import argparse
import contextlib
import datetime as dt
import json
import os
import pathlib
import shutil
import subprocess
import sys
import time


def checkouts():
    here = pathlib.Path(__file__).resolve().parent.parent
    out = subprocess.run(["git", "-C", str(here), "worktree", "list", "--porcelain"], capture_output=True, text=True, encoding="utf-8")
    return [pathlib.Path(l[9:]) for l in out.stdout.splitlines() if l.startswith("worktree ")] or [here]


# git lists the main checkout first. Every worktree shares its lock and claims, or a session in one would see its own empty folder and a free lock.
CHECKOUTS = checkouts()
ROOT = CHECKOUTS[0]
LOGS = ROOT / "Logs"
LOCK = LOGS / "buildlock"
OWNER = LOCK / "owner.txt"
CLAIMS = LOGS / "claims.json"
CLAIMS_GUARD = LOGS / "claims.lock"
QUEUE = LOGS / "buildqueue"
STALE_MINUTES = 25
POLL_SECONDS = 10
TICKET_SECONDS = 90


def now():
    return dt.datetime.now().replace(microsecond=0)


def project_processes():
    script = ("Get-CimInstance Win32_Process -Filter \"Name='Unity.exe' or Name='Deepbound.exe'\" | "
              "Select-Object ProcessId,Name,CommandLine | ConvertTo-Json -Compress")
    try:
        out = subprocess.run(["powershell", "-NoProfile", "-Command", script], capture_output=True, text=True, timeout=30).stdout.strip()
    except (OSError, subprocess.TimeoutExpired):
        return None
    if not out:
        return []
    rows = json.loads(out)
    rows = rows if isinstance(rows, list) else [rows]
    roots = [str(c).replace("\\", "/").lower() for c in CHECKOUTS]
    found = []
    for r in rows:
        cmd = (r.get("CommandLine") or "").replace("\\", "/")
        if r["Name"] == "Deepbound.exe" or any(root in cmd.lower() for root in roots):
            found.append((r["ProcessId"], r["Name"], cmd))
    return found


TOOL_FLAGS = ("-gallery", "-shots", "-camptour", "-bosstest", "-autoplay", "-navcheck", "-smoketest", "-testclient", "-perfprobe",
              "-talkshots", "-ixshots", "-floortour")


def kind(name, cmd):
    if name == "Unity.exe":
        return "batch build" if "-batchmode" in cmd else "Unity editor open on this project (batch builds will fail until it closes)"
    if "-smoketest" in cmd or "-testclient" in cmd:
        return "smoke test"
    if any(f in cmd for f in TOOL_FLAGS):
        return "tool window"
    return "the user's game (never close it)"


def describe(procs):
    if procs is None:
        return ["  (could not list processes)"]
    return [f"  {pid} {name}: {kind(name, cmd)}" for pid, name, cmd in procs]


def read_owner():
    try:
        text = OWNER.read_text(encoding="utf-8").strip()
    except OSError:
        return None, None
    since = None
    if "| since " in text:
        with contextlib.suppress(ValueError):
            since = dt.datetime.fromisoformat(text.rsplit("| since ", 1)[1].strip())
    if since is None:
        with contextlib.suppress(OSError):
            since = dt.datetime.fromtimestamp(OWNER.stat().st_mtime).replace(microsecond=0)
    return text, since


def lock_state():
    if not LOCK.exists():
        return "free", None, None, project_processes()
    text, since = read_owner()
    procs = project_processes()
    age = (now() - since).total_seconds() / 60 if since else None
    busy = procs is None or any(n == "Deepbound.exe" or "-batchmode" in c for _, n, c in procs)
    stale = age is not None and age > STALE_MINUTES and not busy
    return ("stale" if stale else "held"), text, age, procs


def take(who, why):
    LOGS.mkdir(exist_ok=True)
    try:
        LOCK.mkdir()
    except FileExistsError:
        return False
    OWNER.write_text(f"{who} | {why} | since {now().isoformat()}\n", encoding="utf-8")
    return True


def release(who, force=False):
    if not LOCK.exists():
        return True
    text, _ = read_owner()
    state = lock_state()[0]
    if text and not text.startswith(who + " ") and not (force and state == "stale"):
        print(f"not yours: {text}" + ("" if state != "stale" else "  (stale: release with --force)"))
        return False
    with contextlib.suppress(OSError):
        OWNER.unlink()
    LOCK.rmdir()
    return True


def waiting():
    """Tickets of live waiters, oldest first. A waiter rewrites its ticket on every poll, so an old one belongs to a dead process."""
    live = []
    for t in sorted(QUEUE.glob("*.txt")) if QUEUE.exists() else []:
        with contextlib.suppress(OSError):
            if time.time() - t.stat().st_mtime < TICKET_SECONDS:
                live.append(t)
            else:
                t.unlink()
    return live


def wait_for_lock(who, why, minutes):
    QUEUE.mkdir(parents=True, exist_ok=True)
    ticket = QUEUE / f"{time.time_ns()}_{os.getpid()}.txt"
    text = f"{who} | {why} | waiting since {now().isoformat()}\n"
    deadline = time.time() + minutes * 60
    try:
        while True:
            ticket.write_text(text, encoding="utf-8")
            if waiting()[:1] == [ticket] and take(who, why):
                return True
            if time.time() >= deadline:
                return False
            time.sleep(POLL_SECONDS)
    finally:
        with contextlib.suppress(OSError):
            ticket.unlink()


