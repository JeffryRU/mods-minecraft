"""Prueba MegaWorld.exe con copias de una 3.0 (enlaces duros: no ocupan). Uso: python probar.py <carpeta con p30/mods y p31/mods> <zip del instalador 3.0>"""
import sys,os,re,zipfile,shutil,json,subprocess,threading,http.server,functools,hashlib,time,msvcrt,ctypes,stat
from concurrent.futures import ThreadPoolExecutor
A=os.path.dirname(os.path.abspath(__file__)); W=A+'/sale/web'; R=os.path.abspath(sys.argv[1]); EXE=A+'/sale/MegaWorld.exe'; P30=R+'/p30/mods'; malas=0
class S(http.server.SimpleHTTPRequestHandler):
    corta=set(); pedidos=[]
    def log_message(s,*a): pass
    def do_GET(s):
        r=s.path.split('?')[0]; S.pedidos.append(r)
        if r in S.corta: S.corta.discard(r); s.send_response(200); s.send_header('Content-Length','999999'); s.end_headers(); s.wfile.write(b'x'*5000); s.close_connection=True; return
        super().do_GET()
srv=http.server.ThreadingHTTPServer(('localhost',8765),functools.partial(S,directory=W)); threading.Thread(target=srv.serve_forever,daemon=True).start()
base=json.load(open(W+'/lista.json',encoding='utf8'))
def lista(n,f=None): j=json.loads(json.dumps(base)); f and f(j); json.dump(j,open(f'{W}/{n}.json','w',encoding='utf8')); return f'http://localhost:8765/{n}.json'
def copia(n,quita=()):
    d=f'{R}/c-{n}'; shutil.rmtree(d,ignore_errors=True); os.makedirs(d+'/mods'); os.makedirs(d+'/saves/Mundo'); open(d+'/saves/Mundo/level.dat','w').write('mundo'); open(d+'/options.txt','w').write('fov:0.5')
    for f in os.listdir(P30):
        if f not in quita: (os.link if f in M and f not in PRI else shutil.copyfile)(f'{P30}/{f}',f'{d}/mods/{f}')
    return d
def corre(u,d,*x): q=subprocess.run([EXE,'--lista',u,'--carpeta',os.path.abspath(d),'--callado' if '--mirar' not in x else '--mirar',*[y for y in x if y!='--mirar']],capture_output=True,timeout=170); return q.returncode,q.stdout.decode('cp850','replace')
def estado(d): return {f:os.path.getsize(f'{d}/mods/{f}') for f in os.listdir(d+'/mods') if f.endswith('.jar')}
def si(n,ok,x=''):
    global malas; malas+=not ok; print('BIEN' if ok else 'MAL ',n,'' if ok else x)
TL={f:os.path.getsize(P30+'/'+f) for f in os.listdir(P30) if f.startswith('tl_skin')}; M={m['archivo']:m['tam'] for m in base['mods']}; OPC=[m['archivo'] for m in base['mods'] if m.get('opcional')]; OPC30=[f for f in os.listdir(P30) if f.startswith(('AmbientSounds','EnhancedVisuals','Presence','sodium_dynamic','sound-physics'))]
ARR=next(f for f in M if f.startswith('megaworld-arreglos'))
PRI=sorted((f for f in os.listdir(P30) if f.endswith('.jar')),key=str.lower)[:6]
U='http://localhost:8765/lista.json'; sano=lambda d:open(d+'/saves/Mundo/level.dat').read()=='mundo' and open(d+'/options.txt').read()=='fov:0.5'
def normal():
    d=copia('normal'); open(d+'/mods/MiMod-1.0.jar','wb').write(b'PK mio'); c,o=corre(U,d); e=estado(d); si('normal: queda igual que la nueva y conserva el mod propio',c==0 and e=={**M,**TL,'MiMod-1.0.jar':6} and 'tuyos 1' in o and sano(d),o); a=[x for x in os.listdir(d) if x.startswith('mods-viejos')]; si('normal: los 6 viejos quedan apartados',len(a)==1 and len(os.listdir(d+'/'+a[0]))==6,a); si('normal: apunta la version y no deja descargas',open(d+'/mods/.megaworld-version').read().strip()==base['version'] and not os.path.exists(d+'/.megaworld-descargas'))
    t=time.time(); c,o=corre(U,d); si(f'repetir: no hace nada ({time.time()-t:.1f} s)',c==0 and 'bajar 0' in o and 'quitar 0' in o and len([x for x in os.listdir(d) if x.startswith('mods-viejos')])==1,o)
    os.remove(d+'/mods/quark-'+next(f for f in M if f.lower().startswith('quark'))[6:]) if any(f.startswith('quark-') for f in M) else os.remove(d+'/mods/'+next(f for f in M if f.lower().startswith('quark'))); c,o=corre(U,d); si('borrar un mod: lo repone',c==0 and {k:v for k,v in estado(d).items() if k!='MiMod-1.0.jar'}=={**M,**TL},o)
