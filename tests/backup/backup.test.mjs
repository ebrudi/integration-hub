import test from 'node:test';
import assert from 'node:assert/strict';
import {randomBytes,randomUUID} from 'node:crypto';
import {mkdirSync,readFileSync,writeFileSync,linkSync,symlinkSync} from 'node:fs';
import {join} from 'node:path';
import {root,artifactPath,seal,open,restoreBackup} from '../../scripts/backup-lib.mjs';
const password=randomBytes(32).toString('base64');
function directory(){const d=join(root,'artifacts','backups','unit-'+randomUUID());mkdirSync(d,{recursive:true});return d}
test('encrypted archive roundtrips without plaintext in stored bytes',()=>{const d=directory(),body=Buffer.from('Synthetic backup payload '+randomUUID()),entry=seal(body,password,'database.dump',d);assert.deepEqual(open(entry,password,d),body);assert.ok(!readFileSync(join(d,entry.file)).includes(body))});
test('ciphertext tampering is rejected by checksum before restore',()=>{const d=directory(),entry=seal(Buffer.from('Synthetic backup'),password,'database.dump',d);const file=join(d,entry.file),bytes=readFileSync(file);bytes[0]^=1;writeFileSync(file,bytes);assert.throws(()=>open(entry,password,d),/SHA256 mismatch/)});
test('wrong passphrase and authenticated metadata fail closed',()=>{const d=directory(),entry=seal(Buffer.from('Synthetic backup'),password,'database.dump',d);assert.throws(()=>open(entry,randomBytes(32).toString('base64'),d),/authentication failed/);assert.throws(()=>open({...entry,tag:'00'.repeat(16)},password,d),/authentication failed/)});
test('manifest filenames cannot traverse and output stays in project artifacts',()=>{assert.throws(()=>artifactPath(join(root,'docs','wrong')),/individual directory/);assert.throws(()=>open({name:'database.dump',file:'../escape',bytes:1},password,directory()),/manifest entry/)});
test('restore cannot proceed without explicit isolated confirmation',()=>assert.throws(()=>restoreBackup({target:'integrationhub-postgres-1'}),/confirm-isolated-restore/));
test('backup paths and archive reads refuse filesystem links',()=>{const d=directory(),entry=seal(Buffer.from('Synthetic backup'),password,'database.dump',d);linkSync(join(d,entry.file),join(d,'linked.enc'));assert.throws(()=>open(entry,password,d),/regular unlinked files/);const target=directory(),link=join(directory(),'junction');symlinkSync(target,link,process.platform==='win32'?'junction':'dir');assert.throws(()=>artifactPath(join(link,'new')),/symlinks or junctions/)});