def cmd_status(_):
    state, text, age, procs = lock_state()
    if state == "free":
        print("lock: free")
    else:
        print(f"lock: {state} by {text}" + (f" ({age:.0f} min)" if age is not None else ""))
    for line in describe(procs) or ["  no Unity or Deepbound processes for this project"]:
        print(line)
    for place, t in enumerate(waiting(), 1):
        with contextlib.suppress(OSError):
            print(f"  next {place}: {t.read_text(encoding='utf-8').strip()}")
    claims = load_claims()
    print("claims:" if claims else "claims: none")
    for path, c in sorted(claims.items()):
        print(f"  {path}: {c['who']} ({c['why']}, since {c['since']})")


def cmd_take(a):
    if take(a.who, a.why):
        print("taken")
        return 0
    state, text, age, _ = lock_state()
    print(f"held: {text}" + (f" ({age:.0f} min)" if age is not None else "") + ("  STALE" if state == "stale" else ""))
    return 1


def cmd_release(a):
    return 0 if release(a.who, a.force) else 1


def cmd_run(a):
    command = " ".join(a.command).strip()
    if not command:
        print("give the command after --")
        return 2
    bash = shutil.which("bash")
    if not wait_for_lock(a.who, a.why, a.wait):
        print(f"gave up after {a.wait:.0f} min: {read_owner()[0]}")
        return 1
    procs = project_processes() or []
    if any(kind(n, c).startswith("the user's game") for _, n, c in procs):
        release(a.who)
        print("the user's game is running: not starting")
        return 1
    try:
        return subprocess.call([bash, "-c", command] if bash else command, shell=bash is None)
    finally:
        release(a.who)


@contextlib.contextmanager
def claims_guard():
    LOGS.mkdir(exist_ok=True)
    for _ in range(100):
        try:
            CLAIMS_GUARD.mkdir()
            break
        except FileExistsError:
            time.sleep(0.1)
    else:
        CLAIMS_GUARD.rmdir()
        CLAIMS_GUARD.mkdir()
    try:
        yield
    finally:
        CLAIMS_GUARD.rmdir()


def load_claims():
    try:
        return json.loads(CLAIMS.read_text(encoding="utf-8"))
    except (OSError, ValueError):
        return {}


def save_claims(claims):
    tmp = CLAIMS.with_suffix(".tmp")
    tmp.write_text(json.dumps(claims, indent=1, sort_keys=True), encoding="utf-8")
    os.replace(tmp, CLAIMS)


def norm(path):
    p = pathlib.Path(path)
    p = (p if p.is_absolute() else pathlib.Path.cwd() / p).resolve()
    with contextlib.suppress(ValueError):
        return p.relative_to(ROOT).as_posix()
    return p.as_posix()


def conflicts(claims, who, path):
    return [(k, c) for k, c in claims.items() if c["who"] != who and (k == path or path.startswith(k + "/") or k.startswith(path + "/"))]


def cmd_claim(a):
    with claims_guard():
        claims = load_claims()
        blocked = [(p, k, c) for p in map(norm, a.paths) for k, c in conflicts(claims, a.who, p)]
        if blocked:
            for p, k, c in blocked:
                print(f"{p}: claimed by {c['who']} as {k} ({c['why']})")
            return 1
        for p in map(norm, a.paths):
            claims[p] = {"who": a.who, "why": a.why, "since": now().isoformat()}
        save_claims(claims)
    print("claimed")
    return 0


def cmd_unclaim(a):
    with claims_guard():
        claims = load_claims()
        wanted = set(map(norm, a.paths)) if a.paths else None
        for k in [k for k, c in claims.items() if c["who"] == a.who and (wanted is None or k in wanted)]:
            del claims[k]
        save_claims(claims)
    print("released")
    return 0


def cmd_check(a):
    claims = load_claims()
    hits = [(p, k, c) for p in map(norm, a.paths) for k, c in conflicts(claims, a.who, p)]
    for p, k, c in hits:
        print(f"{p}: claimed by {c['who']} as {k} ({c['why']})")
    return 1 if hits else 0


def main():
    ap = argparse.ArgumentParser(description="Shared build lock and file claims for parallel Deepbound sessions.")
    sub = ap.add_subparsers(dest="cmd", required=True)
    sub.add_parser("status").set_defaults(fn=cmd_status)
    p = sub.add_parser("take"); p.add_argument("who"); p.add_argument("why"); p.set_defaults(fn=cmd_take)
    p = sub.add_parser("release"); p.add_argument("who"); p.add_argument("--force", action="store_true"); p.set_defaults(fn=cmd_release)
    p = sub.add_parser("run"); p.add_argument("who"); p.add_argument("why"); p.add_argument("--wait", type=float, default=240)
    p.set_defaults(fn=cmd_run)
    p = sub.add_parser("claim"); p.add_argument("who"); p.add_argument("why"); p.add_argument("paths", nargs="+"); p.set_defaults(fn=cmd_claim)
    p = sub.add_parser("unclaim"); p.add_argument("who"); p.add_argument("paths", nargs="*"); p.set_defaults(fn=cmd_unclaim)
    p = sub.add_parser("check"); p.add_argument("who"); p.add_argument("paths", nargs="+"); p.set_defaults(fn=cmd_check)
    argv = sys.argv[1:]
    cut = argv.index("--") if "--" in argv else len(argv)
    a = ap.parse_args(argv[:cut])
    a.command = argv[cut + 1:]
    sys.exit(a.fn(a) or 0)


if __name__ == "__main__":
    main()
