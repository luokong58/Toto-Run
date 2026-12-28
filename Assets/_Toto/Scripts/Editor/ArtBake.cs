using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Toto.Runtime;
using Toto.Sim;
using Object = UnityEngine.Object;

namespace Toto.Editor
{
    public static partial class ArtBake
    {
        const string Base="Assets/_Toto/";
        const string Source=Base+"Art/";
        const string Art=Base+"Resources/Art/";
        const string Mat=Art+"Materials/";
        const string Anim=Base+"Resources/Animations/";
        const string Hero=Source+"Toto.fbx";
        static readonly string[] Motions={
            // 0..9: Runner core
            "Idle","Run","Jump","Fall","Land","Slide","Hit","Celebrate","Sprint","Death",
            // 10..16: Campus Walk V2.0
            "Walk","Jog","TurnLeft","TurnRight","Interact","LookAround","PhotoPose",
            // 17..33: Badminton V2.1 (17 clips)
            "Badm_Idle","Badm_MoveFwd","Badm_MoveBack","Badm_MoveLeft","Badm_MoveRight",
            "Badm_StartDash","Badm_Stop","Badm_Lunge","Badm_Serve","Badm_Forehand","Badm_Backhand",
            "Badm_Clear","Badm_Lift","Badm_Drop","Badm_Smash","Badm_NetKill","Badm_Recover",
            // 34..48: Hong Quan V2.1 (15 clips)
            "HQ_Idle","HQ_Stance","HQ_StepFwd","HQ_StepBack","HQ_LightPunch1","HQ_LightPunch2",
            "HQ_HeavyPunch","HQ_PalmStrike","HQ_Block","HQ_Dodge","HQ_ComboFinisher",
            "HQ_Hit","HQ_Knockback","HQ_Recover","HQ_Victory",
            // 49..55: Pilot Career V2.4 (7 clips)
            "Pilot_WalkToPlane","Pilot_Board","Pilot_SeatedIdle","Pilot_OperateInstruments",
            "Pilot_ControlYoke","Pilot_Celebrate","Pilot_Disembark",
            // 56..61: Police Officer Career V2.4 (6 clips)
            "Police_PatrolIdle","Police_Salute","Police_Investigate",
            "Police_AimFire","Police_TackleArrest","Police_Victory"
        };
        static readonly string[] BossMotions={
            "Boss_Idle","Boss_Patrol","Boss_Detect","Boss_Approach",
            "Boss_WarnSwipe","Boss_Swipe","Boss_WarnHeavy","Boss_HeavySlam",
            "Boss_WarnCharge","Boss_Charge","Boss_WarnStomp","Boss_Stomp",
            "Boss_Combo","Boss_Block","Boss_Stun","Boss_Hit","Boss_Defeated"
        };
        static readonly string[] SuspectMotions={
            "NPC_Idle","NPC_Patrol","NPC_Alert","NPC_Escape",
            "NPC_Stagger","NPC_Surrender","NPC_Arrested","NPC_CivilianWave"
        };
        [Serializable] class Swatch { public string name,hex; public float metal,gloss; }
        [Serializable] class Palette { public Swatch[] entries; }
        static T Persist<T>(T value,string path) where T:Object
        {
            T old=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!old){AssetDatabase.CreateAsset(value,path);return value;}
            EditorUtility.CopySerialized(value,old);
            EditorUtility.SetDirty(old);
            Object.DestroyImmediate(value);
            return old;
        }
        static Material Lit(string name,Color tint,float gloss=.25f,float metal=0)
        {
            Shader s = Shader.Find("Toto/ToonLit") ?? Shader.Find("Universal Render Pipeline/Lit");
            var m=new Material(s){name=name,enableInstancing=true};
            m.SetColor("_BaseColor",tint);
            m.SetFloat("_Smoothness",gloss);
            m.SetFloat("_Metallic",metal);
            if(s.name=="Toto/ToonLit")
            {
                m.SetColor("_RimColor",new Color(1f,0.96f,0.85f,1f));
                m.SetFloat("_RimPower",3.2f);
                m.SetFloat("_RimStrength",name=="Campus"?0.28f:0.42f);
                m.SetColor("_ShadowTint",new Color(0.50f,0.52f,0.68f,1f));
            }
            return Persist(m,Mat+name+".mat");
        }
        static Texture2D Tile(string name,int size,Func<int,int,Color> paint,bool linear=false,bool normal=false)
        {
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,false,linear);
            var pixels=new Color[size*size];
            for(int i=0;i<pixels.Length;i++) pixels[i]=paint(i%size,i/size);
            tex.SetPixels(pixels);tex.Apply();
            string path=Mat+name+".png";
            File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            imp.sRGBTexture=!linear;imp.mipmapEnabled=true;
            imp.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            imp.textureCompression=TextureImporterCompression.CompressedHQ;imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static void PaletteAssets()
        {
            Directory.CreateDirectory(Mat);AssetDatabase.Refresh();
            var sw=JsonUtility.FromJson<Palette>(File.ReadAllText(Source+"Swatches.json")).entries;
            var fabric=Tile("Cotton",256,(x,y)=> Color.Lerp(new Color(.89f,.9f,.91f),Color.white,((x/3+y/4)%2)*.4f+.6f*Mathf.PerlinNoise(x*.3f,y*.3f)));
            var colors=new Color[64];var mask=new Color[64];
            for(int i=0;i<sw.Length;i++)
            {
                var s=sw[i];ColorUtility.TryParseHtmlString("#"+s.hex,out colors[i]);
                mask[i]=new Color(s.metal,1,0,s.gloss);
                var mat=Lit(s.name,colors[i],s.gloss,s.metal);
                if(s.name=="Shirt"||s.name=="Shorts"){mat.mainTexture=fabric;mat.mainTextureScale=Vector2.one*3;}
            }
            var atlas=Tile("Campus_Albedo",512,(x,y)=> {
                int idx=x/64+8*(y/64);
                float v=.91f+.09f*(y%64)/63f+.027f*Mathf.PerlinNoise(x*.45f,y*.45f);
                return colors[idx]*v;
            });
            var map=Tile("Campus_MetalSmooth",256,(x,y)=>mask[x/32+8*(y/32)],true);
            var master=Lit("Campus",Color.white,1);
            master.mainTexture=atlas;master.SetTexture("_MetallicGlossMap",map);master.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(master);
            AssetDatabase.SaveAssets();
        }
        static AnimatorController MotionsController()
        {
            var importer=(ModelImporter)AssetImporter.GetAtPath(Hero);
            importer.animationType=ModelImporterAnimationType.Generic;
            importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importBlendShapes=true;
            importer.animationCompression=ModelImporterAnimationCompression.Off;
            importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();
            var clips=AssetDatabase.LoadAllAssetsAtPath(Hero).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToList();
            Debug.Log("FBX motions "+string.Join(", ",clips.Select(x=>x.name)));
            string path=Anim+"Toto_Animator.controller";
            var ctrl=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if(!ctrl)
            {
                ctrl=AnimatorController.CreateAnimatorControllerAtPath(path);
                ctrl.AddParameter("AnimState",AnimatorControllerParameterType.Int);
                ctrl.AddParameter("RunSpeed",AnimatorControllerParameterType.Float);
            }
            var sm=ctrl.layers[0].stateMachine;
            for(int i=0;i<Motions.Length;i++)
            {
                var label=Motions[i];
                var c=Object.Instantiate(clips.First(x=>x.name.Split('|').Last()==label));
                c.name="Motion_"+label;c.hideFlags=HideFlags.None;
                // FBX bakes neutral face weights alongside each take. The runtime face driver owns them.
                foreach(var binding in AnimationUtility.GetCurveBindings(c))
                    if(binding.propertyName.StartsWith("blendShape."))AnimationUtility.SetEditorCurve(c,binding,null);
                var cfg=AnimationUtility.GetAnimationClipSettings(c);
                cfg.loopTime=i==0||i==1||i==3||i==5||i==7||i==8||i==10||i==11||i==15||i==16
                    ||i==17||i==18||i==19||i==20||i==21||i==34||i==35||i==36||i==37||i==42||i==48
                    ||i==49||i==51||i==53||i==54||i==56||i==59||i==61;
                AnimationUtility.SetAnimationClipSettings(c,cfg);
                var clip=Persist(c,Anim+c.name+".anim");
                var state=sm.states.Select(x=>x.state).FirstOrDefault(x=>x.name==label);
                if(!state)
                {
                    state=sm.AddState(label,new Vector3(320+(i%3)*250,60+(i/3)*75,0));
                    if(i==0)sm.defaultState=state;
                    var t=sm.AddAnyStateTransition(state);t.canTransitionToSelf=false;t.hasExitTime=false;
                    t.hasFixedDuration=true;t.duration=(i==5||i>=25)?0.055f:0.095f;
                    t.AddCondition(AnimatorConditionMode.Equals,i,"AnimState");
                    if(i==1||i==8||i==10||i==11||i==18||i==19||i==20||i==21||i==36||i==37){state.speedParameter="RunSpeed";state.speedParameterActive=true;}
                }
                state.motion=clip;EditorUtility.SetDirty(state);
            }
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }
        public static void Character()
        {
            PaletteAssets();
            var ctrl=MotionsController();
            var root=new GameObject("Toto_Character");
            var instance=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Hero),root.transform);
            instance.name="Toto";
            instance.transform.localRotation=Quaternion.identity;
            var rig=root.AddComponent<TotoRigRefs>();
            var animator=instance.GetComponent<Animator>()??instance.AddComponent<Animator>();
            animator.runtimeAnimatorController=ctrl;animator.applyRootMotion=false;
            Transform Joint(string key)=>instance.GetComponentsInChildren<Transform>().First(x=>x.name==key);
            rig.hips=Joint("Hips");rig.spine=Joint("Spine");rig.head=Joint("Head");
            rig.armL=Joint("LeftArm");rig.armR=Joint("RightArm");
            rig.leftHand=Joint("LeftHand");rig.rightHand=Joint("RightHand");
            rig.legL=Joint("LeftUpperLeg");rig.legR=Joint("RightUpperLeg");
            foreach(var r in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if(r.sharedMesh.blendShapeCount>0)rig.face=r;
                Debug.Log($"Skin {r.name} {r.sharedMesh.vertexCount} vertices, {r.sharedMesh.blendShapeCount} shapes "+string.Join(" ",r.sharedMaterials.Select(x=>x.name)));
                r.sharedMaterials=r.sharedMaterials.Select(x=>AssetDatabase.LoadAssetAtPath<Material>(Mat+x.name+".mat")).ToArray();
                r.updateWhenOffscreen=true;
                if(r.sharedMaterials.Any(x=>!x))throw new Exception("Unmatched skin palette");
            }
            if(!rig.face)throw new Exception("Missing facial blend shapes");
            AttachEffects(rig);
            PrefabUtility.SaveAsPrefabAsset(root,Art+"Toto.prefab");
            PrefabUtility.SaveAsPrefabAsset(root,Base+"Prefabs/Characters/Toto_Classic.prefab");
            Object.DestroyImmediate(root);
            BakeMinotaur();
            BakeSuspectNpc();
            AssetDatabase.SaveAssets();
            PreviewHero();
        }

        static void BakeSuspectNpc()
        {
            string npcPath = Source + "Police/SuspectNPC.fbx";
            if (!File.Exists(npcPath)) { Debug.LogWarning("[TotoRun] SuspectNPC.fbx not present yet; skipping SuspectNPC bake."); return; }
            var importer = (ModelImporter)AssetImporter.GetAtPath(npcPath);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();

            var clips = AssetDatabase.LoadAllAssetsAtPath(npcPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToList();
            string ctrlPath = Anim + "SuspectNPC_Animator.controller";
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (!ctrl)
            {
                ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
                ctrl.AddParameter("AnimState", AnimatorControllerParameterType.Int);
            }
            var sm = ctrl.layers[0].stateMachine;
            for (int i = 0; i < SuspectMotions.Length; i++)
            {
                string label = SuspectMotions[i];
                var srcClip = clips.FirstOrDefault(x => x.name.Split('|').Last() == label);
                if (srcClip == null) throw new Exception("Missing SuspectNPC clip: " + label);
                var c = Object.Instantiate(srcClip);
                c.name = "Suspect_" + label;
                c.hideFlags = HideFlags.None;
                var cfg = AnimationUtility.GetAnimationClipSettings(c);
                cfg.loopTime = (i == 0 || i == 1 || i == 3 || i == 5 || i == 6 || i == 7);
                AnimationUtility.SetAnimationClipSettings(c, cfg);
                var clip = Persist(c, Anim + c.name + ".anim");
                var state = sm.states.Select(x => x.state).FirstOrDefault(x => x.name == label);
                if (!state)
                {
                    state = sm.AddState(label, new Vector3(320 + (i % 2) * 260, 60 + (i / 2) * 80, 0));
                    if (i == 0) sm.defaultState = state;
                    var t = sm.AddAnyStateTransition(state);
                    t.canTransitionToSelf = false;
                    t.hasExitTime = false;
                    t.hasFixedDuration = true;
                    t.duration = 0.08f;
                    t.AddCondition(AnimatorConditionMode.Equals, i, "AnimState");
                }
                state.motion = clip;
                EditorUtility.SetDirty(state);
            }
            EditorUtility.SetDirty(ctrl);

            var root = new GameObject("Suspect_NPC");
            var inst = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(npcPath), root.transform);
            inst.name = "SuspectNPC";
            inst.transform.localRotation = Quaternion.identity;
            var anim = inst.GetComponent<Animator>() ?? inst.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            foreach (var r in inst.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.sharedMaterials = r.sharedMaterials.Select(x => AssetDatabase.LoadAssetAtPath<Material>(Mat + x.name + ".mat") ?? x).ToArray();
                r.updateWhenOffscreen = true;
            }
            Directory.CreateDirectory(Base + "Prefabs/Characters");
            PrefabUtility.SaveAsPrefabAsset(root, Art + "SuspectNPC.prefab");
            PrefabUtility.SaveAsPrefabAsset(root, Base + "Prefabs/Characters/Suspect_NPC.prefab");
            Object.DestroyImmediate(root);
            Debug.Log("[TotoRun] Baked SuspectNPC prefab with " + SuspectMotions.Length + " skeletal animations.");
        }

        static void BakeMinotaur()
        {
            string bossPath = Source + "HongQuan/Minotaur.fbx";
            if (!File.Exists(bossPath)) { Debug.LogWarning("[TotoRun] Minotaur.fbx not present yet; skipping Boss bake."); return; }
            var importer = (ModelImporter)AssetImporter.GetAtPath(bossPath);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();

            var clips = AssetDatabase.LoadAllAssetsAtPath(bossPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToList();
            string ctrlPath = Anim + "Minotaur_Animator.controller";
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (!ctrl)
            {
                ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
                ctrl.AddParameter("AnimState", AnimatorControllerParameterType.Int);
            }
            var sm = ctrl.layers[0].stateMachine;
            for (int i = 0; i < BossMotions.Length; i++)
            {
                string label = BossMotions[i];
                var srcClip = clips.FirstOrDefault(x => x.name.Split('|').Last() == label);
                if (srcClip == null) throw new Exception("Missing Minotaur clip: " + label);
                var c = Object.Instantiate(srcClip);
                c.name = "Boss_" + label;
                c.hideFlags = HideFlags.None;
                var cfg = AnimationUtility.GetAnimationClipSettings(c);
                cfg.loopTime = (i == 0 || i == 1 || i == 3 || i == 9 || i == 13 || i == 14);
                AnimationUtility.SetAnimationClipSettings(c, cfg);
                var clip = Persist(c, Anim + c.name + ".anim");
                var state = sm.states.Select(x => x.state).FirstOrDefault(x => x.name == label);
                if (!state)
                {
                    state = sm.AddState(label, new Vector3(320 + (i % 2) * 260, 60 + (i / 2) * 80, 0));
                    if (i == 0) sm.defaultState = state;
                    var t = sm.AddAnyStateTransition(state);
                    t.canTransitionToSelf = false;
                    t.hasExitTime = false;
                    t.hasFixedDuration = true;
                    t.duration = 0.08f;
                    t.AddCondition(AnimatorConditionMode.Equals, i, "AnimState");
                }
                state.motion = clip;
                EditorUtility.SetDirty(state);
            }
            EditorUtility.SetDirty(ctrl);

            var root = new GameObject("Minotaur_Boss");
            var inst = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(bossPath), root.transform);
            inst.name = "Minotaur";
            inst.transform.localRotation = Quaternion.identity;
            var anim = inst.GetComponent<Animator>() ?? inst.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            foreach (var r in inst.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.sharedMaterials = r.sharedMaterials.Select(x => AssetDatabase.LoadAssetAtPath<Material>(Mat + x.name + ".mat") ?? x).ToArray();
                r.updateWhenOffscreen = true;
            }
            Directory.CreateDirectory(Base + "Prefabs/Characters");
            PrefabUtility.SaveAsPrefabAsset(root, Art + "Minotaur.prefab");
            PrefabUtility.SaveAsPrefabAsset(root, Base + "Prefabs/Characters/Minotaur_Boss.prefab");
            Object.DestroyImmediate(root);
            Debug.Log("[TotoRun] Baked Minotaur Boss prefab with " + BossMotions.Length + " skeletal animations.");
        }
        static partial void AttachEffects(TotoRigRefs rig);
        static void PreviewHero()
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
            var hero=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art+"Toto.prefab"));
            var sun=Object.FindFirstObjectByType<Light>();
            sun.transform.rotation=Quaternion.Euler(37,210,0);sun.intensity=1.08f;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.86f,.91f,1);RenderSettings.ambientEquatorColor=new Color(.72f,.74f,.78f);
            RenderSettings.ambientGroundColor=new Color(.57f,.49f,.52f);
            var cam=Camera.main;cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.33f,.63f,.7f);cam.fieldOfView=30;
            cam.transform.position=new Vector3(0,1.15f,4.2f);cam.transform.LookAt(Vector3.up*.92f);
            EditorSceneManager.SaveScene(scene,Base+"Scenes/20_Toto_Showcase.unity");
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
            ShaderUtil.allowAsyncCompilation=false;
            var animator=hero.GetComponentInChildren<Animator>();
            cam.Render();
            var skins=hero.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach(var label in new[]{"Front","Side","Back","ThreeQuarter","Run","Sprint","Jump","Slide","Celebrate","Death","Hit","Fall","Land"})
            {
                int i=Array.IndexOf(Motions,label);
                hero.transform.localRotation=Quaternion.Euler(0,label=="Front"?0:label=="Side"?90:label=="Back"?180:label=="ThreeQuarter"?36:63,0);
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Anim+"Motion_"+(i<0?"Idle":label)+".anim");
                clip.SampleAnimation(animator.gameObject,clip.length*(i==9?.95f:.24f));
                cam.fieldOfView=label=="Slide"?38:30;
                cam.transform.LookAt(Vector3.up*(label=="Slide"?.5f:.92f));
                var expression=hero.GetComponent<TotoRigRefs>().face;
                string mood=label switch { "Run" or "Sprint"=>"Happy","Jump" or "Fall"=>"Surprise","Death"=>"Tired","Celebrate"=>"Celebrate","Hit"=>"Hit",_=>""};
                for(int k=0;k<expression.sharedMesh.blendShapeCount;k++)
                    expression.SetBlendShapeWeight(k,mood!=""&&expression.sharedMesh.GetBlendShapeName(k).EndsWith(mood)?100:0);
                var baked=new List<GameObject>();
                foreach(var skin in skins)
                {
                    var copy=new GameObject("Baked");baked.Add(copy);copy.transform.SetParent(skin.transform,false);
                    var mesh=new Mesh();skin.BakeMesh(mesh);
                    copy.AddComponent<MeshFilter>().sharedMesh=mesh;
                    copy.AddComponent<MeshRenderer>().sharedMaterials=skin.sharedMaterials;
                    skin.enabled=false;
                }
                Debug.Log("pose "+label+" "+hero.GetComponent<TotoRigRefs>().armL.localRotation);
                cam.Render();
                TotoBuildPipeline.RenderCameraToPng(cam,840,960,"docs/QA/Toto_"+label+".png");
                foreach(var copy in baked) { Object.DestroyImmediate(copy.GetComponent<MeshFilter>().sharedMesh);Object.DestroyImmediate(copy); }
                foreach(var skin in skins)skin.enabled=true;
            }
        }
    }
}
