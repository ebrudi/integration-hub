import {spawnSync} from 'node:child_process';
import {createCipheriv,createDecipheriv,createHash,randomBytes,scryptSync,timingSafeEqual} from 'node:crypto';
import {mkdirSync,readFileSync,writeFileSync,existsSync,lstatSync} from 'node:fs';
import {resolve,dirname,join,relative,isAbsolute} from 'node:path';
import {fileURLToPath} from 'node:url';

export const root=resolve(dirname(fileURLToPath(import.meta.url)),'..');
export const maxArchiveBytes=256*1024*1024;
export const docker=process.env.DOCKER_EXE||(process.platform==='win32'?'C:\\Program Files\\Docker\\Docker\\resources\\bin\\docker.exe':'docker');
export function command(args,{binary=false,input,env}={}){
 const r=spawnSync(docker,args,{cwd:root,encoding:binary?undefined:'utf8',input,env:{...process.env,...env},maxBuffer:maxArchiveBytes,timeout:120000,windowsHide:true});
 if(r.status!==0)throw new Error(`Docker ${args[0]} failed (${r.status??'spawn'}). Details withheld to avoid leaking configuration; inspect task-owned container status.`);
 return binary?r.stdout:r.stdout.trim();
}
export function inspect(id){if(!/^[a-zA-Z0-9_.-]+$/.test(id))throw new Error('Invalid container identifier.');return JSON.parse(command(['inspect',id]))[0]}
export function sourceIdentity(id){
 const c=inspect(id),labels=c.Config.Labels||{},project=labels['com.docker.compose.project'];
 if(labels['com.docker.compose.service']!=='postgres'||!(project==='integrationhub'||project?.startsWith('integrationhub-phase4-')))throw new Error('Backup source must be this IntegrationHub stack or an explicitly labelled isolated Phase IV fixture.');
 const get=k=>(c.Config.Env||[]).find(x=>x.startsWith(k+'='))?.slice(k.length+1);
 const user=get('POSTGRES_USER')||'postgres',database=get('POSTGRES_DB')||user;
 if(!/^[a-zA-Z_][a-zA-Z0-9_]{0,62}$/.test(user)||!/^[a-zA-Z_][a-zA-Z0-9_]{0,62}$/.test(database))throw new Error('Database/user identifiers exceed supported safe subset.');
 return {id:c.Id,name:c.Name.slice(1),project,user,database,image:c.Config.Image,labels};
}
export function artifactPath(value){
 const base=join(root,'artifacts','backups'),p=resolve(value);const rel=relative(base,p);
 if(rel===''||rel==='..'||rel.startsWith('..'+(process.platform==='win32'?'\\':'/'))||isAbsolute(rel))throw new Error('Backup destination must be an individual directory under project artifacts/backups.');
 let current=root;for(const part of relative(root,p).split(/[\\/]/)){current=join(current,part);try{if(lstatSync(current).isSymbolicLink())throw new Error('Backup paths may not follow symlinks or junctions.')}catch(error){if(error.code!=='ENOENT')throw error}}
 return p;
}
function regularFile(path){const st=lstatSync(path);if(!st.isFile()||st.isSymbolicLink()||st.nlink>1)throw new Error('Backup files must be regular unlinked files, not symlinks/junctions/hardlinks.');return st}
export function passphrase(value=process.env.INTEGRATIONHUB_BACKUP_PASSPHRASE){if(typeof value!=='string'||value.length<24||value.length>1024)throw new Error('Supply a private 24..1024-character INTEGRATIONHUB_BACKUP_PASSPHRASE in this process.');return value}
function key(password,salt){return scryptSync(password,salt,32,{N:32768,r:8,p:1,maxmem:64*1024*1024})}
function hex(value,length){if(typeof value!=='string'||!new RegExp('^[a-f0-9]{'+length+'}$').test(value))throw new Error('Invalid backup cryptographic metadata.');return Buffer.from(value,'hex')}
export function seal(data,password,name,directory){
 if(data.length>maxArchiveBytes)throw new Error('Archive exceeds the 256 MiB bounded local-tool limit.');
 const salt=randomBytes(16),nonce=randomBytes(12),secret=key(password,salt);
 try{const cipher=createCipheriv('aes-256-gcm',secret,nonce);cipher.setAAD(Buffer.from(name));const encrypted=Buffer.concat([cipher.update(data),cipher.final()]);const file=name+'.enc';writeFileSync(join(directory,file),encrypted,{flag:'wx',mode:0o600});return {name,file,bytes:encrypted.length,sha256:createHash('sha256').update(encrypted).digest('hex'),salt:salt.toString('hex'),nonce:nonce.toString('hex'),tag:cipher.getAuthTag().toString('hex')}}finally{secret.fill(0)}
}
export function open(entry,password,directory){
 if(!['database.dump','protocol-state.tar'].includes(entry?.name)||entry.file!==entry.name+'.enc'||entry.bytes<1||entry.bytes>maxArchiveBytes)throw new Error('Invalid archive manifest entry.');
 const file=join(directory,entry.file);if(regularFile(file).size!==entry.bytes)throw new Error('Encrypted archive size mismatch.');const encrypted=readFileSync(file);
 const digest=createHash('sha256').update(encrypted).digest();if(!timingSafeEqual(digest,hex(entry.sha256,64)))throw new Error('Encrypted archive SHA256 mismatch.');
 const secret=key(password,hex(entry.salt,32));
 try{const decipher=createDecipheriv('aes-256-gcm',secret,hex(entry.nonce,24));decipher.setAAD(Buffer.from(entry.name));decipher.setAuthTag(hex(entry.tag,32));return Buffer.concat([decipher.update(encrypted),decipher.final()])}catch{throw new Error('Backup authentication failed; password or authenticated archive metadata is incorrect.')}finally{secret.fill(0)}
}
export function createBackup({container,directory,password,protocolContainer}){
 password=passphrase(password);const source=sourceIdentity(container);directory=artifactPath(directory);if(existsSync(directory))throw new Error('Backup directory already exists; no files will be overwritten.');mkdirSync(directory,{recursive:true,mode:0o700});
 const data=command(['exec',source.id,'pg_dump','-U',source.user,'-d',source.database,'--format=custom','--no-owner','--no-acl'],{binary:true});let entry;
 try{entry=seal(data,password,'database.dump',directory)}finally{data.fill(0)}
 const entries=[entry];
 if(protocolContainer){const p=inspect(protocolContainer);if(p.Config.Labels?.['com.docker.compose.project']!==source.project||p.Config.Labels?.['com.docker.compose.service']!=='protocol-mock')throw new Error('Protocol state source must belong to the same IntegrationHub project.');
  const tar=command(['exec',p.Id,'python','-c',"import tarfile,sys; t=tarfile.open(fileobj=sys.stdout.buffer,mode='w|'); [t.add(p,arcname=p.lstrip('/'),recursive=True) for p in ['/run/protocol-secrets','/run/protocol-keys','/run/protocol-trust','/data']]; t.close()"],{binary:true});try{entries.push(seal(tar,password,'protocol-state.tar',directory))}finally{tar.fill(0)}
 }
 const manifest={format:'integrationhub-backup-v1',createdAt:new Date().toISOString(),source:{project:source.project,database:source.database,user:source.user,image:source.image},encryption:{algorithm:'AES-256-GCM',kdf:'scrypt',N:32768,r:8,p:1},entries,scope:protocolContainer?'Database plus separately captured protocol state; quiesce writers for cross-store consistency.':'PostgreSQL logical snapshot only; protocol state must be preserved separately.'};
 writeFileSync(join(directory,'manifest.json'),JSON.stringify(manifest,null,2),{flag:'wx',mode:0o600});return {directory,manifest};
}
export function verifyBackup(directory,password){
 directory=artifactPath(directory);password=passphrase(password);const file=join(directory,'manifest.json');if(regularFile(file).size>64000)throw new Error('Manifest exceeds 64 KB.');const manifest=JSON.parse(readFileSync(file,'utf8'));
 if(manifest.format!=='integrationhub-backup-v1'||JSON.stringify(manifest.encryption)!==JSON.stringify({algorithm:'AES-256-GCM',kdf:'scrypt',N:32768,r:8,p:1})||!Array.isArray(manifest.entries)||manifest.entries.length<1||manifest.entries.length>2||manifest.entries[0].name!=='database.dump'||new Set(manifest.entries.map(x=>x.name)).size!==manifest.entries.length)throw new Error('Unsupported backup format/parameters.');
 const opened=[];try{for(const e of manifest.entries)opened.push({name:e.name,data:open(e,password,directory)});return {manifest,opened}}catch(error){for(const e of opened)e.data.fill(0);throw error}
}
export function restoreBackup({directory,password,target,confirmIsolated=false}){
 if(!confirmIsolated)throw new Error('Explicit --confirm-isolated-restore required.');const identity=sourceIdentity(target);
 if(identity.project==='integrationhub'||!identity.name.startsWith('integrationhub-phase4-')||identity.labels['integrationhub.restore-target']!=='true'||identity.labels['integrationhub.synthetic']!=='true')throw new Error('Restore refuses main/foreign containers; only a labelled isolated synthetic Phase IV target is supported.');
 const tables=command(['exec',identity.id,'psql','-U',identity.user,'-d',identity.database,'-t','-A','-c',"SELECT count(*) FROM pg_tables WHERE schemaname NOT IN ('pg_catalog','information_schema')"]);if(tables!=='0')throw new Error('Restore target is not empty; no overwrite or --clean is permitted.');
 const bundle=verifyBackup(directory,password);
 try{const dump=bundle.opened.find(x=>x.name==='database.dump').data;command(['exec','-i',identity.id,'pg_restore','--list'],{input:dump});command(['exec','-i',identity.id,'pg_restore','-U',identity.user,'-d',identity.database,'--no-owner','--no-acl','--exit-on-error','--single-transaction'],{input:dump});return {target:identity.name,database:identity.database,entriesVerified:bundle.opened.length,protocolStateRestored:false}}finally{for(const e of bundle.opened)e.data.fill(0)}
}
