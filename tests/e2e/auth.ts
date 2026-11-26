import {Page,test} from '@playwright/test';
const attempts:number[]=[];
/** Pace real sign-ins within the server's ten-per-minute policy. Never relax the policy. */
export async function signIn(page:Page,username='admin',password=process.env.DEMO_PASSWORD||'IntegrationHub!2026_Local'){
 test.setTimeout(90000);
 let now=Date.now();while(attempts.length&&now-attempts[0]>61000)attempts.shift();
 if(attempts.length>=8){const wait=61000-(now-attempts[0]);console.log('Waiting for the real authentication rate-limit window.');await new Promise(resolve=>setTimeout(resolve,wait));now=Date.now();while(attempts.length&&now-attempts[0]>61000)attempts.shift()}
 attempts.push(Date.now());await page.goto('/');await page.getByLabel('Username',{exact:true}).fill(username);await page.getByLabel('Password',{exact:true}).fill(password);await page.getByRole('button',{name:/^Sign in/}).click();
}
