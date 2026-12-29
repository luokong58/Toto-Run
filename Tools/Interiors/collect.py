"""Collect only the current Windows QA pass, including current in-game navigation evidence."""
from reports import *
import shutil
def collect():
    review=ROOT/'Builds/Win64/InsideQA'
    checks=review/'checks.txt'
    log=checks.read_text('utf8')
    assert log.endswith(' failures=0\n') and '\nFAIL ' not in log and ' blocked toward' not in log
    assert len([line for line in log.splitlines() if line.endswith(' back to road')])==sum(len(json.loads(p.read_text('utf8'))['sites']) for p in DATA.glob('*.json'))
    QA.mkdir(parents=True,exist_ok=True)
    files=[checks]
    for key in ids:
        assert 'PASS '+key+' continuous entry ' in log
        for kind in ['entry','outdoor','indoor']:files.append(review/(key+'_'+kind+'.csv'))
    files.extend(p for p in sorted(review.glob('*.png')) if checks.stat().st_mtime-p.stat().st_mtime<480 and p.name not in {'CheckIn.png','Match.png','Arena.png','MapLastPage.png'})
    assert len(files)>100
    assert all(abs(checks.stat().st_mtime-p.stat().st_mtime)<480 for p in files if p.suffix=='.csv')
    for p in files:shutil.copy2(p,QA/p.name)
    merged=ROOT/'docs/Merged'
    merged.mkdir(exist_ok=True)
    shutil.copy2(review/'MapLastPage.png',merged/'MapLastPage.png')
    print('Collected',len(files),'QA files')
    main()
if __name__=='__main__':collect()
