// Toto 快跑 V2.4 - CareerCostumeController: swaps uniforms & career accessories IN-PLACE on Toto's EXISTING skeleton, mesh & Animator (NEVER recreates the character!).
using System.Collections.Generic;
using UnityEngine;

namespace Toto.Runtime
{
    public sealed class CareerCostumeController : MonoBehaviour
    {
        public CareerRole ActiveRole { get; private set; }
        public TotoRigRefs Rig { get; private set; }
        public GameObject ActiveHandProp { get; private set; }

        private readonly Dictionary<SkinnedMeshRenderer, Material[]> _originalMaterials = new Dictionary<SkinnedMeshRenderer, Material[]>();
        private readonly List<GameObject> _spawnedAccessories = new List<GameObject>();
        private Transform _chestBone;
        private bool _initialized;

        public void Bind(TotoRigRefs rig)
        {
            if (rig == null) return;
            if (_initialized && Rig == rig) return;

            Rig = rig;
            _originalMaterials.Clear();
            ClearAccessories();

            foreach (var smr in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var orig = smr.sharedMaterials;
                var copy = new Material[orig.Length];
                for (int i = 0; i < orig.Length; i++) copy[i] = orig[i];
                _originalMaterials[smr] = copy;
            }

            _chestBone = FindBone(rig.transform, "Chest") ?? rig.spine ?? rig.hips;
            if (rig.head == null) rig.head = FindBone(rig.transform, "Head");
            if (rig.rightHand == null) rig.rightHand = FindBone(rig.transform, "RightHand");
            if (rig.leftHand == null) rig.leftHand = FindBone(rig.transform, "LeftHand");

            _initialized = true;
            ActiveRole = CareerRole.Default;
        }

        /// <summary>Applies a career identity in-place on the existing Toto rig without destroying or recreating Toto!</summary>
        public void ApplyCareer(CareerRole role, bool equipHandProp = true)
        {
            if (!_initialized || Rig == null) return;

            RestoreOriginalMaterials();
            ClearAccessories();
            ActiveRole = role;

            var def = CareerCatalog.Get(role);
            if (def == null || role == CareerRole.Default) return;

            // 1. In-place material swap on Toto's existing SkinnedMeshRenderers
            if (def.OverrideUniformMaterials)
            {
                Shader toon = Shader.Find("Toto/ToonLit") ?? Shader.Find("Universal Render Pipeline/Lit");
                foreach (var kv in _originalMaterials)
                {
                    var smr = kv.Key;
                    if (smr == null) continue;
                    var orig = kv.Value;
                    var next = new Material[orig.Length];
                    for (int i = 0; i < orig.Length; i++)
                    {
                        Material m = orig[i];
                        string key = m != null ? m.name : "";
                        if (key.StartsWith("Shirt")) next[i] = MakeUniformMat("Shirt_" + def.CareerId, def.ShirtColor, toon);
                        else if (key.StartsWith("Shorts")) next[i] = MakeUniformMat("Shorts_" + def.CareerId, def.ShortsColor, toon);
                        else if (key.StartsWith("Shoes")) next[i] = MakeUniformMat("Shoes_" + def.CareerId, def.ShoesColor, toon);
                        else if (key.StartsWith("Star")) next[i] = MakeUniformMat("Star_" + def.CareerId, def.StarColor, toon);
                        else next[i] = m;
                    }
                    smr.sharedMaterials = next;
                }
            }

            // 2. Attach career accessories cleanly onto Toto's existing bones (Head / Chest / Hips / RightHand)!
            if (def.AccessoryKeys != null)
            {
                for (int i = 0; i < def.AccessoryKeys.Length; i++)
                {
                    string key = def.AccessoryKeys[i];
                    if (!equipHandProp && (key == "Gear_PoliceBlaster" || key == "Badm_Racket")) continue;
                    AttachAccessory(key);
                }
            }
        }

        public void RestoreDefault()
        {
            ApplyCareer(CareerRole.Default, false);
        }

        public void SetHandPropVisible(bool visible)
        {
            if (ActiveHandProp != null) ActiveHandProp.SetActive(visible);
        }

