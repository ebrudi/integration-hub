import {test,expect} from '@playwright/test';
test('admin can send XML, repair a failed message and preview/version a mapping',async({page})=>{
 const errors:string[]=[];page.on('pageerror',error=>errors.push(error.message));
 await page.goto('/');await page.getByLabel('Username',{exact:true}).fill('admin');await page.getByLabel('Password',{exact:true}).fill(process.env.DEMO_PASSWORD||'IntegrationHub!2026_Local');await page.getByRole('button',{name:/^Sign in/}).click();
 await expect(page.getByRole('heading',{name:'Your integrations, in focus.'})).toBeVisible();await expect(page.locator('.metric').first()).toContainText('Total messages');
 await page.screenshot({path:'../../screenshots/dashboard.png',fullPage:true});
 await page.getByRole('button',{name:'Message monitor',exact:false}).first().click();await page.getByLabel('Message payload').fill('<order><id>E2E-1001</id><total>42.50</total></order>');await page.getByLabel('Deliver to local ERP mock').uncheck();await page.getByRole('button',{name:/Transform & send/}).click();await expect(page.getByRole('heading',{name:'Message inspection'})).toBeVisible();await expect(page.getByText('E2E-1001',{exact:false}).last()).toBeVisible();await expect(page.getByRole('heading',{name:'Processing timeline'})).toBeVisible();
 await page.getByLabel('Message payload').fill('<broken>');await page.getByRole('button',{name:/Transform & send/}).click();await expect(page.getByLabel('Correct payload before retry')).toBeVisible();await page.getByLabel('Correct payload before retry').fill('<order><id>REPAIRED-E2E</id></order>');await page.getByRole('button',{name:/Retry message/}).click();await expect(page.locator('pre').filter({hasText:'REPAIRED-E2E'}).last()).toBeVisible();await expect(page.getByLabel('Correct payload before retry')).toHaveCount(0);
 await page.getByRole('button',{name:'Mapping studio',exact:false}).click();await page.getByRole('button',{name:/Preview/,exact:false}).click();await expect(page.locator('pre').filter({hasText:'ATLAS TRADING'})).toBeVisible();await page.getByRole('button',{name:'Save version',exact:true}).click();await expect(page.getByRole('status').filter({hasText:'Mapping version saved.'})).toBeVisible();await page.screenshot({path:'../../screenshots/mapping-studio.png',fullPage:true});
 await page.getByRole('button',{name:'Toggle theme'}).click();await expect(page.locator('.app')).toHaveClass(/dark/);await page.setViewportSize({width:390,height:844});await expect(page.getByRole('button',{name:'Save version',exact:true})).toBeVisible();expect(errors).toEqual([]);
});
test('unauthenticated API calls are rejected',async({request})=>{const response=await request.get('/api/messages');expect(response.status()).toBe(401)});
test('viewer controls respect the authenticated server role',async({page})=>{
 await page.goto('/');await page.getByLabel('Username',{exact:true}).fill('viewer');await page.getByLabel('Password',{exact:true}).fill(process.env.DEMO_PASSWORD||'IntegrationHub!2026_Local');await page.getByRole('button',{name:/^Sign in/}).click();
 await expect(page.getByRole('heading',{name:'Your integrations, in focus.'})).toBeVisible();await page.getByRole('button',{name:'Message monitor',exact:false}).first().click();await expect(page.getByRole('button',{name:/Transform & send/})).toBeDisabled();
 await page.getByRole('button',{name:'Mapping studio',exact:false}).click();await expect(page.getByRole('button',{name:/Preview/,exact:false})).toBeDisabled();await expect(page.getByRole('button',{name:'Save version',exact:true})).toBeDisabled();
 await page.getByRole('button',{name:'Partners',exact:false}).click();await expect(page.getByRole('button',{name:'Create partner',exact:true})).toHaveCount(0);
});
test('mapping designer accepts a source-field drag and previews the new connection',async({page})=>{
 const errors:string[]=[];page.on('pageerror',error=>errors.push(error.message));
 await page.goto('/');await page.getByLabel('Username',{exact:true}).fill('admin');await page.getByLabel('Password',{exact:true}).fill(process.env.DEMO_PASSWORD||'IntegrationHub!2026_Local');await page.getByRole('button',{name:/^Sign in/}).click();
 await expect(page.getByRole('heading',{name:'Your integrations, in focus.'})).toBeVisible();await page.getByRole('button',{name:'Mapping studio',exact:false}).click();
 const rules=page.locator('.mapping-rule');await expect(rules).toHaveCount(3);
 const source=await page.locator('.tree-field').filter({hasText:'order.id'}).boundingBox();const canvas=await page.locator('#mapping-canvas').boundingBox();
 if(!source||!canvas)throw new Error('Visible source field and mapping canvas are required.');
 const startX=source.x+source.width/2,startY=source.y+source.height/2;
 await page.mouse.move(startX,startY);await page.mouse.down();await page.mouse.move(startX+12,startY+4,{steps:5});
 await page.mouse.move(canvas.x+canvas.width/2,canvas.y+canvas.height-35,{steps:25});await page.mouse.up();
 await expect(rules).toHaveCount(4);await expect(rules.last().locator('.connection > span')).toHaveText('order.id');
 await rules.last().getByRole('textbox',{name:'Target field',exact:true}).fill('duplicateOrderNumber');await page.getByRole('button',{name:/Preview/,exact:false}).click();
 const preview=page.locator('pre').filter({hasText:'duplicateOrderNumber'});await expect(preview).toBeVisible();expect(JSON.parse((await preview.textContent())||'{}').duplicateOrderNumber).toBe('ORD-1001');
 expect(errors).toEqual([]);
});
