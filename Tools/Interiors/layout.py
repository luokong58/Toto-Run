"""Fit game-only public bays to the existing georeferenced envelope, without modifying the campus."""
from references import *
import sys, math
import cv2 as cv, numpy as np
from math import hypot
plan=ROOT/'Assets/_Toto/Resources/Interiors'
plan.mkdir(exist_ok=True,parents=True)
programs=[
{'BY_BLDG_LIBRARY':'library','BY_BLDG_TEACHING_D':'school','BY_BLDG_CANTEEN_NEW':'dining','BY_BLDG_GYM':'gym','BY_BLDG_HEHONGSHEN_A':'gallery','BY_BLDG_DORM_13':'lounge','BY_BLDG_CANTEEN_OLD':'dining','BY_BLDG_LIU_HALL':'school','BY_BLDG_STUDENT_CENTER':'club'},
{'HZ_BUILDING_LIBRARY':'library','HZ_BUILDING_TEACHING_01':'school','HZ_BUILDING_GYM':'gym','HZ_BUILDING_YINGDONG':'gallery','HZ_BUILDING_CANTEEN_N':'dining','HZ_BUILDING_DORM_07':'lounge','HZ_BUILDING_DORM_08':'lounge','HZ_BUILDING_ART_COLLEGE':'school','HZ_BUILDING_MEMORIAL_HALL':'club','HZ_BUILDING_SCIENCE':'gallery'},
{'JD1_BUILDING_HONGDAO':'school','JD1_BUILDING_HONGWEN':'school','JD1_MATCH_PAVILION':'gym','JD1_BUILDING_SIYUAN':'dining','JD1_BUILDING_KEJI':'gallery','JD1_BUILDING_DORM_ABC':'lounge'},
{'JH_OPEN_HOUSE':'club','JH_MATCH_PAVILION':'gym'},
{'BJ_OPEN_HOUSE':'club','BJ_MATCH_PAVILION':'gym'},
{'ZL_BUILDING_TBD_01':'school','ZL_BUILDING_TBD_02':'club','ZL_MATCH_PAVILION':'gym'},
{'PNCS_BUILDING_TBD_01':'school','PNCS_BUILDING_TBD_02':'school','PNCS_BUILDING_TBD_03':'gym','PNCS_BUILDING_TBD_04':'lounge','PNCS_BUILDING_TBD_05':'lounge','PNCS_BUILDING_TBD_06':'lounge'}]
programs[0].update(BY_BLDG_AUDITORIUM='theatre',BY_BLDG_HEHONGSHEN_B='gallery',BY_BLDG_ADMIN='club')
for i in range(7,23):programs[0][f'BY_BLDG_DORM_{i:02d}']='lounge'
programs[1].update(HZ_BUILDING_ADMIN='club',HZ_BUILDING_BLDG_32='club',HZ_BUILDING_SIHEYUAN='club')
programs[2]['JD1_BUILDING_AUDITORIUM']='theatre'
labels={'library':'图书馆','school':'教学空间','gallery':'科学展廊','lounge':'公寓公共厅','club':'校园文化馆','gym':'羽球运动馆','dining':'食堂'}
# Themed public game rooms on anonymous outlines. Labels never assign a real course to a building.
editions={}
for ix,(n,title) in enumerate(zip((26,28,30,33,35,36),('禾苗','柑橘','星河','飞鸟','青竹','春雨'))):
    key='BY_BLDG_TBD_%02d'%n
    programs[0][key]='school'
    editions[key]=(title+'学堂',ix)
for n,title in zip((1,2,11,12,16,18),('茶香','绿茵','银杏','榕荫','相思','木棉')):
    key='BY_BLDG_TBD_%02d'%n
    programs[0][key]='lounge'
    editions[key]=(title+'公寓会客厅',n%3)
programs[1].update(HZ_BUILDING_TEACHING_02='school',HZ_BUILDING_CERAMICS='promenade',HZ_BUILDING_GUESTHOUSE='promenade')
for n,title in enumerate(('潮音学堂','榕江学堂','榕香食集','拾光公寓厅','晴川公寓厅','棉树公寓厅','春晓公寓厅'),2):
    key='JD1_BUILDING_TBD_%02d'%n
    programs[2][key]='school' if n<=3 else 'dining' if n==4 else 'lounge'
    editions[key]=(title,n%3)
