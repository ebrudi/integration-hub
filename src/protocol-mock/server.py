"""Isolated synthetic protocol sandbox. No host paths, shell or remote systems."""
import base64
import hashlib
import hmac
import json
import io
import logging
import os
from pathlib import Path
import secrets
import socket
import threading
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import urlparse, parse_qs
import xml.etree.ElementTree as ET
import paramiko
from cryptography.hazmat.primitives.ciphers.aead import AESGCM
from pyftpdlib.authorizers import DummyAuthorizer
from pyftpdlib.handlers import FTPHandler
from pyftpdlib.servers import FTPServer

logging.getLogger('paramiko').setLevel(logging.CRITICAL)
logging.getLogger('pyftpdlib').setLevel(logging.CRITICAL)
os.umask(0o027)
SECRET=Path('/run/protocol-secrets');TRUST=Path('/run/protocol-trust');KEYS=Path('/run/protocol-keys');FILES=Path('/data/files');PRIVATE=Path('/data/private')
for directory in (SECRET,TRUST,KEYS,FILES,PRIVATE):directory.mkdir(exist_ok=True,parents=True)
master_path=KEYS/'master.key'
if not master_path.exists():master_path.write_bytes(secrets.token_bytes(32));master_path.chmod(0o640)
MASTER=master_path.read_bytes()
if len(MASTER)!=32:raise ValueError('Invalid local master key')
def encrypted(path,name,create):
    if not path.exists():
        plain=create().encode('utf-8');nonce=secrets.token_bytes(12);path.write_bytes(b'\x01'+nonce+AESGCM(MASTER).encrypt(nonce,plain,name.encode('utf-8')));path.chmod(0o640)
    data=path.read_bytes()
    if data[0]!=1:raise ValueError('Unsupported credential envelope')
    return AESGCM(MASTER).decrypt(data[1:13],data[13:],name.encode('utf-8')).decode('utf-8')
def credential(name):
    return encrypted(SECRET/(name+'.enc'),name,lambda:secrets.token_urlsafe(40))
FTP_PASSWORD=credential('ftp-password');SFTP_PASSWORD=credential('sftp-password');TOKEN=credential('http-token')
def generate_key(kind):
    buffer=io.StringIO();key=paramiko.RSAKey.generate(3072) if kind=='host' else paramiko.ECDSAKey.generate();key.write_private_key(buffer);return buffer.getvalue()
