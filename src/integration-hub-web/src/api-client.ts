import {Injectable} from '@angular/core';

export class ApiError extends Error {
 constructor(public readonly status:number,message:string){super(message)}
}

/** Same-origin transport. Credentials are explicitly supplied from in-memory state. */
@Injectable({providedIn:'root'})
export class ApiClient {
 onUnauthorized?:()=>void;
 async request(path:string,token:string,body?:unknown):Promise<any>{
  const response=await fetch('/api'+path,{
   method:body===undefined?'GET':'POST',
   headers:{'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},
   ...(body===undefined?{}:{body:JSON.stringify(body)})
  });
  if(!response.ok){
   if(response.status===401&&token)this.onUnauthorized?.();
   let detail=(await response.text()).slice(0,4096);
   try{const problem=JSON.parse(detail);detail=problem.detail||problem.title||problem.error||detail}catch{}
   throw new ApiError(response.status,detail||'Request failed ('+response.status+')');
  }
  return response.status===204?null:response.json();
 }
}
