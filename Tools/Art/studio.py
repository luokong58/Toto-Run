"""Toto Run • shared Blender 4.5 loft, sweeps, UV and export utilities. Units in metres."""
import bpy, bmesh, math, json, random
from pathlib import Path
from math import sin, cos, pi, sqrt, radians
from mathutils import Vector as V, Matrix
ROOT=Path(__file__).resolve().parents[2]
SRC=ROOT/'ArtSource'
OUT=ROOT/'Assets/_Toto/Art'
SRC.mkdir(exist_ok=True)
OUT.mkdir(exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
scene=bpy.context.scene
scene.render.fps=30
colors=dict(Skin='ffc396',Ear='e98462',Hair='231f29',Frames='161a28',Shirt='ed3925',Star='ffcf27',
 Shorts='216348',Shoes='157054',Cloud='fff9de',Iris='502833',Mouth='682334',Tongue='ff7770',
 Trim='ac2421',Mint='66e1ae',Rubber='203145',Chrome='a7cbd3',Blue='1777bc',Orange='ff631d',
 Cherry='d5223e',Leaf='439445',Gold='e99016',Sea='15c9d9',Ice='93faff',Berry='8a57ce',
 Wood='bc7448',Bark='724537',Palm='236449',Fern='2b925d',Lime='79c954',Sun='b3dc57',
 Bloom='f47291',Petal='ffb496',Brick='bc6350',Clay='da8051',Wall='ffeecb',Stone='ddd0b4',
 Glass='35657c',Sky='61a8b5',Pool='1c888d',Steel='42586c',Slate='647484',Concrete='b8b5ac',
 Rust='984338',Pearl='fff9ee',Pine='18463e',Bronze='684634',Olive='518e32',Blush='ffa183',
 CourtGreen='16825b',MapleFloor='dfa968',LineWhite='ffffff',LEDLight='fffbe8',
 ScoreboardDark='121923',BullHide='7b3626',BullHideDark='4c2018',HornIvory='f2e3be',
 AmberEye='ffae1a',BronzeArmor='8f6332',CrimsonVelvet='a81728',BrightGold='ffd344',
 DarkStone='595e66',JadeStone='3b7d6b',FlameCore='ff6d1f',MistPeak='6d8da3')
def rgb(h):
    return tuple(int(h[i:i+2],16)/255 for i in (0,2,4))
def linear(n):
    return n/12.92 if n<=.04045 else ((n+.055)/1.055)**2.4
metal={'Gold':.48,'Star':.32,'Chrome':.74,'Steel':.34,'Bronze':.56,'Frames':.16,'Glass':.22,'Sky':.18,
 'ScoreboardDark':.35,'BronzeArmor':.68,'BrightGold':.62}
gloss={'Gold':.63,'Star':.58,'Frames':.6,'Chrome':.68,'Shoes':.41,'Hair':.38,'Glass':.75,'Sky':.68,'Cherry':.59,'Iris':.65,
 'CourtGreen':.30,'MapleFloor':.55,'LineWhite':.35,'LEDLight':.82,'ScoreboardDark':.48,'BullHide':.22,'BullHideDark':.26,
 'HornIvory':.46,'AmberEye':.88,'BronzeArmor':.64,'CrimsonVelvet':.28,'BrightGold':.76,'DarkStone':.20,'JadeStone':.52,
 'FlameCore':.78,'MistPeak':.18}
(OUT/'Swatches.json').write_text(json.dumps({'entries':[dict(name=k,hex=h,metal=metal.get(k,0),gloss=gloss.get(k,.24)) for k,h in colors.items()]},indent=1))
mats={}
def material(k):
    if k not in mats:
        m=bpy.data.materials.new(k)
        m.diffuse_color=(*(linear(x) for x in rgb(colors[k])),1)
        m.use_nodes=True
        p=m.node_tree.nodes.get('Principled BSDF')
        p.inputs['Base Color'].default_value=m.diffuse_color
        p.inputs['Metallic'].default_value=metal.get(k,0)
        p.inputs['Roughness'].default_value=1-gloss.get(k,.24)
        mats[k]=m
    return mats[k]
def rot(a):return Matrix.Rotation(a,3,'Z')
def power(v,p):return math.copysign(abs(v)**p,v)
def mix(a,b,t):return a+(b-a)*t
class Mesh:
    def __init__(self):
        self.v=[];self.f=[];self.mi=[];self.smooth=[];self.uv=[];self.w=[]
        self.bone=None;self.origin=V();self.r=rot(0)
    def at(self,xyz=(0,0,0),angle=0):
        self.origin=V(xyz);self.r=rot(angle)
    def vert(self,p,u=.5,v=.5):
        self.v.append(self.origin+self.r@V(p));self.uv.append((u,v))
        self.w.append(self.bone(V(p)) if callable(self.bone) else self.bone)
        return len(self.v)-1
    def face(self,f,k,smooth=False):
        self.f.append(f); self.mi.append(k); self.smooth.append(smooth)
    def skin(self,k,rows,sm=True,cap=True,loop=False):
        n=len(rows[0])
        for i in range(len(rows) if loop else len(rows)-1):
            a=rows[i];b=rows[(i+1)%len(rows)]
            for j in range(n):
                t=(j+1)%n
                self.face([a[j],a[t],b[t],b[j]],k,sm)
        if cap and not loop:
            self.face(rows[0][::-1],k);self.face(rows[-1],k)
    def loft(self,k,rings,n=24,p=1,sm=True,warp=None):
        # z, x radius, y radius, optional x/y centre offsets
        rows=[]
        for i,ring in enumerate(rings):
            z,x,y,cx,cy=(*ring,0,0)[:5]; row=[]
            for j in range(n):
                a=j*2*pi/n
                pos=V((cx+x*power(cos(a),p),cy+y*power(sin(a),p),z))
                row.append(self.vert(warp(pos,a,i) if warp else pos,j/n,i/(len(rings)-1)))
            rows.append(row)
        self.skin(k,rows,sm)
    def bulb(self,k,c,r,n=12,l=8,p=1,warp=None):
        x,y,z=c;rx,ry,rz=r
        def rings():
            for i in range(l+1):
                a=(i/l-.5)*(pi-.055)
                yield z+rz*power(sin(a),p),rx*power(cos(a),p),ry*power(cos(a),p),x,y
        self.loft(k,list(rings()),n,p,True,warp)
    def pipe(self,k,points,r,n=8,loop=False):
        pts=list(map(V,points));rows=[];normal=None
        for i,q in enumerate(pts):
            a=pts[i-1] if i or loop else q
            b=pts[(i+1)%len(pts)] if loop or i<len(pts)-1 else q
            t=(b-a).normalized()
            if normal is None:normal=t.orthogonal().normalized()
            side=t.cross(normal).normalized()
            normal=side.cross(t).normalized()
            radius=r[i] if isinstance(r,(list,tuple)) else r
            rows.append([self.vert(q+radius*(normal*cos(j*2*pi/n)+side*sin(j*2*pi/n)),j/n,i/(len(pts)-1)) for j in range(n)])
        self.skin(k,rows,True,True,loop)
    def box(self,k,c,size,bevel=0,angle=0):
        x,y,z=[v/2 for v in size]; b=min(x*.88,y*.88,z*.88,bevel)
        turn=rot(angle)
        if not b:
            rows=[[self.vert(V(c)+turn@V((a*x,d*y,h)),(a+1)/2,(d+1)/2) for a,d in ((1,1),(-1,1),(-1,-1),(1,-1))] for h in (-z,z)]
        else:
            rows=[]
            for h,r in ((-z,b*.25),(-z+b,b),(z-b,b),(z,b*.25)):
                row=[]
                for j in range(4):
                    for t in range(3):
                        a=(j+t*.5)*pi/2
                        v=V(((-1 if j in (1,2) else 1)*(x-b)+r*cos(a),(-1 if j>1 else 1)*(y-b)+r*sin(a),h))
                        row.append(self.vert(V(c)+turn@v,j/4,h/(2*z)+.5))
                rows.append(row)
        self.skin(k,rows,bool(b))
    def seal(self,k,points,y,depth,bevel=.08,offset=(0,0)):
        # Front-facing bevelled relief in XZ.
        rows=[]
        for d,s in ((-.5,1-bevel),(-.26,1),(.26,1),(.5,1-bevel)):
            rows.append([self.vert((x*s+offset[0],y+d*depth,z*s+offset[1])) for x,z in points])
        self.skin(k,rows,False)
    def star(self,c,r,depth,k='Star'):
        x,y,z=c
        self.seal(k,[(sin(i*pi/5)*r*(.5 if i%2 else 1),cos(i*pi/5)*r*(.5 if i%2 else 1)) for i in range(10)],y,depth,.105,(x,z))
    def finish(self,name,atlas=True):
        m=bpy.data.meshes.new(name)
        m.from_pydata(self.v,[],self.f);m.update()
        ob=bpy.data.objects.new(name,m);scene.collection.objects.link(ob)
        keys=list(dict.fromkeys(self.mi))
        for k in keys:m.materials.append(material(k))
        for f,k,s in zip(m.polygons,self.mi,self.smooth):
            f.material_index=keys.index(k);f.use_smooth=s
        bm=bmesh.new();bm.from_mesh(m)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bm.to_mesh(m);bm.free()
        uv=m.uv_layers.new(name='Surface')
        slots=[list(colors).index(k) for k in keys]
        for f in m.polygons:
            idx=slots[f.material_index]
            for li in f.loop_indices:
                u,v=self.uv[m.loops[li].vertex_index]
                uv.data[li].uv=((idx%8+.18+.64*u)/8,(idx//8+.18+.64*v)/8) if atlas else (u,v)
        groups={}
        for i,w in enumerate(self.w):
            if not w:continue
            for k,value in (w if isinstance(w,dict) else {w:1}).items():
                if not value:continue
                if k not in groups:groups[k]=ob.vertex_groups.new(name=k)
                groups[k].add([i],value,'REPLACE')
        return ob
def save(name):
    bpy.ops.wm.save_as_mainfile(filepath=str(SRC/(name+'.blend')),compress=True)
def export(name,objects,animated=False,atlas=True):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:
        o.select_set(True)
        if atlas and o.type=='MESH':
            o.data.materials.clear();o.data.materials.append(material('Pearl'))
    bpy.context.view_layer.objects.active=objects[0]
    fbx_out=OUT/(name+'.fbx')
    fbx_out.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=str(fbx_out),use_selection=True,axis_forward='-Z',axis_up='Y',
        apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=not animated,add_leaf_bones=False,
        bake_anim=animated,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=0,bake_anim_force_startend_keying=True, use_mesh_modifiers=False)