def debil():
    d=copia('debil',OPC30); c,o=corre(U,d); si('PC debil: lo nota solo y no mete los 5 pesados',c==0 and estado(d)=={**{k:v for k,v in M.items() if k not in OPC},**TL},o); c,o=corre(U,d,'--normal','--mirar'); si('PC debil -> normal: pide los 5',c==2 and 'bajar 5' in o,o)
def otros():
    d=copia('vieja'); open(d+'/mods/.megaworld-version','w').write('2.0'); e=estado(d); c,o=corre(U,d); si('2.0: manda al instalador y no toca nada',c==1 and 'anterior' in o and estado(d)==e,o)
    d=copia('abierto'); f=next(f for f in os.listdir(P30) if f.startswith('moonlight')); e=estado(d); g=open(f'{d}/mods/{f}','rb'); c,o=corre(U,d); g.close(); si('Minecraft abierto: avisa y no toca nada',c==1 and 'abierto' in o and estado(d)==e,o)
    d=copia('danado'); e=estado(d); u=lista('danado',lambda j:[m.update(sha256='0'*64) for m in j['mods'] if m['id']=='carryon']); c,o=corre(u,d); si('descarga que no coincide: no cambia nada',c==1 and estado(d)==e and sano(d),o); c,o=corre(U,d); si('y despues, con la lista buena, termina',c==0 and estado(d)=={**M,**TL},o)
def raros():
    d=copia('corte'); p='/'+next(m['url'] for m in base['mods'] if m['id']=='mwarreglos'); S.corta.add(p); c,o=corre(U,d); si('corte de internet a mitad: reintenta y acaba',c==0 and S.pedidos.count(p)>=2 and estado(d)=={**M,**TL},o)
    d=copia('choque'); e=estado(d); os.makedirs(d+'/mods/'+ARR); c,o=corre(U,d); si('fallo al cambiar: vuelve todo como estaba',c==1 and 'como estaban' in o and {k:v for k,v in estado(d).items() if k!=ARR}==e and open(d+'/mods/.megaworld-version').read().strip()=='3.0',o)
    d=copia('malo'); e=estado(d)
    for n,f in (('ruta',lambda j:j['mods'][0].update(archivo='..\\..\\malo.jar')),('exe',lambda j:j['mods'][0].update(archivo='malo.exe')),('http',lambda j:j['mods'][0].update(url='http://example.com/x.jar')),('file',lambda j:j['mods'][0].update(url='file:///C:/x.jar')),('formato',lambda j:j.update(formato=9))): c,o=corre(lista('malo-'+n,f),d); si(f'lista rara ({n}): la rechaza',c==1 and estado(d)==e,o)
    c,o=corre('http://localhost:8765/noesta.json',d); si('sin lista: avisa',c==1 and 'conectarme' in o,o); d=R+'/c-vacia'; os.makedirs(d+'/mods',exist_ok=True); c,o=corre(U,d); si('carpeta sin MegaWorld: avisa',c==1,o)
    d=copia('renombrado'); f=next(f for f in os.listdir(P30) if f.startswith('carryon')); os.rename(f'{d}/mods/{f}',f'{d}/mods/carry on (1).jar'); c,o=corre(U,d); si('mod viejo con otro nombre: tambien lo quita',c==0 and estado(d)=={**M,**TL},o)