HOST_KEY=paramiko.RSAKey.from_private_key(io.StringIO(encrypted(PRIVATE/'host-key.enc','host-key',lambda:generate_key('host'))))
(TRUST/'host.sha256').write_text('SHA256:'+base64.b64encode(hashlib.sha256(HOST_KEY.asbytes()).digest()).decode().rstrip('='),encoding='ascii')
(TRUST/'host.sha256').chmod(0o644)
CLIENT_KEY=paramiko.ECDSAKey.from_private_key(io.StringIO(encrypted(SECRET/'client-key.enc','client-key',lambda:generate_key('client'))))
sample=FILES/'customers.csv'
if not sample.exists():sample.write_text('Id,Name,Country\nC001,Synthetic Ada,TR\nC002,Synthetic Deniz,DE\n',encoding='utf-8')
NS='urn:integrationhub:synthetic';S11='http://schemas.xmlsoap.org/soap/envelope/';S12='http://www.w3.org/2003/05/soap-envelope'
WSDL=f'''<?xml version="1.0" encoding="utf-8"?><definitions xmlns="http://schemas.xmlsoap.org/wsdl/" xmlns:tns="{NS}" xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:soap="http://schemas.xmlsoap.org/wsdl/soap/" targetNamespace="{NS}"><types><xsd:schema targetNamespace="{NS}"><xsd:element name="message" type="xsd:string"/></xsd:schema></types><message name="Input"><part name="message" type="xsd:string"/></message><message name="Output"><part name="message" type="xsd:string"/></message><portType name="SyntheticPort"><operation name="Echo"><input message="tns:Input"/><output message="tns:Output"/></operation><operation name="Fault"><input message="tns:Input"/><output message="tns:Output"/></operation></portType><binding name="SyntheticBinding" type="tns:SyntheticPort"><soap:binding style="rpc" transport="http://schemas.xmlsoap.org/soap/http"/><operation name="Echo"><soap:operation soapAction="{NS}/Echo"/></operation><operation name="Fault"><soap:operation soapAction="{NS}/Fault"/></operation></binding><service name="SyntheticService"><port name="SyntheticPort" binding="tns:SyntheticBinding"><soap:address location="http://protocol-mock:8080/soap11"/></port></service></definitions>'''
class Http(BaseHTTPRequestHandler):
    protocol_version='HTTP/1.1'
    def log_message(self,*args):pass
    def respond(self,status,body,content='application/json'):
        raw=body.encode('utf-8');self.send_response(status);self.send_header('Content-Type',content+'; charset=utf-8');self.send_header('Content-Length',str(len(raw)));self.send_header('Connection','close');self.end_headers();self.wfile.write(raw)
    def serve(self):
        parsed=urlparse(self.path)
        if parsed.path=='/health':self.respond(200,'{"status":"healthy"}');return
        if not hmac.compare_digest(self.headers.get('Authorization',''),'Bearer '+TOKEN):self.respond(401,'{"error":"Unauthorized"}');return
        try:length=int(self.headers.get('Content-Length','0'))
        except ValueError:self.respond(400,'{}');return
        if not 0<=length<=1000000:self.respond(413,'{}');return
        body=self.rfile.read(length).decode('utf-8')
        if parsed.path=='/service' and parsed.query=='wsdl':self.respond(200,WSDL,'text/xml');return
        if parsed.path=='/echo':
            query=parse_qs(parsed.query)
            if query.get('status')==['503']:self.respond(503,'{"error":"Synthetic unavailable"}');return
            if query.get('delay')==['2']:
                import time;time.sleep(2)
            self.respond(200,json.dumps({'method':self.command,'query':query,'body':body,'correlationId':self.headers.get('X-Correlation-ID'),'synthetic':True}));return
        if parsed.path in ('/soap11','/soap12'):
            try:
                if '<!DOCTYPE' in body.upper() or '<!ENTITY' in body.upper():raise ValueError()
                root=ET.fromstring(body);namespace=S12 if parsed.path=='/soap12' else S11
                if root.tag!='{'+namespace+'}Envelope':raise ValueError()
                soap_body=root.find('{'+namespace+'}Body');operation=list(soap_body)[0];name=operation.tag.split('}')[-1]
                if name not in ('Echo','Fault'):raise ValueError()
                envelope=ET.Element('{'+namespace+'}Envelope');out=ET.SubElement(envelope,'{'+namespace+'}Body')
                if name=='Fault':
                    fault=ET.SubElement(out,'{'+namespace+'}Fault')
                    if namespace==S11:ET.SubElement(fault,'faultcode').text='s:Server';ET.SubElement(fault,'faultstring').text='Synthetic SOAP fault'
                    else:
                        ET.SubElement(ET.SubElement(fault,'{'+namespace+'}Code'),'{'+namespace+'}Value').text='s:Receiver';ET.SubElement(ET.SubElement(fault,'{'+namespace+'}Reason'),'{'+namespace+'}Text',{'{http://www.w3.org/XML/1998/namespace}lang':'en'}).text='Synthetic SOAP fault'
                else:ET.SubElement(ET.SubElement(out,'{'+NS+'}EchoResponse'),'{'+NS+'}message').text=''.join(operation.itertext())
                self.respond(500 if name=='Fault' else 200,ET.tostring(envelope,encoding='unicode'),'application/soap+xml' if namespace==S12 else 'text/xml')
            except (ValueError,ET.ParseError,TypeError,IndexError):self.respond(400,'{"error":"Invalid SOAP"}')
            return
        self.respond(404,'{}')
    do_GET=serve;do_POST=serve;do_PUT=serve;do_PATCH=serve;do_DELETE=serve

