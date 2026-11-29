"""批次 A 驱动：按 gen-specs.json 逐条生成（登录一次，逐条上传附件 → 提交任务 → 轮询 → 下载）。
用法:
  python batch_a_generate.py --batch ResourceCache/chapter-dungeon-20261126 \
      [--cred-file C:/Users/<u>/.gala-credentials.json] [--only ch05] [--model gpt-image-2.6-sunburst-auto]
凭据同 gala_generate.py：--cred-file JSON {"username","password"} 或环境变量 GALA_USER/GALA_PASS。
gen-log.json 逐条记录：附件路径/SHA256/上传 asset id、任务 id、状态、下载文件。
"""
import argparse
import hashlib
import json
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gala_generate as G


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for c in iter(lambda: f.read(1 << 20), b""):
            h.update(c)
    return h.hexdigest()


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--batch", required=True)
    ap.add_argument("--cred-file", dest="cred_file", default="")
    ap.add_argument("--only", default="", help="只跑 key 含此子串的条目（续跑）")
    ap.add_argument("--model", default="")
    a = ap.parse_args()

    specs_doc = json.load(open(os.path.join(a.batch, "gen-specs.json"), encoding="utf-8"))
    model = a.model or specs_doc.get("model", G.PROVIDER and "gpt-image-2.6-sunburst-auto")
    log_path = os.path.join(a.batch, "gen-log.json")
    log = {"modelRequested": model, "entries": []}
    if os.path.exists(log_path):
        log = json.load(open(log_path, encoding="utf-8"))
    done_keys = {e["key"] for e in log["entries"] if e.get("status") == "succeeded"}

    op = G.make_opener()
    G.login(op, a.cred_file or None)
    print("login ok")

    try:
        catalog = G.call(op, "GET", "/api/model-catalog")
        log["modelCatalogObserved"] = catalog if isinstance(catalog, (dict, list)) else str(catalog)[:2000]
    except Exception as e:  # 目录查询失败不阻塞，但如实记录
        log["modelCatalogObserved"] = f"query failed: {e}"
    json.dump(log, open(log_path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)

    for spec in specs_doc["specs"]:
        key = spec["key"]
        if a.only and a.only not in key:
            continue
        if key in done_keys or os.path.exists(os.path.join(a.batch, spec["out"])):
            print(f"skip {key} (done)")
            continue
        entry = {"key": key, "model": model, "size": spec["size"],
                 "referenceImages": [], "uploads": []}
        prompt = open(os.path.join(a.batch, spec["promptFile"]), encoding="utf-8").read()
        refs = []
        for ref in spec["refs"]:
            path = ref["path"]
            ref_sha = sha256(path)
            up = G.upload(op, path, os.path.basename(path),
                          "image/webp" if path.endswith(".webp") else "image/png")
            entry["referenceImages"].append({"role": ref["role"], "path": path, "sha256": ref_sha,
                                             "uploaded": True, "assetId": up["id"]})
            refs.append(up)
            print(f"  uploaded {os.path.basename(path)} ({ref['role']}) -> {up['id']}")
        payload = {"provider_id": G.PROVIDER, "model": model, "prompt": prompt,
                   "n": 1, "quality": "auto", "reference_images": refs, "size": spec["size"]}
        if spec.get("background"):
            payload["background"] = spec["background"]
            payload["output_format"] = spec.get("outputFormat", "png")
        r = G.call(op, "POST", "/api/online-image-tasks", payload)
        task_id = r["task_id"]
        entry["taskId"] = task_id
        print(f"{key}: task {task_id}")
        images = None
        for i in range(60):
            time.sleep(10)
            t = G.call(op, "GET", f"/api/online-image-tasks/{task_id}")
            task = t.get("task", t)
            st = task.get("status")
            print(f"  poll {i}: {st}")
            if st == "succeeded":
                images = task["result"]["images"]
                break
            if st in ("failed", "cancelled"):
                entry["status"] = st
                entry["error"] = str(task.get("error"))
                break
        if not images:
            entry.setdefault("status", "timeout")
            log["entries"].append(entry)
            json.dump(log, open(log_path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
            raise SystemExit(f"{key} did not succeed: {entry.get('error', 'timeout')}")
        dest = os.path.join(a.batch, spec["out"])
        os.makedirs(os.path.dirname(dest), exist_ok=True)
        with op.open(urllib_request(images[0])) as resp, open(dest, "wb") as f:
            f.write(resp.read())
        entry["status"] = "succeeded"
        entry["output"] = spec["out"]
        entry["outputSha256"] = sha256(dest)
        log["entries"].append(entry)
        json.dump(log, open(log_path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        print(f"saved: {dest}")

    ok = sum(1 for e in log["entries"] if e.get("status") == "succeeded")
    print(f"DONE {ok}/{len(specs_doc['specs'])} succeeded")


def urllib_request(url):
    import urllib.request
    return urllib.request.Request(G.BASE + url)


if __name__ == "__main__":
    main()
