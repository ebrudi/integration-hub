"""Local bounded privacy checks. Matched identities and private paths are never printed."""
import json
from pathlib import Path
import re
import struct
import subprocess

root=Path(__file__).resolve().parents[1]
def git(*args):return subprocess.check_output(['git','-C',str(root),*args])
paths=git('ls-files','-z').decode().split('\0')[:-1]
private_path=re.compile(rb'(?:(?i:[A-Za-z]:[\\/]Users[\\/][^\s\\/<>"\x00]{2,})|/(?:Users|home)/[^\s/<>"\x00]{2,})')
emails=re.compile(rb'[A-Za-z0-9_.+%-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}')
current_paths=[];email_contexts=[];pngs=[]
for name in paths:
 data=(root/name).read_bytes()
 if private_path.search(data):current_paths.append(name)
 if not data.startswith(b'\x89PNG\r\n\x1a\n'):
  matches=emails.findall(data)
  if matches:email_contexts.append({'path':name,'count':len(matches),'class':'upstream-notice' if 'NOTICES' in name else 'synthetic-example' if all(x.rsplit(b'@',1)[1].lower().endswith((b'.invalid',b'example.com',b'example.org')) for x in matches) else 'review-required'})
  continue
 offset=8;chunks=[];private=False;identity=False
 while offset+12<=len(data):
  size=struct.unpack('>I',data[offset:offset+4])[0];kind=data[offset+4:offset+8];payload=data[offset+8:offset+8+size];offset+=size+12
  if kind in (b'tEXt',b'zTXt',b'iTXt',b'eXIf'):
   chunks.append(kind.decode());private|=bool(private_path.search(payload));identity|=bool(emails.search(payload))
 pngs.append({'path':name,'metadataChunks':chunks,'privatePathInMetadata':private,'emailInMetadata':identity})
seen=set();history_paths=[]
commits=git('rev-list','--all').decode().splitlines()
for commit in commits:
 for entry in git('ls-tree','-r','-z',commit).split(b'\0'):
  if not entry:continue
  meta,name=entry.split(b'\t',1);kind,sha=meta.split()[1:]
  if kind!=b'blob' or sha in seen:continue
  seen.add(sha)
  if private_path.search(git('cat-file','blob',sha.decode())):history_paths.append({'commit':commit[:12],'path':name.decode()})
authors=set(git('log','--all','--format=%an <%ae>').decode().splitlines())
report={'trackedFiles':len(paths),'commits':len(commits),'uniqueBlobsReviewed':len(seen),'currentPrivatePathFiles':current_paths,'historicalPrivatePathFiles':history_paths,'emailContexts':email_contexts,'gitAuthorMetadata':{'distinctIdentities':len(authors),'nonNoreply':sum('noreply' not in x.lower() for x in authors),'valuesOmitted':True},'screenshots':pngs,'limits':'PNG metadata inspection only; visible raster content needs human/browser review. Known local-path/email patterns are bounded and cannot prove universal PII absence. No history or identity changed.'}
(root/'artifacts/phase5-privacy.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print(json.dumps({k:v for k,v in report.items() if k!='screenshots'},indent=2));print('PNG files inspected:',len(pngs),'metadata identity/path flags:',sum(x['privatePathInMetadata'] or x['emailInMetadata'] for x in pngs))
