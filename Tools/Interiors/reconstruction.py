"""Campus Reconstruction Pipeline. Local authorized evidence only. See docs/V23/PIPELINE.md."""
import json, hashlib, sys, math
from html import escape
from pathlib import Path
from collections import Counter
import av
import cv2 as cv
import numpy as np
from references import ROOT, OUT, schools

fields=['structure','entrance','levels','corridor','stairs','lift','room','openings','ceiling','floor','walls','light','furniture','facilities','connections']
labels=['建筑结构','入口','层数','走廊宽度比例','楼梯','公共电梯厅','房间布局','门窗','天花','地面','墙面','灯光','家具','公共设施','空间连接']

def templates():
    """Seven unapproved, blank requests. No footage, invented timestamps or permissions."""
    target=ROOT/'docs/V23/Intake'
    target.mkdir(parents=True,exist_ok=True)
    for campus in schools:
        register=json.loads((OUT/campus/'media.json').read_text('utf8'))
        clip=dict(still=False,start=None,end=None,view='',floorLabel='',levelEvidence='',visible=False,
                  campusConfirmed=False,publicOnly=False,privacyClear=False,scope='',**dict.fromkeys(fields,''))
        entry=dict(campusId=register['id'],building='BY_BLDG_LIBRARY' if campus==schools[0] else '',
                   localFile='',source='',date='',permissionRecord='',allowReference=False,
                   allowExtraction=False,reviewed=[clip])
        data=dict(campus=campus,school=register['school'],media=[entry])
        (target/(campus+'.json')).write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf8')

def moment(t):
    ms=round(t*1000)
    return f'{ms//3600000:02}:{ms//60000%60:02}:{ms//1000%60:02}.{ms%1000:03}'

def report(folder,result):
    rows=['<!doctype html><html lang="zh-CN"><meta charset="utf-8"><title>实拍分段核对</title>',
          '<style>body{font:16px/1.65 sans-serif;margin:2rem auto;max-width:940px;background:#faf9f3;color:#183e3e}section{border-top:2px solid #39776d;padding:1rem 0}figure{display:inline-grid;margin:6px}img{width:250px}p,li{overflow-wrap:anywhere}</style>',
          '<h1>'+escape(result['campus'])+' · 实拍分段核对</h1>',
          '<p>区间由审阅者填写。缩略图下的时间来自媒体显示时间戳。保留帧仅供内部核对，不代表真实布局已核实。</p>']
    for s in result['segments']:
        c=s['clip']
        span='静态图' if c.get('still') else moment(c['start'])+' 至 '+moment(c['end'])
        rows.append('<section><h2>'+escape(s['building']+' · '+(c.get('floorLabel') or '未定层')+' · '+c['view'])+'</h2><strong>'+span+'</strong>')
        rows.append('<p>'+escape(' · '.join([s['date'],s['source'],s['permissionRecord']]))+'</p>')
        if c.get('levelEvidence'):rows.append('<p>楼层依据　'+escape(c['levelEvidence'])+'</p>')
        if not s['frames']:rows.append('<p>未保留画面，请检查区间、清晰度和重复记录。</p>')
        for index in s['frames']:
            frame=result['selected'][index];name=frame['file']
            time='静态图' if frame['ptsSeconds'] is None else moment(frame['ptsSeconds'])
            rows.append(f'<figure><a href="{name}"><img loading="lazy" src="{name}" alt="{time}"></a><figcaption>{time}</figcaption></figure>')
        rows.append('<ul>'+''.join('<li>'+label+'　'+escape(str(c.get(key) or '未核实'))+'</li>' for key,label in zip(fields,labels))+'</ul></section>')
    (folder/'segments.html').write_text('\n'.join(rows)+'</html>',encoding='utf8')

