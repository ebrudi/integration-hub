import {Injectable} from '@angular/core';
import {apiErrorMessage} from './api-errors';

export class ApiError extends Error {
 constructor(public readonly status:number,message:string){super(message)}
}

/** Same-origin transport. Credentials are explicitly supplied from in-memory state. */
@Injectable({providedIn:'root'})
export class ApiClient {
 onUnauthorized?:()=>void;
 async request(path:string,token:string,body?:unknown):Promise<any>{
  let response:Response;try{response=await fetch('/api'+path,{
   method:body===undefined?'GET':'POST',
   headers:{'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},
   ...(body===undefined?{}:{body:JSON.stringify(body)})
  })}catch{throw new ApiError(0,apiErrorMessage(0,'',document.documentElement.lang))}
  if(!response.ok){
   if(response.status===401&&token)this.onUnauthorized?.();
   throw new ApiError(response.status,apiErrorMessage(response.status,await response.text(),document.documentElement.lang));
  }
  if(response.status===204)return null;
  try{return await response.json()}catch{throw new ApiError(502,apiErrorMessage(502,'',document.documentElement.lang))}
 }
}
