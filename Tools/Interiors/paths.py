"""Find short, obstacle-free paths from a game entrance to an existing in-game road."""
from layout import *
from collections import deque

def connectors(data,sites):
    scale=2
    border=v(data['boundary']['points'])
    origin=border.min(axis=0)-8
    def px(poly):return np.rint((v(poly)-origin)*scale).astype(np.int32)
    def world(pixel):return v(pixel)/scale+origin
    mask=np.zeros(tuple((px(border).max(axis=0)+16)[::-1]),np.uint8)
    cv.fillPoly(mask,[px(border)],255)
    for b in data['buildings']:cv.fillPoly(mask,[px(b['footprint'])],0)
    for a in data['areas']:
        if a['type']=='water':cv.fillPoly(mask,[px(a['polygon'])],0)
    roads=np.zeros_like(mask)
    for r in data['roads']:cv.polylines(roads,[px(r['points'])],False,255,max(1,round(r['width']*scale*.76)))
    def local(s,x,z):
        a=math.radians(s['yaw'])
        return v([s['x']+x*math.cos(a)+z*math.sin(a),s['z']-x*math.sin(a)+z*math.cos(a)])
    for s in sites:
        if s['edge']<0:
            h=s['width']/2
            cv.fillPoly(mask,[px([local(s,x,z) for x,z in [(-h,0),(h,0),(h,s['depth']),(-h,s['depth'])]])],0)
    valid=cv.distanceTransform(mask,cv.DIST_L2,5)>scale*1.25
    for s in sites:
        start=tuple(map(int,px(local(s,0,-5))))
        parent={start:None};queue=deque([start]);path=[]
        while queue:
            x,y=queue.popleft()
            if roads[y,x]:
                p=(x,y)
                while p:
                    path.append(p);p=parent[p]
                break
            for p in [(x-1,y),(x+1,y),(x,y+1),(x,y-1),(x-1,y-1),(x+1,y+1),(x-1,y+1),(x+1,y-1)]:
                if p not in parent and valid[p[1],p[0]]:
                    parent[p]=(x,y);queue.append(p)
        if not path:raise ValueError('No public road connection for '+s['id'])
        simple=[path[0]]
        for i in range(2,len(path)):
            a=simple[-1];b=path[i]
            test=np.rint(np.linspace(a,b,max(abs(a[0]-b[0]),abs(a[1]-b[1]))*2+3)).astype(int)
            if not valid[test[:,1],test[:,0]].all():simple.append(path[i-1])
        if simple[-1]!=start:simple.append(start)
        points=[world(p) for p in simple]+[local(s,0,-3.75)]
        s['approach']=[dict(x=round(float(p[0]),3),z=round(float(p[1]),3)) for p in points]
        print(s['id'],len(simple),round(sum(np.linalg.norm(a-b) for a,b in zip(points,points[1:])),2))
if __name__=='__main__':
    for key,data in maps():
        file=plan/(data['campusId']+'.json')
        obj=json.loads(file.read_text('utf8'))
        connectors(data,obj['sites'])
        file.write_text(json.dumps(obj,ensure_ascii=False,separators=(',',':')),encoding='utf8')
