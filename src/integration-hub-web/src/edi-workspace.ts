import {Component,Input,OnInit,ChangeDetectorRef,inject} from '@angular/core';
import {CommonModule} from '@angular/common';
import {FormsModule} from '@angular/forms';
import {ApiClient} from './api-client';
interface EdiSegment {tag:string;elements:string[][]}
interface EdiDocument {standard:string;profile:string;separators:{element:string;component:string;segment:string;release:string|null};segments:EdiSegment[]}
interface EdiExample {profile:string;payload:string}
@Component({selector:'edi-inspector',standalone:true,imports:[CommonModule,FormsModule],templateUrl:'./edi.html',styleUrls:['./enterprise.css']})
export class EdiInspector implements OnInit {
 @Input() token='';@Input() language='en';@Input() canOperate=false;private client=inject(ApiClient);private cdr=inject(ChangeDetectorRef);profiles:string[]=[];examples:EdiExample[]=[];payload='';example='edifact';outputFormat='JSON';output='';serialized='';document:EdiDocument|null=null;error='';busy=false;selectedSegment=0;mappingRules='[{"source":"segments.2.elements.1.0","target":"documentId","operation":"copy","required":true}]';mappingFormat='JSON';mappingOutput='';
 t(en:string,tr:string){return this.language==='tr'?tr:en}
 get currentSegment(){return this.document?.segments[this.selectedSegment]||null}
 get visibleSegments(){return this.document?.segments.slice(0,200)||[]}
 get highlightedSegments(){const separator=this.document?.separators.segment||"'";return this.payload.split(separator).filter(x=>x.trim()).slice(0,200).map(x=>{const line=x.trim();return {tag:line.slice(0,line.search(/[^A-Za-z0-9]/)),body:line.slice(line.search(/[^A-Za-z0-9]/))+separator}})}
 optionValue(profile:string){return profile==='ORDERS-D96A-synthetic-v1'?'edifact':profile==='850-004010-synthetic-v1'?'x12':profile}
 ngOnInit(){void this.action(async()=>{await this.refreshProfiles();this.sample()})}
 async refreshProfiles(){[this.profiles,this.examples]=await Promise.all([this.client.request('/edi/profiles',this.token),this.client.request('/edi/examples',this.token)]);this.cdr.markForCheck()}
 sample(){const profile=this.example==='edifact'?'ORDERS-D96A-synthetic-v1':this.example==='x12'?'850-004010-synthetic-v1':this.example;this.payload=this.examples.find(x=>x.profile===profile)?.payload||'';this.output='';this.document=null;this.serialized='';this.selectedSegment=0;this.mappingOutput='';const source=profile.includes('D96A')?'segments.2.elements.1.0':profile.startsWith('850')?'segments.3.elements.2.0':'segments.3.elements.1.0';this.mappingRules=JSON.stringify([{source,target:'documentId',operation:'copy',required:true}],null,2)}
 async action(fn:()=>Promise<void>){this.busy=true;this.error='';try{await fn()}catch(e){this.error=e instanceof Error?e.message:String(e)}finally{this.busy=false;this.cdr.markForCheck()}}
 parse(){void this.action(async()=>{const result=await this.client.request('/edi/parse',this.token,{payload:this.payload,outputFormat:this.outputFormat});this.document=result.document;this.output=typeof result.output==='string'?result.output:JSON.stringify(result.output,null,2);this.serialized='';this.selectedSegment=0})}
 serialize(){void this.action(async()=>{this.serialized=(await this.client.request('/edi/serialize',this.token,{document:this.document})).payload;this.payload=this.serialized;const result=await this.client.request('/edi/parse',this.token,{payload:this.serialized,outputFormat:this.outputFormat});this.document=result.document;this.output=typeof result.output==='string'?result.output:JSON.stringify(result.output,null,2)})}
 map(){void this.action(async()=>{const rules=JSON.parse(this.mappingRules);if(!Array.isArray(rules)||rules.length>200)throw new Error(this.t('Mapping requires an array with at most 200 rules.','Eşleme en fazla 200 kural içeren bir dizi gerektirir.'));const result=await this.client.request('/edi/map',this.token,{payload:this.payload,rules,targetFormat:this.mappingFormat});this.mappingOutput=result.output})}
}
