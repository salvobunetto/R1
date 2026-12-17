#!/usr/bin/env python3
"""Build e prova limitata nel tempo; nessuna scrittura USB."""
from pathlib import Path
import subprocess, datetime
root=Path(__file__).resolve().parent
(root/'logs').mkdir(exist_ok=True)
stamp=datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
def run(args,name,timeout=20):
    try:
        p=subprocess.run(args,cwd=root,capture_output=True,text=True,timeout=timeout)
        s=f"time={datetime.datetime.now().astimezone().isoformat()}\ncommand={args!r}\nexit={p.returncode}\n{p.stdout}{p.stderr}"
    except subprocess.TimeoutExpired as e:
        s=f'TIMEOUT after {timeout}s: {args!r}\n{e.stdout!r}\n{e.stderr!r}\n'
    (root/'logs'/f'{stamp}-{name}.txt').write_text(s);print(s)
    return p.returncode if 'p' in locals() else 124
run(['/usr/bin/sw_vers'],'macos')
run(['/usr/bin/uname','-m'],'arch')
run(['/usr/bin/xcrun','clang','--version'],'compiler')
if run(['/usr/bin/xcrun','clang','-arch','arm64','-Wall','-Wextra','-O2','-framework','IOKit','-framework','CoreFoundation','r1_hid.c','-o','r1_hid'],'build'):
    raise SystemExit(1)
run(['/usr/bin/file','r1_hid'],'binary')
run(['/usr/bin/python3','usb_probe.py'],'usb')
raise SystemExit(run([str(root/'r1_hid')],'hid',10))
