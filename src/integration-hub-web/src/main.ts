import {discoverFields, classifyStatus, inferSourceTypes, JsonFieldType} from './schema';
import {bootstrapApplication} from '@angular/platform-browser';
import {Component, signal, computed, inject,ViewChild} from '@angular/core';
import {ApiClient, ApiError} from './api-client';
import {Message,Rule,Mapping,Partner,PartnerDetails,WorkflowSummary,Dashboard} from './models';
import {RULE_OPERATIONS,operationHint} from './rule-operations';
import {CommonModule} from '@angular/common';
import {FormsModule, ReactiveFormsModule, FormControl, FormGroup, Validators} from '@angular/forms';
import {CdkDragDrop, DragDropModule} from '@angular/cdk/drag-drop';
import {WorkflowDesigner} from './workflow';
import {EdiInspector} from './edi';
import {translate} from './localization';
import {metadataCsv} from './csv';
import {AdministrationPanel} from './administration';
import {parseMappingDefinition,exportMappingDefinition} from './mapping-definition';
import {fieldTree} from './field-tree';
import {EnterpriseWorkspace} from './enterprise';
import {ConnectorWorkspace} from './connectors';
import {RetentionSettings} from './retention';
@Component({selector:'app-root',standalone:true,imports:[CommonModule,FormsModule,ReactiveFormsModule,DragDropModule,WorkflowDesigner,EdiInspector,AdministrationPanel,EnterpriseWorkspace,ConnectorWorkspace,RetentionSettings],templateUrl:'./app.html'})
export class App {
 @ViewChild(WorkflowDesigner) workflow?:WorkflowDesigner;
 @ViewChild(EdiInspector) edi?:EdiInspector;
 @ViewChild(AdministrationPanel) administration?:AdministrationPanel;
 @ViewChild(EnterpriseWorkspace) enterprise?:EnterpriseWorkspace;
 @ViewChild(ConnectorWorkspace) connectors?:ConnectorWorkspace;
 readonly operations=RULE_OPERATIONS;
 readonly ruleHint=operationHint;
 private readonly client=inject(ApiClient);
 private cachedSchemaPayload:string|undefined;
 private cachedSchemaFields:readonly string[]|undefined;
 private cachedSourceTypes:ReadonlyMap<string,JsonFieldType>=new Map();
 health=signal<{status:string;database:string;worker:string;rabbitMq:string}|null>(null);
 token=signal(''); role=signal(''); page=signal('Overview'); language=signal(localStorage.getItem('ih-language')==='tr'?'tr':'en'); dark=signal(localStorage.getItem('ih-theme')==='dark'); busy=signal(false); notice=signal(''); error=signal(''); dashboard=signal<Dashboard|null>(null); messages=signal<Message[]>([]); total=signal(0); selected=signal<Message|null>(null); mappings=signal<Mapping[]>([]); partners=signal<Partner[]>([]); search=''; status=''; currentPage=1;
 batchSelection=new Set<string>();batchResults=signal<{id:string;status:string}[]>([]);
 asyncProcessing=false;live=true;createdFrom='';createdTo='';queues=signal<{available:boolean;queues:{name:string;messages:number;consumers:number}[];outboxPending:number;deadLettered:number}|null>(null);deadLetters=signal<Message[]>([]);
 constructor(){this.applyLocale();this.client.onUnauthorized=()=>this.logout();setInterval(()=>{if(this.token()&&this.live&&!this.busy()&&['Overview','Message monitor','Queue monitor'].includes(this.page()))void this.loadPage().catch(()=>{})},5000)}
 applyLocale(){document.documentElement.lang=this.language();document.title=this.t('IntegrationHub - Integration Operations','IntegrationHub - Entegrasyon Operasyonları')}
 toggleLanguage(){this.language.set(this.language()==='en'?'tr':'en');localStorage.setItem('ih-language',this.language());this.applyLocale()}
 toggleTheme(){this.dark.set(!this.dark());localStorage.setItem('ih-theme',this.dark()?'dark':'light')}
 loginForm=new FormGroup({username:new FormControl('admin',{nonNullable:true,validators:[Validators.required]}),password:new FormControl('',{nonNullable:true,validators:[Validators.required]})});
 partnerForm=new FormGroup({code:new FormControl('',{nonNullable:true,validators:[Validators.required,Validators.maxLength(50)]}),name:new FormControl('',{nonNullable:true,validators:[Validators.required,Validators.maxLength(100)]}),email:new FormControl('',{nonNullable:true,validators:[Validators.email,Validators.maxLength(200)]}),messageTypes:new FormControl('XML,JSON,CSV',{nonNullable:true}),isActive:new FormControl(true,{nonNullable:true}),mappingId:new FormControl('',{nonNullable:true}),workflowId:new FormControl('',{nonNullable:true}),connectionProfile:new FormControl('local-erp-orders',{nonNullable:true})});
 editingPartnerId='';partnerDetails=signal<PartnerDetails|null>(null);workflowVersions=signal<WorkflowSummary[]>([]);connectionProfiles=signal<{id:string;name:string}[]>([]);
 selectedMapping='';workflowOpened=signal(false);loadedMapping:{id:string;name:string;version:number}|null=null;mappingEdited=false;
 retryPayload='';
 source='Commerce portal'; target='ERP Sandbox'; sourceFormat='XML'; targetFormat='JSON'; payload='<order><id>ORD-1001</id><customer>Atlas Trading</customer><total>249.90</total></order>'; sendToErp=true;
 mappingName='Commerce / ERP order'; mappingPayload='{"order":{"id":"ORD-1001","customer":"Atlas Trading","total":"249.90","createdAt":"2026-11-26T10:15:00Z","status":"approved","active":true}}'; mappingOutput=''; rules:Rule[]=[{source:'order.id',target:'orderNumber',operation:'copy',value:'',required:true},{source:'order.customer',target:'customerName',operation:'uppercase',value:'',required:true},{source:'order.total',target:'amount',operation:'number',value:'',required:true}]; sourceFields=discoverFields(JSON.parse(this.mappingPayload)); selectedField='order.id';
 nav:{label:string;icon:string;admin?:boolean}[]=[{label:'Overview',icon:'\u25c8'},{label:'Message monitor',icon:'\u21c4'},{label:'Workflow designer',icon:'\u2387'},{label:'Mapping studio',icon:'\u2318'},{label:'Queue monitor',icon:'\u2261'},{label:'EDI inspector',icon:'\u25a4'},{label:'Partners',icon:'\u25c7'},{label:'Connections',icon:'\u21c6'},{label:'Users',icon:'\u2659',admin:true},{label:'Audit trail',icon:'\u2263',admin:true},{label:'Scheduler',icon:'\u25f7'},{label:'Schema registry',icon:'\u25eb'},{label:'XML roundtrip',icon:'\u27f2'},{label:'Settings',icon:'\u2699'},{label:'Platform',icon:'\u25a6'}];
 canDesign=computed(()=>['Admin','IntegrationDeveloper','Integration Developer'].includes(this.role()));
 canEditMapping=computed(()=>this.canDesign()&&!this.busy());
 mappingChanged(){this.mappingOutput='';this.mappingEdited=true}
 removeRule(index:number){if(!this.canEditMapping())return;this.rules.splice(index,1);this.mappingChanged()}
 canWrite=computed(()=>['Admin','IntegrationDeveloper','Integration Developer','Operator'].includes(this.role()));
 tr(text:string){return translate(text,this.language())}
 t(en:string,tr:string){return this.language()==='tr'?tr:en}
 async api(path:string,body?:unknown){try{return await this.client.request(path,this.token(),body)}catch(error){if(error instanceof ApiError&&error.status===401&&this.token())this.logout();throw error}}
 async run(action:()=>Promise<void>){this.busy.set(true);this.error.set('');try{await action()}catch(e){this.error.set(e instanceof Error?e.message:'Request failed')}finally{this.busy.set(false)}}
 login(){if(this.loginForm.invalid)return;this.run(async()=>{const result=await this.api('/auth/login',this.loginForm.getRawValue());this.token.set(result.token);this.role.set(result.role);this.loginForm.controls.password.reset();await this.refresh()})}
 logout(){this.workflowOpened.set(false);this.loadedMapping=null;this.mappingEdited=false;this.batchSelection.clear();this.batchResults.set([]);this.page.set('Overview');this.token.set('');this.role.set('');this.dashboard.set(null);this.messages.set([]);this.selected.set(null);this.partners.set([]);this.mappings.set([]);this.partnerDetails.set(null);this.workflowVersions.set([]);this.connectionProfiles.set([]);this.clearPartnerForm();this.payload='';this.mappingPayload='{}';this.mappingOutput='';this.retryPayload='';this.selectedMapping='';this.notice.set('');this.rules=[];this.partnerForm.reset({code:'',name:'',email:'',messageTypes:'XML,JSON,CSV',isActive:true})}
 refresh(){return this.run(async()=>{await this.loadPage()})}
 async loadPage(){if(['Scheduler','Schema registry','XML roundtrip'].includes(this.page()))await this.enterprise?.load();if(['Users','Audit trail','Connections'].includes(this.page()))await this.administration?.load();if(this.page()==='Workflow designer')await this.workflow?.load();if(this.page()==='EDI inspector')await this.edi?.refreshProfiles();if(this.page()==='Overview')await Promise.all([this.api('/dashboard').then(data=>this.dashboard.set(data)),this.api('/system/health').then(data=>this.health.set(data))]);if(this.page()==='Message monitor'){await Promise.all([this.loadMessages(),this.api('/mappings').then(data=>this.mappings.set(data))]);if(this.selected()&&(['Pending','Processing'].includes(this.selected()!.status)||(this.selected()!.asyncProcessing&&!['Successful','DeadLettered'].includes(this.selected()!.status)))){const message=await this.api('/messages/'+this.selected()!.id);this.selected.set(message)}};if(this.page()==='Mapping studio')this.mappings.set(await this.api('/mappings'));if(this.page()==='Partners')await Promise.all([this.api('/partners').then(data=>this.partners.set(data)),this.api('/mappings').then(data=>this.mappings.set(data)),this.api('/workflows').then(data=>this.workflowVersions.set(data)),this.api('/connections').then(data=>this.connectionProfiles.set(data))]);if(this.page()==='Queue monitor')await Promise.all([this.api('/queues').then(data=>this.queues.set(data)),this.api('/messages/dead-letters').then(data=>this.deadLetters.set(data.items))])}
 navigate(page:string){const workflowWasOpen=this.workflowOpened();if(page==='Workflow designer')this.workflowOpened.set(true);const changed=this.page()!==page;this.notice.set('');this.error.set('');this.page.set(page);this.selected.set(null);this.batchSelection.clear();this.batchResults.set([]);window.scrollTo(0,0);requestAnimationFrame(()=>document.getElementById('workspace-title')?.focus({preventScroll:true}));if(page==='Workflow designer'&&workflowWasOpen&&changed)void this.workflow?.action(()=>this.workflow!.load());if(!changed||!['Workflow designer','EDI inspector','Users','Audit trail','Connections','Scheduler','Schema registry','XML roundtrip'].includes(page))this.refresh()}
 async loadMessages(){const result=await this.api('/messages?'+new URLSearchParams({search:this.search,status:this.status,page:String(this.currentPage),pageSize:'10',...(this.createdFrom?{createdFrom:new Date(this.createdFrom).toISOString()}:{}),...(this.createdTo?{createdTo:new Date(this.createdTo).toISOString()}:{})}));this.messages.set(result.items);this.total.set(result.total)}
 filter(){this.currentPage=1;this.refresh()}
 paginate(delta:number){this.currentPage+=delta;this.refresh()}
 submit(){this.run(async()=>{const result=await this.api('/messages',{source:this.source,target:this.target,sourceFormat:this.sourceFormat,targetFormat:this.targetFormat,payload:this.payload,idempotencyKey:crypto.randomUUID(),sendToErp:this.sendToErp,asyncProcessing:this.asyncProcessing,...(this.selectedMapping?{mappingId:this.selectedMapping}:{})});this.selected.set(result);this.retryPayload=result.payload;await this.loadMessages();this.notice.set(this.t('Message submitted. Processing history is available below.','Mesaj gönderildi. İşleme geçmişi aşağıdadır.'))})}
 selectBatch(id:string,event:Event){if((event.target as HTMLInputElement).checked){if(this.batchSelection.size<20)this.batchSelection.add(id)}else this.batchSelection.delete(id)}
 batchReprocess(){this.run(async()=>{const result=await this.api('/operations/reprocess',{ids:[...this.batchSelection]});this.batchResults.set(result.items);this.batchSelection.clear();await this.loadPage();this.notice.set(this.t('Batch reprocessing completed. Review each result.','Toplu yeniden işleme tamamlandı. Her sonucu inceleyin.'))})}
 reprocess(message:Message){this.run(async()=>{await this.api('/messages/'+message.id+'/reprocess',{});await this.loadPage();this.notice.set(this.t('Message queued for a new processing cycle.','Mesaj yeni işleme döngüsü için kuyruğa alındı.'))})}
 exportMessages(){const rows=[['ID','Correlation','Source','Target','Status','Created','Attempts'],...this.messages().map(m=>[m.id,m.correlationId,m.source,m.target,m.status,m.createdAt,String(m.attempts)])];const csv=metadataCsv(rows);const url=URL.createObjectURL(new Blob([csv],{type:'text/csv;charset=utf-8'}));const link=document.createElement('a');link.href=url;link.download='integrationhub-message-page.csv';link.click();URL.revokeObjectURL(url)}
 detail(id:string){this.run(async()=>{const message=await this.api('/messages/'+id);this.selected.set(message);this.retryPayload=message.payloadMasked?'':message.payload||''})}
 revealPayload(message:Message){this.run(async()=>{const raw=await this.api('/messages/'+message.id+'/payload');this.selected.set({...message,...raw,payloadMasked:false});this.retryPayload=raw.payload||''})}
 retry(message:Message){this.run(async()=>{this.selected.set(await this.api('/messages/'+message.id+'/retry',message.payloadMasked?{}:{payload:this.retryPayload||message.payload}));await this.loadMessages();this.notice.set('Retry requested.')})}
 collapsedSource=new Set<string>();collapsedTarget=new Set<string>();
 sourceTree(){return fieldTree(this.sourceFields,this.collapsedSource)}
 targetType(path:string){return this.ruleHint(this.rules.find(r=>r.target===path)?.operation||'copy').outputType}
 targetTree(){return fieldTree(this.rules.map(r=>r.target),this.collapsedTarget)}
 toggleTree(path:string,target=false){const set=target?this.collapsedTarget:this.collapsedSource;if(set.has(path))set.delete(path);else set.add(path)}
 exportMapping(){try{const url=URL.createObjectURL(new Blob([exportMappingDefinition(this.mappingName,this.rules)],{type:'application/json;charset=utf-8'}));const link=document.createElement('a');link.href=url;link.download='integrationhub-mapping.json';link.click();URL.revokeObjectURL(url)}catch(e){this.error.set(e instanceof Error?e.message:this.t('Invalid mapping definition.','Geçersiz eşleme tanımı.'))}}
 importMapping(event:Event){const input=event.target as HTMLInputElement;const file=input.files?.[0];if(!file)return;this.run(async()=>{if(file.size>512000)throw new Error(this.t('Mapping import maximum 512000 bytes.','Eşleme içe aktarımı en fazla 512000 bayt olabilir.'));const definition=parseMappingDefinition(await file.text());this.loadedMapping=null;this.mappingName=definition.name;this.rules=definition.rules;this.mappingOutput='';this.notice.set(this.t('Mapping imported locally. Save version validates the definition on the server.','Eşleme yerel olarak içe aktarıldı. Sürümü kaydetmek tanımı sunucuda doğrular.'))}).finally(()=>{input.value=''})}
 addRule(){if(!this.canEditMapping()||this.rules.length>=200)return;this.mappingChanged();this.rules.push({source:this.selectedField,target:'',operation:'copy',value:'',required:false})}
 drop(event:CdkDragDrop<any>){if(!this.canEditMapping())return;this.selectedField=event.item.data;this.addRule()}
 preview(){this.mappingOutput='';this.run(async()=>{const result=await this.api('/mappings/preview',{payload:this.mappingPayload,sourceFormat:'JSON',rules:this.rules});this.mappingOutput=typeof result.output==='string'?result.output:JSON.stringify(result.output,null,2)})}
 saveMapping(){this.run(async()=>{const saved=await this.api('/mappings',{name:this.mappingName,rules:this.rules});this.loadedMapping={id:saved.id,name:saved.name||this.mappingName,version:saved.version};this.mappingEdited=false;this.mappings.set(await this.api('/mappings'));this.notice.set('Mapping version saved.')})}
 createPartner(){if(this.partnerForm.invalid)return;this.run(async()=>{const value=this.partnerForm.getRawValue();await this.api(this.editingPartnerId?'/partners/'+this.editingPartnerId+'/update':'/partners',{...value,mappingId:value.mappingId||null,workflowId:value.workflowId||null});const updated=!!this.editingPartnerId;this.partners.set(await this.api('/partners'));this.clearPartnerForm();this.notice.set(updated?this.t('Partner updated.','İş ortağı güncellendi.'):this.tr('Partner created.'))})}
 clearPartnerForm(){this.editingPartnerId='';this.partnerForm.reset({code:'',name:'',email:'',messageTypes:'XML,JSON,CSV',isActive:true,mappingId:'',workflowId:'',connectionProfile:'local-erp-orders'})}
 editPartner(partner:Partner){this.editingPartnerId=partner.id;this.partnerForm.reset({...partner,mappingId:partner.mappingId||'',workflowId:partner.workflowId||'',connectionProfile:partner.connectionProfile||'local-erp-orders'});void this.inspectPartner(partner.id)}
 inspectPartner(id:string){return this.run(async()=>{const detail:PartnerDetails=await this.api('/partners/'+id+'/details');this.partnerDetails.set(detail);if(detail.workflow&&!this.workflowVersions().some(v=>v.id===detail.workflow!.id))this.workflowVersions.update(list=>[detail.workflow!,...list])})}
 useMapping(mapping:Mapping){if(this.busy())return;this.mappingChanged();this.mappingName=mapping.name;this.rules=structuredClone(mapping.rules);this.loadedMapping={id:mapping.id,name:mapping.name,version:mapping.version};this.mappingEdited=false;this.notice.set(this.t('Loaded ','Yüklendi: ')+mapping.name+' / v'+mapping.version+' · '+mapping.rules.length+this.t(' rules. The editor is ready.',' kural. Düzenleyici hazır.'));requestAnimationFrame(()=>{const input=document.getElementById('mapping-name') as HTMLInputElement|null;input?.scrollIntoView({block:'center',behavior:'auto'});input?.focus({preventScroll:true})})}
 async copyMappingId(){if(!this.loadedMapping)return;try{await navigator.clipboard.writeText(this.loadedMapping.id);this.notice.set(this.t('Mapping version ID copied.','Eşleme sürüm kimliği kopyalandı.'))}catch{const input=document.getElementById('mapping-version-id') as HTMLInputElement|null;input?.focus();input?.select();this.notice.set(this.t('Version ID selected. Press Ctrl+C to copy.','Sürüm kimliği seçildi. Kopyalamak için Ctrl+C kullanın.'))}}
 openWorkflowMessage(id:string){this.navigate('Message monitor');void this.detail(id)}
 chartHeight(value:number){const max=Math.max(1,...(this.dashboard()?.daily||[]).map(d=>d.total));return Math.max(3,value/max*132)}
 statusClass(status:string){return classifyStatus(status)}
 sourceType(field:string):JsonFieldType{if(this.cachedSchemaPayload!==this.mappingPayload||this.cachedSchemaFields!==this.sourceFields){this.cachedSchemaPayload=this.mappingPayload;this.cachedSchemaFields=this.sourceFields;this.cachedSourceTypes=inferSourceTypes(this.mappingPayload,this.sourceFields)}return this.cachedSourceTypes.get(field)||'unknown'}
 discoverSchema(){if(this.busy())return;this.mappingChanged();try{this.sourceFields=discoverFields(JSON.parse(this.mappingPayload)).slice(0,200);this.selectedField=this.sourceFields[0]||'';this.error.set('')}catch(e){this.error.set(e instanceof Error?e.message:'Invalid JSON')}}
}
bootstrapApplication(App).catch(console.error);
