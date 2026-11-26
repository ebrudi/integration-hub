"""Bounded local publication review; outputs counts/paths, never matched secrets."""
import json, re, subprocess
from pathlib import Path
root=Path(__file__).resolve().parents[1]
def git(*args):
    return subprocess.check_output(['git','-C',str(root),*args])
paths=git('ls-files','-z').decode().split('\0')[:-1]
patterns=[rb'AKIA[0-9A-Z]{16}',rb'gh[pousr]_[A-Za-z0-9]{20,}',rb'sk-proj-[A-Za-z0-9_-]{20,}',rb'-----BEGIN (?:RSA |OPENSSH |EC )?PRIVATE KEY-----']
def hit(data):return any(re.search(p,data) for p in patterns)
current=[p for p in paths if hit((root/p).read_bytes())]
commits=git('rev-list','--all').decode().splitlines()
seen=set(); historical=[]; versions=0
for commit in commits:
    for entry in git('ls-tree','-r','-z',commit).split(b'\0'):
        if not entry:continue
        meta,path=entry.split(b'\t',1);kind,sha=meta.split()[1:]
        if kind!=b'blob':continue
        versions+=1
        if sha in seen:continue
        seen.add(sha)
        if hit(git('cat-file','blob',sha.decode())):historical.append({'commit':commit[:12],'path':path.decode()})
suspicious=[p for p in paths if re.search(r'(^|/)(\.env|[^/]+\.(pem|key|pfx|p12|dump|bak|db|sql|zip|tar))$',p,re.I)]
authors=set(git('log','--all','--format=%an <%ae>').decode().splitlines())
report={'trackedFiles':len(paths),'commits':len(commits),'historicalFileVersions':versions,'uniqueHistoricalBlobs':len(seen),'currentPrivatePrefixMatches':current,'historicalPrivatePrefixMatches':historical,'trackedSuspiciousNames':suspicious,'trackedFilesOver1MB':[p for p in paths if (root/p).stat().st_size>1048576],'gitAuthorMetadata':{'distinctIdentities':len(authors),'nonNoreplyIdentities':sum('noreply' not in a.lower() for a in authors),'valuesOmitted':True},'limits':'Bounded known-prefix/name/size scan, not proof of arbitrary secret, PII or proprietary-code absence. Git metadata requires owner privacy review.'}
output=root/'artifacts'/'phase4-publication-final.json';output.parent.mkdir(exist_ok=True)
output.write_text(json.dumps(report,indent=2),encoding='utf-8')
print(json.dumps(report,indent=2))
raise SystemExit(1 if current or historical or suspicious else 0)
