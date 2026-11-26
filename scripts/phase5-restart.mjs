import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {existsSync} from 'node:fs';
import {join} from 'node:path';
import {command,inspect,root} from './backup-lib.mjs';
// Explicit coordinated maintenance command; never imported by the normal E2E suite.
assert.ok(process.argv.includes('--confirm-coordinated-api-recreate'),'Explicit coordinated API recreation flag required');
const require=createRequire(join(root,'src','integration-hub-web','package.json')),{chromium}=require('@playwright/test');
const browserPath=process.env.CHROME_PATH||['C:/Program Files/Google/Chrome/Application/chrome.exe','C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(existsSync);assert.ok(browserPath,'Installed Chrome/Edge required');
const web=command(['compose','-p','integrationhub','ps','-q','web']),old=command(['compose','-p','integrationhub','ps','-q','api']),oldMounts=inspect(old).Mounts.filter(m=>m.Type==='volume').map(m=>m.Name).sort();let checks=0;
function check(v,label){assert.ok(v,label);checks++;console.log('PASS '+label)}
if(!process.argv.includes('--verify-current-replacement')){
command(['compose','-p','integrationhub','up','-d','--no-deps','--no-build','--force-recreate','api']);
const replacement=command(['compose','-p','integrationhub','ps','-q','api']);check(replacement!==old,'Actual API container was recreated');
check(command(['compose','-p','integrationhub','ps','-q','web'])===web,'Existing Nginx web container remains unchanged');
assert.deepEqual(inspect(replacement).Mounts.filter(m=>m.Type==='volume').map(m=>m.Name).sort(),oldMounts);check(true,'API recreation preserves exact existing credential/key/trust volume identities');
}
const deadline=Date.now()+90000;while(Date.now()<deadline){try{const r=await fetch('http://127.0.0.1:5180/health',{signal:AbortSignal.timeout(4000)}),proxy=await fetch('http://127.0.0.1:4280/api/dashboard',{signal:AbortSignal.timeout(4000)});if(r.ok&&(await r.json()).status==='Healthy'&&proxy.status===401)break;}catch{}await new Promise(r=>setTimeout(r,1000));}assert.ok(Date.now()<deadline,'Web proxy must recover actual API health within bounded deadline');check(true,'Unrecreated Nginx proxy recovers healthy replacement API and its authorization challenge');
const browser=await chromium.launch({headless:true,executablePath:browserPath});
try{
 const page=await browser.newPage({viewport:{width:1440,height:1050}});await page.addInitScript(()=>{localStorage.setItem('ih-language','en');localStorage.setItem('ih-theme','light')});await page.goto('http://127.0.0.1:4280/');
 await page.getByLabel('Username',{exact:true}).fill('admin');await page.getByLabel('Password',{exact:true}).fill(process.env.DEMO_PASSWORD||'IntegrationHub!2026_Local');
 const response=page.waitForResponse(r=>r.url().endsWith('/api/auth/login')&&r.request().method()==='POST');await page.getByRole('button',{name:/^Sign in/}).click();assert.equal((await response).status(),200);await page.locator('nav').waitFor();check(true,'Real browser sign-in succeeds through preserved web proxy after API replacement');
 await page.screenshot({path:join(root,'screenshots','phase5-api-recreate-login.png')});
 await page.route('**/api/mappings',route=>route.fulfill({status:502,contentType:'text/html',body:'<!DOCTYPE html><html><body>private upstream details</body></html>'}));await page.locator('nav button[data-page="Mapping studio"]').click();const alert=page.getByRole('alert');await alert.waitFor();const text=await alert.innerText();check(text.includes('API is temporarily unreachable')&&!text.includes('<html>')&&!text.includes('private upstream'),'Post-restart browser converts HTML gateway failure to safe actionable feedback');
}finally{await browser.close();}
console.log(`Phase V API recreation/browser recovery: ${checks} checks passed. Persistent data preserved; no volumes deleted.`);
