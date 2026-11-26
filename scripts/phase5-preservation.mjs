import assert from 'node:assert/strict';
import {createHash} from 'node:crypto';
import {mkdirSync,readFileSync,writeFileSync,existsSync} from 'node:fs';
import {join,resolve,relative,isAbsolute} from 'node:path';
import {command,inspect,root} from './backup-lib.mjs';
// Read-only database access. No authentication, writes, restart or volume operations.
const args=process.argv.slice(2),arg=k=>args.includes(k)?args[args.indexOf(k)+1]:undefined,mode=args[0];
assert.ok(['capture','verify'].includes(mode),'Use capture or verify');
const id=arg('--id'),name=arg('--name');assert.match(id||'',/^[a-f0-9-]{36}$/i);assert.ok(name&&name.length<=200,'Explicit protected mapping name required');
const base=join(root,'artifacts','phase5'),file=resolve(arg('--file')||join(base,'protected-mapping.json')),rel=relative(base,file);assert.ok(rel&&!isAbsolute(rel)&&rel!=='..'&&!rel.startsWith('..\\')&&!rel.startsWith('../'),'Evidence must remain under ignored artifacts/phase5');
const pg=command(['compose','-p','integrationhub','ps','-q','postgres']);const c=inspect(pg);assert.equal(c.Config.Labels['com.docker.compose.project'],'integrationhub');assert.equal(c.Config.Labels['com.docker.compose.service'],'postgres');
const result=command(['exec','-i',pg,'psql','-X','-A','-t','-v','ON_ERROR_STOP=1','-U','integrationhub','-d','integrationhub'],{input:'BEGIN READ ONLY;\nSELECT json_agg(row_to_json(m) ORDER BY "Id") FROM "Mappings" m;\nROLLBACK;'});
const line=result.split(/\r?\n/).find(x=>x.trim().startsWith('['));assert.ok(line,'Mapping JSON query missing');const rows=JSON.parse(line);
const canonical=v=>Array.isArray(v)?v.map(canonical):v&&typeof v==='object'?Object.fromEntries(Object.keys(v).sort().map(k=>[k,canonical(v[k])])):v;
const fingerprint=row=>createHash('sha256').update(JSON.stringify(canonical({...row,RulesJson:JSON.parse(row.RulesJson)}))).digest('hex');
const selected=rows.find(x=>x.Id===id);assert.ok(selected,'Protected mapping ID must exist');assert.equal(selected.Name,name,'Protected mapping name');assert.equal(selected.Version,1,'Protected immutable version must remain v1');assert.equal(JSON.parse(selected.RulesJson).length,5,'Protected mapping must retain five rules');
const current={format:'IntegrationHub.PhaseV.MappingPreservation.v1',at:new Date().toISOString(),protected:{id,name,version:1,rules:5,sha256:fingerprint(selected)},versions:rows.map(x=>({id:x.Id,sha256:fingerprint(x)}))};
if(mode==='capture'){assert.ok(!existsSync(file),'Refuse overwrite of original preservation baseline');mkdirSync(base,{recursive:true});writeFileSync(file,JSON.stringify(current,null,2),{flag:'wx'});console.log('PASS captured protected mapping v1/five-rule immutable fingerprint and '+rows.length+' existing versions; evidence ignored');}
else{const before=JSON.parse(readFileSync(file,'utf8'));assert.equal(before.format,current.format);assert.deepEqual(current.protected,before.protected,'Protected mapping immutable fingerprint changed');for(const old of before.versions)assert.equal(current.versions.find(x=>x.id===old.id)?.sha256,old.sha256,'Existing mapping version changed or disappeared: '+old.id);console.log('PASS protected mapping name/v1/five rules and all '+before.versions.length+' pre-existing immutable versions preserved; additions allowed');}