        private void AttachAccessory(string key)
        {
            Transform parent = null;
            Vector3 localPos = Vector3.zero;
            Vector3 localEuler = Vector3.zero;
            Vector3 localScale = Vector3.one;

            switch (key)
            {
                case "Gear_PilotSunglasses":
                    parent = Rig.head;
                    // Head bone head is at y=0.89; Toto's eye bridge is at y=1.303 (+0.413 along Head bone +Y) and z=+0.49 forward!
                    localPos = new Vector3(0f, 0.415f, 0.495f);
                    localEuler = Vector3.zero;
                    localScale = Vector3.one * 1.04f;
                    break;
                case "Gear_PilotCap":
                    parent = Rig.head;
                    localPos = new Vector3(0f, 0.805f, 0.03f);
                    localEuler = new Vector3(-6f, 0f, 0f);
                    break;
                case "Gear_PilotEpaulettes":
                    parent = _chestBone;
                    localPos = new Vector3(0f, 0.06f, 0f);
                    localEuler = Vector3.zero;
                    break;
                case "Gear_PoliceCap":
                    parent = Rig.head;
                    localPos = new Vector3(0f, 0.810f, 0.035f);
                    localEuler = new Vector3(-5f, 0f, 0f);
                    break;
                case "Gear_PoliceBadgeBelt":
                    parent = _chestBone;
                    localPos = new Vector3(0f, -0.02f, 0f);
                    localEuler = Vector3.zero;
                    break;
                case "Gear_PoliceBlaster":
                    parent = Rig.rightHand;
                    localPos = new Vector3(0.01f, 0.05f, 0.03f);
                    localEuler = new Vector3(-86f, 0f, 0f);
                    break;
                case "Badm_Racket":
                    parent = Rig.rightHand;
                    localPos = new Vector3(0f, 0.02f, 0.04f);
                    localEuler = new Vector3(78f, 0f, 0f);
                    break;
                default:
                    parent = _chestBone;
                    break;
            }
            if (parent == null) return;

            GameObject go;
            if (Resources.Load<GameObject>("Art/" + key) != null)
            {
                go = CampusArt.Spawn(key, parent);
            }
            else
            {
                go = BuildFallbackAccessory(key, parent);
            }

            if (go == null) return;
            go.name = "CareerAcc_" + key;
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            _spawnedAccessories.Add(go);

            if (key == "Gear_PoliceBlaster" || key == "Badm_Racket")
                ActiveHandProp = go;
        }

        private void RestoreOriginalMaterials()
        {
            foreach (var kv in _originalMaterials)
            {
                if (kv.Key != null) kv.Key.sharedMaterials = kv.Value;
            }
        }

        private void ClearAccessories()
        {
            for (int i = 0; i < _spawnedAccessories.Count; i++)
            {
                if (_spawnedAccessories[i] != null) Destroy(_spawnedAccessories[i]);
            }
            _spawnedAccessories.Clear();
            ActiveHandProp = null;
        }

        private static Material MakeUniformMat(string key, Color tint, Shader toon)
        {
            var mat = ProceduralMeshUtil.GetMaterial(key, tint, 0.34f);
            if (toon != null && mat.shader != toon)
            {
                mat.shader = toon;
                mat.SetColor("_BaseColor", tint);
            }
            return mat;
        }

