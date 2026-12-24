import sys,subprocess,time
from urllib.parse import urlencode
sys.path.insert(0,'/opt/huzstudio/monitoring')
from configure import ROOT,grafana
from verify import verify
TOKEN=(ROOT/'grafana-read-token').read_text().strip()
checkpoint=int(time.time())-30
path='/api/datasources/proxy/uid/prometheus/api/v1/query?'+urlencode({'query':'huzstudio_process_memory_bytes{service_name="huzstudio-platform-api"}','time':checkpoint})
before=grafana('GET',path,token=TOKEN)['data']['result']
assert before,'Missing checkpoint metric'
log_path='/api/datasources/proxy/uid/loki/loki/api/v1/query_range?'+urlencode({'query':'{service_name="huzstudio-platform-api"}','start':(checkpoint-300)*1000000000,'end':checkpoint*1000000000,'limit':1})
logs_before=grafana('GET',log_path,token=TOKEN)['data']['result']
assert logs_before,'Missing checkpoint logs'
subprocess.run(['docker','compose','-f','/opt/huzstudio/monitoring/compose.yaml','restart','prometheus','loki','grafana','collector'],check=True)
for attempt in range(30):
    try:
        after=grafana('GET',path,token=TOKEN)['data']['result']
        logs_after=grafana('GET',log_path,token=TOKEN)['data']['result']
        if after==before and logs_after==logs_before:
            print('Restart: historical metric/log checkpoint retained; existing Viewer token and datasource provisioning still valid.',flush=True)
            break
    except (OSError,RuntimeError):
        pass
    time.sleep(2)
else:
    raise RuntimeError('Historical checkpoint not restored after restart.')
verify()
