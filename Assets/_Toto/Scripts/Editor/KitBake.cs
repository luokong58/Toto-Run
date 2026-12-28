using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Toto.Runtime;
using Toto.Sim;
using Object = UnityEngine.Object;

namespace Toto.Editor
{
    public static partial class ArtBake
    {
        static Material Surface(string name, Color color, float amount, float seam, bool pavement=false)
        {
            int size=name=="Asphalt"?1024:512;
            var mat=Lit(name,color,.19f);
            float Height(int x,int y)
            {
                x=(x+size)%size;y=(y+size)%size;
                float a=Mathf.PerlinNoise(x*.41f,y*.41f);
                float b=Mathf.PerlinNoise(x*.077f,y*.077f);
                int block=size/6;
                bool line=pavement&&(x%64<2 || (y+(x/64%2)*64)%128<2);
                return line?seam:.57f*a+.43f*b;
            }
            mat.mainTexture=Tile(name+"_Base",size,(x,y)=>{
                float v=.97f+(Height(x,y)-.5f)*amount;
                if(pavement && (x%64<2||(y+(x/64%2)*64)%128<2))v=.71f;
                if(name=="Asphalt" && y<3)v*=.76f;
                return new Color(v,v,v);
            });
            mat.SetTexture("_BumpMap",Tile(name+"_Normal",size,(x,y)=>{
                var n=new Vector3((Height(x-1,y)-Height(x+1,y))*.47f,(Height(x,y-1)-Height(x,y+1))*.47f,1).normalized;
                return new Color(.5f+.5f*n.x,.5f+.5f*n.y,.5f+.5f*n.z);
            },true,true));mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_OcclusionMap",Tile(name+"_AO",size/2,(x,y)=>Color.white*(.83f+.16f*Height(x*2,y*2)),true));
            mat.EnableKeyword("_OCCLUSIONMAP");EditorUtility.SetDirty(mat);
            return mat;
        }
        static void Kit()
        {
            Persist(new Material(Shader.Find("Toto/Day")){name="SkyDay"},Mat+"SkyDay.mat");
            Persist(new Material(Shader.Find("Toto/Pond")){name="Pond"},Mat+"Pond.mat");
            Surface("Asphalt",new Color(.376f,.437f,.50f),.29f,.25f);
            Surface("Pavers",new Color(.88f,.793f,.661f),.15f,-.32f,true);
            Surface("Grass",new Color(.482f,.727f,.317f),.46f,.25f);
            var opaque=AssetDatabase.LoadAssetAtPath<Material>(Mat+"Campus.mat");
            var glow=Persist(new Material(opaque){name="Prize"},Mat+"Prize.mat");
            glow.SetTexture("_EmissionMap",opaque.mainTexture);
            glow.SetColor("_EmissionColor",Color.white*.43f);glow.EnableKeyword("_EMISSION");
            var glass=Lit("ShieldShell",new Color(.17f,.74f,1,.22f),.62f);
            glass.SetFloat("_Surface",1);glass.SetFloat("_SrcBlend",5);glass.SetFloat("_DstBlend",10);
            glass.SetFloat("_ZWrite",0);glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.SetOverrideTag("RenderType","Transparent");glass.renderQueue=3000;
            glass.SetShaderPassEnabled("ShadowCaster",false);
            var meshes=new Dictionary<string,Mesh>();
            foreach(string path in new[]{
                Source+"CampusKit.fbx",
                Source+"Haizhu.fbx",
                Source+"Environment/JiedongNo1/JiedongNo1.fbx",
                Source+"Environment/GDPolice_Jiahe/GDPolice_Jiahe.fbx",
                Source+"Environment/GDPolice_Binjiang/GDPolice_Binjiang.fbx",
                Source+"Environment/JieyangZhenli/JieyangZhenli.fbx",
                Source+"Environment/PuningChaosShi/PuningChaosShi.fbx",
                Source+"Environment/ZhongkaiBaiyun/ZhongkaiBaiyun.fbx",
                Source+"Badminton/BadmintonArena.fbx",
                Source+"HongQuan/HongQuanArena.fbx",
                Source+"Pilot/TrainerAircraft.fbx",
                Source+"Careers/CareerGear.fbx"})
            {
                if(!File.Exists(path))continue;
                var importer=(ModelImporter)AssetImporter.GetAtPath(path);
                importer.importAnimation=false;importer.materialImportMode=ModelImporterMaterialImportMode.None;
                importer.SaveAndReimport();
                foreach(var m in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>())meshes[m.name]=m;
            }
            foreach(string key in meshes.Keys)
            {
                if(key.EndsWith("_L1")||key.EndsWith("_L2"))continue;
                bool multi=key.EndsWith("_L0");
                string name=multi?key.Substring(0,key.Length-3):key;
                var go=new GameObject(name);
                bool pickup=name.StartsWith("Pickup_"), obstacle=name.StartsWith("Obstacle_"),aura=name.StartsWith("Aura_");
                var lods=new List<LOD>();
                for(int i=0;i<3;i++)
                {
                    if(!multi&&i>0)break;
                    if(!meshes.TryGetValue(multi?name+"_L"+i:key,out var mesh))break;
                    var child=new GameObject("Detail"+i);
                    child.transform.SetParent(go.transform,false);
                    child.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var renderer=child.AddComponent<MeshRenderer>();
                    bool isGlass = name=="Aura_Bubble" || name=="Aircraft_CanopyGlass";
                    bool isGlow = pickup || aura || name=="Aircraft_SkyRing";
                    renderer.sharedMaterial=isGlass?glass:(isGlow?glow:opaque);
                    if(aura||pickup||isGlass||name=="Aircraft_SkyRing")renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    lods.Add(new LOD(i==0?.29f:i==1?.072f:.014f,new Renderer[]{renderer}));
                }
                if(!pickup&&!aura&&!obstacle&&!name.StartsWith("Badm_")&&!name.StartsWith("HQ_")&&!name.StartsWith("Aircraft_")&&!name.StartsWith("Gear_")&&!name.StartsWith("Prop_"))
                {
                    var group=go.AddComponent<LODGroup>();
                    bool isCampusAsset = name.StartsWith("HZ_") || name.StartsWith("JD1_") || name.StartsWith("GPJ_") || name.StartsWith("GPB_") || name.StartsWith("ZL_") || name.StartsWith("PNCS_") || name.StartsWith("BY_");
                    lods[lods.Count-1]=new LOD(isCampusAsset?.008f:.024f,lods.Last().renderers);
                    group.SetLODs(lods.ToArray());group.RecalculateBounds();
                }
                if(obstacle)
                {
                    if(!Enum.TryParse(name.Substring(9),out ObstacleKind kind))kind=ObstacleKind.Cart;
                    var spec=ObstacleCatalog.Get(kind);
                    var hit=go.AddComponent<BoxCollider>();hit.isTrigger=true;
                    hit.size=new Vector3(spec.HalfWidth*2,spec.Top-spec.Bottom,spec.Length);
                    hit.center=Vector3.up*(spec.Top+spec.Bottom)*.5f;
                }
                if(pickup){var hit=go.AddComponent<SphereCollider>();hit.radius=.36f;hit.isTrigger=true;}
                if(name.StartsWith("Campus_Tree"))
                {
                    go.layer=26;var trunk=go.AddComponent<CapsuleCollider>();
                    trunk.center=Vector3.up*1.56f;trunk.height=3.4f;trunk.radius=.29f;
                }
                if(obstacle||pickup)
                {
                    var path=Base+"Prefabs/"+(pickup?"Collectibles/":"Obstacles/")+name+".prefab";
                    PrefabUtility.SaveAsPrefabAsset(go,path);
                }
                PrefabUtility.SaveAsPrefabAsset(go,Art+name+".prefab");
                Object.DestroyImmediate(go);
            }
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            Debug.Log($"Imported {meshes.Count} static meshes. Gate bounds {meshes["HZ_GATE_SW"].bounds}.");
        }
        static partial void AttachEffects(TotoRigRefs rig)
        {
            Kit();
            GameObject Effect(string key,float y)
            {
                var effect=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Art+"Aura_"+key+".prefab"),rig.transform);
                effect.name=key;effect.transform.localPosition=Vector3.up*y;effect.SetActive(false);
                return effect;
            }
            rig.shieldAura=Effect("Shield",.88f);
            var bubble=Effect("Bubble",.88f);
            bubble.transform.SetParent(rig.shieldAura.transform,true);bubble.SetActive(true);
            rig.boostGlow=Effect("Boost",.35f);rig.magnetRing=Effect("Magnet",.8f);
        }
    }
}
