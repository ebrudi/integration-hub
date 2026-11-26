import {test,expect} from '@playwright/test';
import {signIn} from './auth';
const navigate=async(page:any,name:string)=>page.locator(`nav button[data-page="${name}"]`).click();
test('all fifteen workspaces fit desktop tablet and mobile in both themes and languages',async({page})=>{
 await signIn(page);test.setTimeout(600000);await page.locator('.live-toggle input').uncheck();
 // Observe actual server limits instead of suppressing 429 responses or fabricating API data.
 await page.waitForTimeout(61000);
 const errors:string[]=[];page.on('pageerror',error=>errors.push(error.message));
 page.on('response',response=>{if(response.url().includes('/api/')&&response.status()>=400)errors.push(`HTTP ${response.status()} ${new URL(response.url()).pathname}`)});
 const pages=['Overview','Message monitor','Mapping studio','Workflow designer','EDI inspector','Partners','Connections','Scheduler','Schema registry','XML roundtrip','Queue monitor','Audit trail','Users','Settings','Platform'];
 let checked=0;
 for(const viewport of [{name:'desktop',width:1440,height:1050},{name:'tablet',width:1024,height:900},{name:'mobile',width:390,height:844}]){
  await page.setViewportSize(viewport);
  for(const language of ['en','tr']){
   const wanted=language==='en'?'TR':'EN';if(await page.getByRole('button',{name:'Toggle language',exact:true}).innerText()!==wanted)await page.getByRole('button',{name:'Toggle language',exact:true}).click();
   for(const theme of ['light','dark']){
    if(await page.locator('.app').evaluate(el=>el.classList.contains('dark'))!==(theme==='dark'))await page.getByRole('button',{name:'Toggle theme',exact:true}).click();
    for(const name of pages){
     await navigate(page,name);await page.waitForTimeout(1600);
     const dimensions=await page.evaluate(()=>({actual:document.documentElement.scrollWidth,viewport:innerWidth}));
     expect(dimensions.actual,`${viewport.name}/${language}/${theme}/${name}`).toBeLessThanOrEqual(dimensions.viewport);
     await expect(page.locator('main.content h1')).not.toBeEmpty();
     if(viewport.name==='desktop'&&language==='en'&&theme==='light')await page.screenshot({path:`../../screenshots/phase4-${name.toLowerCase().replaceAll(' ','-')}.png`});
     if(viewport.name==='tablet'&&language==='tr'&&theme==='dark'&&['Workflow designer','Mapping studio'].includes(name))await page.screenshot({path:`../../screenshots/phase4-${name.toLowerCase().replaceAll(' ','-')}-tablet-tr-dark.png`});
     checked++;
    }
   }
  }
 }
 expect(checked).toBe(180);expect(errors).toEqual([]);
 await page.screenshot({path:'../../screenshots/phase4-mobile-tr-dark.png'});
 console.log(`Verified ${checked} actual workspace/viewport/language/theme combinations.`);
});
