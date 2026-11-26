"""Local exact-platform archive scans with a verified, read-only, fresh advisory DB."""
import collections
import datetime
import hashlib
import io
import json
import os
from pathlib import Path
import subprocess
import sys
import tarfile

root=Path(__file__).resolve().parents[1]
docker=os.environ.get('DOCKER_EXE',r'C:\Program Files\Docker\Docker\resources\bin\docker.exe' if os.name=='nt' else 'docker')
scanner='aquasec/trivy:0.76.2@sha256:8f6bb947dbc528902e11f2f5be52f7b519f6a39d5d148f41166f2040499768fb'
arguments=sys.argv[1:];candidate=None
if len(arguments)==3 and arguments[0]=='--candidate':
 candidate=arguments[1];services=[arguments[2]]
 if not services[0].replace('-','').isalnum():raise ValueError('Invalid candidate label')
else:services=arguments or ['postgres','rabbitmq','erp-mock','protocol-mock','api','worker','web']
allowed={'postgres','rabbitmq','erp-mock','protocol-mock','api','worker','web'}
if candidate:allowed.add(services[0])
if not services or any(s not in allowed for s in services):raise ValueError('Unknown project service')
verified=json.loads((root/'artifacts/phase5-trivy-db-verified.json').read_text(encoding='utf-8'))
now=datetime.datetime.now(datetime.timezone.utc)
updated=datetime.datetime.fromisoformat(verified['metadata']['UpdatedAt'].replace('Z','+00:00'))
next_update=datetime.datetime.fromisoformat(verified['metadata']['NextUpdate'].replace('Z','+00:00'))
if verified.get('verified') is not True or now-updated>datetime.timedelta(hours=48) or next_update<=now:raise ValueError('DB verification/freshness unavailable')
archives=root/'artifacts/phase5-image-archives';archives.mkdir(exist_ok=True)
results=root/'artifacts/phase5-scan-results';results.mkdir(exist_ok=True)
records=[]
def call(args,timeout):return subprocess.check_output([docker,*args],cwd=root,timeout=timeout)
def require(value,message):
 if not value:raise ValueError(message)