def nueva():
    d=copia('retirado'); u=lista('sinuno',lambda j:(j['anteriores'].append(j['mods'][5]['archivo']),j['mods'].pop(5),j.update(version='9.9'))); c,o=corre(u,d); x=base['mods'][5]['archivo']; si('mod que se retira del pack: se aparta',c==0 and x not in estado(d) and len(estado(d))==len(M)+len(TL)-1,o)
def yo():
    d=R+'/c-yo'; shutil.rmtree(d,ignore_errors=True); os.makedirs(d); x=d+'/MegaWorld.exe'; shutil.copyfile(EXE,x); b=open(EXE,'rb').read()+b'NUEVO'; open(W+'/nuevo.bin','wb').write(b); f=lambda j:j.update(programa={'version':99,'url':'nuevo.bin','sha256':hashlib.sha256(b).hexdigest()})
    u=lista('yo',f); p=subprocess.Popen([x,'--raiz',d,'--lista',u,'--carpeta',d]); t=time.time()
    while open(x,'rb').read()[-5:]!=b'NUEVO' and time.time()-t<20:
        time.sleep(.3)
    bien=open(x,'rb').read()==b; time.sleep(1.5); subprocess.run(['taskkill','/F','/PID',str(p.pid)],capture_output=True); q=subprocess.run(['powershell','-NoProfile','-Command',f"Get-Process MegaWorld -ErrorAction SilentlyContinue | Where-Object {{ $_.Path -like '*c-yo*' }} | ForEach-Object {{ $_.Id; Stop-Process -Id $_.Id -Force }}"],capture_output=True); os.remove(W+'/nuevo.bin'); si('el programa se cambia a si mismo y se vuelve a abrir',bien and q.stdout.strip()!=b'',q.stdout)
def menu():
    r=R+'/c-raiz'; shutil.rmtree(r,ignore_errors=True); a=copia('m1'); b=copia('m2'); os.makedirs(r); os.rename(a,r+'/.minecraft'); os.rename(b,r+'/.megaworld'); mc,mw=r+'/.minecraft',r+'/.megaworld'
    def k(*x): q=subprocess.run([EXE,'--lista',U,'--raiz',r,'--callado',*x],capture_output=True,timeout=170); return q.returncode,q.stdout.decode('cp850','replace')
    e=estado(mw); c,o=k('--elige','tl'); si('menu TLauncher: actualiza .minecraft y no toca la otra',c==0 and estado(mc)=={**M,**TL} and estado(mw)==e,o); c,o=k('--elige','oficial'); si('menu Minecraft normal: actualiza .megaworld',c==0 and estado(mw)=={**M,**TL},o)
    os.makedirs(r+'/MegaWorld',exist_ok=True); shutil.rmtree(mc); json.dump({'tipo':'tl'},open(r+'/MegaWorld/ajustes.json','w')); c,o=k(); si('lo elegido se recuerda y no se va a la otra carpeta',c==1 and 'No encuentro' in o,o); json.dump({'tipo':'oficial'},open(r+'/MegaWorld/ajustes.json','w')); c,o=k(); si('lo elegido se recuerda (normal)',c==0,o)
    json.dump({'launcher':'x.exe','debil':{}},open(r+'/MegaWorld/ajustes.json','w')); c,o=k(); si('ajustes de la version 1 siguen valiendo',c==0,o)