programs[5]['ZL_BUILDING_TBD_03']='school'
editions['ZL_BUILDING_TBD_03']=('南庭学堂',3)
programs[5]['ZL_BUILDING_TBD_04']='foodhall'
editions['ZL_BUILDING_TBD_04']=('榕荫餐厅',2)
labels.update(foodhall='餐厅')
def v(pts):return np.array(pts,dtype=np.float32)
def signed(poly,p):return cv.pointPolygonTest(poly,(float(p[0]),float(p[1])),True)
def dist(p,line):
    a=line[:-1];u=line[1:]-a
    t=np.clip(((p-a)*u).sum(axis=1)/np.maximum(.0001,(u*u).sum(axis=1)),0,1)
    d=p-a-u*t[:,None]
    return math.sqrt((d*d).sum(axis=1).min())
def place(data,stage):
    border=v(data['boundary']['points'])
    footprints={b['id']:v(b['footprint']) for b in data['buildings']}
    roads=[v(r['points']) for r in data['roads'] if len(r['points'])>1]
    path=next(p for p in (ROOT/'Assets/_Toto/Resources/Maps').rglob('*route.json') if json.loads(p.read_text(encoding='utf8'))['routeId'].startswith(data['campusId']) or (stage==1 and 'Haizhu' in str(p)) or p.parent.name=={'JiedongNo1HighSchool':'JiedongNo1','PuningChaosShiHighSchool':'PuningChaosShi','JieyangZhenliMiddleSchool':'JieyangZhenli','GuangdongPoliceCollege_Jiahe':'Jiahe','GuangdongPoliceCollege_Binjiang':'Binjiang'}.get(data['campusId']))
    route=v(json.loads(path.read_text(encoding='utf8'))['points'])
    wet=[v(a['polygon']) for a in data['areas'] if a['type']=='water']
    obstacles=list(footprints.values())+wet
    sites=[]
    def free(p,margin,omit=None):
        return signed(border,p)>margin and all(f is omit or signed(f,p)<-margin for f in obstacles)
    for ix,(key,kind) in enumerate(programs[stage].items()):
        b=next((b for b in data['buildings'] if b['id']==key),None)
        best=None;high=-1e6
        if b:
            poly=footprints[key]
            sizes=[(28,25),(22,22),(17,20),(16,22),(15,20),(14,19)] if kind=='gym' else [(32,24),(28,20),(23,18),(19,15),(17,13),(16,12),(26,11.55),(22,10.15),(17,10.1),(22,9.39),(17,9.4),(19,8.8),(16,8.73)]
            if kind=='foodhall':sizes=[(12,18)]
            if key=='PNCS_BUILDING_TBD_03':sizes=[(46,29)]
            if kind=='promenade':sizes=[(7,21),(6.5,19),(6,17),(6.35,13),(6,12),(5.8,10.7)]
            if key=='HZ_BUILDING_TEACHING_02':sizes=[(13,24),(12.6,21),(12,19)]
            for i,(a,end) in enumerate(zip(poly,np.roll(poly,-1,axis=0))):
                length=np.linalg.norm(end-a)
                if length<(3.35 if kind=='theatre' else 5):continue
                tangent=(end-a)/length
                inward=v([-tangent[1],tangent[0]])
                if signed(poly,(a+end)/2+inward*.3)<0:inward*=-1
                for t in ([.5,.535,.565,.59,.215,.195,.185,.81,.79] if kind=="promenade" else [.5,.35,.65,.21,.79]):
                    # Keep these two courtyards on the road-facing edge. The shorter Euclidean
                    # candidates terminate between disconnected building footprints.
                    if key in ("BY_BLDG_TBD_11","BY_BLDG_TBD_18") and (i!=18 or t!=.79):continue
                    if length*min(t,1-t)<(1.68 if kind=='theatre' else 2.2):continue
                    p=a+(end-a)*t
                    if not all(free(p-inward*x,min(x*.65,2.3)) for x in (1.2,3.1,6.2)):continue
                    if kind=='theatre':
                        w,d=(16,21) if stage==0 else (22,31)
                        if not all(signed(poly,p+tangent*u+inward*s)>.08 for s in (4.33,d-.09) for u in (-w/2,w/2)):continue
                        score=-min(dist(p-inward*5,r) for r in roads)
                        if score>high:best=(p,inward,w,d,i);high=score
                        continue
                    for w,d in sizes:
                        if not all(signed(poly,p+tangent*u+inward*s)>.08 for s in [.32,2.0,d*.48,d-.1] for u in [-w/2,-w*.25,0,w*.25,w/2]):continue
                        road=min(dist(p-inward*5,r) for r in roads)
                        score=w+d-0.32*road-.08*dist(p,route)-abs(.5-t)*5
                        if score>high:best=(p,inward,w,d,i);high=score
                        break
        else:
            # Explicitly fictional pavilions on clear ground. No real police building is entered.
            for a,end in zip(route,np.roll(route,-1,axis=0)):
                if np.linalg.norm(end-a)<.1:continue
                x=(end-a)/np.linalg.norm(end-a)
                for side in [1,-1]:
                    n=v([x[1],-x[0]])*side
                    for t in np.arange(.1,1,.08):
                        for setback in [8,12,18,24,28,36]:
                            p=a+t*(end-a)+n*setback
                            if not free(p-n*3,2.5):continue
                            for w,d in ([(21,23),(17,20)] if kind=='gym' else [(23,18),(17,13)]):
                                if not all(free(p+n*y+x*u,1) and dist(p+n*y+x*u,route)>5.5 for y in [0,d*.25,d*.5,d*.75,d] for u in [-w/2,-w/4,0,w/4,w/2]):continue
                                score=w+d-setback-abs(t-.5)*4-ix*.01
                                if score>high:best=(p,n,w,d,-1);high=score
                                break
        if not best:
            print('NO FIT',key);continue
        p,n,w,d,edge=best
        if b is None:
            x=v([n[1],-n[0]])
            obstacles.append(v([p+x*u+n*s for u,s in [(-w/2,0),(w/2,0),(w/2,d),(-w/2,d)]]))
        name=b['name'].split('（')[0] if b and 'TBD' not in key else labels[kind]+' · 创作'
        if kind=='gym':name='羽球运动馆 · 创作'
        if 'TBD' in key and kind!='gym':
            name=(b['name'].split('（')[0] if stage==6 else labels[kind])+' · 创作'
        if 'ADMIN' in key:name='开放日迎宾厅 · 创作'
        if key=='HZ_BUILDING_BLDG_32':name='32幢 · 文化展厅'
        if key=='HZ_BUILDING_MEMORIAL_HALL':name='廖仲恺何香凝纪念馆'
        if key in editions:name=editions[key][0]+' · 创作'
        if key=='HZ_BUILDING_CERAMICS':name='陶艺展廊 · 创作'
        if key=='HZ_BUILDING_GUESTHOUSE':name='迎宾茶廊 · 创作'
        if key=='HZ_BUILDING_TEACHING_02':name='教学楼 2 · 规划示意'
        if key=='PNCS_BUILDING_TBD_03':name='羽球馆 · 餐厅与礼堂'
        floors=1 if kind in ['gym','theatre','promenade','foodhall'] else 2
        entry=dict(campus=data['campusId'],id=key,kind=kind,title=name,school=stage,variant=ix,edge=edge,
            x=round(float(p[0]),4),z=round(float(p[1]),4),yaw=round(math.degrees(math.atan2(*n)),4),width=w,depth=d,floors=floors,fictional=True)
        if key in editions:entry["theme"]=editions[key][1]
        sites.append(entry)
        print(key,w,d,entry['x'],entry['z'],edge)
    return sites
if __name__=='__main__':
    for stage,(key,data) in enumerate(maps()):
        if stage>=int(sys.argv[1]):break
        if len(sys.argv)>2 and stage<int(sys.argv[2]):continue
        sites=place(data,stage)
        (plan/(data['campusId']+'.json')).write_text(json.dumps(dict(sites=sites),ensure_ascii=False,indent=2),encoding='utf8')