for service in services:
 if candidate:
  image=json.loads(call(['image','inspect',candidate],15))[0];tag=candidate
  container={'Image':image['Id']};expected=None
 else:
  container=json.loads(call(['inspect','integrationhub-'+service+'-1'],15))[0]
  expected=container['ImageManifestDescriptor']['digest'];tag=container['Config']['Image']
 archive=archives/(service+'-'+container['Image'].split(':',1)[1][:16]+'.tar') if candidate else archives/(service+'.tar')
 if archive.exists() and expected:
  with tarfile.open(archive) as previous:
   if 'blobs/sha256/'+expected.split(':',1)[1] not in previous.getnames():
    archive=archives/(service+'-'+expected.split(':',1)[1][:16]+'.tar')
 if not archive.exists():call(['image','save','--platform','linux/amd64','--output',str(archive),tag],120)
 with tarfile.open(archive) as source:
  if candidate:
   index=json.load(source.extractfile('index.json'));platforms=[entry for entry in index['manifests'] if entry.get('platform',{}).get('os')=='linux' and entry.get('platform',{}).get('architecture')=='amd64']
   require(len(platforms)==1,'Candidate must resolve exactly one linux/amd64 platform');expected=platforms[0]['digest']
  def blob(digest):
   content=source.extractfile('blobs/sha256/'+digest.split(':',1)[1]);require(content is not None,'Missing OCI blob')
   data=content.read();require('sha256:'+hashlib.sha256(data).hexdigest()==digest,'Archive OCI blob digest mismatch');return json.loads(data)
  manifest=blob(expected);configuration=blob(manifest['config']['digest'])
  require(configuration['os']=='linux' and configuration['architecture']=='amd64','Wrong image platform')
  docker_manifests=json.load(source.extractfile('manifest.json'))
  if len(docker_manifests)>1:
   # Docker 29 may export sibling aliases. Select only the proven runnable platform;
   # retain the original archive and copy the exact referenced blobs unchanged.
   selected=[entry for entry in docker_manifests if entry['Config']=='blobs/sha256/'+manifest['config']['digest'].split(':',1)[1]]
   require(len(selected)==1,'Ambiguous Docker config selection')
   index=json.load(source.extractfile('index.json'))
   descriptors=[entry for entry in index['manifests'] if entry['digest']==expected]
   require(len(descriptors)==1,'Expected platform absent from OCI index')
   index['manifests']=descriptors
   normalized=archives/(service+'-'+expected.split(':',1)[1][:16]+'-single.tar')
   replacements={'manifest.json':json.dumps(selected).encode(),'index.json':json.dumps(index).encode()}
   wanted={'blobs/sha256/'+digest.split(':',1)[1] for digest in [expected,manifest['config']['digest'],*[layer['digest'] for layer in manifest['layers']]]}
   if normalized.exists():
    with tarfile.open(normalized) as prior:
     data=prior.extractfile('blobs/sha256/'+expected.split(':',1)[1]).read()
     require('sha256:'+hashlib.sha256(data).hexdigest()==expected,'Existing normalized platform mismatch')
     require(len(json.load(prior.extractfile('manifest.json')))==1,'Existing normalized archive is not single-image')
   else:
    with tarfile.open(normalized,'x') as output:
     for entry in source:
      if entry.name in replacements:
       data=replacements[entry.name];header=tarfile.TarInfo(entry.name);header.size=len(data);output.addfile(header,io.BytesIO(data))
      elif entry.name in wanted or entry.name=='oci-layout':
       content=source.extractfile(entry);require(content is not None,'Missing archive content');output.addfile(entry,content)
   archive=normalized
 record={'service':service,'targetType':'candidate' if candidate else 'running','runningImageIndex':container['Image'],'runningPlatformManifest':expected,'verifiedConfigDigest':manifest['config']['digest'],'capturedAt':datetime.datetime.now(datetime.timezone.utc).isoformat(),'archiveBytes':archive.stat().st_size,'archiveName':archive.name}
 arguments=['run','--rm','--name','integrationhub-phase5-scan-'+service,'--network','none','--cpus','1','--memory','1g','--user','65532:65532','--cap-drop','ALL','--security-opt','no-new-privileges','--read-only','--tmpfs','/tmp:rw,nosuid,noexec,size=256m','--tmpfs','/cache:rw,nosuid,noexec,size=256m','--mount','type=volume,source=integrationhub_trivy_verified_phase5,target=/cache/db,volume-subpath=db,readonly','--mount','type=bind,source='+str(archive)+',target=/input/image.tar,readonly','--mount','type=bind,source='+str(results)+',target=/results',scanner,'image','--input','/input/image.tar','--cache-dir','/cache','--cache-backend','memory','--offline-scan','--skip-db-update','--skip-java-db-update','--scanners','vuln','--timeout','3m','--format','json','--output','/results/'+service+'.json']
 with (root/'artifacts'/('phase5-scan-'+service+'.log')).open('wb') as log:
  process=subprocess.run([docker,*arguments],cwd=root,stdout=log,stderr=subprocess.STDOUT,timeout=210)
 record['scannerExitCode']=process.returncode
 if process.returncode==0:
  report=json.loads((results/(service+'.json')).read_text(encoding='utf-8'))
  findings=[item for section in report.get('Results',[]) for item in section.get('Vulnerabilities',[])]
  record['counts']=dict(collections.Counter(item['Severity'] for item in findings));record['securityGate']='FAIL' if any(item['Severity'] in ('HIGH','CRITICAL') for item in findings) else 'PASS'
  record['os']=report.get('Metadata',{}).get('OS',{})
 else:record['securityGate']='BLOCKED'
 records.append(record)
 (root/'artifacts'/('phase5-scan-record-'+service+'.json')).write_text(json.dumps(record,indent=2),encoding='utf-8')
 print(json.dumps(record),flush=True)
raise SystemExit(1 if any(row['securityGate']!='PASS' for row in records) else 0)
