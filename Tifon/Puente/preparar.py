"""Reconstruct Puerto assets from approved original ranges without starting gameplay."""
import hashlib,json,os,shutil,subprocess,tempfile,zlib
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor

root = Path(__file__).resolve().parents[1]
raw = root / 'Raw'
spec = json.loads((root/'Puente/manifest.json').read_text())
url = 'https://drive.usercontent.google.com/download?id=1fPdpCACTOZju-L13xb2aDJ_QbbdsN4ye&export=download&confirm=t'

def checked(item):
    f=root/item['dest']
    return f.is_file() and hashlib.sha256(f.read_bytes()).hexdigest()==item['sha']

def restore(group):
    idx,b=group
    files=[i for i in spec['files'] if i['block']==idx and not checked(i)]
    if not files:return
    begin,end=b['start'],b['end']
    with tempfile.TemporaryFile() as stream:
        source=os.getenv('TIFON_SOURCE')
        if source:
            with open(source,'rb') as f:
                f.seek(begin)
                stream.write(f.read(end-begin))
        else:
            subprocess.run(['curl','-fsSL','--retry','4','--max-time','180','--max-filesize',str(end-begin),
                            '--range',f'{begin}-{end-1}',url],stdout=stream,check=True)
        if stream.tell()!=end-begin:raise ValueError('Rango incorrecto '+str(idx))
        for i in files:
            stream.seek(i['offset']-begin)
            data=stream.read(i['packed'])
            if i['method']==8:data=zlib.decompress(data,-15)
            elif i['method']!=0:raise ValueError('Método ZIP desconocido')
            if hashlib.sha256(data).hexdigest()!=i['sha']:raise ValueError(i['path'])
            f=(root/i['dest']).resolve()
            if root not in f.parents:raise ValueError('Ruta no válida')
            f.parent.mkdir(parents=True,exist_ok=True)
            f.write_bytes(data)

def main():
    with ThreadPoolExecutor(max_workers=3) as pool:list(pool.map(restore,enumerate(spec['blocks'])))
    print('Recursos comprobados:',len(spec['files']),flush=True)
    (raw/'project.godot').write_text('config_version=5\n')
    for f in (root/'Puente').glob('*.gd'):shutil.copy2(f,raw)
    models=root/'Assets/Resources/Models'
    for d in [models,root/'Assets/Skins']:d.mkdir(parents=True,exist_ok=True)
    def convert(script,*args):
        subprocess.run([os.getenv('GODOT','godot'),'--headless','--path',str(raw),'-s',script,'--',*map(str,args)],check=True)
    for job in ('models','ak105','l119a2','p2011','urgi','wear'):
        convert('convert.gd',root/'Assets/Yard' if job=='wear' else models,job)
    convert('crowd.gd',root)
    for folder,pattern,count in [(models,'*.glb',41),(root/'Assets/Skins','*.png',48),(root/'Import','*.vat',8)]:
        if len(list(folder.glob(pattern)))!=count:raise RuntimeError('Conversión incompleta '+str(folder))
    shutil.rmtree(raw)

if __name__=='__main__':main()
