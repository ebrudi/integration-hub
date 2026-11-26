"""Inventory installed Python dependency metadata/licenses; no network or secrets."""
from importlib import metadata
import json
from pathlib import Path
requirements={line.split('==')[0].lower() for line in Path('/app/requirements.txt').read_text().splitlines() if '==' in line}
items=[];notices=['# Protocol mock Python third-party notices','', 'Generated from pinned installed distributions. IntegrationHub project license remains undecided. License files remain installed in each distribution; this aggregate preserves supplied texts.','']
for dist in sorted(metadata.distributions(),key=lambda d:d.metadata['Name'].lower()):
    name=dist.metadata['Name']
    if name.lower() not in requirements:continue
    item={'name':name,'version':dist.version,'license':dist.metadata.get('License-Expression') or dist.metadata.get('License'),'source':dist.metadata.get_all('Project-URL') or [],'licenseFiles':[]}
    notices+=['## '+name+' '+dist.version,'']
    for file in dist.files or []:
        if '.dist-info/' not in str(file) or not any(word in file.name.upper() for word in ['LICENSE','COPYING','NOTICE']):continue
        path=Path(dist.locate_file(file))
        if path.is_file():
            item['licenseFiles'].append(str(file));notices+=['### '+str(file),'','```text',path.read_text(encoding='utf-8'),'```','']
    items.append(item)
print(json.dumps({'packages':items,'notices':'\n'.join(notices)},ensure_ascii=True))
