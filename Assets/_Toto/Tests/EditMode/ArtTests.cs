using System.Linq;
using UnityEngine;
using NUnit.Framework;
using Toto.Runtime;
using Toto.Sim;

namespace Toto.Tests.EditMode
{
    public class ArtTests
    {
        [Test]
        public void JointAndExpressionBindings()
        {
            var hero=Resources.Load<TotoRigRefs>("Art/Toto");
            var names=hero.GetComponentsInChildren<Transform>().Select(x=>x.name).ToArray();
            foreach(string joint in new[]{"Hips","Spine","Chest","Neck","Head"})
                CollectionAssert.Contains(names,joint);
            foreach(string side in new[]{"Left","Right"})
                foreach(string joint in new[]{"Arm","Forearm","Hand","UpperLeg","LowerLeg","Foot"})
                    CollectionAssert.Contains(names,side+joint);
            var face=hero.face.sharedMesh;
            Assert.AreEqual(6,face.blendShapeCount);
            foreach(var r in hero.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Assert.AreEqual(r.bones.Length,r.sharedMesh.bindposes.Length);
                Assert.AreEqual(r.sharedMaterials.Length,r.sharedMesh.subMeshCount);
            }
        }

        [Test]
        public void MotionBindsAndSlideFitsBelowBar()
        {
            var rig=Object.Instantiate(Resources.Load<TotoRigRefs>("Art/Toto"));
            var mesh=new Mesh();
            try
            {
                var a=rig.GetComponentInChildren<Animator>();
                var clips=a.runtimeAnimatorController.animationClips;
                Assert.AreEqual(62,clips.Length);
                var run=clips.Single(c=>c.name=="Motion_Run");
                run.SampleAnimation(a.gameObject,0);
                var start=rig.armL.localRotation;
                run.SampleAnimation(a.gameObject,run.length*.25f);
                Assert.Greater(Quaternion.Angle(start,rig.armL.localRotation),20);
                run.SampleAnimation(a.gameObject,run.length);
                Assert.Less(Quaternion.Angle(start,rig.armL.localRotation),.5f);
                var slide=clips.Single(c=>c.name=="Motion_Slide");
                for(int i=0;i<8;i++)
                {
                    slide.SampleAnimation(a.gameObject,slide.length*i/8);
                    foreach(var r in rig.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        r.BakeMesh(mesh);
                        float top=mesh.vertices.Max(v=>r.transform.TransformPoint(v).y);
                        Assert.Less(top+.04f,ObstacleCatalog.Get(ObstacleKind.Bar).Bottom+.03f,r.name+" height "+top);
                    }
                }
            }
            finally {Object.DestroyImmediate(mesh);Object.DestroyImmediate(rig.gameObject);}
        }

        [Test]
        public void ObstacleProxiesMatchSimulation()
        {
            foreach(ObstacleKind kind in System.Enum.GetValues(typeof(ObstacleKind)))
            {
                if(kind==ObstacleKind.None)continue;
                var p=Resources.Load<GameObject>("Art/Obstacle_"+kind);
                var box=p.GetComponent<BoxCollider>();var spec=ObstacleCatalog.Get(kind);
                Assert.IsTrue(box.isTrigger);
                Assert.AreEqual(spec.HalfWidth*2,box.size.x,.001);
                Assert.AreEqual(spec.Length,box.size.z,.001);
                Assert.AreEqual(spec.Bottom,box.center.y-box.size.y*.5f,.001);
                Assert.AreEqual(spec.Top,box.center.y+box.size.y*.5f,.001);
            }
            foreach(PickupKind kind in System.Enum.GetValues(typeof(PickupKind)))
                Assert.IsTrue(Resources.Load<GameObject>("Art/Pickup_"+kind).GetComponent<SphereCollider>().isTrigger);
        }

