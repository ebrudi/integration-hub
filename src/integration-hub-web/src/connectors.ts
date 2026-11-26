import {Component,Input,OnInit,ChangeDetectorRef,inject} from '@angular/core';
import {CommonModule} from '@angular/common';
import {FormsModule} from '@angular/forms';
import {ApiClient} from './api-client';
interface Profile {id:string;name:string;protocol:string;operations:string[];warning?:string}
interface ConnectorResult {profileId:string;protocol:string;operation:string;statusCode:number;body:string;format:string;files:{name:string;size:number}[];durationMs:number;fault?:{code:string;reason:string}}
interface ConnectorHistory {id:number;at:string;actor:string;action:string;resource:string}
@Component({selector:'connector-workspace',standalone:true,imports:[CommonModule,FormsModule],templateUrl:'./connectors.html',styleUrls:['./enterprise.css']})
export class ConnectorWorkspace implements OnInit {
 @Input() token='';@Input() language='en';@Input() canOperate=false;
 private client=inject(ApiClient);private cdr=inject(ChangeDetectorRef);profiles:Profile[]=[];profileId='';operation='GET';body='{"id":"HTTP-DEMO","synthetic":true}';path='/echo';fileName='synthetic-customers.csv';pattern='*.csv';headers='{}';query='{}';timeoutSeconds=5;maxAttempts=1;busy=false;error='';result:ConnectorResult|null=null;wsdl:{operations:{name:string;action:string}[];targetNamespace:string;wsdl:string}|null=null;history:ConnectorHistory[]=[];
 t(en:string,tr:string){return this.language==='tr'?tr:en}
 get profile(){return this.profiles.find(p=>p.id===this.profileId)}
 get isFile(){return this.profile?.protocol.toUpperCase().includes('FTP')||false}
 get isSoap(){return this.profile?.protocol.toUpperCase().includes('SOAP')||false}
 ngOnInit(){void this.action(async()=>{[this.profiles,this.history]=await Promise.all([this.client.request('/connectors',this.token),this.client.request('/connectors/history',this.token)]);this.profileId=this.profiles[0]?.id||'';this.selectProfile()})}
 async action(fn:()=>Promise<void>){this.busy=true;this.error='';try{await fn()}catch(e){this.error=e instanceof Error?e.message:String(e)}finally{this.busy=false;this.cdr.markForCheck()}}
 selectProfile(){this.operation=this.profile?.operations[0]||'';this.body=this.isFile?'id,name\nDEMO-1,Atlas Synthetic\n':this.isSoap?'Synthetic SOAP order':'{"id":"HTTP-DEMO","synthetic":true}';this.path=this.isFile?'':'/echo';this.result=null;this.wsdl=null}
 fields(value:string){if(value.length>8192)throw new Error(this.t('Header/query definition maximum 8192 characters.','Header/query tanımı en fazla 8192 karakter olabilir.'));const parsed=JSON.parse(value);if(!parsed||typeof parsed!=='object'||Array.isArray(parsed)||Object.keys(parsed).length>32||Object.values(parsed).some(x=>typeof x!=='string'))throw new Error(this.t('Headers and query must be objects with string values.','Header ve query, metin değerleri içeren nesneler olmalıdır.'));return parsed as Record<string,string>}
 inspectWsdl(){void this.action(async()=>{this.wsdl=await this.client.request('/connectors/'+this.profileId+'/wsdl',this.token)})}
 execute(){void this.action(async()=>{this.result=await this.client.request('/connectors/'+this.profileId+'/execute',this.token,{operation:this.operation,body:this.body,path:this.path||undefined,fileName:this.fileName,pattern:this.pattern,headers:this.fields(this.headers),query:this.fields(this.query),timeoutSeconds:this.timeoutSeconds,maxAttempts:this.maxAttempts});this.history=await this.client.request('/connectors/history',this.token)})}
 selectFile(name:string){this.fileName=name;this.operation='download'}
 download(){if(!this.result?.body)return;const url=URL.createObjectURL(new Blob([this.result.body],{type:'text/plain;charset=utf-8'}));const link=document.createElement('a');link.href=url;link.download=this.fileName.replace(/[^a-zA-Z0-9._-]/g,'_')||'integrationhub-response.txt';link.click();URL.revokeObjectURL(url)}
}
