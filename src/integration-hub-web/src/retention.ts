import {Component,Input,OnInit,ChangeDetectorRef,inject} from '@angular/core';
import {FormsModule} from '@angular/forms';
import {ApiClient} from './api-client';
interface RetentionPreview {retentionDays:number;mode:string;eligibleMessages:number;eligibleWorkflowExecutions:number}
@Component({selector:'retention-settings',standalone:true,imports:[FormsModule],styleUrls:['./enterprise.css'],template:`<section class="panel"><span class="pill">{{t('ADMINISTRATION','YÖNETİM')}}</span><h2>{{t('Retention policy preview','Saklama politikası önizlemesi')}}</h2><p>{{t('Save a retention window and preview eligible records. This release does not delete messages or execution history.','Saklama süresini kaydedin ve uygun kayıtları önizleyin. Bu sürüm mesajları veya çalıştırma geçmişini silmez.')}}</p>@if(error){<div class="alert error" role="alert">{{error}}</div>}@if(notice){<div class="alert success" role="status">{{notice}}</div>}<div class="form-grid"><label>{{t('Retention days','Saklama günü')}}<input type="number" min="7" max="3650" [(ngModel)]="days"></label><div class="workspace-actions"><button class="secondary" [disabled]="busy||days<7||days>3650" (click)="save()">{{t('Save retention preview policy','Saklama önizleme politikasını kaydet')}}</button></div></div>@if(preview){<div class="health-strip"><span>{{t('Mode','Mod')}}: {{preview.mode}}</span><span>{{t('Eligible messages','Uygun mesajlar')}}: {{preview.eligibleMessages}}</span><span>{{t('Eligible workflow executions','Uygun iş akışı çalıştırmaları')}}: {{preview.eligibleWorkflowExecutions}}</span></div>}</section>`})
export class RetentionSettings implements OnInit {
 @Input() token='';@Input() language='en';private client=inject(ApiClient);private cdr=inject(ChangeDetectorRef);days=30;preview:RetentionPreview|null=null;busy=false;error='';notice='';
 t(en:string,tr:string){return this.language==='tr'?tr:en}
 ngOnInit(){void this.action(()=>this.load())}
 async action(fn:()=>Promise<void>){this.busy=true;this.error='';try{await fn()}catch(e){this.error=e instanceof Error?e.message:String(e)}finally{this.busy=false;this.cdr.markForCheck()}}
 async load(){this.preview=await this.client.request('/operations/retention',this.token);this.days=this.preview!.retentionDays}
 save(){void this.action(async()=>{await this.client.request('/operations/retention',this.token,{retentionDays:this.days});await this.load();this.notice=this.t('Retention preview policy saved. No records were deleted.','Saklama önizleme politikası kaydedildi. Hiçbir kayıt silinmedi.')})}
}
