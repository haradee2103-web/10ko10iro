# 十個十色: Blender を開いたまま、リポジトリの Logs/Blender/run_request.txt に書かれたスクリプトを
# 裏で(--background で別の Blender を起動して)実行する見張り役。開いているシーンには触れない。
# 使い方: Blender の Python コンソールで
#   exec(open(r"C:\Users\G2538\Documents\GitHub\10ko10iro\Tools\Blender\watch_runner.py", encoding="utf-8").read())
import os
import subprocess

import bpy

JIKKO_REPO = r"C:\Users\G2538\Documents\GitHub\10ko10iro"
JIKKO_DIR = os.path.join(JIKKO_REPO, "Logs", "Blender")


def jikko_poll():
    req = os.path.join(JIKKO_DIR, "run_request.txt")
    try:
        if os.path.exists(req):
            with open(req, encoding="utf-8") as f:
                script = f.read().strip()
            os.remove(req)
            log = open(os.path.join(JIKKO_DIR, "run_log.txt"), "w", encoding="utf-8")
            subprocess.Popen(
                [bpy.app.binary_path, "--background", "--factory-startup",
                 "--python", os.path.join(JIKKO_REPO, script)],
                stdout=log, stderr=subprocess.STDOUT, cwd=JIKKO_REPO)
            log.close()
            with open(os.path.join(JIKKO_DIR, "runner_status.txt"), "w", encoding="utf-8") as f:
                f.write("started " + script)
    except Exception as e:  # 見張りは止めない
        with open(os.path.join(JIKKO_DIR, "runner_status.txt"), "w", encoding="utf-8") as f:
            f.write("error " + repr(e))
    return 2.0


os.makedirs(JIKKO_DIR, exist_ok=True)
if not bpy.app.timers.is_registered(jikko_poll):
    bpy.app.timers.register(jikko_poll, persistent=True)
with open(os.path.join(JIKKO_DIR, "runner_status.txt"), "w", encoding="utf-8") as f:
    f.write("watching")
print("jikko runner: watching", JIKKO_DIR)
