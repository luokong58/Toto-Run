using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public static class ObstacleFactory
    {
        public static GameObject CreateObstacle(ObstacleKind kind, Transform parent)
        {
            return CampusArt.Spawn("Obstacle_"+kind,parent);
        }
    }
}
