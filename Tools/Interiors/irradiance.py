"""Bake scalar contact occlusion under furniture and a local luminaire field, in paired floor channels."""
from layout import *
from paths import connectors
def bake(s):
    size=512
    u=(np.arange(size,dtype=np.float32)+.5)/size
    x,z=np.meshgrid((u-.5)*s['width'],(1-u)*s['depth'])
    maps=[]
    for i in range(2):
        y=i*4.05
        mask=np.zeros_like(x)
        illuminance=np.zeros_like(x)
        for p in s['boxes']:
            if abs(p['y']-p['h']*.5-y)>.18 or p['pitch'] or p['z']<0 or p['y']+p['h']*.5-y<=.12:continue
            ax,az=p['x'],p['z']
            w,d=p['w'],p['d']
            a=int(size*(.5+(ax-w*.47)/s['width']))
            b=int(size*(1-(az+d*.47)/s['depth']))
            c=int(size*(.5+(ax+w*.47)/s['width']))
            e=int(size*(1-(az-d*.47)/s['depth']))
            cv.rectangle(mask,(a,b),(c,e),1,-1)
        radius=size/s['width']
        def blur(field,metres):
            return cv.GaussianBlur(field,(0,0),radius*metres,sigmaY=size*metres/s['depth'])
        penumbra=cv.warpAffine(mask,np.float32([[1,0,-.19*radius],[0,1,.24*size/s['depth']]]),(size,size))
        ao=blur(mask,.103)*.26+blur(mask,.39)*.26+blur(penumbra,.155)*.195
        for p in s['lights']:
            if not 0<p['y']-y<(8 if s['floors']==1 else 4.05):continue
            illuminance+=np.exp(-((x-p['x'])**2+(z-p['z'])**2)*.295)
        maps.append(np.clip(.63+.266*illuminance-ao,0,1))
    # RGB image, Unity imports as linear data.
    img=np.stack([np.zeros_like(x),maps[1],maps[0]],axis=2)
    cv.imwrite(str(ROOT/'Assets/_Toto/Art/Interiors'/(s['id']+'_AO.png')),np.uint8(img*255))
if __name__=='__main__':
    for key,data in maps():
        file=plan/(data['campusId']+'.json')
        obj=json.loads(file.read_text('utf8'))
        for site in obj['sites']:bake(site)
