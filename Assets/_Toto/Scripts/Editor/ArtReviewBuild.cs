using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Toto.Runtime;
using Toto.Sim;
using Object=UnityEngine.Object;

namespace Toto.Editor
{
    public static partial class ArtBake
    {
        public static void Verify()
        {
            Directory.CreateDirectory("docs/QA");
            var list=new List<string>();
            void Validate(GameObject go,string path)
            {
                foreach(var t in go.GetComponentsInChildren<Transform>(true))
                    if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)!=0)throw new Exception("Script "+path+"/"+t.name);
                foreach(var f in go.GetComponentsInChildren<MeshFilter>(true))
                    if(!f.sharedMesh)throw new Exception("Mesh "+path+"/"+f.name);
                foreach(var r in go.GetComponentsInChildren<Renderer>(true))
                    if(r.sharedMaterials.Any(m=>!m||!m.shader))throw new Exception("Material "+path+"/"+r.name);
                foreach(var a in go.GetComponentsInChildren<Animator>(true))
                {
                    int minClips = path.Contains("Suspect") ? 8 : (path.Contains("Minotaur") ? 17 : 62);
                    if(!a.runtimeAnimatorController||a.runtimeAnimatorController.animationClips.Length<minClips)throw new Exception("Animator "+path);
                }
                if(path.Contains("Obstacle_")&&!go.GetComponent<BoxCollider>())throw new Exception("Collision "+path);
                if(path.Contains("Pickup_")&&!go.GetComponent<SphereCollider>())throw new Exception("Trigger "+path);
                foreach(var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if(!r.sharedMesh||r.bones.Length<1||r.bones.Any(b=>!b))throw new Exception("Skin "+path);
            }
            foreach(var path in Directory.GetFiles(Base,"*.prefab",SearchOption.AllDirectories))
            {
                Validate(AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\','/')),path);
                list.Add("PASS "+path);
            }
            foreach(var path in Directory.GetFiles(Base+"Scenes","*.unity"))
            {
                var s=EditorSceneManager.OpenScene(path.Replace('\\','/'),OpenSceneMode.Single);
                foreach(var go in s.GetRootGameObjects())Validate(go,path);
                list.Add("PASS "+path);
            }
            File.WriteAllLines("docs/QA/Bindings.txt",list);
            foreach(var key in new[]{"Pond","SkyDay","Campus"})
            {
                var m=CampusArt.Surface(key);
                if(!m||!m.shader||ShaderUtil.ShaderHasError(m.shader))
                    throw new Exception("Shader "+key);
            }
            Debug.Log($"Validated {list.Count} prefabs and scenes");
        }
        [MenuItem("TotoRun/4. Validate and Render Art Gallery")]
        public static void Gallery()
        {
            Directory.CreateDirectory("docs/QA");
            ShaderUtil.allowAsyncCompilation=false;
            Verify();
            EditorSceneManager.OpenScene(Base+"Scenes/12_HaizhuCampus_Landmarks.unity");
            var cam=Camera.main;
            CampusLight.Day(cam);
            void Shot(string name,Vector3 from,Vector3 target,float fov=48,int width=1440,int height=840)
            {
                cam.transform.position=from;cam.transform.LookAt(target);
                cam.fieldOfView=fov;
                cam.Render();cam.Render();
                TotoBuildPipeline.RenderCameraToPng(cam,width,height,"docs/QA/"+name+".png");
            }
            // Keep verification views free of foreground tree crowns. Runtime shots retain all planting.
            var plants=Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(o=>o.name.StartsWith("Campus_Tree")).ToList();
            void ClearForeground(Vector3 p,float radius)
            {
                foreach(var group in plants)
                    group.gameObject.SetActive(Vector3.Distance(group.transform.position,p)>radius);
            }
            Shot("GateSW",new Vector3(34,5,-181),new Vector3(27,4.82f,-145));
            Shot("GateNorth",new Vector3(-87,5,392),new Vector3(-93,2,372));
            Shot("Admin",new Vector3(13,7,-51),new Vector3(10,14,6));
            var admin=GameObject.Find("HZ_BUILDING_ADMIN").GetComponent<LODGroup>();
            for(int i=0;i<admin.lodCount;i++)
            {
                admin.ForceLOD(i);
                Shot("Admin_LOD"+i,new Vector3(13,7,-51),new Vector3(10,14,6));
            }
            admin.ForceLOD(-1);
            var levels=new List<string>{"asset,level,screenRelativeHeight,triangles"};
            foreach(var group in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).GroupBy(g=>g.name).Select(g=>g.First()).OrderBy(g=>g.name))
            {
                var details=group.GetLODs();
                for(int i=0;i<details.Length;i++)
                {
                    var tris=details[i].renderers.Sum(r=>{
                        var m=r.GetComponent<MeshFilter>().sharedMesh;
                        return Enumerable.Range(0,m.subMeshCount).Sum(s=>(long)m.GetIndexCount(s)/3);
                    });
                    levels.Add(FormattableString.Invariant($"{group.name},{i},{details[i].screenRelativeTransitionHeight:F3},{tris}"));
                }
            }
            File.WriteAllLines("docs/QA/DetailLevels.csv",levels);
            Shot("CampusRoad",new Vector3(35,2.2f,-122),new Vector3(28,1,-79));
            Shot("Plaza",new Vector3(26,6,-39),new Vector3(12,3,-16));
            ClearForeground(new Vector3(14,0,81),5);
            Shot("Garden",new Vector3(14,6,81),new Vector3(17,0,71));
            ClearForeground(Vector3.zero,-1);
            Shot("Teaching",new Vector3(-57,36,82),new Vector3(-16,9,33));
            ClearForeground(new Vector3(27,0,88),16);
            Shot("Library",new Vector3(27,11,88),new Vector3(61,11,75));
            ClearForeground(new Vector3(9,0,80),13);
            Shot("Yingdong",new Vector3(5,16,65),new Vector3(8,11,123),55);
            Shot("Memorial",new Vector3(-144,4,309),new Vector3(-151,5,285));
            ClearForeground(new Vector3(-121,0,325),11);
            Shot("Monument",new Vector3(-117,5,328),new Vector3(-125,4,319));
            ClearForeground(Vector3.zero,-1);
            RenderSettings.fog=false;
            Shot("Track",new Vector3(-62,155,58),new Vector3(-116,0,83),68);
            var map=CampusMapData.LoadFromJson(File.ReadAllText(Base+"Maps/Haizhu/Definitions/haizhu_campus.json"),File.ReadAllText(Base+"Maps/Haizhu/Route/haizhu_route.json"));
            RenderSettings.fog=false;cam.farClipPlane=2200;
            cam.orthographic=true;
            foreach(var b in map.Buildings.Where(b=>b.Verified))
            {
                var bounds=GameObject.Find(b.Id).GetComponentInChildren<Renderer>().bounds;
                var look=bounds.center;
                float radius=Mathf.Max(bounds.size.x*.48f,bounds.size.y*.75f,bounds.size.z*.73f);
                cam.orthographicSize=radius+3;
                Shot("Buildings/"+b.Id,look+new Vector3(-.49f,1.4f,-.95f)*(radius+12),look,50,960,660);
            }
            foreach(var group in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None))group.ForceLOD(group.lodCount-1);
            cam.orthographicSize=427;
            cam.transform.position=new Vector3(-15,960,20);
            cam.transform.rotation=Quaternion.Euler(90,0,0);
            cam.Render();
            TotoBuildPipeline.RenderCameraToPng(cam,1600,2000,"docs/QA/Campus.png");
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
            cam=Camera.main;CampusLight.Day(cam);
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.29f,.478f,.57f);
            RenderSettings.fog=false;
            void Line(string title,string prefix,string[] names,float spacing,float distance,float height)
            {
                var stage=new GameObject("Display");
                for(int i=0;i<names.Length;i++)
                {
                    var t=CampusArt.Spawn(prefix+names[i],stage.transform).transform;
                    t.position=Vector3.right*((i-(names.Length-1)*.5f)*spacing);
                    t.rotation=Quaternion.Euler(0,12,0);
                }
                Shot(title,new Vector3(0,height+distance*.214f,distance),Vector3.up*height,28,1920,600);
                Object.DestroyImmediate(stage);
            }
            Line("JumpAndSlide","Obstacle_",new[]{"Cone","Barricade","Hurdle","Bar"},2.51f,6.8f,.64f);
            Line("Blockers","Obstacle_",new[]{"Bike","Fence","Dummy","Cart","CleaningCart","Suitcase","Tire"},2.16f,9.67f,.88f);
            Line("Prizes","Pickup_",new[]{"Cherry","Star","GoldCherry","Badge","Shield","Magnet","CherryBoost","Special","HiddenEgg"},1.063f,6.33f,0);
            Line("Furniture","Campus_",new[]{"Rack","Bench","Rail","Board","Lamp","Bin","Traffic","Sign","Bed","Pot"},3.23f,21,1.91f);
            Line("Planting","Campus_",new[]{"Tree0","Tree1","Tree2","Tree3","Bush","Bed"},6.23f,26,3.36f);

            // Render all 6 Map Previews + Campus Verification Gallery!
            CaptureAllV2PreviewsAndGallery();
        }

        [MenuItem("TotoRun/5. Capture All 6 Campus Previews & V2.0 Gallery")]
        public static void CaptureAllV2PreviewsAndGallery()
        {
            CaptureJiedongAndMapPreviews();
            Directory.CreateDirectory("docs/QA");
            Directory.CreateDirectory("Assets/_Toto/Resources/MapPreviews");
            ShaderUtil.allowAsyncCompilation = false;

            void CaptureNewCampus(
                string tag, string lmScene, string boScene, string tracedDir, string previewPng,
                Vector3 prevFrom, Vector3 prevLook,
                Vector3 heroFrom, Vector3 heroLook,
                Vector3 topCenter, float orthoSize, int topW, int topH)
            {
                Directory.CreateDirectory(tracedDir);
                EditorSceneManager.OpenScene(Base + "Scenes/" + lmScene + ".unity", OpenSceneMode.Single);
                var cam = Camera.main;
                CampusLight.Day(cam);

                // 1. 16:9 Map Selection Card Preview (sunlit main gate & campus entry)
                cam.orthographic = false;
                cam.fieldOfView = 46f;
                cam.transform.position = prevFrom;
                cam.transform.LookAt(prevLook);
                cam.Render(); cam.Render();
                TotoBuildPipeline.RenderCameraToPng(cam, 960, 540, previewPng);

                // 2. Hero gate/landmark shot
                cam.fieldOfView = 50f;
                cam.transform.position = heroFrom;
                cam.transform.LookAt(heroLook);
                cam.Render(); cam.Render();
                TotoBuildPipeline.RenderCameraToPng(cam, 1440, 840, "docs/QA/" + tag + "_GateHero.png");
                File.Copy("docs/QA/" + tag + "_GateHero.png", Path.Combine(tracedDir, "unity_" + tag.ToLowerInvariant() + "_gate_hero.png"), true);

                // 3. Detailed Campus Top-Down Render (true north up)
                RenderSettings.fog = false;
                foreach (var group in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None))
                    group.ForceLOD(group.lodCount - 1);
                float topY = Mathf.Max(920f, orthoSize * 1.15f);
                cam.farClipPlane = topY + 1200f;
                cam.orthographic = true;
                cam.orthographicSize = orthoSize;
                cam.transform.position = new Vector3(topCenter.x, topY, topCenter.z);
                cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                cam.Render();
                TotoBuildPipeline.RenderCameraToPng(cam, topW, topH, "docs/QA/" + tag + "_CampusTopDown.png");
                File.Copy("docs/QA/" + tag + "_CampusTopDown.png", Path.Combine(tracedDir, "unity_" + tag.ToLowerInvariant() + "_detailed_topdown.png"), true);
                foreach (var group in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None))
                    group.ForceLOD(-1);

                // 4. Blockout Top-Down Verification Shot
                EditorSceneManager.OpenScene(Base + "Scenes/" + boScene + ".unity", OpenSceneMode.Single);
                var boCam = Camera.main;
                RenderSettings.fog = false;
                boCam.orthographic = true;
                boCam.orthographicSize = orthoSize;
                boCam.farClipPlane = topY + 1200f;
                boCam.transform.position = new Vector3(topCenter.x, topY, topCenter.z);
                boCam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                boCam.Render();
                TotoBuildPipeline.RenderCameraToPng(boCam, topW, topH, Path.Combine(tracedDir, "unity_" + tag.ToLowerInvariant() + "_blockout_topdown.png"));
                File.Copy(Path.Combine(tracedDir, "unity_" + tag.ToLowerInvariant() + "_blockout_topdown.png"), "docs/QA/" + tag + "_BlockoutTopDown.png", true);
            }

            // 1. Guangdong Police College - Jiahe Campus (668x747m)
            CaptureNewCampus(
                "GDPolice_Jiahe", "33_GDPolice_Jiahe_Landmarks", "30_GDPolice_Jiahe_Blockout",
                "Assets/_Toto/Maps/GDPolice/Jiahe/Traced", "Assets/_Toto/Resources/MapPreviews/preview_gdpolice_jiahe.png",
                new Vector3(-232f, 8.0f, -272f), new Vector3(-196f, 5.5f, -234f),
                new Vector3(-244f, 11.5f, -285f), new Vector3(-200f, 5.5f, -238f),
                new Vector3(0f, 0f, 0f), 405f, 1520, 1680);

            // 2. Guangdong Police College - Binjiang Campus (402x321m)
            CaptureNewCampus(
                "GDPolice_Binjiang", "37_GDPolice_Binjiang_Landmarks", "34_GDPolice_Binjiang_Blockout",
                "Assets/_Toto/Maps/GDPolice/Binjiang/Traced", "Assets/_Toto/Resources/MapPreviews/preview_gdpolice_binjiang.png",
                new Vector3(16f, 8.0f, 178f), new Vector3(17f, 5.5f, 136f),
                new Vector3(24f, 18f, 184f), new Vector3(22f, 6f, 56f),
                new Vector3(0f, 0f, 12f), 205f, 1680, 1440);

            // 3. Jieyang Zhenli Middle School - Main Campus (147x130m)
            CaptureNewCampus(
                "JieyangZhenli", "43_JieyangZhenli_Landmarks", "40_JieyangZhenli_Blockout",
                "Assets/_Toto/Maps/JieyangZhenli/Traced", "Assets/_Toto/Resources/MapPreviews/preview_zhenli.png",
                new Vector3(-54f, 5.8f, 57f), new Vector3(-38f, 4.2f, 22f),
                new Vector3(-58f, 14f, 62f), new Vector3(4f, 4f, -4f),
                new Vector3(0f, 0f, 0f), 88f, 1440, 1320);

            // 4. Puning ChaosShi High School (292x282m)
            CaptureNewCampus(
                "PuningChaosShi", "53_PuningChaosShi_Landmarks", "50_PuningChaosShi_Blockout",
                "Assets/_Toto/Maps/PuningChaosShi/Traced", "Assets/_Toto/Resources/MapPreviews/preview_chaoshi.png",
                new Vector3(-81f, 8.5f, -112f), new Vector3(-64f, 6.0f, -72f),
                new Vector3(-88f, 18f, -118f), new Vector3(-28f, 8f, -18f),
                new Vector3(0f, 0f, 0f), 175f, 1520, 1480);

            // 5. Zhongkai University of Agriculture and Engineering - Baiyun Campus (1644x2758m, Main Gate @ -482.5, 1340)
            CaptureNewCampus(
                "ZhongkaiBaiyun", "63_ZhongkaiBaiyun_Landmarks", "60_ZhongkaiBaiyun_Blockout",
                "Assets/_Toto/Maps/ZhongkaiBaiyun/Traced", "Assets/_Toto/Resources/MapPreviews/preview_baiyun.png",
                new Vector3(-496f, 8.5f, 1364f), new Vector3(-472f, 5.5f, 1312f),
                new Vector3(-506f, 15f, 1380f), new Vector3(-448f, 7f, 1272f),
                new Vector3(0f, 0f, 0f), 1440f, 1200, 2000);

            AssetDatabase.Refresh();
            foreach (string p in new[]
            {
                "Assets/_Toto/Resources/MapPreviews/preview_haizhu.png",
                "Assets/_Toto/Resources/MapPreviews/preview_baiyun.png",
                "Assets/_Toto/Resources/MapPreviews/preview_jiedong_no1.png",
                "Assets/_Toto/Resources/MapPreviews/preview_gdpolice_jiahe.png",
                "Assets/_Toto/Resources/MapPreviews/preview_gdpolice_binjiang.png",
                "Assets/_Toto/Resources/MapPreviews/preview_zhenli.png",
                "Assets/_Toto/Resources/MapPreviews/preview_chaoshi.png"
            })
            {
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Default;
                    imp.sRGBTexture = true;
                    imp.mipmapEnabled = false;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.SaveAndReimport();
                }
            }
            TotoEditorAssetBuilder.CreateMapDefinitions();
            CaptureActivityPreviews();
            AssetDatabase.SaveAssets();
            Debug.Log("[TotoRun] Captured all 6 V2.0 campus previews, V2.1 activity previews, blockout top-downs & hero shots.");
        }

        [MenuItem("TotoRun/6. Capture V2.1 Badminton & Hong Quan Previews")]
        public static void CaptureActivityPreviews()
        {
            Directory.CreateDirectory("docs/QA");
            Directory.CreateDirectory("Assets/_Toto/Resources/ActivityPreviews");
            ShaderUtil.allowAsyncCompilation = false;

            // 1. Badminton Arena Hero Preview (Toto & Rival mid-rally with rackets + shuttlecock in bright indoor stadium!)
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = Camera.main;
            CampusLight.BadmintonHall(cam);
            var bRoot = new GameObject("BadmPreviewStage");
            CampusArt.Spawn("Badm_CourtFloor", bRoot.transform);
            CampusArt.Spawn("Badm_NetAssembly", bRoot.transform);
            CampusArt.Spawn("Badm_StadiumHall", bRoot.transform);

            var totoB = TotoCharacterBuilder.BuildToto(bRoot.transform, "toto_badminton");
            totoB.transform.SetPositionAndRotation(new Vector3(-0.9f, 0f, -3.1f), Quaternion.Euler(0f, 12f, 0f));
            var r1 = CampusArt.Spawn("Badm_Racket", totoB.rightHand != null ? totoB.rightHand : totoB.transform);
            r1.transform.localPosition = new Vector3(0f, 0.02f, 0.04f);
            r1.transform.localRotation = Quaternion.Euler(78f, 0f, 0f);
            var animB = totoB.GetComponentInChildren<Animator>();
            var smashClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Anim + "Motion_Badm_Smash.anim");
            if (animB && smashClip) smashClip.SampleAnimation(animB.gameObject, smashClip.length * 0.45f);

            var rival = TotoCharacterBuilder.BuildToto(bRoot.transform, "rival_badminton");
            rival.transform.SetPositionAndRotation(new Vector3(1.1f, 0f, 3.6f), Quaternion.Euler(0f, 192f, 0f));
            var r2 = CampusArt.Spawn("Badm_Racket", rival.rightHand != null ? rival.rightHand : rival.transform);
            r2.transform.localPosition = new Vector3(0f, 0.02f, 0.04f);
            r2.transform.localRotation = Quaternion.Euler(78f, 0f, 0f);

            var shuttle = CampusArt.Spawn("Badm_Shuttlecock", bRoot.transform);
            shuttle.transform.SetPositionAndRotation(new Vector3(-0.15f, 2.35f, -0.45f), Quaternion.Euler(115f, 18f, 0f));
            shuttle.transform.localScale = Vector3.one * 1.85f;

            cam.orthographic = false;
            cam.fieldOfView = 44f;
            cam.transform.position = new Vector3(-3.8f, 3.1f, -8.4f);
            cam.transform.LookAt(new Vector3(0.1f, 1.55f, 0.4f));
            cam.Render(); cam.Render();
            TotoBuildPipeline.RenderCameraToPng(cam, 960, 540, "Assets/_Toto/Resources/ActivityPreviews/preview_badminton.png");
            TotoBuildPipeline.RenderCameraToPng(cam, 1440, 840, "docs/QA/Badminton_ArenaHero.png");

            // 2. Hong Quan Fantasy Arena Hero Preview (Toto in Horse Stance vs towering Minotaur Boss at golden-hour sunset!)
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            cam = Camera.main;
            CampusLight.HongQuanDojo(cam);
            var hRoot = new GameObject("HQPreviewStage");
            CampusArt.Spawn("HQ_ArenaPlatform", hRoot.transform);
            CampusArt.Spawn("HQ_PerimeterRing", hRoot.transform);
            CampusArt.Spawn("HQ_PagodaBackdrop", hRoot.transform);

            var totoH = TotoCharacterBuilder.BuildToto(hRoot.transform, "toto_hongquan");
            totoH.transform.SetPositionAndRotation(new Vector3(-1.7f, 0f, -2.2f), Quaternion.Euler(0f, 34f, 0f));
            var animH = totoH.GetComponentInChildren<Animator>();
            var punchClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Anim + "Motion_HQ_HeavyPunch.anim");
            if (animH && punchClip) punchClip.SampleAnimation(animH.gameObject, punchClip.length * 0.45f);

            var bossPrefab = Resources.Load<GameObject>("Art/Minotaur");
            if (bossPrefab != null)
            {
                var boss = Object.Instantiate(bossPrefab, hRoot.transform);
                boss.transform.SetPositionAndRotation(new Vector3(1.5f, 0f, 1.4f), Quaternion.Euler(0f, 214f, 0f));
                var bossAnim = boss.GetComponentInChildren<Animator>();
                var roarClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Anim + "Boss_Boss_WarnHeavy.anim");
                if (bossAnim && roarClip) roarClip.SampleAnimation(bossAnim.gameObject, roarClip.length * 0.55f);
            }

            cam.orthographic = false;
            cam.fieldOfView = 42f;
            cam.transform.position = new Vector3(-5.8f, 2.75f, -6.2f);
            cam.transform.LookAt(new Vector3(0.15f, 1.45f, 0.1f));
            cam.Render(); cam.Render();
            TotoBuildPipeline.RenderCameraToPng(cam, 960, 540, "Assets/_Toto/Resources/ActivityPreviews/preview_hongquan.png");
            TotoBuildPipeline.RenderCameraToPng(cam, 1440, 840, "docs/QA/HongQuan_ArenaHero.png");

            AssetDatabase.Refresh();
            foreach (string p in new[] { "Assets/_Toto/Resources/ActivityPreviews/preview_badminton.png", "Assets/_Toto/Resources/ActivityPreviews/preview_hongquan.png" })
            {
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Default;
                    imp.sRGBTexture = true;
                    imp.mipmapEnabled = false;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.SaveAndReimport();
                }
            }
            TotoEditorAssetBuilder.CreateActivityDefinitions();

            // 3. V2.4 Pilot Flight Hero Preview (Toto wearing iconic Aviator Sunglasses + Pilot Uniform + Cap inside TrainerAircraft!)
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            cam = Camera.main;
            CampusLight.Day(cam);
            var pRoot = new GameObject("PilotPreviewStage");
            if (Resources.Load<GameObject>("Art/Aircraft_Fuselage") != null)
            {
                CampusArt.Spawn("Aircraft_Fuselage", pRoot.transform);
                if (Resources.Load<GameObject>("Art/Aircraft_CockpitInterior") != null) CampusArt.Spawn("Aircraft_CockpitInterior", pRoot.transform);
                if (Resources.Load<GameObject>("Art/Aircraft_CanopyGlass") != null) CampusArt.Spawn("Aircraft_CanopyGlass", pRoot.transform);
                if (Resources.Load<GameObject>("Art/Aircraft_ControlYoke") != null)
                    CampusArt.Spawn("Aircraft_ControlYoke", pRoot.transform).transform.localPosition = new Vector3(0f, 0.65f, 0.75f);
                if (Resources.Load<GameObject>("Art/Aircraft_Propeller") != null)
                    CampusArt.Spawn("Aircraft_Propeller", pRoot.transform).transform.localPosition = new Vector3(0f, 1.14f, 3.52f);
                if (Resources.Load<GameObject>("Art/Aircraft_LandingGear") != null)
                    CampusArt.Spawn("Aircraft_LandingGear", pRoot.transform).transform.localPosition = new Vector3(0f, 0.46f, 0.15f);
            }
            var totoP = TotoCharacterBuilder.BuildToto(pRoot.transform, "toto_classic");
            totoP.transform.SetPositionAndRotation(new Vector3(0f, 0.35f, 0.15f), Quaternion.identity);
            var pCareer = totoP.gameObject.AddComponent<TotoCareerSystem>();
            pCareer.BindToToto(totoP, CareerRole.Pilot, false);
            var animP = totoP.GetComponentInChildren<Animator>();
            var yokeClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Anim + "Motion_Pilot_ControlYoke.anim");
            if (animP && yokeClip) yokeClip.SampleAnimation(animP.gameObject, yokeClip.length * 0.45f);
            cam.orthographic = false;
            cam.fieldOfView = 36f;
            cam.transform.position = new Vector3(-2.45f, 2.25f, 2.75f);
            cam.transform.LookAt(new Vector3(0f, 1.38f, 0.32f));
            cam.Render(); cam.Render();
            TotoBuildPipeline.RenderCameraToPng(cam, 1440, 840, "docs/QA/Pilot_HeroPreview.png");

            // 4. V2.4 Police Officer + Suspect NPC Hero Preview
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            cam = Camera.main;
            CampusLight.Day(cam);
            var qRoot = new GameObject("PolicePreviewStage");
            var totoQ = TotoCharacterBuilder.BuildToto(qRoot.transform, "toto_classic");
            totoQ.transform.SetPositionAndRotation(new Vector3(-1.05f, 0f, -0.45f), Quaternion.Euler(0f, 22f, 0f));
            var qCareer = totoQ.gameObject.AddComponent<TotoCareerSystem>();
            qCareer.BindToToto(totoQ, CareerRole.PoliceOfficer, true);
            var animQ = totoQ.GetComponentInChildren<Animator>();
            var aimClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Anim + "Motion_Police_AimFire.anim");
            if (animQ && aimClip) aimClip.SampleAnimation(animQ.gameObject, aimClip.length * 0.40f);
            var susPrefab = Resources.Load<GameObject>("Art/SuspectNPC");
            if (susPrefab != null)
            {
                var sus = Object.Instantiate(susPrefab, qRoot.transform);
                sus.transform.SetPositionAndRotation(new Vector3(1.25f, 0f, 0.65f), Quaternion.Euler(0f, 210f, 0f));
                var susAnim = sus.GetComponentInChildren<Animator>();
                var surrClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Anim + "Suspect_NPC_Surrender.anim");
                if (susAnim && surrClip) surrClip.SampleAnimation(susAnim.gameObject, surrClip.length * 0.50f);
            }
            cam.orthographic = false;
            cam.fieldOfView = 40f;
            cam.transform.position = new Vector3(0.25f, 1.85f, -4.35f);
            cam.transform.LookAt(new Vector3(0.05f, 1.15f, 0.15f));
            cam.Render(); cam.Render();
            TotoBuildPipeline.RenderCameraToPng(cam, 1440, 840, "docs/QA/Police_HeroPreview.png");

            AssetDatabase.SaveAssets();
            Debug.Log("[TotoRun] Captured V2.4 Badminton, Hong Quan, Pilot & Police 3D previews and bound ActivityDefinitions.");
        }

        [MenuItem("TotoRun/5b. Capture Jiedong No.1 & Haizhu Previews")]
        public static void CaptureJiedongAndMapPreviews()
        {
            Directory.CreateDirectory("docs/QA");
            Directory.CreateDirectory("Assets/_Toto/Resources/MapPreviews");
            Directory.CreateDirectory("Assets/_Toto/Maps/JiedongNo1/Traced");
            ShaderUtil.allowAsyncCompilation = false;

            // 1. Haizhu Map Preview (960x540 crisp sunlit shot of SW Main Gate + Admin Rotunda)
            EditorSceneManager.OpenScene(Base + "Scenes/12_HaizhuCampus_Landmarks.unity", OpenSceneMode.Single);
            var cam = Camera.main;
            CampusLight.Day(cam);
            RenderSettings.fog = true;
            cam.orthographic = false;
            cam.fieldOfView = 46f;
            cam.transform.position = new Vector3(34f, 6.2f, -179f);
            cam.transform.LookAt(new Vector3(24f, 5.2f, -135f));
            cam.Render(); cam.Render();
            TotoBuildPipeline.RenderCameraToPng(cam, 960, 540, "Assets/_Toto/Resources/MapPreviews/preview_haizhu.png");

            // 2. Jiedong No.1 Landmarks & Hero Views (22_JiedongNo1_Landmarks.unity)
            EditorSceneManager.OpenScene(Base + "Scenes/22_JiedongNo1_Landmarks.unity", OpenSceneMode.Single);
            cam = Camera.main;
            CampusLight.Day(cam);
            void JdShot(string path, Vector3 from, Vector3 target, float fov = 48f, int w = 1440, int h = 840)
            {
                cam.orthographic = false;
                cam.fieldOfView = fov;
                cam.transform.position = from;
                cam.transform.LookAt(target);
                cam.Render(); cam.Render();
                TotoBuildPipeline.RenderCameraToPng(cam, w, h, path);
            }

            // Map Selection Card Preview (South Main Gate + Track + 风雨礼堂 + Curved Building)
            JdShot("Assets/_Toto/Resources/MapPreviews/preview_jiedong_no1.png",
                new Vector3(106f, 7.5f, -144f), new Vector3(88f, 5.5f, -106f), 46f, 960, 540);
            JdShot("docs/QA/JiedongNo1_GateSouth.png",
                new Vector3(108f, 6.5f, -148f), new Vector3(92f, 5.2f, -114f), 48f);
            File.Copy("docs/QA/JiedongNo1_GateSouth.png", "Assets/_Toto/Maps/JiedongNo1/Traced/unity_jiedong_landmarks_gate.png", true);

            // 风雨礼堂 + SE Basketball Courts + 400m Track
            JdShot("docs/QA/JiedongNo1_Auditorium.png",
                new Vector3(68f, 15f, -84f), new Vector3(106f, 9f, 16f), 52f);
            File.Copy("docs/QA/JiedongNo1_Auditorium.png", "Assets/_Toto/Maps/JiedongNo1/Traced/unity_jiedong_auditorium_courts.png", true);

            // Central Boulevard looking at Curved Central Building + 400m Track + Flagpole
            JdShot("docs/QA/JiedongNo1_CentralPlaza.png",
                new Vector3(74f, 16f, -82f), new Vector3(10f, 10f, 58f), 50f);

            // Northern Teaching & Dorms (弘道楼, 弘文楼, 科技楼, A/B/C宿舍, 思源楼)
            RenderSettings.fog = false;
            JdShot("docs/QA/JiedongNo1_TeachingNorth.png",
                new Vector3(-164f, 38f, 134f), new Vector3(-22f, 10f, 138f), 52f);
            File.Copy("docs/QA/JiedongNo1_TeachingNorth.png", "Assets/_Toto/Maps/JiedongNo1/Traced/unity_jiedong_teaching_north.png", true);

            // Full Campus Top-Down Detailed 3D Render (true north up)
            foreach (var group in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None))
                group.ForceLOD(group.lodCount - 1);
            cam.farClipPlane = 2400f;
            cam.orthographic = true;
            cam.orthographicSize = 245f;
            cam.transform.position = new Vector3(2f, 820f, 28f);
            cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cam.Render();
            TotoBuildPipeline.RenderCameraToPng(cam, 1600, 1680, "docs/QA/JiedongNo1_CampusTopDown.png");
            foreach (var group in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None))
                group.ForceLOD(-1);

            // 3. Jiedong No.1 Blockout Top-Down Verification Screenshot (20_JiedongNo1_Blockout.unity)
            EditorSceneManager.OpenScene(Base + "Scenes/20_JiedongNo1_Blockout.unity", OpenSceneMode.Single);
            var boCam = Camera.main;
            RenderSettings.fog = false;
            boCam.orthographic = true;
            boCam.orthographicSize = 245f;
            boCam.transform.position = new Vector3(2f, 820f, 28f);
            boCam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            boCam.Render();
            TotoBuildPipeline.RenderCameraToPng(boCam, 1600, 1680, "Assets/_Toto/Maps/JiedongNo1/Traced/unity_jiedong_blockout_topdown.png");
            File.Copy("Assets/_Toto/Maps/JiedongNo1/Traced/unity_jiedong_blockout_topdown.png", "docs/QA/JiedongNo1_BlockoutTopDown.png", true);

            // Reimport preview PNGs cleanly and bind them directly onto MapDefinition assets!
            AssetDatabase.Refresh();
            foreach (string p in new[] { "Assets/_Toto/Resources/MapPreviews/preview_haizhu.png", "Assets/_Toto/Resources/MapPreviews/preview_jiedong_no1.png" })
            {
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Default;
                    imp.sRGBTexture = true;
                    imp.mipmapEnabled = false;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.SaveAndReimport();
                }
            }
            TotoEditorAssetBuilder.CreateMapDefinitions();
            AssetDatabase.SaveAssets();
            Debug.Log("[TotoRun] Captured Jiedong No.1 verification screenshots & updated MapDefinition preview textures.");
        }
        public static void ReviewBuild()
        {
            Directory.CreateDirectory("docs/QA");
            TotoBuildPipeline.SetupAll();
            Gallery();
            TotoBuildPipeline.BuildWindowsRelease();
        }
    }
}
