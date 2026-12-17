import subprocess, plistlib, json, datetime
from pathlib import Path
p=subprocess.run(['/usr/sbin/ioreg','-r','-c','IOUSBHostDevice','-a'],capture_output=True,timeout=15)
if p.returncode: raise SystemExit(p.stderr.decode())
items=plistlib.loads(p.stdout)
keys=['USB Product Name','USB Vendor Name','idVendor','idProduct','bDeviceClass','bDeviceSubClass','bDeviceProtocol','locationID','bInterfaceNumber','bInterfaceClass','bInterfaceSubClass','bInterfaceProtocol','IORegistryEntryName']
found=[]; candidates=[]
def walk(x,matched=False):
    if not isinstance(x,dict): return
    matched=matched or (x.get('idVendor')==0x2047 and x.get('idProduct')==0x301)
    if matched: found.append({k:x[k] for k in keys if k in x})
    elif x.get('bInterfaceClass')==3: candidates.append({k:x[k] for k in keys if k in x})
    for c in x.get('IORegistryEntryChildren',[]): walk(c,matched)
for x in items: walk(x)
result={'time':datetime.datetime.now().astimezone().isoformat(),'target':'2047:0301','matches':found,'other_hid_interfaces':candidates if not found else []}
s=json.dumps(result,indent=2); print(s)
Path(__file__).with_name('logs').joinpath('usb.json').write_text(s+'\n')
