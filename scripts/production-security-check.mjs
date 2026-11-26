import assert from 'node:assert/strict';
import { createHmac, randomBytes } from 'node:crypto';
import { spawnSync } from 'node:child_process';
import { existsSync } from 'node:fs';

const docker = existsSync('C:/Program Files/Docker/Docker/resources/bin/docker.exe') ? 'C:/Program Files/Docker/Docker/resources/bin/docker.exe' : 'docker';
const tag = `ihub-security-${randomBytes(5).toString('hex')}`;
const network=tag+'-private';let networkCreated=false;
const names = { db: `${tag}-db`, dev: `${tag}-dev`, prod: `${tag}-prod`, rejected: `${tag}-rejected` };
const created = new Set();
const secret = () => randomBytes(32).toString('hex');
const databasePassword = secret(), demoPassword = secret(), ownerPassword = secret(), developmentKey = secret(), productionKey = secret();
let checks = 0;
const keepAlive = setInterval(() => {}, 1000);
function command(args, allowedFailure = false) {
  const r = spawnSync(docker, args, { encoding: 'utf8', timeout: 60000, windowsHide: true });
  if (r.status !== 0 && !allowedFailure) throw new Error(`Docker operation failed (${args[0]}); output withheld to avoid credential disclosure.`);
  return r;
}
function check(value, name) { assert.ok(value, name); checks++; console.log(`PASS ${name}`); }
const delay = ms => new Promise(resolve => setTimeout(resolve, ms));
async function until(action, name) {
  const end = Date.now() + 60000;
  while (Date.now() < end) { try { if (await action()) return; } catch {} await delay(500); }
  throw new Error(`Timed out: ${name}`);
}
async function request(base, path, body, token) {
  const response = await fetch(base + path, { method: body === undefined ? 'GET' : 'POST', headers: { ...(body === undefined ? {} : { 'Content-Type': 'application/json' }), ...(token ? { Authorization: `Bearer ${token}` } : {}) }, body: body === undefined ? undefined : JSON.stringify(body), signal: AbortSignal.timeout(5000) });
  return { status: response.status, body: await response.json().catch(() => null) };
}
function startApi(name, environment, key, image) {
  const args = ['run', '-d', '--name', name, '--label','integrationhub.audit.run='+tag,'--network', network, '--memory','384m','--cpus','0.75','-p', '127.0.0.1::8080'];
  for (const [k, v] of Object.entries({ ASPNETCORE_ENVIRONMENT: environment, DOTNET_ENVIRONMENT: environment, ASPNETCORE_URLS: 'http://+:8080', ConnectionStrings__Database: `Host=${names.db};Database=synthetic_security;Username=synthetic;Password=${databasePassword}`, Jwt__Key: key, DEMO_PASSWORD: demoPassword })) args.push('-e', `${k}=${v}`);
  args.push(image); command(args); created.add(name);
  return JSON.parse(command(['inspect', name]).stdout)[0];
}
function baseOf(container) { return `http://127.0.0.1:${container.NetworkSettings.Ports['8080/tcp'][0].HostPort}`; }
try {
  const current = JSON.parse(command(['inspect', 'integrationhub-api-1']).stdout)[0];
  const image = current.Image;
  command(['network','create','--label','integrationhub.audit.run='+tag,network]);networkCreated=true;
  command(['run', '-d', '--name', names.db,'--label','integrationhub.audit.run='+tag, '--network', network,'--memory','256m','--cpus','0.5','--tmpfs','/var/lib/postgresql/data:rw,nosuid,size=128m', '-e', 'POSTGRES_USER=synthetic', '-e', `POSTGRES_PASSWORD=${databasePassword}`, '-e', 'POSTGRES_DB=synthetic_security', process.env.POSTGRES_TEST_IMAGE||'integrationhub-postgres:17.12-secure']); created.add(names.db);
  await until(() => command(['exec', names.db, 'pg_isready', '-U', 'synthetic', '-d', 'synthetic_security'], true).status === 0, 'isolated PostgreSQL startup');
  const devBase = baseOf(startApi(names.dev, 'Development', developmentKey, image));
  await until(async () => (await request(devBase, '/health')).status === 200, 'isolated Development API startup');
  const demo = await request(devBase, '/api/auth/login', { username: 'admin', password: demoPassword });
  check(demo.status === 200, 'isolated Development demo account can log in');
  const owner = await request(devBase, '/api/users', { username: 'synthetic-production-owner', password: ownerPassword, role: 'Admin' }, demo.body.token);
  check(owner.status === 201 && owner.body.isDevelopmentDemo === false, 'explicit owner account is non-demo');
  const before = await request(devBase, '/api/users', undefined, demo.body.token);
  check(before.body.length === 5 && before.body.filter(x => x.isDevelopmentDemo).length === 4, 'only four demo users and explicit owner exist');
  const developmentOwner = await request(devBase, '/api/auth/login', { username: 'synthetic-production-owner', password: ownerPassword });
  assert.equal(developmentOwner.status, 200);
  command(['stop', '-t', '5', names.dev]);
  const prodBase = baseOf(startApi(names.prod, 'Production', productionKey, image));
  await until(async () => (await request(prodBase, '/health')).status === 200, 'isolated Production API startup');
  check((await request(prodBase, '/api/auth/login', { username: 'admin', password: demoPassword })).status === 401, 'Production rejects persisted demo account');
  const productionOwner = await request(prodBase, '/api/auth/login', { username: 'synthetic-production-owner', password: ownerPassword });
  check(productionOwner.status === 200, 'Production accepts explicitly provisioned owner');
  const after = await request(prodBase, '/api/users', undefined, productionOwner.body.token);
  check(after.status === 200 && after.body.length === 5, 'Production does not seed extra accounts');
  check((await request(prodBase, '/api/users', undefined, developmentOwner.body.token)).status === 401, 'Production rejects Development-signed owner JWT');
  const demoParts = demo.body.token.split('.');
  const demoInput = `${demoParts[0]}.${demoParts[1]}`;
  const productionSignedDemo = `${demoInput}.${createHmac('sha256', productionKey).update(demoInput).digest('base64url')}`;
  check((await request(prodBase, '/api/users', undefined, productionSignedDemo)).status === 401, 'Production rejects demo JWT even with valid Production signature');
  const rejected = startApi(names.rejected, 'Production', 'development-only-integrationhub-signing-key-2026-change-before-production', image);
  await until(() => JSON.parse(command(['inspect', rejected.Id]).stdout)[0].State.Running === false, 'public-key Production startup rejection');
  const state = JSON.parse(command(['inspect', rejected.Id]).stdout)[0].State;
  check(state.ExitCode !== 0, 'Production public development signing key exits nonzero');
  console.log(`Production security checks passed: ${checks}. Random credentials and keys were neither printed nor persisted by this script.`);
} catch (error) {
  console.error(error instanceof assert.AssertionError ? error.message : String(error.message ?? error));
  process.exitCode = 1;
} finally {
  for (const name of [names.rejected, names.prod, names.dev, names.db]) if (created.has(name)){const c=JSON.parse(command(['inspect',name]).stdout)[0];assert.equal(c.Config.Labels['integrationhub.audit.run'],tag);command(['stop','-t','10',c.Id],true);}
  if(networkCreated)console.log('Isolated identity fixture containers/network retained stopped; no volumes deleted.');
  clearInterval(keepAlive);
}
