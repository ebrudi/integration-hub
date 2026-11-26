"""Read-only proof that the final healthy fleet matches the reviewed scanner artifacts."""
import collections
import datetime
import json
import os
from pathlib import Path
import subprocess

root=Path(__file__).resolve().parents[1]
docker=os.environ.get('DOCKER_EXE',r'C:\Program Files\Docker\Docker\resources\bin\docker.exe' if os.name=='nt' else 'docker')
targets={'postgres':'postgres-fixed-candidate','rabbitmq':'rabbit-base-candidate','erp-mock':'erp-fixed-candidate','protocol-mock':'protocol-fixed-candidate','api':'api','worker':'worker','web':'web-fixed-candidate'}
verified=json.loads((root/'artifacts/phase5-trivy-db-verified.json').read_text(encoding='utf-8'))
now=datetime.datetime.now(datetime.timezone.utc)
updated=datetime.datetime.fromisoformat(verified['metadata']['UpdatedAt'].replace('Z','+00:00'))
expiry=datetime.datetime.fromisoformat(verified['metadata']['NextUpdate'].replace('Z','+00:00'))
if verified.get('verified') is not True or now-updated>datetime.timedelta(hours=48) or expiry<=now:raise ValueError('Verified advisory metadata is stale/unavailable')
rows=[]
for service,label in targets.items():
    live=json.loads(subprocess.check_output([docker,'inspect','integrationhub-'+service+'-1'],timeout=15))[0]
    record=json.loads((root/'artifacts'/('phase5-scan-record-'+label+'.json')).read_text(encoding='utf-8'))
    result=json.loads((root/'artifacts/phase5-scan-results'/(label+'.json')).read_text(encoding='utf-8'))
    findings=[v for section in result.get('Results',[]) for v in section.get('Vulnerabilities',[])]
    counts=dict(collections.Counter(v['Severity'] for v in findings))
    manifest=live['ImageManifestDescriptor']['digest'];health=live['State'].get('Health',{}).get('Status')
    match=manifest==record['runningPlatformManifest'] and result['Metadata']['ImageID']==record['verifiedConfigDigest']
    rows.append({'service':service,'actualImageIndex':live['Image'],'actualPlatformManifest':manifest,'reviewedPlatformManifest':record['runningPlatformManifest'],'reviewedConfigDigest':record['verifiedConfigDigest'],'exactRunnableImageMatch':match,'health':health,'counts':counts,'securityGate':'PASS' if match and health=='healthy' and not counts.get('HIGH',0) and not counts.get('CRITICAL',0) else 'FAIL'})
report={'checkedAt':now.isoformat(),'advisoryLayerDigest':verified['officialLayerDigest'],'rawDbSha256':verified['rawDatabaseSha256DerivedFromVerifiedArchive'],'advisoryUpdatedAt':verified['metadata']['UpdatedAt'],'advisoryNextUpdate':verified['metadata']['NextUpdate'],'images':rows,'limits':'Digest/config agreement transfers completed archive scan findings to the deployed runnable image; this read-only check does not itself rerun transport, restore or UI tests.'}
(root/'artifacts/phase5-final-deployed-images.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print(json.dumps(report,indent=2))
raise SystemExit(1 if any(row['securityGate']!='PASS' for row in rows) else 0)
