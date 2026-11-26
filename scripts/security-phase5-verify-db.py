"""Verify trusted OCI layer bytes and bounded Trivy DB metadata before extraction."""
import datetime
import hashlib
import json
from pathlib import Path
import tarfile

root=Path(__file__).resolve().parents[1]
def require(condition,message):
 if not condition:raise ValueError(message)
manifest=json.loads((root/'artifacts/phase5-trivy-mirror-manifest.json').read_text(encoding='utf-8-sig'))
layers=manifest['layers']
require(len(layers)==1 and layers[0]['mediaType']=='application/vnd.aquasec.trivy.db.layer.v1.tar+gzip','Unexpected OCI layer schema')
expected=layers[0]['digest'];require(expected.startswith('sha256:'),'Expected SHA-256 digest')
archive=Path((root/'artifacts/phase5-trivy-db-target.txt').read_text(encoding='utf-8-sig').strip())
require(archive.parent.resolve()==(root/'artifacts').resolve(),'Archive must stay inside project artifacts')
require(archive.stat().st_size==layers[0]['size'] and archive.stat().st_size<=268435456,'Archive size mismatch or limit exceeded')
digest=hashlib.sha256()
with archive.open('rb') as stream:
 for data in iter(lambda:stream.read(1048576),b''):digest.update(data)
require('sha256:'+digest.hexdigest()==expected,'Whole OCI layer digest mismatch')
metadata=None;db_digest=None;members=[]
with tarfile.open(archive,mode='r|gz') as stream:
 for member in stream:
  name=member.name.removeprefix('./')
  require(member.isfile() and name in ('metadata.json','trivy.db') and name not in members,'Unexpected archive member')
  require(0<member.size<=2147483648,'Uncompressed member exceeds bound')
  members.append(name);content=stream.extractfile(member);require(content is not None,'Missing member content')
  if name=='metadata.json':
   require(member.size<=65536,'Metadata too large');metadata=json.loads(content.read())
  else:
   raw=hashlib.sha256()
   for data in iter(lambda:content.read(1048576),b''):raw.update(data)
   db_digest=raw.hexdigest()
require(sorted(members)==['metadata.json','trivy.db'] and metadata is not None and metadata['Version']==2,'Unexpected DB layout or version')
def date(value):return datetime.datetime.fromisoformat(value.replace('Z','+00:00'))
now=datetime.datetime.now(datetime.timezone.utc);updated=date(metadata['UpdatedAt']);next_update=date(metadata['NextUpdate'])
require(-datetime.timedelta(minutes=5)<=now-updated<=datetime.timedelta(hours=48),'DB freshness outside bound')
require(next_update>now,'DB next-update timestamp expired')
report={'verifiedAt':now.isoformat(),'archiveBytes':archive.stat().st_size,'officialLayerDigest':expected,'verified':True,'metadata':metadata,'rawDatabaseSha256DerivedFromVerifiedArchive':db_digest,'members':members,'limits':'TLS official mirror manifest + exact whole-layer digest + schema/freshness verified; official Trivy must still open the BoltDB before accepting scan results.'}
(root/'artifacts/phase5-trivy-db-verified.json').write_text(json.dumps(report,indent=2),encoding='utf-8');print(json.dumps(report,indent=2))
