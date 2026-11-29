# -*- coding: utf-8 -*-
import hashlib, glob, os, datetime
for folder in glob.glob(r'C:/Users/admin/AppData/LocalLow/*/古墟大陆'):
    for p in glob.glob(folder + '/gxdl-account-*.json*'):
        st = os.stat(p)
        h = hashlib.md5(open(p, 'rb').read()).hexdigest()
        print(datetime.datetime.fromtimestamp(st.st_mtime).strftime('%m-%d %H:%M'), h, p)