def frames(file):
    if file.suffix.lower() in ['.jpg','.jpeg','.png','.webp']:
        a=cv.imdecode(np.fromfile(str(file),np.uint8),cv.IMREAD_COLOR)
        if a is None:raise ValueError('Unreadable image')
        yield None,a
        return
    if file.suffix.lower() not in ['.mp4','.mov','.mkv','.webm']:raise ValueError('Local image or video required')
    with av.open(str(file),options={'protocol_whitelist':'file'}) as video:
        stream=video.streams.video[0]
        for frame in video.decode(stream):
            if frame.pts is None:continue
            t=float((frame.pts-(stream.start_time or 0))*stream.time_base)
            yield t,frame.to_ndarray(format='bgr24')

def extract(manifest):
    m=json.loads(manifest.read_text('utf-8-sig'))
    campus=m['campus']
    if campus not in schools:raise ValueError('Unknown campus')
    register=json.loads((OUT/campus/'media.json').read_text('utf8'))
    keys={b['id'] for b in register['buildings']}
    folder=ROOT/'Logs/Interiors/Evidence'/campus/manifest.stem
    folder.mkdir(parents=True,exist_ok=True)
    log=[];segments=[];rejected=Counter();cache={}
    for entry in m['media']:
        if not (entry.get('allowExtraction') is True and entry.get('allowReference') is True and
                all(isinstance(entry.get(k),str) and entry[k].strip() for k in ['permissionRecord','source','date'])):
            rejected['rights']+=1;continue
        if entry.get('campusId')!=register['id'] or entry.get('building') not in keys:
            rejected['location']+=1;continue
        clips=[]
        for c in entry.get('reviewed',[]):
            if not all(c.get(flag) is True for flag in ('visible','campusConfirmed','publicOnly','privacyClear')) or not c.get('view'):
                rejected['review']+=1;continue
            if campus.startswith('GDPolice') and c.get('scope')!='authorized-public-exhibition':
                rejected['scope']+=1;continue
            if c.get('floorLabel') and not str(c.get('levelEvidence') or '').strip():
                rejected['unconfirmed_floor']+=1;continue
            if not c.get('still'):
                if not all(type(c.get(k)) in (int,float) and math.isfinite(c[k]) for k in ('start','end')) or not 0<=c['start']<c['end']:
                    rejected['interval']+=1;continue
                if any(not p.get('still') and p['start']<c['end'] and c['start']<p['end'] for p in clips):
                    raise ValueError('Split overlapping review intervals before extracting')
            clips.append(c)
        if not clips:continue
        name=Path(entry['localFile'])
        if name.is_absolute() or '..' in name.parts:raise ValueError('Use relative local paths')
        file=(manifest.parent/name).resolve(strict=True)
        if not file.is_relative_to(manifest.parent.resolve()):raise ValueError('File outside intake')
        digest=hashlib.sha256(file.read_bytes()).hexdigest() if file.stat().st_size<16_000_000 else None
        if digest is None:
            with file.open('rb') as f:digest=hashlib.file_digest(f,'sha256').hexdigest()
        still=file.suffix.lower() in ['.jpg','.jpeg','.png','.webp']
        if any(bool(c.get('still'))!=still for c in clips) or (still and len(clips)!=1):
            raise ValueError('Use one still review per photo or time intervals for a video')
        metadata={k:entry[k] for k in ['source','date','permissionRecord','campusId','building']}
        by_clip={}
        for c in clips:
            by_clip[id(c)]=len(segments)
            segments.append(dict(**metadata,sha256=digest,clip=c,frames=[]))
        last={}
        for t,img in frames(file):
            clip=next((c for c in clips if (t is None and c.get('still') is True) or
                (t is not None and not c.get('still') and 0<=c['start']<=t<c['end'])),None)
            if not clip:continue
            idx=by_clip[id(clip)]
            if t is not None and t-last.get(idx,-1)<.50:continue
            if t is not None:last[idx]=t
            gray=cv.cvtColor(img,cv.COLOR_BGR2GRAY)
            score=cv.Laplacian(gray,cv.CV_64F).var()
            if score<64 or min(gray.shape)<300:rejected['blur_or_small']+=1;continue
            thumb=cv.resize(gray,(48,32),interpolation=cv.INTER_AREA)
            key=(entry['building'],clip.get('floorLabel'),clip['view'])
            if any(cv.absdiff(thumb,p).mean()<7 for p in cache.get(key,[])):
                rejected['near_duplicate']+=1;continue
            cache.setdefault(key,[]).append(thumb)
            label=digest[:16]+'_'+str(idx)+'_'+('still' if t is None else str(round(t*1000)))+'.png'
            cv.imencode('.png',img)[1].tofile(str(folder/label))
            segments[idx]['frames'].append(len(log))
            log.append(dict(file=label,sha256=digest,ptsSeconds=t,view=clip['view'],focus=round(score,2),
                segment=idx,observations={key:clip.get(key) or '未核实' for key in fields},**metadata))
    result=dict(campus=campus,selected=log,segments=segments,rejected=dict(rejected))
    report(folder,result)
    (folder/'sequence.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf8')
    print(campus,len(log),dict(rejected))
    return result

