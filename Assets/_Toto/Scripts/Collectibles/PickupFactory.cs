using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public static class PickupFactory
    {
        public static GameObject CreatePickup(PickupKind kind, Transform parent)
        {
            return CampusArt.Spawn("Pickup_"+kind,parent);
        }
    }
}
