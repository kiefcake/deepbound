"""Builds the Blender-made characters.

  python tools/blender/build.py                       export every model to Assets/Art/Blender/Resources/Blender
  python tools/blender/build.py twice_crowned         export one
  python tools/blender/build.py twice_crowned --preview [--only Head,Grip]   render a contact sheet instead

BLENDER names the Blender 5.3 executable; the default is the portable copy under ~/Tools/blender.
"""
import argparse
import os
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
OUT = ROOT / "Assets/Art/Blender/Resources/Blender"
SHOTS = ROOT / "Shots/blender"
BLENDER = os.environ.get("BLENDER") or str(Path.home() / "Tools/blender/blender-5.3.1-windows-x64/blender.exe")


def fbx_name(model):
    return "".join(w.capitalize() for w in model.split("_"))


def blender(model, *args):
    done = subprocess.run([BLENDER, "--background", "--factory-startup", "--python-exit-code", "1", "--python", str(HERE / "run_model.py"), "--", model, *args],
                          capture_output=True, text=True, encoding="utf-8", errors="replace")
    keep = [l for l in done.stdout.splitlines() if l.startswith("[figure]")]
    print("\n".join(keep))
    if done.returncode:
        print(done.stdout[-3000:], done.stderr[-4000:], sep="\n")
    return done.returncode


def sheet(folder, name, tags):
    from PIL import Image
    shots = [Image.open(p) for p in (folder / ("%s_%s.png" % (name, t)) for t in tags) if p.exists()]
    size = shots[0].width
    wide = Image.new("RGB", (size * 3, size * ((len(shots) + 2) // 3)))
    for i, s in enumerate(shots):
        wide.paste(s.convert("RGB"), (i % 3 * size, i // 3 * size))
    path = folder / (name + "_sheet.png")
    wide.save(path)
    print("[figure] sheet", path)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("models", nargs="*")
    ap.add_argument("--preview", action="store_true")
    ap.add_argument("--only", default="")
    ap.add_argument("--size", type=int, default=720)
    ap.add_argument("--blend", help="also save the assembled scene to this .blend, to look at it in Blender")
    a = ap.parse_args()
    models = a.models or sorted(p.stem for p in (HERE / "models").glob("*.py"))
    failed = 0
    for m in models:
        args = ["--size", str(a.size)]
        if a.blend:
            args += ["--blend", str(Path(a.blend).resolve())]
        if a.preview:
            args += ["--render", str(SHOTS)] + (["--only", a.only] if a.only else [])
        else:
            args += ["--export", str(OUT / (fbx_name(m) + ".fbx"))]
        code = blender(m, *args)
        failed += code != 0
        if a.preview and not code:
            sheet(SHOTS, fbx_name(m), ["front", "quarter", "side", "back"] + ([] if a.only else ["bust", "last"]))
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
