// Toto 快跑 - ScriptableObject config for runtime & Inspector tuning.
using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    [CreateAssetMenu(fileName = "CampusGameConfig", menuName = "TotoRun/Campus Game Config")]
    public sealed class CampusGameConfigSO : ScriptableObject
    {
        [Header("跑道与移动")]
        public float laneWidth = 2.6f;
        public float laneChangeTime = 0.16f;
        public float gravity = 32f;
        public float jumpHeight = 1.45f;
        public float slideDuration = 0.72f;
        public float inputBufferTime = 0.20f;

        [Header("速度与难度")]
        public float startSpeed = 10f;
        public float maxSpeed = 23f;
        public float speedRampDistance = 2600f;
        public float minReactionTime = 0.60f;

        [Header("收集物与道具（车厘子主题）")]
        public float pickupRadius = 0.95f;
        public float magnetRadius = 11f;
        public float magnetDuration = 10f;
        public float cherryBoostDuration = 12f;
        public int cherryBoostMultiplier = 2;

        public RunConfig ToRunConfig(bool tutorialEnabled)
        {
            return new RunConfig
            {
                LaneWidth = laneWidth,
                LaneChangeTime = laneChangeTime,
                Gravity = gravity,
                JumpHeight = jumpHeight,
                SlideDuration = slideDuration,
                InputBufferTime = inputBufferTime,
                StartSpeed = startSpeed,
                MaxSpeed = maxSpeed,
                SpeedRampDistance = speedRampDistance,
                MinReactionTime = minReactionTime,
                PickupRadius = pickupRadius,
                MagnetRadius = magnetRadius,
                MagnetDuration = magnetDuration,
                CherryBoostDuration = cherryBoostDuration,
                CherryBoostMultiplier = cherryBoostMultiplier,
                Tutorial = tutorialEnabled,
            };
        }
    }
}
