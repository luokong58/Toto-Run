// Toto 快跑 V2.1 - Builds the rigged, multi-skin 3D Toto character (including Badminton, Hong Quan & Rival jerseys).
using UnityEngine;

namespace Toto.Runtime
{
    public static class TotoCharacterBuilder
    {
        private struct SkinPalette
        {
            public Color Skin, Dark, Shirt, Star, Shorts, Shoes;
        }

        private static SkinPalette GetPalette(string skinId)
        {
            switch (skinId)
            {
                case "toto_sport":
                    return new SkinPalette
                    {
                        Skin = new Color(0.84f, 0.67f, 0.59f),
                        Dark = new Color(0.12f, 0.10f, 0.09f),
                        Shirt = new Color(0.14f, 0.45f, 0.84f),
                        Star = new Color(0.98f, 0.85f, 0.14f),
                        Shorts = new Color(0.14f, 0.17f, 0.24f),
                        Shoes = new Color(0.88f, 0.22f, 0.18f),
                    };
                case "toto_scholar":
                    return new SkinPalette
                    {
                        Skin = new Color(0.84f, 0.67f, 0.59f),
                        Dark = new Color(0.12f, 0.10f, 0.09f),
                        Shirt = new Color(0.15f, 0.46f, 0.36f),
                        Star = new Color(0.98f, 0.84f, 0.20f),
                        Shorts = new Color(0.32f, 0.24f, 0.18f),
                        Shoes = new Color(0.24f, 0.18f, 0.14f),
                    };
                case "toto_champion":
                    return new SkinPalette
                    {
                        Skin = new Color(0.84f, 0.67f, 0.59f),
                        Dark = new Color(0.12f, 0.10f, 0.09f),
                        Shirt = new Color(0.72f, 0.09f, 0.22f),
                        Star = new Color(1.00f, 0.86f, 0.18f),
                        Shorts = new Color(0.94f, 0.78f, 0.18f),
                        Shoes = new Color(0.72f, 0.09f, 0.22f),
                    };
                case "toto_badminton":
                    return new SkinPalette
                    {
                        Skin = new Color(0.84f, 0.67f, 0.59f),
                        Dark = new Color(0.12f, 0.10f, 0.09f),
                        Shirt = new Color(0.08f, 0.64f, 0.88f), // crisp championship cyan jersey
                        Star = new Color(1.00f, 0.88f, 0.22f),
                        Shorts = new Color(0.95f, 0.97f, 1.00f), // pure white athletic shorts
                        Shoes = new Color(0.08f, 0.72f, 0.62f),
                    };
                case "toto_hongquan":
                    return new SkinPalette
                    {
                        Skin = new Color(0.84f, 0.67f, 0.59f),
                        Dark = new Color(0.12f, 0.10f, 0.09f),
                        Shirt = new Color(0.84f, 0.16f, 0.14f), // Lingnan martial crimson tunic
                        Star = new Color(1.00f, 0.82f, 0.16f),
                        Shorts = new Color(0.14f, 0.14f, 0.18f), // black kung-fu trousers
                        Shoes = new Color(0.14f, 0.12f, 0.12f),
                    };
                case "rival_badminton":
                    return new SkinPalette
                    {
                        Skin = new Color(0.84f, 0.67f, 0.59f),
                        Dark = new Color(0.12f, 0.10f, 0.09f),
                        Shirt = new Color(0.22f, 0.24f, 0.74f), // rival cobalt blue jersey
                        Star = new Color(1.00f, 0.58f, 0.12f),
                        Shorts = new Color(0.12f, 0.16f, 0.28f),
                        Shoes = new Color(0.96f, 0.44f, 0.14f),
                    };
                default:
                    return new SkinPalette
                    {
                        Skin = new Color(0.84f, 0.67f, 0.59f),
                        Dark = new Color(0.12f, 0.10f, 0.09f),
                        Shirt = new Color(0.79f, 0.24f, 0.16f),
                        Star = new Color(0.96f, 0.82f, 0.11f),
                        Shorts = new Color(0.20f, 0.36f, 0.20f),
                        Shoes = new Color(0.18f, 0.33f, 0.19f),
                    };
            }
        }

        public static TotoRigRefs BuildToto(Transform parent, string skinId = "toto_classic")
        {
            var pal = GetPalette(skinId);
            var rig = Object.Instantiate(Resources.Load<TotoRigRefs>("Art/Toto"), parent, false);
            // Resolve hand sockets if missing on legacy prefab
            if (rig.rightHand == null || rig.leftHand == null)
            {
                foreach (var t in rig.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "RightHand") rig.rightHand = t;
                    else if (t.name == "LeftHand") rig.leftHand = t;
                }
            }
            if (skinId != "toto_classic")
            {
                Shader toon = Shader.Find("Toto/ToonLit") ?? Shader.Find("Universal Render Pipeline/Lit");
                foreach (var renderer in rig.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var mats = renderer.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        string key = mats[i].name;
                        if (key != "Shirt" && key != "Shorts" && key != "Shoes" && key != "Star") continue;
                        var tint = key == "Shirt" ? pal.Shirt : (key == "Shorts" ? pal.Shorts : (key == "Shoes" ? pal.Shoes : pal.Star));
                        var mat = ProceduralMeshUtil.GetMaterial(key + "_" + skinId, tint, 0.34f);
                        if (toon != null && mat.shader != toon) { mat.shader = toon; mat.SetColor("_BaseColor", tint); }
                        mats[i] = mat;
                    }
                    renderer.sharedMaterials = mats;
                }
            }
            return rig;
        }
    }
}
