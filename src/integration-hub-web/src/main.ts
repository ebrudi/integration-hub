import {discoverFields, classifyStatus, inferSourceTypes, JsonFieldType} from './schema';
import {bootstrapApplication} from '@angular/platform-browser';
import {Component, signal, computed, inject} from '@angular/core';
import {ApiClient, ApiError} from './api-client';
import {Message,Rule,Mapping,Partner,Dashboard} from './models';
import {RULE_OPERATIONS,operationHint} from './rule-operations';
import {CommonModule} from '@angular/common';
import {FormsModule, ReactiveFormsModule, FormControl, FormGroup, Validators} from '@angular/forms';
import {CdkDragDrop, DragDropModule} from '@angular/cdk/drag-drop';
@Component({selector:'app-root',standalone:true,imports:[CommonModule,FormsModule,ReactiveFormsModule,DragDropModule],templateUrl:'./app.html'})
export class App {
 readonly operations=RULE_OPERATIONS;
 readonly ruleHint=operationHint;
 private readonly client=inject(ApiClient);
 private cachedSchemaPayload:string|undefined;
 private cachedSchemaFields:readonly string[]|undefined;
 private cachedSourceTypes:ReadonlyMap<string,JsonFieldType>=new Map();
 health=signal<{status:string;database:string;worker:string;rabbitMq:string}|null>(null);
 token=signal(''); role=signal(''); page=signal('Overview'); language=signal('en'); dark=signal(false); busy=signal(false); notice=signal(''); error=signal(''); dashboard=signal<Dashboard|null>(null); messages=signal<Message[]>([]); total=signal(0); selected=signal<Message|null>(null); mappings=signal<Mapping[]>([]); partners=signal<Partner[]>([]); search=''; status=''; currentPage=1;
 loginForm=new FormGroup({username:new FormControl('admin',{nonNullable:true,validators:[Validators.required]}),password:new FormControl('',{nonNullable:true,validators:[Validators.required]})});
 partnerForm=new FormGroup({code:new FormControl('',{nonNullable:true,validators:[Validators.required,Validators.maxLength(50)]}),name:new FormControl('',{nonNullable:true,validators:[Validators.required,Validators.maxLength(100)]}),email:new FormControl('',{nonNullable:true,validators:[Validators.email,Validators.maxLength(200)]}),messageTypes:new FormControl('XML,JSON,CSV',{nonNullable:true}),isActive:new FormControl(true,{nonNullable:true})});
 selectedMapping='';
 retryPayload='';
 source='Commerce portal'; target='ERP Sandbox'; sourceFormat='XML'; targetFormat='JSON'; payload='<order><id>ORD-1001</id><customer>Atlas Trading</customer><total>249.90</total></order>'; sendToErp=true;
 mappingName='Commerce / ERP order'; mappingPayload='{"order":{"id":"ORD-1001","customer":"Atlas Trading","total":"249.90","createdAt":"2026-11-26T10:15:00Z","status":"approved","active":true}}'; mappingOutput=''; rules:Rule[]=[{source:'order.id',target:'orderNumber',operation:'copy',value:'',required:true},{source:'order.customer',target:'customerName',operation:'uppercase',value:'',required:true},{source:'order.total',target:'amount',operation:'number',value:'',required:true}]; sourceFields=discoverFields(JSON.parse(this.mappingPayload)); selectedField='order.id';
 nav=[{label:'Overview',icon:'\u25c8'},{label:'Message monitor',icon:'\u21c4'},{label:'Mapping studio',icon:'\u2318'},{label:'Partners',icon:'\u25c7'},{label:'Platform',icon:'\u25a6'}];
 canDesign=computed(()=>['Admin','Integration Developer'].includes(this.role()));
 canWrite=computed(()=>['Admin','IntegrationDeveloper','Integration Developer','Operator'].includes(this.role()));
 t(en:string,tr:string){return this.language()==='tr'?tr:en}
 async api(path:string,body?:unknown){try{return await this.client.request(path,this.token(),body)}catch(error){if(error instanceof ApiError&&error.status===401&&this.token())this.logout();throw error}}
 async run(action:()=>Promise<void>){this.busy.set(true);this.error.set('');try{await action()}catch(e){this.error.set(e instanceof Error?e.message:'Request failed')}finally{this.busy.set(false)}}
 login(){if(this.loginForm.invalid)return;this.run(async()=>{const result=await this.api('/auth/login',this.loginForm.getRawValue());this.token.set(result.token);this.role.set(result.role);this.loginForm.controls.password.reset();await this.refresh()})}
 logout(){this.token.set('');this.role.set('');this.dashboard.set(null);this.messages.set([]);this.selected.set(null);this.partners.set([]);this.mappings.set([]);this.payload='';this.mappingPayload='{}';this.mappingOutput='';this.retryPayload='';this.selectedMapping='';this.notice.set('');this.rules=[];this.partnerForm.reset({code:'',name:'',email:'',messageTypes:'XML,JSON,CSV',isActive:true})}
 refresh(){return this.run(async()=>{await this.loadPage()})}
 async loadPage(){if(this.page()==='Overview')await Promise.all([this.api('/dashboard').then(data=>this.dashboard.set(data)),this.api('/system/health').then(data=>this.health.set(data))]);if(this.page()==='Message monitor'){await Promise.all([this.loadMessages(),this.api('/mappings').then(data=>this.mappings.set(data))])};if(this.page()==='Mapping studio')this.mappings.set(await this.api('/mappings'));if(this.page()==='Partners')this.partners.set(await this.api('/partners'))}
 navigate(page:string){this.page.set(page);this.selected.set(null);this.refresh()}
 async loadMessages(){const result=await this.api('/messages?'+new URLSearchParams({search:this.search,status:this.status,page:String(this.currentPage),pageSize:'10'}));this.messages.set(result.items);this.total.set(result.total)}
 filter(){this.currentPage=1;this.refresh()}
 paginate(delta:number){this.currentPage+=delta;this.refresh()}
 submit(){this.run(async()=>{const result=await this.api('/messages',{source:this.source,target:this.target,sourceFormat:this.sourceFormat,targetFormat:this.targetFormat,payload:this.payload,idempotencyKey:crypto.randomUUID(),sendToErp:this.sendToErp,...(this.selectedMapping?{mappingId:this.selectedMapping}:{})});this.selected.set(result);this.retryPayload=result.payload;await this.loadMessages();this.notice.set('Message submitted. Processing history is available below.')})}
 detail(id:string){this.run(async()=>{const message=await this.api('/messages/'+id);this.selected.set(message);this.retryPayload=message.payload})}
 retry(message:Message){this.run(async()=>{this.selected.set(await this.api('/messages/'+message.id+'/retry',{payload:this.retryPayload||message.payload}));await this.loadMessages();this.notice.set('Retry requested.')})}
 addRule(){this.rules.push({source:this.selectedField,target:'',operation:'copy',value:'',required:false})}
 drop(event:CdkDragDrop<any>){this.selectedField=event.item.data;this.addRule()}
 preview(){this.mappingOutput='';this.run(async()=>{const result=await this.api('/mappings/preview',{payload:this.mappingPayload,sourceFormat:'JSON',rules:this.rules});this.mappingOutput=typeof result.output==='string'?result.output:JSON.stringify(result.output,null,2)})}
 saveMapping(){this.run(async()=>{await this.api('/mappings',{name:this.mappingName,rules:this.rules});this.mappings.set(await this.api('/mappings'));this.notice.set('Mapping version saved.')})}
 createPartner(){if(this.partnerForm.invalid)return;this.run(async()=>{await this.api('/partners',this.partnerForm.getRawValue());this.partners.set(await this.api('/partners'));this.partnerForm.reset({code:'',name:'',email:'',messageTypes:'XML,JSON,CSV',isActive:true});this.notice.set('Partner created.')})}
 useMapping(mapping:Mapping){this.mappingName=mapping.name;this.rules=structuredClone(mapping.rules);this.notice.set('Loaded mapping version '+mapping.version)}
 chartHeight(value:number){const max=Math.max(1,...(this.dashboard()?.daily||[]).map(d=>d.total));return Math.max(3,value/max*132)}
 statusClass(status:string){return classifyStatus(status)}
 sourceType(field:string):JsonFieldType{if(this.cachedSchemaPayload!==this.mappingPayload||this.cachedSchemaFields!==this.sourceFields){this.cachedSchemaPayload=this.mappingPayload;this.cachedSchemaFields=this.sourceFields;this.cachedSourceTypes=inferSourceTypes(this.mappingPayload,this.sourceFields)}return this.cachedSourceTypes.get(field)||'unknown'}
 discoverSchema(){try{this.sourceFields=discoverFields(JSON.parse(this.mappingPayload));this.selectedField=this.sourceFields[0]||'';this.error.set('')}catch(e){this.error.set(e instanceof Error?e.message:'Invalid JSON')}}
}
bootstrapApplication(App).catch(console.error);
