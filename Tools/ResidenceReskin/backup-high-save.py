import glob, shutil, os
src = glob.glob(r'C:\Users\admin\AppData\LocalLow\FunGame\*\gxdl-account-e7a96b7d*.json')[0]
dst = r'G:\demos\gxdl\ResourceCache\high-20261126-save-backup.json'
shutil.copy2(src, dst)
print('backed up', os.path.getsize(dst), 'bytes')
