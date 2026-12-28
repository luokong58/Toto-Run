// Toto 快跑 V2.4 - Pure C# 5 MissionEvidenceSystem: clue collection & suspect identification state (zero UnityEngine dependency).
using System;
using System.Collections.Generic;

namespace Toto.Sim
{
    /// <summary>Single inspectable evidence clue or stolen training briefcase in the tactical precinct.</summary>
    public sealed class EvidenceClue
    {
        public string ClueId;
        public string Title;
        public string Description;
        public float X;
        public float Z;
        public float Radius;
        public bool Collected;
        public bool RevealsSuspectIdentity;
        public bool IsBriefcase;

        public EvidenceClue()
        {
            ClueId = "";
            Title = "";
            Description = "";
            Radius = 3.8f;
        }

        public EvidenceClue(string clueId, string title, string description, float x, float z, float radius, bool revealsSuspectIdentity, bool isBriefcase)
        {
            ClueId = clueId;
            Title = title;
            Description = description;
            X = x;
            Z = z;
            Radius = radius > 0.5f ? radius : 3.8f;
            Collected = false;
            RevealsSuspectIdentity = revealsSuspectIdentity;
            IsBriefcase = isBriefcase;
        }
    }

    /// <summary>Tracks field evidence collection and unlocks suspect identity confirmation.</summary>
    public sealed class MissionEvidenceSystem
    {
        public List<EvidenceClue> Clues { get; private set; }
        public int RequiredCluesToIdentify { get; private set; }
        public bool IsSuspectIdentified { get; private set; }
        public string LastIdentifiedReason { get; private set; }

        public MissionEvidenceSystem()
        {
            Clues = new List<EvidenceClue>();
            RequiredCluesToIdentify = 0;
            IsSuspectIdentified = false;
            LastIdentifiedReason = "";
        }

        public int TotalCount
        {
            get { return Clues != null ? Clues.Count : 0; }
        }

        public int CollectedCount
        {
            get
            {
                if (Clues == null) return 0;
                int count = 0;
                for (int i = 0; i < Clues.Count; i++)
                {
                    if (Clues[i] != null && Clues[i].Collected) count++;
                }
                return count;
            }
        }

        public bool AllCollected
        {
            get { return TotalCount > 0 && CollectedCount >= TotalCount; }
        }

        public void Reset(List<EvidenceClue> clues, int requiredToIdentify, bool initiallyIdentified)
        {
            Clues = clues != null ? clues : new List<EvidenceClue>();
            RequiredCluesToIdentify = requiredToIdentify < 0 ? 0 : requiredToIdentify;
            IsSuspectIdentified = initiallyIdentified;
            LastIdentifiedReason = initiallyIdentified ? "警务指挥中心已核验演练目标身份" : "";
        }

        /// <summary>Finds the closest uncollected clue to (px, pz) and returns its XZ distance.</summary>
        public EvidenceClue FindNearestUncollected(float px, float pz, out float bestDistance)
        {
            bestDistance = float.MaxValue;
            EvidenceClue best = null;
            if (Clues == null) return null;

            for (int i = 0; i < Clues.Count; i++)
            {
                EvidenceClue c = Clues[i];
                if (c == null || c.Collected) continue;
                float d = PatrolRouteData.Distance2D(px, pz, c.X, c.Z);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = c;
                }
            }
            return best;
        }

        /// <summary>Checks whether an uncollected clue is currently within interaction range without mutating state.</summary>
        public bool HasCollectibleNear(float px, float pz, float maxRange, out EvidenceClue clue)
        {
            clue = null;
            if (Clues == null) return false;

            float bestDist = float.MaxValue;
            for (int i = 0; i < Clues.Count; i++)
            {
                EvidenceClue c = Clues[i];
                if (c == null || c.Collected) continue;
                float effRadius = maxRange > 0f ? Math.Max(c.Radius, maxRange) : c.Radius;
                float d = PatrolRouteData.Distance2D(px, pz, c.X, c.Z);
                if (d <= effRadius && d < bestDist)
                {
                    bestDist = d;
                    clue = c;
                }
            }
            return clue != null;
        }

        /// <summary>Collects the nearest uncollected clue within its radius and updates suspect identification state.</summary>
        public bool CollectNear(float px, float pz, out EvidenceClue clue)
        {
            return CollectNear(px, pz, 0f, out clue);
        }

        /// <summary>Collects the nearest uncollected clue within max(clue.Radius, minRange) and updates identification state.</summary>
        public bool CollectNear(float px, float pz, float minRange, out EvidenceClue clue)
        {
            if (!HasCollectibleNear(px, pz, minRange, out clue))
                return false;

            clue.Collected = true;
            if (!IsSuspectIdentified)
            {
                if (clue.RevealsSuspectIdentity)
                {
                    IsSuspectIdentified = true;
                    LastIdentifiedReason = "关键物证锁定目标：" + clue.Title;
                }
                else if (RequiredCluesToIdentify > 0 && CollectedCount >= RequiredCluesToIdentify)
                {
                    IsSuspectIdentified = true;
                    LastIdentifiedReason = string.Format("已集齐 {0} 条关键线索，确认演练目标身份！", CollectedCount);
                }
            }
            return true;
        }

        /// <summary>Marks the suspect identified via direct visual scan / close-range verification.</summary>
        public void MarkSuspectIdentifiedByVisualScan(string reason)
        {
            IsSuspectIdentified = true;
            LastIdentifiedReason = string.IsNullOrEmpty(reason) ? "目视核验确认虚构演练目标身份" : reason;
        }
    }
}
