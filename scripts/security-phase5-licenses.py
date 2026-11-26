"""Compare checked-in dependency license catalogs against exact package locks."""
import json
from pathlib import Path
root=Path(__file__).resolve().parents[1]
def load(path):return json.loads((root/path).read_text(encoding='utf-8-sig'))
nuget=set()
for folder in ('src','tests'):
 for path in (root/folder).glob('*/packages.lock.json'):
  for packages in json.loads(path.read_text(encoding='utf-8-sig'))['dependencies'].values():
   for name,meta in packages.items():
    if meta.get('type')!='Project':nuget.add(name.lower()+'/'+meta['resolved'])
nucatalog={item['Package'].lower() for item in load('docs/product/NUGET_LICENSE_INVENTORY.json')}
npmlock=load('src/integration-hub-web/package-lock.json')['packages'];npm={name for name in npmlock if name}
npmrows=load('docs/product/NPM_LICENSE_INVENTORY.json');npmcatalog={item['path'] for item in npmrows}
pins=[line.split('==') for line in (root/'src/protocol-mock/requirements.txt').read_text().splitlines() if '==' in line]
pythonrows=load('docs/phase-iii/PYTHON_LICENSE_INVENTORY.json')
report={'nugetResolved':len(nuget),'nugetInventory':len(nucatalog),'nugetMissing':sorted(nuget-nucatalog),'nugetExtra':sorted(nucatalog-nuget),'npmLockEntries':len(npm),'npmInventory':len(npmcatalog),'npmMissing':sorted(npm-npmcatalog),'npmExtra':sorted(npmcatalog-npm),'npmVersionMismatch':[x['path'] for x in npmrows if x['path'] in npmlock and x['version']!=npmlock[x['path']]['version']],'pythonPinned':len(pins),'pythonInventory':len(pythonrows),'pythonMissing':[name for name,version in pins if not any(x['name'].lower()==name.lower() and x['version']==version for x in pythonrows)],'noticeFilesPresent':all((root/name).exists() for name in ['THIRD_PARTY_NOTICES.md','src/protocol-mock/THIRD_PARTY_NOTICES.md']),'limit':'Catalog coverage/version checks, not a legal certification or final project-license decision.'}
(root/'artifacts/phase5-license-catalog.json').write_text(json.dumps(report,indent=2),encoding='utf-8');print(json.dumps(report,indent=2))
raise SystemExit(1 if any(report[name] for name in ['nugetMissing','nugetExtra','npmMissing','npmExtra','npmVersionMismatch','pythonMissing']) or not report['noticeFilesPresent'] else 0)
