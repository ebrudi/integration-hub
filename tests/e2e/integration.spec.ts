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
 await expect(rules).toHaveCount(4);await expect(rules.last().getByRole('textbox',{name:'Source field',exact:true})).toHaveValue('order.id');
 await rules.last().getByRole('textbox',{name:'Target field',exact:true}).fill('duplicateOrderNumber');await page.getByRole('button',{name:/Preview/,exact:false}).click();
 const preview=page.locator('pre').filter({hasText:'duplicateOrderNumber'});await expect(preview).toBeVisible();expect(JSON.parse((await preview.textContent())||'{}').duplicateOrderNumber).toBe('ORD-1001');
 expect(errors).toEqual([]);
});
test('mapping studio previews bounded date arithmetic boolean conditional and concat rules',async({page})=>{
 const errors:string[]=[];page.on('pageerror',error=>errors.push(error.message));
 await page.goto('/');await page.getByLabel('Username',{exact:true}).fill('admin');await page.getByLabel('Password',{exact:true}).fill(process.env.DEMO_PASSWORD||'IntegrationHub!2026_Local');await page.getByRole('button',{name:/^Sign in/}).click();
 await expect(page.getByRole('heading',{name:'Your integrations, in focus.'})).toBeVisible();await page.getByRole('button',{name:'Mapping studio',exact:false}).click();
 await page.getByLabel('JSON payload',{exact:true}).fill(JSON.stringify({order:{id:'ORD-PHASE3',customer:'Atlas Trading',total:'25.50',createdAt:'2026-11-26T10:15:00Z',status:'approved',active:true}}));await page.getByRole('button',{name:'Discover source fields',exact:true}).click();
 await expect(page.locator('.tree-field').filter({hasText:'order.total'}).locator('small')).toHaveText('string');
 await expect(page.locator('.tree-field').filter({hasText:'order.active'}).locator('small')).toHaveText('boolean');
 const cases=[
  {source:'order.createdAt',target:'formattedDate',operation:'date',value:'yyyyMMdd'},
  {source:'order.total',target:'adjustedTotal',operation:'add',value:'10'},
  {source:'order.total',target:'doubledTotal',operation:'multiply',value:'2'},
  {source:'order.active',target:'isActive',operation:'boolean',value:null},
  {source:'order.status',target:'routingLabel',operation:'conditional',value:JSON.stringify({equals:'approved',then:'READY',else:'HOLD'})},
  {source:'order.id,order.customer',target:'displayLabel',operation:'concat',value:' / '}
 ];
 for(const rule of cases){
  await page.getByRole('button',{name:/Add field connection/}).click();const editor=page.locator('.mapping-rule').last();
  await editor.getByRole('textbox',{name:'Source field',exact:true}).fill(rule.source);await editor.getByRole('textbox',{name:'Target field',exact:true}).fill(rule.target);await editor.getByRole('combobox',{name:'Rule operation',exact:true}).selectOption(rule.operation);
  if(rule.value!==null)await editor.getByRole('textbox',{name:'Rule value',exact:true}).fill(rule.value);
  await expect(editor.locator('.rule-help')).not.toBeEmpty();
 }
 await page.getByRole('button',{name:/Preview/,exact:false}).click();const preview=page.locator('pre').filter({hasText:'formattedDate'});await expect(preview).toBeVisible();
 const output=JSON.parse((await preview.textContent())||'{}');expect(output).toMatchObject({formattedDate:'20261126',adjustedTotal:35.5,doubledTotal:51,isActive:true,routingLabel:'READY',displayLabel:'ORD-PHASE3 / Atlas Trading'});
 expect(errors).toEqual([]);
});
