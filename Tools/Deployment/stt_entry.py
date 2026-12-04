"""Packaged lifetime adapter; the verified STT decoder/model/server is unchanged."""
import os, runpy, sys, threading, time
from pathlib import Path
parent = int(os.environ.get("PNL_SERVICE_PARENT", "0"))
if parent <= 0:
    raise SystemExit("Missing service owner")
if sys.platform == "darwin":
    if os.getppid() != parent:
        raise SystemExit("Invalid service owner")
    def watch():
        while os.getppid() == parent:
            time.sleep(0.5)
        os._exit(0)
    threading.Thread(target=watch, daemon=True).start()
# runpy does not modify import paths under -I. Explicit trusted bundled directory only.
sys.path.insert(0, str(Path(__file__).resolve().parent))
runpy.run_path(str(Path(__file__).with_name("server.py")), run_name="__main__")
