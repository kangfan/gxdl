import hashlib, os, glob

save_dir = os.path.expandvars(r"%USERPROFILE%\AppData\LocalLow\FunGame\古墟大陆")
base_dir = r"G:/demos/gxdl/Reference/ReskinAB-20261126/save-backup"

def md5(path):
    with open(path, "rb") as f:
        return hashlib.md5(f.read()).hexdigest()

for cur in sorted(glob.glob(os.path.join(save_dir, "gxdl-account-*.json"))):
    name = os.path.basename(cur)
    base = os.path.join(base_dir, name)
    if os.path.exists(base):
        same = md5(cur) == md5(base)
        print(("MATCH " if same else "DIFF  ") + name)
    else:
        print("NO-BASELINE " + name + " mtime=" + str(os.path.getmtime(cur)))
