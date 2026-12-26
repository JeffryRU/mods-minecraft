"""Prepara una version para los jugadores: escribe sale/web/lista.json y aparta los archivos que hay que alojar (los que no estan en Modrinth ni en CurseForge).
Uso: python publicar.py <carpeta mods buena> <version> novedades.txt [--sin nombre.jar ...] --instalador <zip de la 3.0> (la IP y la pagina de encender, cifradas, de ip.json: poner-clave.ps1)
No sube nada: eso se hace aparte."""
import sys,os,re,json,hashlib,zipfile,shutil,urllib.request,urllib.parse,datetime
A=os.path.dirname(os.path.abspath(__file__)); W=os.path.join(A,'sale','web'); a=sys.argv[1:]
def op(n,v=None):
    if n in a: i=a.index(n); v=a[i+1]; del a[i:i+2]
    return v
zin=op('--instalador'); sin=set()
while '--sin' in a: sin.add(op('--sin'))
mods,ver,nov=a; OPC={'ambientsounds','enhancedvisuals','presencefootsteps','sodium_dynamic_lights','sound_physics_remastered'}   # los que el instalador no pone en un PC debil
def mod(f):
    try: t=zipfile.ZipFile(f).read('META-INF/mods.toml').decode('utf8','replace')
    except KeyError: return '',''
    t=t[max(0,t.find('[[mods]]')):]; i=re.search(r'''^\s*modId\s*=\s*["']([^"']+)''',t,re.M); n=re.search(r'''^\s*displayName\s*=\s*["']([^"'$]+)''',t,re.M); return i[1] if i else '',n[1].strip() if n else ''
CF=json.load(open(A+'/curseforge.json'))   # archivo -> numero en CurseForge, de los que no estan en Modrinth
CONSERVA=['tlskincape']   # no se puede repartir: quien lo tiene (la 3.0 lo pone) se lo queda
L=[]; H={}; quedan=set()
for f in sorted(os.listdir(mods),key=str.lower):
    if f.endswith('.jar') and f not in sin: b=open(os.path.join(mods,f),'rb').read(); i,n=mod(os.path.join(mods,f)); m={'id':i,'nombre':n or re.split(r'[-_]\d|\.jar',f)[0],'archivo':f,'tam':len(b),'sha256':hashlib.sha256(b).hexdigest()}; L.append(m)
    else: continue
    if i in CONSERVA: L.pop(); quedan.add(f); continue
    H[hashlib.sha1(b).hexdigest()]=m; m.update(opcional=True) if i in OPC else None
r=json.load(urllib.request.urlopen(urllib.request.Request('https://api.modrinth.com/v2/version_files',data=json.dumps({'hashes':list(H),'algorithm':'sha1'}).encode(),headers={'User-Agent':'mod-lookup/1.0','Content-Type':'application/json'}),timeout=60))
shutil.rmtree(W,ignore_errors=True); os.makedirs(W+'/archivos'); propios=[]
for h,m in H.items():
    u=next((x['url'] for x in r.get(h,{}).get('files',[]) if x['hashes']['sha1']==h),None); c=CF.get(m['archivo']); u=u or c and f"https://edge.forgecdn.net/files/{c//1000}/{c%1000}/{urllib.parse.quote(m['archivo'])}"
    if u: m['url']=u
    else: m['url']='archivos/'+m['sha256'][:16]+'.jar'; propios.append(m); shutil.copyfile(os.path.join(mods,m['archivo']),os.path.join(W,m['url']))
ids=[m['id'] for m in L if m['id']]; assert len(ids)==len(set(ids)),'mods repetidos: '+str({i for i in ids if ids.count(i)>1})
# lo que hace falta para instalar desde cero: sale del instalador de la 3.0, menos lo que cada mod vuelve a crear solo
FORGE='1.20.1-47.4.32'; NO=re.compile(r'config/(dnl/patrons\.json|epicfight/native/|embeddium-fingerprint\.json|xaeropatreon\.txt)'); z=zipfile.ZipFile(zin); sha=lambda b:hashlib.sha256(b).hexdigest()
P={n.split('/pack/',1)[1]:z.read(n) for n in sorted(z.namelist()) if '/pack/' in n and not n.endswith('/')}; caja=os.path.join(W,'caja.zip')
with zipfile.ZipFile(caja,'w',zipfile.ZIP_DEFLATED) as s:
    for n,b in P.items():
        if n.startswith(('config/','defaultconfigs/','moonlight-global-datapacks/')) and not NO.match(n): s.writestr(zipfile.ZipInfo(n,(2026,1,1,0,0,0)),b,zipfile.ZIP_DEFLATED)
b=open(caja,'rb').read(); ub='archivos/ajustes-'+sha(b)[:16]+'.zip'; os.replace(caja,W+'/'+ub); f=next(z.read(n) for n in z.namelist() if n.endswith(f'forge-{FORGE}-installer.jar'))
SH={'ComplementaryReimagined_r5.10.1.zip':'HVnmMxH1/versions/fokAwHpM','MakeUp-UltraFast-9.6b.zip':'izsIPI7a/versions/lmC9ppNR'}
receta={'forge':FORGE.replace('-','-forge-'),'libreria':'net/minecraftforge/forge/'+FORGE,'servidor':'MegaWorld','ipCifrada':json.load(open(A+'/ip.json',encoding='utf-8-sig')) if os.path.exists(A+'/ip.json') else None,'instalador':{'url':f'https://maven.minecraftforge.net/net/minecraftforge/forge/{FORGE}/forge-{FORGE}-installer.jar','sha256':sha(f),'tam':len(f)},'ajustes':{'url':ub,'sha256':sha(b),'tam':len(b)},'extras':[{'ruta':n,'url':'https://cdn.modrinth.com/data/'+SH[n.split('/')[1]]+'/'+n.split('/')[1],'sha256':sha(b),'tam':len(b)} for n,b in P.items() if n.startswith('shaderpacks/')]}
hist=os.path.join(A,'historial.json'); V=json.load(open(hist,encoding='utf8')) if os.path.exists(hist) else {}; V[ver]=[m['archivo'] for m in L]; ant=sorted({f for v,l in V.items() for f in l}-set(V[ver])-quedan)
exe=os.path.join(A,'sale','MegaWorld.exe'); n=int(re.search(r'int VERSION = (\d+)',open(A+'/MegaWorld.cs',encoding='utf8').read())[1]); shutil.copyfile(exe,W+'/MegaWorld.exe'); hx=hashlib.sha256(open(exe,'rb').read()).hexdigest(); ux='archivos/MegaWorld-'+hx[:16]+'.exe'; shutil.copyfile(exe,W+'/'+ux)   # con su huella en el nombre: GitHub guarda copias unos minutos y podria servir el viejo
j={'formato':1,'version':ver,'minimo':'3.0','fecha':datetime.date.today().isoformat(),'web':'','novedades':[x.strip() for x in open(nov,encoding='utf8') if x.strip()],'programa':{'version':n,'url':ux,'sha256':hx},'anteriores':ant,'conserva':CONSERVA,'instalar':receta,'mods':L}
json.dump(j,open(W+'/lista.json','w',encoding='utf8'),ensure_ascii=False,indent=1); json.dump(V,open(hist,'w',encoding='utf8'),indent=1)
print(len(L),'mods;',len(L)-len(propios),'de Modrinth o CurseForge;',len(propios),'a alojar',sum(m['tam'] for m in propios)>>20,'MB; se retiran',ant); print('\n'.join('  '+m['archivo'] for m in propios))
