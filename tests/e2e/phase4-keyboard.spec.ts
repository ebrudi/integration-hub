import {test,expect} from '@playwright/test';
import {signIn} from './auth';
const nav=async(page:any,name:string)=>page.locator(`nav button[data-page="${name}"]`).click();

test('workflow keyboard editing preserves undo and freezes the graph during validation',async({page})=>{
 await signIn(page);await nav(page,'Workflow designer');await expect(page.getByRole('button',{name:'Validate workflow',exact:true})).toBeEnabled();
 const node=page.locator('[data-node-id="transform"]');await node.focus();await page.keyboard.press('Enter');
 const left=await node.evaluate((el:HTMLElement)=>el.style.left);
 await page.keyboard.press('Shift+ArrowRight');await expect(node).toHaveCSS('left',(parseFloat(left)+10)+'px');
 await page.getByRole('button',{name:/Undo/}).focus();await page.keyboard.press('Space');await expect(node).toHaveCSS('left',left);
 await expect(page.getByRole('button',{name:'Connect input start',exact:true})).toBeDisabled();
 await expect(page.getByRole('button',{name:'Connect output end',exact:true})).toBeDisabled();
 await page.locator('.wf-connection-list summary').focus();await page.keyboard.press('Enter');
 await page.getByRole('button',{name:'Remove connection start → transform',exact:true}).focus();await page.keyboard.press('Space');await expect(page.locator('.wf-edges > path')).toHaveCount(2);
 await page.getByRole('button',{name:/Undo/}).click();await expect(page.locator('.wf-edges > path')).toHaveCount(3);
 let release!:()=>void;const gate=new Promise<void>(resolve=>release=resolve);let arrived!:()=>void;const requested=new Promise<void>(resolve=>arrived=resolve);
 await page.route('**/api/workflows/validate',async route=>{arrived();await gate;await route.continue()});
 try{await page.getByRole('button',{name:'Validate workflow',exact:true}).click();await requested;
  await expect(page.getByLabel('Workflow name',{exact:true})).toBeDisabled();await expect(page.getByRole('button',{name:/Save workflow version/})).toBeDisabled();
  await expect(page.getByRole('status').filter({hasText:'Working…'})).toBeVisible();await node.focus();await page.keyboard.press('Shift+ArrowRight');await expect(node).toHaveCSS('left',left);
 }finally{release()}
 await expect(page.getByRole('heading',{name:'Workflow is valid',exact:true})).toBeVisible();
 await page.screenshot({path:'../../screenshots/phase4-workflow-keyboard.png',fullPage:true});
 await page.locator('.profile').click();await signIn(page,'viewer');await nav(page,'Workflow designer');
 await expect(page.getByRole('button',{name:'Connect output start',exact:true})).toBeDisabled();
 await expect(page.getByRole('button',{name:'Save workflow version',exact:true})).toBeDisabled();
 await nav(page,'Mapping studio');await expect(page.getByRole('textbox',{name:'Target field',exact:true}).first()).toBeDisabled();
 await expect(page.getByRole('button',{name:'+ Map selected field',exact:true})).toBeDisabled();
});
