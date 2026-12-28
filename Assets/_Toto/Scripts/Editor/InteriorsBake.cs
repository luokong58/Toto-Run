#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using Toto.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Toto.Editor
{
    public static class InteriorsBake
    {
        const string Folder="Assets/_Toto/Resources/Interiors/";
        const string Art="Assets/_Toto/Art/Interiors/";
        static Material Save(string name,Material mat)
        {
            string path=Folder+name+".mat";
            var original=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!original){AssetDatabase.CreateAsset(mat,path);return mat;}
            EditorUtility.CopySerialized(mat,original);EditorUtility.SetDirty(original);
            Object.DestroyImmediate(mat);return original;
        }
        static GameObject Child(string name,Transform parent,Vector3 pos)
        {
            var go=new GameObject(name){layer=26};
            go.transform.SetParent(parent,false);go.transform.localPosition=pos;return go;
        }
        static void Leaf(Transform parent,BayDoor door,int side,int index)
        {
            float w=door.width*.5f;
            var go=Child((side<0?"Left":"Right")+index,parent,door.Pos+Vector3.right*side*w*.5f);
            var box=go.AddComponent<BoxCollider>();
            box.center=Vector3.up*1.31f;box.size=new Vector3(w,2.62f,.128f);
            void Strip(string key,float x,float y,float z,float a,float b,float c)
            {
                var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(part.GetComponent<Collider>());
                part.name=key;var t=part.transform;t.SetParent(go.transform,false);
                t.localPosition=new Vector3(x,y,z);t.localScale=new Vector3(a,b,c);
                part.GetComponent<MeshRenderer>().sharedMaterial=CampusArt.Surface(key);
            }
            Strip("ShieldShell",0,1.31f,0,w-.04f,2.55f,.031f);
            foreach(int k in new[]{-1,1})
            {
                Strip("Slate",k*(w-.051f)*.5f,1.31f,0,.051f,2.62f,.09f);
                Strip("Slate",0,1.31f+1.248f*k,0,w,.124f,.097f);
                Strip("Gold",-side*(w*.5f-.119f),1.1f,.071f*k,.046f,.45f,.046f);
            }
            Strip("JadeStone",0,1.51f,0,w,.076f,.052f);
            Strip("Gold",0,1.445f,0,w,.022f,.053f);
        }
        [MenuItem("TotoRun/Interiors/Rebuild public interiors")]
        public static void Bake()
        {
            Directory.CreateDirectory(Folder+"Bays");
            Directory.CreateDirectory(Art+"Preview");
            AssetDatabase.Refresh();
            var campus=CampusArt.Surface("Campus");
            Save("Portal",new Material(campus){shader=Shader.Find("Toto/PortalFacade")});
            var baked=Save("Baked",new Material(Shader.Find("Toto/InteriorLight")));
            baked.SetTexture("_BaseMap",campus.GetTexture("_BaseMap"));EditorUtility.SetDirty(baked);
            var glass=CampusArt.Surface("ShieldShell");
            if(!glass||!baked.GetTexture("_BaseMap"))throw new Exception("Missing campus palette or glazing");
            foreach(string file in Directory.GetFiles(Folder,"*.json"))
            {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
                var sites=JsonUtility.FromJson<PublicBayList>(File.ReadAllText(file)).sites;
                int i=0;
                foreach(var site in sites)
                {
                    if(site.boxes==null || site.doors.Length==0)throw new Exception("Unbuilt "+site.id);
                    string image=Art+site.id+"_AO.png";
                    var tex=(TextureImporter)AssetImporter.GetAtPath(image);
                    if(tex.sRGBTexture || tex.wrapMode!=TextureWrapMode.Clamp)
                    {
                        tex.sRGBTexture=false;tex.wrapMode=TextureWrapMode.Clamp;
                        tex.textureCompression=TextureImporterCompression.CompressedHQ;
                        tex.mipmapEnabled=true;tex.SaveAndReimport();
                    }
                    var lit=new Material(baked);
                    lit.SetVector("_Dimensions",new Vector4(site.width,site.depth,site.floors,0));
                    lit.SetTexture("_Field",AssetDatabase.LoadAssetAtPath<Texture2D>(image));
                    lit=Save("Bays/"+site.id+"_Lighting",lit);
                    string path=Art+site.id+".fbx";
                    var model=(ModelImporter)AssetImporter.GetAtPath(path);
                    if(model.importAnimation||model.materialImportMode!=ModelImporterMaterialImportMode.None)
                    {
                        model.importAnimation=false;model.materialImportMode=ModelImporterMaterialImportMode.None;
                        model.isReadable=false;model.SaveAndReimport();
                    }
                    var root=new GameObject(site.id+"_Public");
                    var meshes=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToArray();
                    int v=0;
                    foreach(var mesh in meshes)
                    {
                        v+=mesh.vertexCount;
                        string name=mesh.name.Split('.')[0].Replace("_Mesh","");
                        Debug.Log("[Bay] "+site.id+" "+name+" "+mesh.bounds);
                        if(!mesh.HasVertexAttribute(VertexAttribute.TexCoord1))throw new Exception("No baked UV "+name);
                        var obj=Child(name,root.transform,Vector3.zero);
                        obj.transform.localRotation=Quaternion.Euler(0,180,0);
                        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                        var mr=obj.AddComponent<MeshRenderer>();
                        mr.sharedMaterial=name.StartsWith("Glazing")?glass:lit;
                        if(name.StartsWith("Glazing"))mr.shadowCastingMode=ShadowCastingMode.Off;
                    }
                    if(!root.transform.Find("Detail0")||!root.transform.Find("Floor0")||!root.transform.Find("Porch"))throw new Exception("Missing bay layers "+path);
                    var bounds=root.transform.Find("Floor0").GetComponent<MeshRenderer>().bounds;
                    if(Mathf.Abs(bounds.center.z-site.depth*.5f)>1.1f || Mathf.Abs(bounds.size.x-site.width)>1.1f)throw new Exception("Check units "+bounds);
                    var solid=Child("Collision",root.transform,Vector3.zero);
                    foreach(var b in site.boxes)
                    {
                        var go=Child("Solid",solid.transform,new Vector3(b.x,b.y,b.z));
                        go.transform.localRotation=Quaternion.Euler(b.pitch,0,0);
                        go.AddComponent<BoxCollider>().size=new Vector3(b.w,b.h,b.d);
                    }
                    for(int j=0;j<site.doors.Length;j++)
                        foreach(int side in new[]{-1,1})Leaf(root.transform,site.doors[j],side,j);
                    string dest=Folder+"Bays/"+site.id+".prefab";
                    PrefabUtility.SaveAsPrefabAssetAndConnect(root,dest,InteractionMode.AutomatedAction);
                    root.transform.position=new Vector3(i%3*42,0,i/3*36);
                    Debug.Log("[Public] "+site.id+" v="+v+" proxies="+site.boxes.Length);
                    i++;
                }
                Camera.main.transform.SetPositionAndRotation(new Vector3(0,2.25f,-9),Quaternion.Euler(3,0,0));
                EditorSceneManager.SaveScene(scene,Art+"Preview/"+Path.GetFileNameWithoutExtension(file)+".unity");
            }
            AssetDatabase.SaveAssets();
        }
        public static void Build()=>TotoBuildPipeline.BuildWindowsRelease();
        public static void RefreshBuild(){Bake();Build();}
    }
}
#endif
