import {test,expect} from '@playwright/test';
import {signIn} from './auth';
test('actual login validation loading mapping errors and message empty states remain usable',async({page})=>{
 await page.goto('/');await expect(page.getByRole('button',{name:/^Sign in/})).toBeDisabled();
 await page.getByLabel('Password',{exact:true}).fill('not-a-valid-demo-password');
 const rejected=page.waitForResponse(response=>response.url().endsWith('/api/auth/login'));
 await page.getByRole('button',{name:/^Sign in/}).click();expect((await rejected).status()).toBe(401);
 await expect(page.getByRole('alert')).toBeVisible();await page.screenshot({path:'../../screenshots/phase4-login-error.png'});
 let release!:()=>void;const gate=new Promise<void>(resolve=>release=resolve);
 await page.route('**/api/dashboard',async route=>{await gate;await route.continue()});
 try{
  await signIn(page);await expect(page.getByRole('progressbar',{name:'Loading',exact:true})).toBeVisible();
  await expect(page.getByLabel('Loading dashboard',{exact:true})).toBeVisible();
  await page.screenshot({path:'../../screenshots/phase4-dashboard-loading.png'});
 }finally{release()}
 await expect(page.locator('.metric-grid .metric strong').first()).toBeVisible();
 await page.locator('.live-toggle input').uncheck();
 await page.locator('nav button[data-page="Message monitor"]').click();
 await page.getByRole('textbox',{name:'Search messages',exact:true}).fill('phase4-no-match-'+Date.now());await page.getByRole('button',{name:'Search',exact:true}).click();
 await expect(page.getByRole('cell',{name:'No messages match these filters.',exact:true})).toBeVisible();await page.screenshot({path:'../../screenshots/phase4-message-empty.png'});
 await page.locator('nav button[data-page="Mapping studio"]').focus();await page.keyboard.press('Enter');
 await expect(page.locator('#workspace-title')).toBeFocused();
 await page.getByLabel('JSON payload',{exact:true}).fill('{"broken":');await page.getByRole('button',{name:'Discover source fields',exact:true}).click();
 await expect(page.getByRole('alert')).toBeVisible();await page.evaluate(()=>window.scrollTo(0,0));await page.screenshot({path:'../../screenshots/phase4-mapping-validation.png'});
 await page.getByLabel('JSON payload',{exact:true}).fill('{"order":{"id":"PHASE4","customer":"Synthetic","total":"12"}}');
 await page.getByRole('button',{name:'▷ Preview',exact:true}).click();await expect(page.getByRole('heading',{name:'Transformation preview',exact:true}).locator('..').locator('pre')).toContainText('PHASE4');
 await page.getByRole('textbox',{name:'Target field',exact:true}).first().fill('changedOrderNumber');
 await expect(page.getByRole('heading',{name:'Transformation preview',exact:true}).locator('..').locator('pre')).not.toContainText('PHASE4');
 await page.locator('nav button[data-page="Settings"]').click();
 await expect(page.getByText('Content erasure is disabled in this environment. Dry-run is available; no automatic deletion runs.',{exact:true})).toBeVisible();
 await page.getByRole('button',{name:'Preview retention batch',exact:true}).click();
 await expect(page.getByRole('status').filter({hasText:'Dry-run only. No content was erased.'})).toBeVisible();
 await expect(page.getByRole('button',{name:'Erase approved content',exact:true})).toBeDisabled();
 await page.locator('retention-settings').screenshot({path:'../../screenshots/phase4-retention-dry-run.png'});
});