def selftest():
    folder=ROOT/'Logs/Interiors/Fixture';folder.mkdir(parents=True,exist_ok=True)
    path=folder/'focus.mp4'
    with av.open(str(path),'w') as movie:
        channel=movie.add_stream('mpeg4',rate=8);channel.codec_context.width=640;channel.codec_context.height=400;channel.codec_context.pix_fmt='yuv420p'
        for i in range(24):
            image=np.zeros((400,640,3),np.uint8)
            if i<16:
                image[:,::9]=255
                if i>=8:image[:200]=0
            frame=av.VideoFrame.from_ndarray(image,format='bgr24')
            for packet in channel.encode(frame):movie.mux(packet)
        for packet in channel.encode():movie.mux(packet)
    clip=dict(start=0,end=3,view='Synthetic test only',visible=True,campusConfirmed=True,publicOnly=True,privacyClear=True)
    entry=dict(allowExtraction=True,allowReference=True,permissionRecord='synthetic',date='test only',source='Generated lines, NOT evidence',campusId='ZhongkaiBaiyunCampus',building='BY_BLDG_LIBRARY',reviewed=[clip,dict(clip,visible=False)],localFile=path.name)
    m=folder/'test.json';m.write_text(json.dumps(dict(campus=schools[0],media=[entry,dict(entry,campusId='wrong'),dict(entry,allowExtraction=False)])))
    r=extract(m)
    assert [p['ptsSeconds'] for p in r['selected']]==[0,1] and len(r['rejected'])==5
    assert r['segments'][0]['frames']==[0,1]
    a=dict(clip,end=.25,floorLabel='TEST A',levelEvidence='synthetic')
    b=dict(a,start=.25,end=.5,floorLabel='TEST B')
    m=folder/'segments.json'
    clips=[a,b,dict(clip,start=None),dict(a,levelEvidence='')]
    m.write_text(json.dumps(dict(campus=schools[0],media=[dict(entry,reviewed=clips)])))
    r=extract(m)
    assert [s['frames'] for s in r['segments']]==[[0],[1]]
    assert r['selected'][1]['ptsSeconds']==.25 and r['rejected']=={'interval':1,'unconfirmed_floor':1}
    assert '00:00:00.250' in (ROOT/'Logs/Interiors/Evidence'/schools[0]/'segments/segments.html').read_text('utf8')
    for school in schools:
        m=ROOT/'docs/V23/Intake'/(school+'.json')
        if m.is_file():
            sample=json.loads(m.read_text('utf8'))
            assert sample['campus']==school and not sample['media'][0]['allowExtraction']
if __name__=='__main__':
    if sys.argv[1]=='--test':selftest()
    elif sys.argv[1]=='--templates':templates()
    else:extract(Path(sys.argv[1]))
