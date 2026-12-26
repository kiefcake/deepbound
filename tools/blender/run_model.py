"""Runs inside Blender (see build.py): builds one model, then previews or exports it."""
import argparse
import importlib
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path[:0] = [str(HERE), str(HERE / "models")]

import figure  # noqa: E402

FULL = (("front", 0, 4, None), ("quarter", 35, 6, None), ("side", 90, 4, None), ("back", 180, 6, None))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("model")
    ap.add_argument("--export")
    ap.add_argument("--render")
    ap.add_argument("--blend")
    ap.add_argument("--only", default="", help="comma-separated pivots: preview just these, close up")
    ap.add_argument("--size", type=int, default=720)
    a = ap.parse_args(sys.argv[sys.argv.index("--") + 1:])
    start = time.time()
    module = importlib.import_module(a.model)
    fig = module.make().build()
    fig.report()
    print("[figure] built in %.0f s" % (time.time() - start))
    if a.export:
        fig.export(Path(a.export))
    if a.blend:
        fig.save(Path(a.blend))
    if a.render:
        folder = Path(a.render)
        folder.mkdir(parents=True, exist_ok=True)
        if a.only:
            only = tuple(a.only.split(","))
            fig.show(only=only)
            fig.render(folder, [(t, y, p, only) for t, y, p, _ in FULL], a.size)
        else:
            fig.show()
            bust = (("bust", 20, 3, ("Head",)),) if any(o.name.endswith("__Head") for o in fig.objects) else ()
            fig.render(folder, FULL + bust, a.size)
            if fig.late:
                fig.show(last=True)
                fig.render(folder, (("last", 30, 5, None),), a.size)
        print("[figure] rendered in %.0f s" % (time.time() - start))


main()
