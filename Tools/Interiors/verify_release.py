"""Check the two ZIP manifests, publishable content, and optional MSI admin extraction."""
from pathlib import Path
from zipfile import ZipFile
import argparse, hashlib, json, posixpath, re, sys

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT/'Tools/Art'))
from archive import binary, sha, release

def manifest(text):
    rows = [line.split('  ', 1) for line in text.splitlines()]
    files = {n: h for h, n in rows}
    assert len(files) == len(rows)
    return files

def read_zip(name):
    with ZipFile(release/name) as archive:
        hashes = manifest(archive.read('SHA256SUMS.txt').decode())
        assert len(hashes) + 1 == len(archive.namelist())
        assert set(archive.namelist()) == set(hashes) | {'SHA256SUMS.txt'}
        for n, digest in hashes.items():
            assert not Path(n).is_absolute() and '..' not in Path(n).parts
            assert 'DoNotShip' not in n and '__pycache__' not in n
            assert not n.startswith(('Logs/', 'Reference/', 'frames.zip', 'Release/')) and '/Source/' not in n
            with archive.open(n) as stream:
                assert hashlib.file_digest(stream, 'sha256').hexdigest() == digest, n
        print(name, len(hashes), 'files verified')
        return hashes

def main():
    args = argparse.ArgumentParser()
    args.add_argument('--installed', type=Path, help='Directory containing the MSI-extracted TotoRun.exe')
    args.add_argument('--game-only', action='store_true')
    options = args.parse_args()
    expected = {n:sha(p) for p,n in binary()}
    assert {'UnityPlayer.dll','TotoRun.exe','PLAY.txt'} <= set(expected)
    assert read_zip('TotoRun-Win64.zip') == expected
    if options.installed:
        for n,h in expected.items():
            assert sha(options.installed/n) == h,n
        print('MSI contents match the Windows player')
    if (release/'TotoRun-Setup-x64.msi').exists():
        downloads = manifest((release/'SHA256SUMS.txt').read_text('ascii'))
        assert set(downloads) == {'TotoRun-Setup-x64.msi', 'TotoRun-Win64.zip'}
        for n,h in downloads.items():
            assert sha(release/n) == h,n
    if options.game_only:
        return
    whole = read_zip('TotoRun-Complete.zip')
    assert manifest((release/'Complete.sha256').read_text('ascii')) == {'TotoRun-Complete.zip':sha(release/'TotoRun-Complete.zip')}
    assert {k[13:]:h for k,h in whole.items() if k.startswith('Builds/Win64/')} == expected
    assert sum(k.endswith('.blend') for k in whole) == 23
    assert sum(k.endswith('.fbx') for k in whole) == 100
    with ZipFile(release/'TotoRun-Complete.zip') as z:
        assert 'bundleVersion: 2.4.1' in z.read('ProjectSettings/ProjectSettings.asset').decode()
        for name in ['docs/V23/QA/checks.txt','docs/Merged/MSI-checks.txt']:
            assert 'DONE checks=2247 failures=0' in z.read(name).decode()
        assert 'Summary: 436 passed, 0 failed' in z.read('docs/V23/QA/Sim84.txt').decode()
        plans=[s for k in whole if re.fullmatch('Assets/_Toto/Resources/Interiors/[^/]+[.]json',k)
               for s in json.loads(z.read(k))['sites']]
        assert len(plans)==84 and sum(s['floors'] for s in plans)==156
        page=z.read('docs/V23/TOUR.html').decode()
        assert page.count('<article ')==84 and page.count('<section ')==7
        images=set()
        for uri in re.findall(r'(?:href|src)="([^"]+)"',page):
            if uri.startswith('#'):
                continue
            path=posixpath.normpath('docs/V23/'+uri)
            assert path in whole, path
            if path.endswith('.png'):
                images.add(path)
        assert len(images)==150
        for name in ['README.md','docs/GAMEPLAY.md','docs/DEVELOPMENT.md','docs/Merged/README.md']:
            assert sha(ROOT/name)==whole[name],name
    print('Validated 84 interiors, 156 stamps, 150 gallery images and the merged project.')

if __name__ == '__main__':
    main()
