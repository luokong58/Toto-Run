using System;
using System.Linq;
using NUnit.Framework;
using Toto.Runtime;
using UnityEngine;

namespace Toto.Tests.EditMode
{
    public class InteriorTests
    {
        [TestCaseSource(nameof(Maps))]
        public void PublicRoomsMatchTheirCampusAndColliders(string id)
        {
            var sites=PublicBay.Load(id);
            Assert.That(sites.Length,Is.GreaterThan(0));
            Assert.AreEqual(1,sites.Count(b=>b.kind=="gym"));
            Assert.AreEqual(sites.Length,sites.Select(b=>b.id).Distinct().Count());
            foreach(var bay in sites)
            {
                Assert.IsTrue(bay.fictional);
                Assert.AreEqual(id,bay.campus);
                if(id.StartsWith("GuangdongPolice"))Assert.Less(bay.edge,0);
                Assert.GreaterOrEqual(bay.approach.Length,2);
                Assert.AreEqual(bay.id=="PNCS_BUILDING_TBD_03"?4:bay.floors*2,bay.rooms.Length);
                Assert.AreEqual(bay.id=="PNCS_BUILDING_TBD_03"?3:bay.floors==1?1:5,bay.doors.Length);
                var root=Resources.Load<GameObject>(bay.Resource);
                Assert.IsNotNull(root,bay.id);
                Assert.AreEqual(bay.boxes.Length+2*bay.doors.Length,root.GetComponentsInChildren<BoxCollider>().Length);
                foreach(var box in root.GetComponentsInChildren<BoxCollider>())
                {
                    Assert.AreEqual(26,box.gameObject.layer);
                    Assert.Greater(Mathf.Min(box.size.x,box.size.y,box.size.z),0);
                }
                for(int i=0;i<bay.floors;i++)
                    Assert.IsNotNull(root.transform.Find("Detail"+i),bay.id);
                if(bay.floors==2)
                {
                    var slope=bay.boxes.Single(b=>b.pitch!=0 && b.w>1);
                    Assert.That(Math.Abs(slope.pitch),Is.LessThan(45));
                    Assert.That(slope.h,Is.LessThan(.23f));
                    Assert.That(bay.depth-bay.ascentEnd,Is.GreaterThan(1.5f));
                    foreach(var rail in bay.boxes.Where(b=>b.pitch!=0 && b.h>1))
                    {
                        var angle=Mathf.Abs(rail.pitch)*Mathf.Deg2Rad;
                        var extent=.5f*(Mathf.Cos(angle)*rail.d+Mathf.Sin(angle)*rail.h);
                        Assert.GreaterOrEqual(rail.z-extent,bay.ascentStart-.002f,bay.id+" handrail clearance");
                        Assert.LessOrEqual(rail.z+extent,bay.ascentEnd+.002f,bay.id+" top turn");
                    }
                }
                var inside=bay.World(.6f,1.7f);
                Assert.IsTrue(bay.Contains(bay.Local(inside)));
                Assert.IsFalse(bay.Contains(bay.Local(bay.World(0,-2))));
            }
        }
        static string[] Maps=>MapRegistry.MapOrder;
    }
}
