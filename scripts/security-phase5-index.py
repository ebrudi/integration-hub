"""Inspect exact staged Git blobs without changing the index or printing matched values."""
import json
from pathlib import Path
import re
import struct
import subprocess
import zlib

root=Path(__file__).resolve().parents[1]
def git(*args):return subprocess.check_output(['git','-C',str(root),*args])
prefixes=[rb'AKIA[0-9A-Z]{16}',rb'gh[pousr]_[A-Za-z0-9]{20,}',rb'sk-proj-[A-Za-z0-9_-]{20,}',rb'-----BEGIN (?:RSA |OPENSSH |EC )?PRIVATE KEY-----']
private_path=re.compile(rb'(?:(?i:[A-Za-z]:[\\/]Users[\\/][^\s\\/<>"\x00]{2,})|/(?:Users|home)/[^\s/<>"\x00]{2,})')
email=re.compile(rb'[A-Za-z0-9_.+%-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}')
matches=[];paths=[];suspicious=[];large=[];pngs=[];unmerged=[];personal_paths=[]
for record in git('ls-files','--stage','-z').split(b'\0'):
 if not record:continue
 meta,path=record.split(b'\t',1);mode,sha,stage=meta.split();name=path.decode('utf-8');paths.append(name)
 if stage!=b'0':unmerged.append(name);continue
 if mode==b'160000':raise ValueError('Submodule requires separate publication review')
 data=git('cat-file','blob',sha.decode())
 if any(re.search(pattern,data) for pattern in prefixes):matches.append(name)
 if not data.startswith(b'\x89PNG\r\n\x1a\n') and private_path.search(data):personal_paths.append(name)
 if re.search(r'(^|/)(\.env|[^/]+\.(pem|key|pfx|p12|dump|bak|db|sql|zip|tar))$',name,re.I):suspicious.append(name)
 if len(data)>1048576:large.append(name)
 if not data.startswith(b'\x89PNG\r\n\x1a\n'):continue
 offset=8;chunks=[];flag=False
 while offset+12<=len(data):
  size=struct.unpack('>I',data[offset:offset+4])[0]
  if size>len(data)-offset-12:raise ValueError('Malformed PNG staged blob: '+name)
  kind=data[offset+4:offset+8];payload=data[offset+8:offset+8+size];offset+=size+12
  if kind in (b'tEXt',b'zTXt',b'iTXt',b'eXIf'):
   chunks.append(kind.decode('ascii'));texts=[payload]
   if kind==b'zTXt':
    compressed=payload.split(b'\0',1)[1][1:];decoder=zlib.decompressobj();texts.append(decoder.decompress(compressed,1048576))
   flag|=any(bool(private_path.search(text) or email.search(text)) for text in texts)
 pngs.append({'path':name,'metadataChunks':chunks,'identityOrPersonalPathInMetadata':flag})
report={'scope':'Exact stage-0 index blobs; current working tree and historical blobs are reviewed separately. Raster pixels are not OCR-cleared.','stagedFiles':len(paths),'knownPrefixMatchPaths':matches,'personalHomePathFiles':personal_paths,'suspiciousFilenamePaths':suspicious,'filesOver1MiB':large,'unmergedPaths':unmerged,'pngFiles':len(pngs),'pngMetadataIdentityFlagPaths':[x['path'] for x in pngs if x['identityOrPersonalPathInMetadata']],'pngMetadata':pngs,'unstagedTrackedPaths':git('diff','--name-only','-z').decode('utf-8').split('\0')[:-1],'limits':'Known private-token/key prefixes and metadata patterns only; no universal arbitrary-secret/PII/proprietary-code guarantee. Matched values and author emails are never printed.'}
(root/'artifacts/phase5-exact-index-review.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print(json.dumps({k:v for k,v in report.items() if k!='pngMetadata'},indent=2))
raise SystemExit(1 if matches or personal_paths or suspicious or unmerged or report['pngMetadataIdentityFlagPaths'] else 0)
