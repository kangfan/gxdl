"""icon-redraw-20261126 批次驱动：登录一次、参考图缓存复用、逐任务生成下载。
用法: python icon_redraw_20261126.py --tasks G:/demos/gxdl/ResourceCache/icon-redraw-20261126/tasks.json
凭据: %USERPROFILE%/.gala-credentials.json 或 GALA_USER/GALA_PASS
"""
import argparse
import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gala_generate as g

ROOT = "G:/demos/gxdl"
STYLE_REF = ROOT + "/ResourceCache/style-reference/main-ui.webp"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--tasks", required=True)
    ap.add_argument("--cred-file", dest="cred_file",
                    default=os.path.join(os.environ.get("USERPROFILE", ""), ".gala-credentials.json"))
    a = ap.parse_args()
    tasks = json.load(open(a.tasks, encoding="utf-8"))

    op = g.make_opener()
    g.login(op, a.cred_file if os.path.exists(a.cred_file) else None)

    # 查询并记录 catalog 实际模型名
    cat = g.call(op, "GET", "/api/model-catalog")
    models = [m["key"] for p in cat.get("providers", []) for m in p.get("models", [])]
    print("catalog models:", models)

    ref_cache = {}
    def ref(path):
        if path not in ref_cache:
            ext = os.path.splitext(path)[1].lower().lstrip(".")
            ct = {"png": "image/png", "webp": "image/webp", "jpg": "image/jpeg"}[ext]
            ref_cache[path] = g.upload(op, path, os.path.basename(path), ct)
        return ref_cache[path]

    for t in tasks:
        refs = [ref(p) for p in t["refs"]]
        ppath = t["prompt"] if os.path.isabs(t["prompt"]) else os.path.join(ROOT, t["prompt"])
        prompt = open(ppath, encoding="utf-8").read()
        payload = {"provider_id": g.PROVIDER, "model": t.get("model", models[0]),
                   "prompt": prompt, "n": 1, "quality": "auto", "reference_images": refs}
        if t.get("size"):
            payload["size"] = t["size"]
        payload.update(t.get("extra", {}))
        r = g.call(op, "POST", "/api/online-image-tasks", payload)
        task_id = r["task_id"]
        print(f"[{t['name']}] task: {task_id}", flush=True)
        images = None
        for i in range(60):
            import time
            time.sleep(10)
            resp = g.call(op, "GET", f"/api/online-image-tasks/{task_id}")
            task = resp.get("task", resp)
            st = task.get("status")
            print(f"[{t['name']}] poll {i}: {st}", flush=True)
            if st == "succeeded":
                images = task["result"]["images"]
                break
            if st in ("failed", "cancelled"):
                print(f"[{t['name']}] FAILED: {task.get('error')}", flush=True)
                break
        if not images:
            continue
        out = t["out"] if os.path.isabs(t["out"]) else os.path.join(ROOT, t["out"])
        os.makedirs(os.path.dirname(out), exist_ok=True)
        with op.open(g.urllib.request.Request(g.BASE + images[0])) as resp, open(out, "wb") as f:
            f.write(resp.read())
        print(f"[{t['name']}] saved: {out}", flush=True)
    print("ALL DONE", flush=True)


if __name__ == "__main__":
    main()