Z=zipfile.ZipFile(sys.argv[2]); CZ={n.split('/pack/')[1]:Z.getinfo(n).file_size for n in Z.namelist() if '/pack/config/' in n and not n.endswith('/')}; NO=('config/dnl/patrons.json','config/epicfight/native/','config/embeddium-fingerprint.json','config/xaeropatreon.txt')
def instalar():
    P31=R+'/p31/mods'
    def casa(n,forge=True,mc=True):
        r=f'{R}/c-i{n}'; shutil.rmtree(r,ignore_errors=True); os.makedirs(r+('/.minecraft' if mc else ''))
        if forge: os.makedirs(r+'/.minecraft/versions/1.20.1-forge-47.4.32'); open(r+'/.minecraft/versions/1.20.1-forge-47.4.32/1.20.1-forge-47.4.32.json','w').write('{}'); os.makedirs(r+'/.minecraft/libraries/net/minecraftforge/forge/1.20.1-47.4.32')
        return r
    def siembra(d):   # como si ya estuvieran bajados: asi no se bajan 800 MB en cada prueba
        os.makedirs(d+'/.megaworld-descargas',exist_ok=True)
        for m in base['mods']: os.link(f"{P31}/{m['archivo']}",f"{d}/.megaworld-descargas/{m['sha256']}.jar")
    def i(r,t,*x,u=U): q=subprocess.run([EXE,'--lista',u,'--raiz',r,'--callado','--instalar','--elige',t,'--java',JAVA,*x],capture_output=True,timeout=170); return q.returncode,q.stdout.decode('cp850','replace')
    def conf(d): return {k:v for k,v in CZ.items() if not k.startswith(NO)}=={k:os.path.getsize(d+'/'+k) for k in CZ if os.path.exists(d+'/'+k)}
    ps=f"Add-Type -TypeDefinition ([IO.File]::ReadAllText('{A}/Clave.cs'));$s=[Clave]::Cierra(\"203.0.113.5`nhttps://pagina.example/x\",'cuatro palabras de prueba ñ');$s|Select-Object vueltas,sal,iv,datos,sello|ConvertTo-Json -Compress"; sobre=json.loads(subprocess.run(['powershell','-NoProfile','-Command',ps],capture_output=True).stdout); K=('--clave','cuatro palabras de prueba ñ'); con=lista('conip',lambda j:j['instalar'].update(ipCifrada=sobre)); pub=open(W+'/conip.json',encoding='utf8').read(); si('ni la IP ni la pagina se ven en la lista publica','203.0.113.5' not in pub and 'pagina.example' not in pub and base['web']=='')
    r=casa('mala'); c,o=i(r,'tl','--clave','otra contraseña cualquiera',u=con); si('contraseña mala: no instala nada',c==1 and 'no es la clave' in o and not os.path.exists(r+'/.minecraft/mods'),o); roto=lista('roto',lambda j:j['instalar'].update(ipCifrada={**sobre,'datos':sobre['iv']})); c,o=i(r,'tl',*K,u=roto); si('IP cifrada manipulada: la rechaza',c==1 and '203.' not in o,o)
    r=casa('sinclave'); d=r+'/.minecraft'; siembra(d); c,o=i(r,'tl',u=con); si('instalar sin contraseña: juego completo, sin servidor ni IP',c==0 and estado(d)==M and not os.path.exists(d+'/servers.dat') and '203.0.113.5' not in o,o)
    r=casa('cero'); d=r+'/.minecraft'; siembra(d); c,o=i(r,'tl',*K,u=con); op=open(d+'/options.txt').read(); si('instalar de cero (TLauncher): mods, configuraciones, shaders, opciones y servidor',c==0 and estado(d)==M and conf(d) and len(os.listdir(d+'/shaderpacks'))==2 and 'renderDistance:8' in op and 'lang:es_es' in op and b'203.0.113.5' in open(d+'/servers.dat','rb').read() and open(d+'/mods/.megaworld-version').read().strip()==base['version'] and not os.path.exists(d+'/.megaworld-descargas'),o)
    r=casa('ajeno'); d=r+'/.minecraft'; siembra(d); os.makedirs(d+'/mods'); os.makedirs(d+'/config'); open(d+'/mods/otro.jar','w').write('x'); open(d+'/config/mio.txt','w').write('mio'); open(d+'/options.txt','w').write('renderDistance:20\nsimulationDistance:10\nfov:0.7\n'); open(d+'/servers.dat','w').write('mis servidores')
    c,o=i(r,'tl',*K,u=con); op=open(d+'/options.txt').read(); a=[x for x in os.listdir(d) if x.startswith('mods-viejos')]; si('instalar con otros mods: los aparta y respeta opciones y servidores',c==0 and estado(d)==M and a and os.listdir(d+'/'+a[0])==['otro.jar'] and open(d+'/config_antes_de_megaworld/mio.txt').read()=='mio' and 'renderDistance:8' in op and 'simulationDistance:10' in op and 'fov:0.7' in op and open(d+'/servers.dat').read()=='mis servidores' and '203.0.113.5' in o,o)
    r=casa('ofi'); d=r+'/.megaworld'; siembra(d); lp=r+'/.minecraft/launcher_profiles.json'; json.dump({'profiles':{'x1':{'name':'Mío','lastUsed':'2026-01-01T00:00:00.000Z'}},'settings':{'a':True},'version':3},open(lp,'w',encoding='utf8')); c,o=i(r,'oficial','--debil'); j=json.load(open(lp,encoding='utf8')); q=j['profiles'].get('megaworld',{})
    si('instalar en Minecraft normal y PC debil: perfil nuevo sin tocar los suyos',c==0 and estado(d)=={k:v for k,v in M.items() if k not in OPC} and conf(d) and j['profiles']['x1']['name']=='Mío' and j['settings']=={'a':True} and q.get('lastVersionId')=='1.20.1-forge-47.4.32' and os.path.normpath(q['gameDir'])==os.path.normpath(d) and '-Xmx' in q['javaArgs'] and 'graphicsMode:0' in open(d+'/options.txt').read() and not os.path.exists(r+'/.minecraft/mods'),o)
    r=casa('nada',False,False); c,o=i(r,'tl'); si('instalar sin Minecraft: explica que hacer',c==1 and '1.20.1' in o and not os.path.exists(r+'/.minecraft'),o); r=casa('sinofi'); c,o=i(r,'oficial'); si('instalar sin launcher oficial: avisa',c==1 and 'launcher oficial' in o,o)
    r=casa('vieja'); d=copia('i20'); shutil.move(d,r+'/x'); [shutil.move(r+'/x/'+f,r+'/.minecraft/'+f) for f in os.listdir(r+'/x')]; d=r+'/.minecraft'; os.remove(d+'/mods/.megaworld-version'); siembra(d); c,o=i(r,'tl'); si('pasar una 2.0 a la 3.1: queda igual y guarda el mundo',c==0 and {k:v for k,v in estado(d).items() if k not in TL}==M and sano2(d),o)
    for n,f in (('dano',lambda j:j['instalar']['ajustes'].update(sha256='0'*64)),('fuera',None)):
        r=casa(n); d=r+'/.minecraft'; siembra(d)
        if f is None:
            with zipfile.ZipFile(W+'/fuera.zip','w') as z: z.writestr('../../fuera.txt','x')
            b=open(W+'/fuera.zip','rb').read(); f=lambda j:j['instalar']['ajustes'].update(url='fuera.zip',tam=len(b),sha256=hashlib.sha256(b).hexdigest())
        c,o=i(r,'tl',u=lista('i'+n,f)); si(f'instalar con archivo malo ({n}): no pone nada',c==1 and estado(d)=={} and not os.path.exists(R+'/fuera.txt') and not os.path.exists(r+'/fuera.txt'),o)
    r=casa('prism',False); 
    for n,v in (('Vieja','3.0'),('Buena',base['version']),('SinMarca',None)): m=f'{r}/PrismLauncher/instances/{n}/minecraft/mods'; os.makedirs(m); v and open(m+'/.megaworld-version','w').write(v); time.sleep(.05)
    ps=f"$m=[Reflection.Assembly]::LoadFile('{os.path.normpath(EXE)}').GetType('Motor');$m.GetField('Datos').SetValue($null,'{os.path.normpath(r)}');$m.GetMethod('DePrism').Invoke($null,@('3.0'))"; o=subprocess.run(['powershell','-NoProfile','-Command',ps],capture_output=True,text=True).stdout.strip(); si('encuentra la instancia de Prism con la marca',o.endswith('Buena\\minecraft'),o)
def sano2(d): return open(d+'/saves/Mundo/level.dat').read()=='mundo' and 'fov:0.5' in open(d+'/options.txt').read()
JAVA=os.environ['APPDATA']+'/PrismLauncher/java/java-runtime-gamma/bin/java.exe'
with ThreadPoolExecutor(4) as t:
    for f in [t.submit(g) for g in (raros,normal,otros,debil,nueva,yo,menu,instalar)]:
        try: f.result()
        except Exception as e: si('la prueba acaba',False,repr(e))
for f in os.listdir(W):
    if f.endswith('.json') and f!='lista.json' or f=='fuera.zip': os.remove(W+'/'+f)
for f in os.listdir(R):
    if f.startswith('c-'): shutil.rmtree(R+'/'+f,ignore_errors=True)
print('MALAS',malas)
