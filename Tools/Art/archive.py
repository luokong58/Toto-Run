"""Package the inspected project and x64 build without editor caches or software downloads."""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
import hashlib

root=Path(__file__).resolve().parents[2]
release=root/'Release'
release.mkdir(exist_ok=True)
build=root/'Builds/Win64'
def source():
    import subprocess
    names=subprocess.check_output(['git','ls-files','-z'],cwd=root).decode('utf8').split('\x00')
    if 'ProjectSettings/ProjectSettings.asset' not in names:raise RuntimeError('Use a checked-out source tree')
    for n in names:
        if not n:continue
        if n.startswith(('Reference/','Logs/','Builds/','Release/')) or '/Source/' in n or n=='frames.zip':raise ValueError(n)
        yield root/n,n

def binary():
    yield root/'docs/PLAY.txt','PLAY.txt'
    for p in sorted(build.rglob('*')):
        name=p.relative_to(build)
        if p.is_file() and name.parts[0] not in {'Review','Pilot','InsideQA','PLAY.txt','SHA256SUMS.txt'} and 'DoNotShip' not in str(name) and p.suffix.lower() not in {'.pdb','.log','.bak','.tmp'}:
            yield p,name.as_posix()
def sha(p):
    with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def make(name,files):
    path=release/name
    listing=[]
    with ZipFile(path,'w',ZIP_DEFLATED,compresslevel=6) as z:
        for p,n in files:
            z.write(p,n)
            listing.append((n,p.stat().st_size,sha(p)))
        z.writestr('SHA256SUMS.txt',''.join(f'{h}  {n}\n' for n,_,h in listing))
    with ZipFile(path) as z:
        assert z.testzip() is None
        assert len(z.namelist())==len(set(z.namelist()))==len(listing)+1
        for n,size,h in listing:
            assert z.getinfo(n).file_size==size
            assert hashlib.sha256(z.read(n)).hexdigest()==h
    print(name,len(listing),path.stat().st_size,sha(path))
    return sha(path)+'  '+name+'\n'
if __name__=='__main__':
    import sys
    assert (build/'TotoRun.exe').exists() and (root/'ArtSource/Toto.blend').exists()
    game=list(binary())
    if '--source' not in sys.argv:
        make('TotoRun-Win64.zip',game)
    if '--game' not in sys.argv:
        make('TotoRun-Complete.zip',list(source())+[(p,'Builds/Win64/'+n) for p,n in game])
    downloads=('TotoRun-Setup-x64.msi','TotoRun-Win64.zip')
    if all((release/n).exists() for n in downloads):
        (release/'SHA256SUMS.txt').write_text(''.join(sha(release/n)+'  '+n+'\n' for n in downloads),encoding='ascii',newline='\r\n')
    if '--game' not in sys.argv:
        name='TotoRun-Complete.zip'
        (release/'Complete.sha256').write_text(sha(release/name)+'  '+name+'\n',encoding='ascii')
