#!/usr/bin/env python3
"""Read-only live support probe; no customer mutations or private payload output."""
import shlex
import subprocess

REMOTE = r'''
import base64, hashlib, hmac, json, pathlib, subprocess, sys, time, uuid
sys.path.insert(0, '/opt/huzstudio/backend')
from preflight import read_env
values=read_env(pathlib.Path('/etc/huzstudio/runtime/dine.env'))
key=base64.b64decode(values['Management__DineSigningKey'],validate=True)
actor=str(uuid.uuid4())

def get(path, support=False, signed=True):
    args=['curl','--noproxy','*','--silent','--show-error','--connect-timeout','2','--max-time','8','--max-filesize','8388608',
        '--cacert','/etc/huzstudio/ca/backend-ca.pem','--resolve','dine.backend.huzstudio.com:8445:127.0.0.1',
        '--write-out','\n%{http_code}','https://dine.backend.huzstudio.com:8445'+path]
    if signed:
        at=str(int(time.time()))
        message=f'dine-support.v1\n{actor}\n{at}\nGET\n{path}\n\n\n{hashlib.sha256(b"").hexdigest().upper()}' if support else f'dine-management.read\n{actor}\n{at}\nGET\n{path}'
        signature=hmac.new(key,message.encode(),hashlib.sha256).hexdigest().upper()
        for name,value in [('X-Dine-Actor',actor),('X-Dine-Time',at),('X-Dine-Signature',signature)]:
            args+=['--header',name+': '+value]
    result=subprocess.run(args,capture_output=True,text=True,timeout=10)
    if result.returncode:raise RuntimeError('Private TLS read failed; diagnostics suppressed.')
    body,_,status=result.stdout.rpartition('\n')
    return int(status),body

status,body=get('/internal/admin/v1/dine/businesses?pageSize=1')
if status!=200:raise RuntimeError('Business read failed: '+str(status))
businesses=json.loads(body)['items']
if not businesses:raise RuntimeError('No business is available for the read-only probe.')
org=str(uuid.UUID(businesses[0]['organizationId']))
prefix='/internal/admin/v1/dine/support/'+org
status,_=get(prefix+'/workspace',True,False)
if status!=401:raise RuntimeError('Unsigned support read did not fail closed.')
for suffix in ['/workspace','/menus?page=1&pageSize=25','/support-history','/support-notes','/analytics','/assets?page=1']:
    status,body=get(prefix+suffix,True)
    if status!=200:raise RuntimeError('Signed support read failed for '+suffix+': '+str(status))
    json.loads(body)
print('Live private TLS support reads passed: unsigned=401; workspace, menus, history, notes, analytics and media=200. No customer records changed.')
'''

result = subprocess.run(
    ['ssh', '-o', 'BatchMode=yes', 'huz-backend', shlex.join(['sudo', '-n', 'python3', '-c', REMOTE])],
    capture_output=True, text=True, timeout=80)
if result.returncode:
    raise SystemExit('Read-only Dine support verification failed; private diagnostics suppressed.')
print(result.stdout.strip())
