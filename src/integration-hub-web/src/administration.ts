import {Component,Input,OnChanges,ChangeDetectorRef,inject} from '@angular/core';
import {CommonModule} from '@angular/common';
import {FormsModule} from '@angular/forms';
import {ApiClient} from './api-client';
interface User {id:string;username:string;role:string;isActive:boolean;isDevelopmentDemo:boolean}
interface Connection {id:string;name:string;protocol:string;method:string;destination:string;credentials:string;managedBy:string;editable:boolean}
interface Audit {id:number;at:string;actor:string;action:string;resource:string}
@Component({selector:'administration-panel',standalone:true,imports:[CommonModule,FormsModule],templateUrl:'./administration.html'})
export class AdministrationPanel implements OnChanges {
 @Input() token='';@Input() language='en';@Input() section='Users';@Input() canDesign=false;
 private client=inject(ApiClient);private cdr=inject(ChangeDetectorRef);users:User[]=[];connections:Connection[]=[];audit:Audit[]=[];busy=false;error='';notice='';username='';password='';role='Viewer';resetUser:User|null=null;resetPassword='';auditSearch='';
 roles=['Admin','Integration Developer','Operator','Viewer'];connectionResults:Record<string,{success:boolean;durationMs:number;message:string}>={};
 t(en:string,tr:string){return this.language==='tr'?tr:en}
 roleLabel(role:string){return ({Admin:this.t('Admin','Yönetici'),'Integration Developer':this.t('Integration Developer','Entegrasyon Geliştiricisi'),Operator:this.t('Operator','Operatör'),Viewer:this.t('Viewer','Görüntüleyici')} as Record<string,string>)[role]||role}
 get validNewUser(){return /^[a-zA-Z0-9._-]{3,100}$/.test(this.username)&&this.password.length>=16&&this.password.length<=256}
 get filteredAudit(){const term=this.auditSearch.toLowerCase();return this.audit.filter(a=>(a.actor+' '+a.action+' '+a.resource).toLowerCase().includes(term))}
 ngOnChanges(){void this.action(()=>this.load())}
 async action(fn:()=>Promise<void>){this.busy=true;this.error='';try{await fn()}catch(e){this.error=e instanceof Error?e.message:String(e)}finally{this.busy=false;this.cdr.markForCheck()}}
 async api(path:string,body?:unknown){return this.client.request(path,this.token,body)}
 async load(){if(this.section==='Users')this.users=await this.api('/users');if(this.section==='Audit trail')this.audit=await this.api('/audit');if(this.section==='Connections')this.connections=await this.api('/connections');this.cdr.markForCheck()}
 create(){if(!this.validNewUser)return;void this.action(async()=>{await this.api('/users',{username:this.username,password:this.password,role:this.role});this.username='';this.password='';this.role='Viewer';await this.load();this.notice=this.t('User created.','Kullanıcı oluşturuldu.')})}
 update(user:User){void this.action(async()=>{await this.api('/users/'+user.id+'/update',{role:user.role,isActive:user.isActive});await this.load();this.notice=this.t('User access updated. Existing sessions for this account are revoked.','Kullanıcı erişimi güncellendi. Bu hesabın mevcut oturumları iptal edilir.')})}
 beginReset(user:User){this.resetUser=user;this.resetPassword='';this.notice=''}
 cancelReset(){this.resetUser=null;this.resetPassword=''}
 reset(){if(!this.resetUser||this.resetPassword.length<16)return;void this.action(async()=>{await this.api('/users/'+this.resetUser!.id+'/password',{password:this.resetPassword});this.cancelReset();this.notice=this.t('Password reset. Existing sessions for this account are revoked.','Parola sıfırlandı. Bu hesabın mevcut oturumları iptal edilir.')})}
 testConnection(connection:Connection){void this.action(async()=>{this.connectionResults[connection.id]=await this.api('/connections/'+connection.id+'/test',{})})}
}
