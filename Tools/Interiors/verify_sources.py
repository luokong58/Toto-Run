"""Blender 4.5 LTS. Compare each editable bay with a fresh FBX import."""
from pathlib import Path
import bpy,sys,json
import numpy as np
sys.path.insert(0,str(Path(__file__).parent))
from references import ROOT,ids,schools
art=ROOT/'Assets/_Toto/Art/Interiors'
report=['Blender '+bpy.app.version_string,'Object counts, vertex counts, polygons, finite coordinates and UV channels']
def inspect(o):
    m=o.data
    assert m.vertices and m.polygons and m.uv_layers,o.name
    xyz=np.empty(len(m.vertices)*3,dtype=np.float32)
    m.vertices.foreach_get('co',xyz)
    assert np.isfinite(xyz).all() and np.abs(xyz).max()<110,o.name
    return (len(m.vertices),len(m.polygons),len(m.uv_layers))
count=0
for key,campus in list(zip(schools,ids))+[('PublicFurniture',None)]:
    file=ROOT/'ArtSource/Interiors'/(key+'.blend')
    bpy.ops.wm.open_mainfile(filepath=str(file),load_ui=False)
    meshes={o.name:inspect(o) for o in bpy.context.scene.objects if o.type=='MESH'}
    idsHere=[s['id'] for s in json.loads((ROOT/'Assets/_Toto/Resources/Interiors'/(campus+'.json')).read_text('utf8'))['sites']] if campus else [key]
    for bid in idsHere:
        expected=sorted(v for name,v in meshes.items() if not campus or name.startswith(bid+'_'))
        assert expected and (not campus or all(v[2]>=2 for v in expected)),bid
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=str(art/(bid+'.fbx')),use_anim=False)
        got=sorted(inspect(o) for o in bpy.context.scene.objects if o.type=='MESH')
        assert expected==got,(bid,expected,got)
        count+=1
        report.append('PASS %s / %s meshes=%d vertices=%d polygons=%d'%(key,bid,len(got),sum(g[0] for g in got),sum(g[1] for g in got)))
    print('VERIFIED',key,len(idsHere),flush=True)
report.append('PASS %d FBX / %d blend'%(count,len(schools)+1))
(ROOT/'docs/V23/QA/geometry.txt').write_text('\n'.join(report)+'\n',encoding='utf8')
