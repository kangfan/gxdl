"""GALA-STUDIO 生图管线：登录 → 上传参考图 → 提交生成任务 → 轮询 → 下载原图。
用法:
  python gala_generate.py --out raw/mockup.png --prompt-file p1.txt [--ref a.webp --ref b.png]
                          [--model gpt-image-2.6-sunburst-auto] [--size 1024x1536]
凭据来源（按优先级）：
  1. --cred-file <path>：JSON 文件，格式 {"username": "...", "password": "..."}
     （推荐放在仓库外，如 %USERPROFILE%/.gala-credentials.json，勿提交入库）
  2. 环境变量 GALA_USER / GALA_PASS（LDAP 账号）
"""
import argparse
import http.cookiejar
import json
import os
import sys
import time
import urllib.request

BASE = "http://gala-studio.wckj.com"
PROVIDER = "gala-gateway"


def make_opener():
    jar = http.cookiejar.CookieJar()
    return urllib.request.build_opener(urllib.request.HTTPCookieProcessor(jar))


def call(op, method, path, payload=None, raw=None, headers=None):
    data = None
    h = dict(headers or {})
    if payload is not None:
        data = json.dumps(payload).encode()
        h["Content-Type"] = "application/json"
    elif raw is not None:
        data = raw
    req = urllib.request.Request(BASE + path, data=data, method=method, headers=h)
    with op.open(req, timeout=120) as r:
        body = r.read()
    if not body:
        return {}
    try:
        return json.loads(body)
    except ValueError:
        return body


def load_creds(cred_file):
    """凭据：优先 --cred-file（JSON：{"username","password"}），否则环境变量。"""
    if cred_file:
        with open(cred_file, encoding="utf-8") as f:
            c = json.load(f)
        return c["username"], c["password"]
    if os.environ.get("GALA_USER") and os.environ.get("GALA_PASS"):
        return os.environ["GALA_USER"], os.environ["GALA_PASS"]
    raise SystemExit("no credentials: pass --cred-file (JSON {username,password}) "
                     "or set GALA_USER/GALA_PASS")


def login(op, cred_file=None):
    user, pwd = load_creds(cred_file)
    r = call(op, "POST", "/auth/login", {
        "username": user,
        "password": pwd,
    })
    if not r.get("authenticated"):
        raise SystemExit(f"login failed: {r}")


def upload(op, path, filename, content_type):
    size = os.path.getsize(path)
    sess = call(op, "POST", "/api/assets/uploads", {
        "filename": filename, "content_type": content_type,
        "size_bytes": size, "kind": "image", "folder": "",
        "purpose": "asset", "operation": "",
    })
    asset_id = sess["asset_id"]
    part = sess["parts"][0]
    if part["size_bytes"] != size:
        raise SystemExit("part size mismatch")
    # OSS 预签名按无 Content-Type 计算，PUT 必须用 octet-stream，带文件真实 mime 会 403
    op.open(urllib.request.Request(part["upload_url"], data=open(path, "rb").read(), method="PUT",
                                   headers={"Content-Type": "application/octet-stream"}), timeout=300).read()
    done = call(op, "POST", f"/api/assets/uploads/{asset_id}/complete", {})
    print(f"uploaded {filename} -> asset {done.get('id') or asset_id}")
    return {"id": str(done.get("id") or asset_id), "url": str(done.get("url")), "kind": "image", "mime": content_type}


def generate(op, prompt, refs, model, size):
    payload = {"provider_id": PROVIDER, "model": model, "prompt": prompt,
               "n": 1, "quality": "auto", "reference_images": refs}
    if size:
        payload["size"] = size
    r = call(op, "POST", "/api/online-image-tasks", payload)
    task_id = r["task_id"]
    print("task:", task_id)
    for i in range(60):
        time.sleep(10)
        t = call(op, "GET", f"/api/online-image-tasks/{task_id}")
        task = t.get("task", t)
        st = task.get("status")
        print(f"  poll {i}: {st}")
        if st == "succeeded":
            return task["result"]["images"]
        if st in ("failed", "cancelled"):
            raise SystemExit(f"task {st}: {task.get('error')}")
    raise SystemExit("task timeout")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--cred-file", dest="cred_file", default="",
                    help="JSON 凭据文件路径，格式 {\"username\":\"...\",\"password\":\"...\"}")
    ap.add_argument("--out", required=True)
    ap.add_argument("--prompt-file")
    ap.add_argument("--prompt")
    ap.add_argument("--ref", action="append", default=[])
    ap.add_argument("--model", default="gpt-image-2.6-sunburst-auto")
    ap.add_argument("--size", default="")
    a = ap.parse_args()
    prompt = a.prompt or (open(a.prompt_file, encoding="utf-8").read() if a.prompt_file else None)
    if not prompt:
        raise SystemExit("need --prompt or --prompt-file")

    op = make_opener()
    login(op, a.cred_file or None)
    refs = []
    for p in a.ref:
        ext = os.path.splitext(p)[1].lower().lstrip(".")
        ct = {"png": "image/png", "webp": "image/webp", "jpg": "image/jpeg", "jpeg": "image/jpeg"}[ext]
        refs.append(upload(op, p, os.path.basename(p), ct))
    images = generate(op, prompt, refs, a.model, a.size)
    out_dir = os.path.dirname(os.path.abspath(a.out))
    os.makedirs(out_dir, exist_ok=True)
    for i, img_path in enumerate(images):
        suffix = f"_{i}" if len(images) > 1 else ""
        dest = os.path.splitext(a.out)[0] + suffix + ".png"
        with op.open(urllib.request.Request(BASE + img_path)) as r, open(dest, "wb") as f:
            f.write(r.read())
        print("saved:", dest)


if __name__ == "__main__":
    main()