class SSH(paramiko.ServerInterface):
    def check_auth_password(self,username,password):return paramiko.AUTH_SUCCESSFUL if username=='synthetic' and hmac.compare_digest(password,SFTP_PASSWORD) else paramiko.AUTH_FAILED
    def check_auth_publickey(self,username,key):return paramiko.AUTH_SUCCESSFUL if username=='synthetic' and hmac.compare_digest(key.asbytes(),CLIENT_KEY.asbytes()) else paramiko.AUTH_FAILED
    def get_allowed_auths(self,username):return 'password,publickey'
    def check_channel_request(self,kind,channel):return paramiko.OPEN_SUCCEEDED if kind=='session' else paramiko.OPEN_FAILED_ADMINISTRATIVELY_PROHIBITED
    # No exec/shell/forwarding callbacks are enabled.
def safe_path(path):
    name=path.lstrip('/')
    if not name:return FILES
    if '/' in name or '\\' in name or '..' in name or len(name)>100 or not all(c.isascii() and (c.isalnum() or c in '_.-') for c in name):raise OSError('Invalid sandbox path')
    result=FILES/name
    if result.is_symlink():raise OSError('Symlinks prohibited')
    return result
class SFTP(paramiko.SFTPServerInterface):
    def list_folder(self,path):
        try:
            if safe_path(path)!=FILES:return paramiko.SFTP_PERMISSION_DENIED
            return [self.entry(p) for p in FILES.iterdir() if p.is_file() and not p.is_symlink()][:101]
        except OSError:return paramiko.SFTP_PERMISSION_DENIED
    def entry(self,path):
        attr=paramiko.SFTPAttributes.from_stat(path.stat());attr.filename=path.name;return attr
    def stat(self,path):
        try:return paramiko.SFTPAttributes.from_stat(safe_path(path).stat())
        except OSError:return paramiko.SFTP_NO_SUCH_FILE
    lstat=stat
    def open(self,path,flags,attr):
        try:
            resolved=safe_path(path)
            if resolved==FILES:return paramiko.SFTP_PERMISSION_DENIED
            fd=os.open(resolved,flags,0o640);mode='r+b' if flags&os.O_RDWR else 'wb' if flags&os.O_WRONLY else 'rb';file=os.fdopen(fd,mode)
            handle=paramiko.SFTPHandle(flags)
            if flags&os.O_WRONLY or flags&os.O_RDWR:handle.writefile=file
            if not flags&os.O_WRONLY:handle.readfile=file
            return handle
        except OSError:return paramiko.SFTP_NO_SUCH_FILE
ssh_slots=threading.BoundedSemaphore(8)
def ssh_client(sock):
    transport=paramiko.Transport(sock);transport.add_server_key(HOST_KEY);transport.set_subsystem_handler('sftp',paramiko.SFTPServer,SFTP)
    try:
        transport.start_server(server=SSH())
        while transport.is_active():threading.Event().wait(0.2)
    except (EOFError,paramiko.SSHException,OSError):pass
    finally:transport.close();ssh_slots.release()
def ssh_loop():
    sock=socket.socket();sock.setsockopt(socket.SOL_SOCKET,socket.SO_REUSEADDR,1);sock.bind(('0.0.0.0',2222));sock.listen(8)
    while True:
        connection,_=sock.accept()
        if not ssh_slots.acquire(blocking=False):connection.close();continue
        threading.Thread(target=ssh_client,args=(connection,),daemon=True).start()
authorizer=DummyAuthorizer();authorizer.add_user('synthetic',FTP_PASSWORD,str(FILES),perm='elrw')
passive_min=int(os.environ.get('FTP_PASSIVE_MIN','30000'));passive_max=int(os.environ.get('FTP_PASSIVE_MAX','30009'))
FTPHandler.authorizer=authorizer;FTPHandler.passive_ports=range(passive_min,passive_max+1);FTPHandler.timeout=10
ftp=FTPServer(('0.0.0.0',2121),FTPHandler);ftp.max_cons=12;ftp.max_cons_per_ip=8
threading.Thread(target=ftp.serve_forever,daemon=True).start();threading.Thread(target=ssh_loop,daemon=True).start()
print('Synthetic HTTP/SOAP, FTP and pinned-key SFTP listeners ready.',flush=True)
ThreadingHTTPServer(('0.0.0.0',8080),Http).serve_forever()