        [Test]
        public void EveryMappedBuildingHasAMeshAndDetailGroup()
        {
            var pairs = new[]
            {
                ("Maps/Haizhu/haizhu_campus", "Maps/Haizhu/haizhu_route"),
                ("Maps/ZhongkaiBaiyun/baiyun_campus", "Maps/ZhongkaiBaiyun/baiyun_route"),
                ("Maps/JiedongNo1/jiedong_no1_campus", "Maps/JiedongNo1/jiedong_no1_route"),
                ("Maps/GDPolice/Jiahe/gdpolice_jiahe_campus", "Maps/GDPolice/Jiahe/gdpolice_jiahe_route"),
                ("Maps/GDPolice/Binjiang/gdpolice_binjiang_campus", "Maps/GDPolice/Binjiang/gdpolice_binjiang_route"),
                ("Maps/JieyangZhenli/zhenli_campus", "Maps/JieyangZhenli/zhenli_route"),
                ("Maps/PuningChaosShi/chaoshi_campus", "Maps/PuningChaosShi/chaoshi_route"),
            };
            foreach (var (cPath, rPath) in pairs)
            {
                var map=CampusMapData.LoadFromJson(Resources.Load<TextAsset>(cPath).text,Resources.Load<TextAsset>(rPath).text);
                foreach(var b in map.Buildings)
                {
                    var p=Resources.Load<GameObject>("Art/"+b.Id);
                    Assert.IsTrue(p,b.Id);
                    Assert.Greater(p.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount,3);
                    Assert.GreaterOrEqual(p.GetComponent<LODGroup>().lodCount,1);
                }
                foreach(var g in map.Gates)
                {
                    var p=Resources.Load<GameObject>("Art/"+g.Id);
                    Assert.IsTrue(p,g.Id);
                    Assert.Greater(p.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount,3);
                }
            }
        }

        [Test]
        public void V21BadmintonAndHongQuanModelsAndMinotaurRigExist()
        {
            foreach (var key in new[] { "Badm_CourtFloor", "Badm_NetAssembly", "Badm_StadiumHall", "Badm_Racket", "Badm_Shuttlecock", "HQ_ArenaPlatform", "HQ_PerimeterRing", "HQ_PagodaBackdrop" })
            {
                var p = Resources.Load<GameObject>("Art/" + key);
                Assert.IsTrue(p != null, "Missing V2.1 arena/equipment prefab: " + key);
                Assert.Greater(p.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount, 10, key);
            }
            var boss = Resources.Load<GameObject>("Art/Minotaur");
            Assert.IsNotNull(boss, "Missing rigged Minotaur Boss prefab");
            var anim = boss.GetComponentInChildren<Animator>();
            Assert.IsNotNull(anim);
            Assert.AreEqual(17, anim.runtimeAnimatorController.animationClips.Length);
            var skins = boss.GetComponentsInChildren<SkinnedMeshRenderer>();
            Assert.GreaterOrEqual(skins.Length, 3);
            foreach (var r in skins) Assert.GreaterOrEqual(r.bones.Length, 20);
        }

        [Test]
        public void V24AircraftCareerGearAndSuspectNpcRigExist()
        {
            foreach (var key in new[]
            {
                "Aircraft_Fuselage", "Aircraft_CanopyGlass", "Aircraft_CockpitInterior",
                "Aircraft_ControlYoke", "Aircraft_Propeller", "Aircraft_LandingGear",
                "Aircraft_Jetliner", "Aircraft_AirportWorld", "Aircraft_SkyRing",
                "Gear_PilotSunglasses", "Gear_PilotCap", "Gear_PilotEpaulettes",
                "Gear_PoliceCap", "Gear_PoliceBadgeBelt", "Gear_PoliceBlaster",
                "Prop_Handcuffs", "Prop_EvidenceBriefcase", "Prop_EvidenceClue",
                "Prop_FlightPortalPlane", "Prop_PolicePortalBadge"
            })
            {
                var p = Resources.Load<GameObject>("Art/" + key);
                Assert.IsTrue(p != null, "Missing V2.4 aircraft/career gear prefab: " + key);
                Assert.Greater(p.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount, 8, key);
            }

            var suspect = Resources.Load<GameObject>("Art/SuspectNPC");
            Assert.IsNotNull(suspect, "Missing rigged SuspectNPC prefab");
            var anim = suspect.GetComponentInChildren<Animator>();
            Assert.IsNotNull(anim);
            Assert.AreEqual(8, anim.runtimeAnimatorController.animationClips.Length);
            var skins = suspect.GetComponentsInChildren<SkinnedMeshRenderer>();
            Assert.GreaterOrEqual(skins.Length, 2);
            foreach (var r in skins) Assert.GreaterOrEqual(r.bones.Length, 15);
        }
    }
}
