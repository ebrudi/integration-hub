"""Query public PyPI version advisories for the ten public locked dependency names."""
import json
from pathlib import Path
from urllib.request import urlopen
checks=[]
for line in Path('/app/requirements.txt').read_text().splitlines():
    if '==' not in line:continue
    name,version=line.split('==')
    with urlopen('https://pypi.org/pypi/'+name+'/'+version+'/json',timeout=15) as response:data=json.load(response)
    checks.append({'name':name,'version':version,'vulnerabilities':[v['id'] for v in data.get('vulnerabilities',[])]})
print(json.dumps({'source':'PyPI version JSON vulnerability feed, not an OS scan or exhaustive security guarantee','checks':checks},indent=2))
raise SystemExit(1 if any(check['vulnerabilities'] for check in checks) else 0)
