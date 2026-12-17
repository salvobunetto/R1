#!/usr/bin/env python3
"""Esegue una sola prova fisica e salva il risultato (nessun mock)."""
import subprocess, sys, datetime
from pathlib import Path
root=Path(__file__).resolve().parent
if len(sys.argv)!=2 or sys.argv[1] not in ('version','nfc','uhf'):
    raise SystemExit('Uso: python3 read_tag.py version|nfc|uhf')
mode=sys.argv[1];log=root/'logs'/(datetime.datetime.now().strftime('%Y%m%d-%H%M%S')+'-'+mode+'.txt')
with log.open('w') as f:
    f.write('time='+datetime.datetime.now().astimezone().isoformat()+'\n');f.flush()
    p=subprocess.Popen([str(root/'r1_hid'),'--'+mode],cwd=root,stdout=f,stderr=subprocess.STDOUT)
    try: code=p.wait(timeout=18)
    except (subprocess.TimeoutExpired,KeyboardInterrupt):
        p.terminate()
        try: code=p.wait(timeout=3)
        except subprocess.TimeoutExpired:
            p.kill();p.wait();code=124
            f.write('\nHARD_TIMEOUT: processo terminato; arresto radio non confermato, scollegare il lettore.\n')
print(log.read_text());print('Log:',log);raise SystemExit(code)