        private static Transform FindBone(Transform root, string boneName)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == boneName) return t;
            return null;
        }

        /// <summary>Graceful low-poly procedural fallback used ONLY if CareerGear.fbx has not been baked yet.</summary>
        private static GameObject BuildFallbackAccessory(string key, Transform parent)
        {
            var root = new GameObject("Fallback_" + key);
            root.transform.SetParent(parent, false);
            var gold = ProceduralMeshUtil.GetMaterial("FB_Gold", new Color(0.98f, 0.80f, 0.16f), 0.7f, 0.6f);
            var lens = ProceduralMeshUtil.GetMaterial("FB_ShadeLens", new Color(0.06f, 0.08f, 0.12f), 0.9f, 0.3f);
            var navy = ProceduralMeshUtil.GetMaterial("FB_Navy", new Color(0.08f, 0.15f, 0.32f), 0.35f);
            var red = ProceduralMeshUtil.GetMaterial("FB_TieRed", new Color(0.76f, 0.14f, 0.14f), 0.3f);

            switch (key)
            {
                case "Gear_PilotSunglasses":
                    ProceduralMeshUtil.CreatePart(root.transform, "LensL", ProceduralMeshUtil.CreateBoxMesh("SL_L", new Vector3(0.28f, 0.17f, 0.04f)), lens, new Vector3(-0.18f, 0f, 0.02f), Vector3.zero);
                    ProceduralMeshUtil.CreatePart(root.transform, "LensR", ProceduralMeshUtil.CreateBoxMesh("SL_R", new Vector3(0.28f, 0.17f, 0.04f)), lens, new Vector3(0.18f, 0f, 0.02f), Vector3.zero);
                    ProceduralMeshUtil.CreatePart(root.transform, "Bridge", ProceduralMeshUtil.CreateBoxMesh("SL_B", new Vector3(0.14f, 0.03f, 0.03f)), gold, new Vector3(0f, 0.05f, 0.02f), Vector3.zero);
                    break;
                case "Gear_PilotCap":
                case "Gear_PoliceCap":
                    ProceduralMeshUtil.CreatePart(root.transform, "Crown", ProceduralMeshUtil.CreateCylinderMesh("CapCrown", 0.44f, 0.48f, 0.18f, 16), navy, new Vector3(0f, 0.08f, 0f), Vector3.zero);
                    ProceduralMeshUtil.CreatePart(root.transform, "Visor", ProceduralMeshUtil.CreateBoxMesh("CapVisor", new Vector3(0.56f, 0.03f, 0.28f)), lens, new Vector3(0f, 0f, 0.42f), new Vector3(12f, 0f, 0f));
                    ProceduralMeshUtil.CreatePart(root.transform, "Emblem", ProceduralMeshUtil.CreateStarMesh("CapStar", 0.09f, 0.04f, 0.03f), gold, new Vector3(0f, 0.10f, 0.46f), Vector3.zero);
                    break;
                case "Gear_PilotEpaulettes":
                    ProceduralMeshUtil.CreatePart(root.transform, "EpL", ProceduralMeshUtil.CreateBoxMesh("EpL", new Vector3(0.14f, 0.04f, 0.10f)), gold, new Vector3(-0.22f, 0.11f, 0f), Vector3.zero);
                    ProceduralMeshUtil.CreatePart(root.transform, "EpR", ProceduralMeshUtil.CreateBoxMesh("EpR", new Vector3(0.14f, 0.04f, 0.10f)), gold, new Vector3(0.22f, 0.11f, 0f), Vector3.zero);
                    ProceduralMeshUtil.CreatePart(root.transform, "Tie", ProceduralMeshUtil.CreateBoxMesh("Tie", new Vector3(0.07f, 0.26f, 0.03f)), red, new Vector3(0f, -0.02f, 0.17f), Vector3.zero);
                    break;
                case "Gear_PoliceBadgeBelt":
                    ProceduralMeshUtil.CreatePart(root.transform, "Badge", ProceduralMeshUtil.CreateStarMesh("PolBadge", 0.08f, 0.035f, 0.03f), gold, new Vector3(-0.11f, 0.06f, 0.18f), Vector3.zero);
                    ProceduralMeshUtil.CreatePart(root.transform, "Belt", ProceduralMeshUtil.CreateBoxMesh("PolBelt", new Vector3(0.54f, 0.08f, 0.36f)), lens, new Vector3(0f, -0.22f, 0f), Vector3.zero);
                    break;
                case "Gear_PoliceBlaster":
                    ProceduralMeshUtil.CreatePart(root.transform, "Barrel", ProceduralMeshUtil.CreateBoxMesh("PolGun", new Vector3(0.07f, 0.10f, 0.30f)), navy, new Vector3(0f, 0.04f, 0.12f), Vector3.zero);
                    ProceduralMeshUtil.CreatePart(root.transform, "Tip", ProceduralMeshUtil.CreateBoxMesh("PolTip", new Vector3(0.08f, 0.08f, 0.06f)), gold, new Vector3(0f, 0.04f, 0.28f), Vector3.zero);
                    break;
            }
            return root;
        }

        private void OnDestroy()
        {
            ClearAccessories();
        }
    }
}
