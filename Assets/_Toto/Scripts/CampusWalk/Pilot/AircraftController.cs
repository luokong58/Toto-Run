// Toto 快跑 V2.4 - 3D Aircraft assembly, Pilot Toto boarding/flight career lifecycle, live propeller/gear/yoke/trails, engine audio & 3 camera modes.
using System.Collections.Generic;
using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public enum AircraftCameraMode
    {
        Chase3P = 0,
        Cockpit1P = 1,
        WingHero = 2
    }

    public enum PilotBoardingPhase
    {
        WalkToPlane = 0,
        Boarding = 1,
        CockpitStartup = 2,
        Flying = 3,
        Celebration = 4,
        Disembark = 5
    }

    public sealed class AircraftController : MonoBehaviour
    {
        public const float BoardingWalkEnd = 0.65f;
        public const float BoardingClimbEnd = 1.25f;
        public const float BoardingTotalDuration = 1.80f;

        public string AircraftId { get; private set; }
        public AircraftCameraMode CameraMode { get; private set; }
        public PilotBoardingPhase BoardingPhase { get; private set; }
        public bool IsBoardingComplete { get { return BoardingPhase >= PilotBoardingPhase.Flying; } }

        public Transform AircraftRoot { get; private set; }
        public Transform PropellerPivot { get; private set; }
        public Transform PropellerPivotAlt { get; private set; }
        public Transform YokePivot { get; private set; }
        public Transform GearPivot { get; private set; }
        public TotoRigRefs TotoRig { get; private set; }
        public TotoCareerSystem Career { get; private set; }

        private Transform _visualRoot;
        private Transform _totoPivot;
        private readonly List<Renderer> _totoRenderers = new List<Renderer>(16);

        private TrailRenderer _wingTrailL;
        private TrailRenderer _wingTrailR;
        private Material _wingTrailMat;
        private AudioSource _engineAudio;

        private Vector3 _seatLocalPos = new Vector3(0f, 0.72f, 0.16f);
        private Vector3 _cockpitEyeLocalPos = new Vector3(0f, 1.84f, 0.44f);
        private float _wingHalfSpan = 4.95f;
        private Vector3 _gearBaseLocalPos;
        private Vector3 _gearBaseLocalScale = Vector3.one;
        private Quaternion _yokeBaseLocalRot = Quaternion.identity;

        private float _boardingTimer;
        private float _smoothedYokePitch;
        private float _smoothedYokeRoll;
        private float _camOrbitInitialized;
        private Vector3 _smoothCamPos;
        private Quaternion _smoothCamRot = Quaternion.identity;
        private bool _totoVisible = true;
        private bool _enginePaused;

        public void Initialize(string aircraftId, string playerSkinId, bool startAirborne)
        {
            AircraftId = string.IsNullOrEmpty(aircraftId) ? "skywing_trainer" : aircraftId;
            CameraMode = AircraftCameraMode.Chase3P;

            AircraftRoot = new GameObject("AircraftRoot").transform;
            AircraftRoot.SetParent(transform, false);

            BuildAircraftVisuals(AircraftId);
            BuildPilotToto(playerSkinId);
            BuildEngineAudio();

            if (startAirborne)
            {
                SkipBoarding();
            }
            else
            {
                BeginBoardingSequence();
            }
        }

        public void RebuildAircraft(string aircraftId)
        {
            string nextId = string.IsNullOrEmpty(aircraftId) ? "skywing_trainer" : aircraftId;
            if (nextId == AircraftId && _visualRoot != null) return;
            AircraftId = nextId;
            BuildAircraftVisuals(AircraftId);
            if (_totoPivot != null && IsBoardingComplete)
            {
                _totoPivot.localPosition = _seatLocalPos;
                _totoPivot.localRotation = Quaternion.identity;
            }
        }

        private void BuildAircraftVisuals(string aircraftId)
        {
            if (_visualRoot != null) Destroy(_visualRoot.gameObject);
            if (_wingTrailMat != null) { Destroy(_wingTrailMat); _wingTrailMat = null; }

            _visualRoot = new GameObject("AircraftVisuals").transform;
            _visualRoot.SetParent(AircraftRoot, false);

            PropellerPivot = null;
            PropellerPivotAlt = null;
            YokePivot = null;
            GearPivot = null;
            _seatLocalPos = new Vector3(0f, 0.72f, 0.16f);
            _cockpitEyeLocalPos = new Vector3(0f, 1.84f, 0.44f);
            _wingHalfSpan = aircraftId == "skywing_jetliner" ? 6.2f : 4.95f;

            bool isJetliner = aircraftId == "skywing_jetliner";
            string fuselageKey = isJetliner && Resources.Load<GameObject>("Art/Aircraft_Jetliner") != null
                ? "Aircraft_Jetliner"
                : "Aircraft_Fuselage";

            bool hasImportedFuselage = Resources.Load<GameObject>("Art/" + fuselageKey) != null;

            if (hasImportedFuselage)
            {
                var fuselage = CampusArt.Spawn(fuselageKey, _visualRoot);
                Bounds fuseBounds = ComputeLocalBounds(fuselage, _visualRoot);
                if (fuseBounds.size.x > 4f) _wingHalfSpan = fuseBounds.extents.x * 0.96f;

                if (isJetliner && fuselageKey == "Aircraft_Jetliner")
                {
                    // SkyWing Jetliner is a self-contained twin-engine airliner with integral gear & engines.
                    _seatLocalPos = new Vector3(0.00f, 1.32f, 2.35f);
                    _cockpitEyeLocalPos = new Vector3(0.00f, 2.52f, 2.68f);
                }
                else
                {
                    // Exact verified Unity local coordinates from ArtSource/TrainerAircraft.blend:
                    // Seat root=(0, 0.35, 0.15), Yoke=(0, 0.65, 0.75), Prop=(0, 1.14, 3.52), Gear=(0, 0.46, 0.15).
                    _seatLocalPos = new Vector3(0.00f, 0.35f, 0.15f);
                    _cockpitEyeLocalPos = new Vector3(0.00f, 1.32f, -0.08f);

                    if (Resources.Load<GameObject>("Art/Aircraft_CockpitInterior") != null)
                        CampusArt.Spawn("Aircraft_CockpitInterior", _visualRoot);

                    if (Resources.Load<GameObject>("Art/Aircraft_CanopyGlass") != null)
                        CampusArt.Spawn("Aircraft_CanopyGlass", _visualRoot);

                    if (Resources.Load<GameObject>("Art/Aircraft_ControlYoke") != null)
                    {
                        var yPivot = new GameObject("YokePivot").transform;
                        yPivot.SetParent(_visualRoot, false);
                        yPivot.localPosition = new Vector3(0.00f, 0.65f, 0.75f);
                        CampusArt.Spawn("Aircraft_ControlYoke", yPivot);
                        YokePivot = yPivot;
                        _yokeBaseLocalRot = YokePivot.localRotation;
                    }

                    if (Resources.Load<GameObject>("Art/Aircraft_Propeller") != null)
                    {
                        var pPivot = new GameObject("PropellerPivot").transform;
                        pPivot.SetParent(_visualRoot, false);
                        pPivot.localPosition = new Vector3(0.00f, 1.14f, 3.52f);
                        CampusArt.Spawn("Aircraft_Propeller", pPivot);
                        PropellerPivot = pPivot;
                    }

                    if (Resources.Load<GameObject>("Art/Aircraft_LandingGear") != null)
                    {
                        var gPivot = new GameObject("GearPivot").transform;
                        gPivot.SetParent(_visualRoot, false);
                        gPivot.localPosition = new Vector3(0.00f, 0.46f, 0.15f);
                        CampusArt.Spawn("Aircraft_LandingGear", gPivot);
                        GearPivot = gPivot;
                        _gearBaseLocalPos = GearPivot.localPosition;
                        _gearBaseLocalScale = GearPivot.localScale;
                    }
                }
            }
            else
            {
                BuildFallbackCartoonAircraft(_visualRoot, isJetliner);
            }

            BuildWingtipTrails(_visualRoot, isJetliner);
        }

        private void BuildFallbackCartoonAircraft(Transform root, bool isJetliner)
        {
            Color bodyCol = isJetliner ? new Color(0.95f, 0.97f, 1.00f) : new Color(0.96f, 0.97f, 0.99f);
            Color stripeCol = isJetliner ? new Color(0.08f, 0.32f, 0.78f) : new Color(0.10f, 0.56f, 0.92f);
            Color accentCol = isJetliner ? new Color(0.98f, 0.74f, 0.14f) : new Color(0.90f, 0.24f, 0.18f);
            Color darkCol = new Color(0.14f, 0.17f, 0.22f);
            Color cabinCol = new Color(0.18f, 0.22f, 0.28f);
            Color metalCol = new Color(0.76f, 0.80f, 0.86f);
            Color screenCol = new Color(0.12f, 0.82f, 0.96f);

            var bodyMat = ProceduralMeshUtil.GetMaterial(isJetliner ? "AirJetBody" : "AirBody", bodyCol, 0.45f, 0.1f);
            var stripeMat = ProceduralMeshUtil.GetMaterial(isJetliner ? "AirJetStripe" : "AirStripe", stripeCol, 0.45f, 0.15f);
            var accentMat = ProceduralMeshUtil.GetMaterial(isJetliner ? "AirJetAccent" : "AirAccent", accentCol, 0.50f, 0.15f);
            var darkMat = ProceduralMeshUtil.GetMaterial("AirDark", darkCol, 0.30f);
            var cabinMat = ProceduralMeshUtil.GetMaterial("AirCabin", cabinCol, 0.25f);
            var metalMat = ProceduralMeshUtil.GetMaterial("AirMetal", metalCol, 0.70f, 0.55f);
            var screenMat = ProceduralMeshUtil.GetMaterial("AirAvionics", screenCol, 0.85f, 0.1f, false, screenCol * 0.6f);
            var glassMat = ProceduralMeshUtil.GetMaterial("AirCanopyGlass", new Color(0.55f, 0.84f, 1.0f, 0.26f), 0.92f, 0.05f, true);

            float lenScale = isJetliner ? 1.20f : 1.0f;
            float wingSpan = isJetliner ? 12.4f : 9.9f;
            _wingHalfSpan = wingSpan * 0.5f;

            // 1. Fuselage & Nose Cowling
            var fuse = new GameObject("Aircraft_Fuselage");
            fuse.transform.SetParent(root, false);
            ProceduralMeshUtil.CreatePart(fuse.transform, "LowerHull",
                ProceduralMeshUtil.CreateBoxMesh("AirLowerHull", new Vector3(1.56f, 0.88f, 4.4f * lenScale), 0.92f, 0.96f),
                bodyMat, new Vector3(0f, 1.12f, 0.15f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(fuse.transform, "NoseCone",
                ProceduralMeshUtil.CreateBoxMesh("AirNose", new Vector3(1.36f, 0.84f, 1.85f * lenScale), 0.62f, 0.72f),
                stripeMat, new Vector3(0f, 1.16f, 2.75f * lenScale), Vector3.zero);
            ProceduralMeshUtil.CreatePart(fuse.transform, "TailBoom",
                ProceduralMeshUtil.CreateBoxMesh("AirTail", new Vector3(1.18f, 0.74f, 3.1f * lenScale), 0.58f, 0.78f),
                bodyMat, new Vector3(0f, 1.24f, -2.95f * lenScale), Vector3.zero);
            ProceduralMeshUtil.CreatePart(fuse.transform, "SideStripeL",
                ProceduralMeshUtil.CreateBoxMesh("AirStripeL", new Vector3(0.06f, 0.24f, 5.8f * lenScale)),
                accentMat, new Vector3(-0.79f, 1.18f, -0.35f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(fuse.transform, "SideStripeR",
                ProceduralMeshUtil.CreateBoxMesh("AirStripeR", new Vector3(0.06f, 0.24f, 5.8f * lenScale)),
                accentMat, new Vector3(0.79f, 1.18f, -0.35f), Vector3.zero);

            // Main Wings + Winglets
            ProceduralMeshUtil.CreatePart(fuse.transform, "MainWing",
                ProceduralMeshUtil.CreateBoxMesh("AirMainWing", new Vector3(wingSpan, 0.18f, 1.88f), 0.94f, 0.84f),
                bodyMat, new Vector3(0f, 0.96f, 0.40f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(fuse.transform, "WingStripeL",
                ProceduralMeshUtil.CreateBoxMesh("AirWingStrL", new Vector3(wingSpan * 0.42f, 0.195f, 0.34f)),
                stripeMat, new Vector3(-wingSpan * 0.25f, 0.965f, 0.68f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(fuse.transform, "WingStripeR",
                ProceduralMeshUtil.CreateBoxMesh("AirWingStrR", new Vector3(wingSpan * 0.42f, 0.195f, 0.34f)),
                stripeMat, new Vector3(wingSpan * 0.25f, 0.965f, 0.68f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(fuse.transform, "WingletL",
                ProceduralMeshUtil.CreateBoxMesh("AirWingletL", new Vector3(0.12f, 0.68f, 0.78f), 0.7f, 0.6f),
                accentMat, new Vector3(-_wingHalfSpan, 1.24f, 0.25f), new Vector3(0f, 0f, 16f));
            ProceduralMeshUtil.CreatePart(fuse.transform, "WingletR",
                ProceduralMeshUtil.CreateBoxMesh("AirWingletR", new Vector3(0.12f, 0.68f, 0.78f), 0.7f, 0.6f),
                accentMat, new Vector3(_wingHalfSpan, 1.24f, 0.25f), new Vector3(0f, 0f, -16f));

            // Horizontal & Vertical Stabilizers
            ProceduralMeshUtil.CreatePart(fuse.transform, "TailPlane",
                ProceduralMeshUtil.CreateBoxMesh("AirHStab", new Vector3(3.6f, 0.13f, 1.05f), 0.88f, 0.72f),
                bodyMat, new Vector3(0f, 1.48f, -4.10f * lenScale), Vector3.zero);
            ProceduralMeshUtil.CreatePart(fuse.transform, "TailFin",
                ProceduralMeshUtil.CreateBoxMesh("AirVStab", new Vector3(0.18f, 1.75f, 1.45f), 0.68f, 0.58f),
                stripeMat, new Vector3(0f, 2.22f, -3.95f * lenScale), new Vector3(-14f, 0f, 0f));
            ProceduralMeshUtil.CreatePart(fuse.transform, "TailStar",
                ProceduralMeshUtil.CreateStarMesh("AirTailStar", 0.26f, 0.11f, 0.22f),
                accentMat, new Vector3(0f, 2.38f, -3.95f * lenScale), new Vector3(0f, 90f, 0f));

            // Twin engine pods on Jetliner
            if (isJetliner)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    ProceduralMeshUtil.CreatePart(fuse.transform, side < 0 ? "EnginePodL" : "EnginePodR",
                        ProceduralMeshUtil.CreateCylinderMesh("AirJetPod", 0.44f, 0.40f, 1.85f, 14),
                        stripeMat, new Vector3(side * 2.45f, 0.78f, 0.65f), new Vector3(90f, 0f, 0f));
                }
            }

            // 2. Cockpit Interior (seat + detailed instrument dashboard + throttle quadrant)
            var cockpit = new GameObject("Aircraft_CockpitInterior");
            cockpit.transform.SetParent(root, false);
            ProceduralMeshUtil.CreatePart(cockpit.transform, "SeatCushion",
                ProceduralMeshUtil.CreateBoxMesh("AirSeatBase", new Vector3(0.76f, 0.16f, 0.68f)),
                cabinMat, new Vector3(0f, 0.78f, 0.12f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(cockpit.transform, "SeatBack",
                ProceduralMeshUtil.CreateBoxMesh("AirSeatBack", new Vector3(0.74f, 0.96f, 0.16f)),
                cabinMat, new Vector3(0f, 1.32f, -0.22f), new Vector3(-8f, 0f, 0f));
            ProceduralMeshUtil.CreatePart(cockpit.transform, "Dashboard",
                ProceduralMeshUtil.CreateBoxMesh("AirDash", new Vector3(1.32f, 0.52f, 0.52f), 0.92f, 0.85f),
                darkMat, new Vector3(0f, 1.36f, 1.38f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(cockpit.transform, "GlassAvionicsL",
                ProceduralMeshUtil.CreateBoxMesh("AirPfdL", new Vector3(0.42f, 0.24f, 0.04f)),
                screenMat, new Vector3(-0.28f, 1.42f, 1.12f), new Vector3(-16f, 0f, 0f));
            ProceduralMeshUtil.CreatePart(cockpit.transform, "GlassAvionicsR",
                ProceduralMeshUtil.CreateBoxMesh("AirPfdR", new Vector3(0.42f, 0.24f, 0.04f)),
                screenMat, new Vector3(0.28f, 1.42f, 1.12f), new Vector3(-16f, 0f, 0f));
            ProceduralMeshUtil.CreatePart(cockpit.transform, "ThrottleLever",
                ProceduralMeshUtil.CreateBoxMesh("AirThrottle", new Vector3(0.14f, 0.18f, 0.08f)),
                accentMat, new Vector3(0.42f, 1.24f, 0.88f), new Vector3(18f, 0f, 0f));

            // 3. Control Yoke (pivots live with pitch & roll!)
            var yokePivotGo = new GameObject("YokePivot");
            yokePivotGo.transform.SetParent(root, false);
            yokePivotGo.transform.localPosition = new Vector3(0f, 1.08f, 1.06f);
            YokePivot = yokePivotGo.transform;
            _yokeBaseLocalRot = Quaternion.identity;
            ProceduralMeshUtil.CreatePart(YokePivot, "YokeColumn",
                ProceduralMeshUtil.CreateCylinderMesh("AirYokeCol", 0.045f, 0.04f, 0.34f, 10),
                metalMat, new Vector3(0f, 0.16f, 0f), new Vector3(-12f, 0f, 0f));
            ProceduralMeshUtil.CreatePart(YokePivot, "YokeBar",
                ProceduralMeshUtil.CreateBoxMesh("AirYokeBar", new Vector3(0.52f, 0.06f, 0.06f)),
                darkMat, new Vector3(0f, 0.32f, -0.04f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(YokePivot, "YokeGripL",
                ProceduralMeshUtil.CreateBoxMesh("AirYokeGripL", new Vector3(0.06f, 0.22f, 0.06f)),
                accentMat, new Vector3(-0.24f, 0.38f, -0.04f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(YokePivot, "YokeGripR",
                ProceduralMeshUtil.CreateBoxMesh("AirYokeGripR", new Vector3(0.06f, 0.22f, 0.06f)),
                accentMat, new Vector3(0.24f, 0.38f, -0.04f), Vector3.zero);

            // 4. Translucent Glass Canopy (clear view of sunglasses Toto!)
            var canopy = new GameObject("Aircraft_CanopyGlass");
            canopy.transform.SetParent(root, false);
            var glassPart = ProceduralMeshUtil.CreatePart(canopy.transform, "CanopyBubble",
                ProceduralMeshUtil.CreateFacetedSphere("AirCanopyBubble", new Vector3(0.74f, 0.68f, 1.65f), 14, 8),
                glassMat, new Vector3(0f, 1.82f, 0.25f), Vector3.zero);
            var gr = glassPart.GetComponent<MeshRenderer>();
            if (gr != null) gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Sleek front canopy frame bow
            ProceduralMeshUtil.CreatePart(canopy.transform, "CanopyArch",
                ProceduralMeshUtil.CreateBoxMesh("AirCanopyArch", new Vector3(1.42f, 0.06f, 0.08f)),
                stripeMat, new Vector3(0f, 1.64f, 1.52f), Vector3.zero);

            // 5. Spinning Propeller (or Twin Jetliner Fans)
            var propGo = new GameObject("PropellerPivot");
            propGo.transform.SetParent(root, false);
            propGo.transform.localPosition = isJetliner
                ? new Vector3(-2.45f, 0.78f, 1.58f)
                : new Vector3(0f, 1.18f, 3.74f);
            PropellerPivot = propGo.transform;
            BuildPropellerBlades(PropellerPivot, isJetliner ? 0.36f : 1.05f, accentMat, darkMat);

            if (isJetliner)
            {
                var propR = new GameObject("PropellerPivotR");
                propR.transform.SetParent(root, false);
                propR.transform.localPosition = new Vector3(2.45f, 0.78f, 1.58f);
                PropellerPivotAlt = propR.transform;
                BuildPropellerBlades(PropellerPivotAlt, 0.36f, accentMat, darkMat);
            }

            // 6. Retractable Tricycle Landing Gear (top pivot at belly y = 0.76, tires touch y = 0.0)
            var gearGo = new GameObject("GearPivot");
            gearGo.transform.SetParent(root, false);
            gearGo.transform.localPosition = new Vector3(0f, 0.76f, 0f);
            GearPivot = gearGo.transform;
            _gearBaseLocalPos = GearPivot.localPosition;
            _gearBaseLocalScale = Vector3.one;

            // Nose gear
            ProceduralMeshUtil.CreatePart(GearPivot, "NoseStrut",
                ProceduralMeshUtil.CreateCylinderMesh("AirNoseStrut", 0.06f, 0.07f, 0.56f, 8),
                metalMat, new Vector3(0f, -0.28f, 2.35f * lenScale), Vector3.zero);
            ProceduralMeshUtil.CreatePart(GearPivot, "NoseWheel",
                ProceduralMeshUtil.CreateCylinderMesh("AirNoseWheel", 0.22f, 0.22f, 0.16f, 12),
                darkMat, new Vector3(0f, -0.54f, 2.35f * lenScale), new Vector3(0f, 0f, 90f));
            // Main left & right gear
            for (int s = -1; s <= 1; s += 2)
            {
                ProceduralMeshUtil.CreatePart(GearPivot, s < 0 ? "MainStrutL" : "MainStrutR",
                    ProceduralMeshUtil.CreateCylinderMesh("AirMainStrut", 0.07f, 0.08f, 0.62f, 8),
                    metalMat, new Vector3(s * 1.32f, -0.26f, -0.15f), new Vector3(0f, 0f, s * 16f));
                ProceduralMeshUtil.CreatePart(GearPivot, s < 0 ? "MainWheelL" : "MainWheelR",
                    ProceduralMeshUtil.CreateCylinderMesh("AirMainWheel", 0.27f, 0.27f, 0.20f, 12),
                    darkMat, new Vector3(s * 1.48f, -0.49f, -0.15f), new Vector3(0f, 0f, 90f));
            }
        }

        private static void BuildPropellerBlades(Transform hub, float bladeRadius, Material spinnerMat, Material bladeMat)
        {
            ProceduralMeshUtil.CreatePart(hub, "Spinner",
                ProceduralMeshUtil.CreateFacetedSphere("AirSpinner", new Vector3(0.20f, 0.20f, 0.34f), 10, 6),
                spinnerMat, new Vector3(0f, 0f, 0.10f), Vector3.zero);
            for (int i = 0; i < 3; i++)
            {
                float ang = i * 120f;
                var arm = new GameObject("Blade_" + i);
                arm.transform.SetParent(hub, false);
                arm.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
                ProceduralMeshUtil.CreatePart(arm.transform, "Mesh",
                    ProceduralMeshUtil.CreateBoxMesh("AirBlade", new Vector3(0.14f, bladeRadius, 0.04f), 0.72f, 0.8f),
                    bladeMat, new Vector3(0f, bladeRadius * 0.5f, 0f), new Vector3(0f, 18f, 0f));
            }
        }

        private void BuildWingtipTrails(Transform parent, bool isJetliner)
        {
            Shader trShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
            _wingTrailMat = new Material(trShader);
            Color c = new Color(0.96f, 0.98f, 1.0f, 0.72f);
            _wingTrailMat.SetColor("_BaseColor", c);
            _wingTrailMat.color = c;
            _wingTrailMat.SetFloat("_Surface", 1f);
            _wingTrailMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _wingTrailMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _wingTrailMat.SetFloat("_ZWrite", 0f);
            _wingTrailMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _wingTrailMat.SetOverrideTag("RenderType", "Transparent");
            _wingTrailMat.renderQueue = 3090;

            float y = isJetliner ? 1.15f : 1.08f;
            _wingTrailL = CreateWingTrail(parent, "WingTrailL", new Vector3(-_wingHalfSpan, y, 0.05f));
            _wingTrailR = CreateWingTrail(parent, "WingTrailR", new Vector3(_wingHalfSpan, y, 0.05f));
        }

        private TrailRenderer CreateWingTrail(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.65f;
            tr.minVertexDistance = 0.35f;
            tr.startWidth = 0.18f;
            tr.endWidth = 0.02f;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            tr.sharedMaterial = _wingTrailMat;
            tr.emitting = false;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.84f, 0.94f, 1f), 1f) },
                new[] { new GradientAlphaKey(0.68f, 0f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = grad;
            return tr;
        }

        private void BuildPilotToto(string playerSkinId)
        {
            var pivotGo = new GameObject("PilotTotoPivot");
            pivotGo.transform.SetParent(AircraftRoot, false);
            _totoPivot = pivotGo.transform;

            TotoRig = TotoCharacterBuilder.BuildToto(_totoPivot, string.IsNullOrEmpty(playerSkinId) ? "toto_classic" : playerSkinId);
            TotoRig.transform.localScale = Vector3.one * 0.86f;

            // Bind TotoCareerSystem IN-PLACE on Toto's existing skeleton -> Pilot uniform + Aviator Sunglasses + Cap + Epaulettes!
            Career = TotoRig.gameObject.AddComponent<TotoCareerSystem>();
            Career.BindToToto(TotoRig, CareerRole.Pilot, false);

            CacheTotoRenderers();
        }

        private void CacheTotoRenderers()
        {
            _totoRenderers.Clear();
            if (_totoPivot == null) return;
            foreach (var r in _totoPivot.GetComponentsInChildren<Renderer>(true))
            {
                if (r != null) _totoRenderers.Add(r);
            }
        }

        private void BuildEngineAudio()
        {
            _engineAudio = gameObject.AddComponent<AudioSource>();
            _engineAudio.loop = true;
            _engineAudio.playOnAwake = false;
            _engineAudio.spatialBlend = 0f;
            var clip = Resources.Load<AudioClip>("Audio/sfx_plane_engine");
            if (clip != null)
            {
                _engineAudio.clip = clip;
                _engineAudio.volume = 0.22f;
                _engineAudio.pitch = 0.78f;
                _engineAudio.Play();
            }
        }

        public void BeginBoardingSequence()
        {
            BoardingPhase = PilotBoardingPhase.WalkToPlane;
            _boardingTimer = 0f;
            ClearWingTrails();
            UpdateTotoBoardingPose(0f);
        }

        public void SkipBoarding()
        {
            BoardingPhase = PilotBoardingPhase.Flying;
            _boardingTimer = BoardingTotalDuration;
            if (_totoPivot != null)
            {
                _totoPivot.localPosition = _seatLocalPos;
                _totoPivot.localRotation = Quaternion.identity;
            }
        }

        public void StartCelebration()
        {
            BoardingPhase = PilotBoardingPhase.Celebration;
            if (_totoPivot != null)
            {
                _totoPivot.localPosition = _seatLocalPos;
                _totoPivot.localRotation = Quaternion.identity;
            }
        }

        public void StartDisembark()
        {
            BoardingPhase = PilotBoardingPhase.Disembark;
            if (_totoPivot != null)
            {
                _totoPivot.localPosition = new Vector3(-1.55f, 0f, 0.35f);
                _totoPivot.localRotation = Quaternion.Euler(0f, -90f, 0f);
            }
        }

        public void ClearWingTrails()
        {
            if (_wingTrailL != null) _wingTrailL.Clear();
            if (_wingTrailR != null) _wingTrailR.Clear();
        }

        public void SetCameraMode(AircraftCameraMode mode)
        {
            CameraMode = mode;
            UpdateTotoVisibilityForCamera();
        }

        public AircraftCameraMode CycleCameraMode()
        {
            int next = ((int)CameraMode + 1) % 3;
            SetCameraMode((AircraftCameraMode)next);
            return CameraMode;
        }

        public void SetEnginePaused(bool paused)
        {
            _enginePaused = paused;
            if (_engineAudio == null || _engineAudio.clip == null) return;
            if (paused) _engineAudio.Pause();
            else _engineAudio.UnPause();
        }

        public void SyncAndAnimate(
            FlightPhysicsModel physics,
            FlightControlInput control,
            GameSettingsData settings,
            float dt)
        {
            if (physics == null) return;

            // 1. Sync world transform strictly from real aerodynamic FlightPhysicsModel!
            transform.position = new Vector3(physics.PosX, physics.PosY, physics.PosZ);
            transform.rotation = Quaternion.Euler(-physics.PitchDeg, physics.YawDeg, -physics.RollDeg);

            // 2. Advance Pilot Boarding & Career Animation Lifecycle
            if (BoardingPhase < PilotBoardingPhase.Flying)
            {
                _boardingTimer += dt;
                if (_boardingTimer < BoardingWalkEnd)
                    BoardingPhase = PilotBoardingPhase.WalkToPlane;
                else if (_boardingTimer < BoardingClimbEnd)
                    BoardingPhase = PilotBoardingPhase.Boarding;
                else if (_boardingTimer < BoardingTotalDuration)
                    BoardingPhase = PilotBoardingPhase.CockpitStartup;
                else
                    BoardingPhase = PilotBoardingPhase.Flying;
            }
            UpdateTotoBoardingPose(dt);
            DrivePilotCareerAnimation(physics, control, dt);

            // 3. Spin Propeller(s): 200 + throttle * 1600 deg/sec
            float propDegPerSec = BoardingPhase < PilotBoardingPhase.CockpitStartup
                ? 140f
                : (200f + physics.Throttle * 1600f);
            if (PropellerPivot != null)
                PropellerPivot.Rotate(0f, 0f, propDegPerSec * dt, Space.Self);
            if (PropellerPivotAlt != null)
                PropellerPivotAlt.Rotate(0f, 0f, -propDegPerSec * dt, Space.Self);

            // 4. Retract / Extend Landing Gear smoothly using GearDeploy (0..1)
            if (GearPivot != null)
            {
                float d = Mathf.Clamp01(physics.GearDeploy);
                GearPivot.gameObject.SetActive(d > 0.03f);
                GearPivot.localScale = new Vector3(
                    _gearBaseLocalScale.x,
                    Mathf.Max(0.05f, _gearBaseLocalScale.y * d),
                    _gearBaseLocalScale.z);
                GearPivot.localPosition = _gearBaseLocalPos + new Vector3(0f, (1f - d) * 0.28f, 0f);
            }

            // 5. Tilt Control Yoke live with pitch & roll input
            _smoothedYokePitch = Mathf.Lerp(_smoothedYokePitch, control.PitchInput, Mathf.Clamp01(dt * 12f));
            _smoothedYokeRoll = Mathf.Lerp(_smoothedYokeRoll, control.RollInput, Mathf.Clamp01(dt * 12f));
            if (YokePivot != null)
            {
                YokePivot.localRotation = _yokeBaseLocalRot * Quaternion.Euler(-_smoothedYokePitch * 18f, 0f, -_smoothedYokeRoll * 32f);
            }

            // 6. Wingtip air trails when airborne & flying briskly
            bool emitTrails = !physics.OnGround && physics.Airspeed > 26f;
            if (_wingTrailL != null) _wingTrailL.emitting = emitTrails;
            if (_wingTrailR != null) _wingTrailR.emitting = emitTrails;

            // 7. Modulate Engine Audio pitch & volume by throttle & airspeed
            UpdateEngineAudio(physics, settings);
        }

        private void UpdateTotoBoardingPose(float dt)
        {
            if (_totoPivot == null) return;

            if (BoardingPhase == PilotBoardingPhase.WalkToPlane)
            {
                float u = Mathf.Clamp01(_boardingTimer / BoardingWalkEnd);
                Vector3 startPos = new Vector3(-3.35f, 0f, 0.55f);
                Vector3 doorPos = new Vector3(-1.35f, 0f, 0.30f);
                _totoPivot.localPosition = Vector3.Lerp(startPos, doorPos, u);
                _totoPivot.localRotation = Quaternion.Euler(0f, 96f, 0f);
            }
            else if (BoardingPhase == PilotBoardingPhase.Boarding)
            {
                float u = Mathf.Clamp01((_boardingTimer - BoardingWalkEnd) / (BoardingClimbEnd - BoardingWalkEnd));
                Vector3 doorPos = new Vector3(-1.35f, 0f, 0.30f);
                Vector3 pos = Vector3.Lerp(doorPos, _seatLocalPos, u);
                pos.y += Mathf.Sin(u * Mathf.PI) * 0.72f;
                _totoPivot.localPosition = pos;
                _totoPivot.localRotation = Quaternion.Slerp(Quaternion.Euler(0f, 96f, 0f), Quaternion.identity, u);
            }
            else if (BoardingPhase != PilotBoardingPhase.Disembark)
            {
                _totoPivot.localPosition = _seatLocalPos;
                _totoPivot.localRotation = Quaternion.identity;
            }
        }

        private void DrivePilotCareerAnimation(FlightPhysicsModel physics, FlightControlInput control, float dt)
        {
            if (Career == null || Career.CareerAnim == null) return;

            PilotAnimState anim;
            float speedRatio = Mathf.Clamp01(physics.Airspeed / 55f);
            float bankLean = 0f;

            switch (BoardingPhase)
            {
                case PilotBoardingPhase.WalkToPlane:
                    anim = PilotAnimState.WalkToPlane;
                    speedRatio = 0.55f;
                    break;
                case PilotBoardingPhase.Boarding:
                    anim = PilotAnimState.Board;
                    speedRatio = 0.45f;
                    break;
                case PilotBoardingPhase.CockpitStartup:
                    anim = PilotAnimState.OperateInstruments;
                    speedRatio = 0.3f;
                    break;
                case PilotBoardingPhase.Celebration:
                    anim = PilotAnimState.Celebrate;
                    speedRatio = 0.6f;
                    break;
                case PilotBoardingPhase.Disembark:
                    anim = PilotAnimState.Disembark;
                    speedRatio = 0.4f;
                    break;
                default:
                    bool activeControl = !physics.OnGround ||
                        Mathf.Abs(control.PitchInput) > 0.05f ||
                        Mathf.Abs(control.RollInput) > 0.05f ||
                        Mathf.Abs(control.YawInput) > 0.05f ||
                        physics.Throttle > 0.25f;
                    anim = activeControl ? PilotAnimState.ControlYoke : PilotAnimState.SeatedIdle;
                    bankLean = -physics.RollDeg * 0.45f;
                    break;
            }

            Career.CareerAnim.UpdatePilot(anim, speedRatio, bankLean, dt);
        }

        private void UpdateEngineAudio(FlightPhysicsModel physics, GameSettingsData settings)
        {
            if (_engineAudio == null || _engineAudio.clip == null) return;
            if (_enginePaused) return;
            if (!_engineAudio.isPlaying) _engineAudio.Play();

            float master = settings != null ? settings.MasterVolume : 0.85f;
            float sfx = settings != null ? settings.SfxVolume : 0.90f;
            float baseVol = BoardingPhase < PilotBoardingPhase.CockpitStartup ? 0.10f : (0.14f + physics.Throttle * 0.24f);
            _engineAudio.volume = Mathf.Clamp01(master * sfx * baseVol);
            float jetBoost = AircraftId == "skywing_jetliner" ? 0.16f : 0f;
            _engineAudio.pitch = Mathf.Clamp(0.72f + physics.Throttle * 0.82f + Mathf.Clamp01(physics.Airspeed / 95f) * 0.26f + jetBoost, 0.65f, 1.95f);
        }

        public void UpdateCamera(Camera cam, FlightPhysicsModel physics, float lookYawOffset, float lookPitchOffset, float dt, bool snap = false)
        {
            if (cam == null || physics == null) return;

            UpdateTotoVisibilityForCamera();

            // During WalkToPlane / Boarding, frame a crisp hero shot showing sunglasses Toto striding up & boarding the cockpit!
            if (BoardingPhase < PilotBoardingPhase.CockpitStartup && CameraMode == AircraftCameraMode.Chase3P)
            {
                Vector3 boardCamPos = transform.TransformPoint(new Vector3(-5.8f, 2.75f, 4.4f));
                Vector3 boardLook = transform.TransformPoint(new Vector3(-0.85f, 1.45f, 0.35f));
                if (boardCamPos.y < 1.1f) boardCamPos.y = 1.1f;
                ApplyCameraPose(cam, boardCamPos, Quaternion.LookRotation(boardLook - boardCamPos, Vector3.up), 54f, dt, snap || _camOrbitInitialized < 0.5f, 8f);
                _camOrbitInitialized = 1f;
                return;
            }

            if (CameraMode == AircraftCameraMode.Cockpit1P)
            {
                Vector3 eyePos = transform.TransformPoint(_cockpitEyeLocalPos);
                Quaternion lookRot = transform.rotation * Quaternion.Euler(14f + lookPitchOffset, lookYawOffset, 0f);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 72f, snap ? 1f : Mathf.Clamp01(dt * 10f));
                cam.transform.SetPositionAndRotation(eyePos, lookRot);
                _smoothCamPos = eyePos;
                _smoothCamRot = lookRot;
                _camOrbitInitialized = 1f;
                return;
            }

            if (CameraMode == AircraftCameraMode.WingHero)
            {
                // Front-quarter hero angle showcasing Toto in Aviator Sunglasses inside the translucent glass cockpit!
                Quaternion orbit = Quaternion.Euler(lookPitchOffset * 0.5f, lookYawOffset * 0.7f, 0f);
                Vector3 localOffset = orbit * new Vector3(-3.85f, 2.55f, 3.45f);
                Vector3 desiredPos = transform.TransformPoint(localOffset);
                if (desiredPos.y < 0.9f) desiredPos.y = 0.9f;
                Vector3 target = transform.TransformPoint(new Vector3(0f, 1.65f, 0.25f));
                Quaternion desiredRot = Quaternion.LookRotation(target - desiredPos, Vector3.up);
                ApplyCameraPose(cam, desiredPos, desiredRot, 48f, dt, snap || _camOrbitInitialized < 0.5f, 11f);
                _camOrbitInitialized = 1f;
                return;
            }

            // Default: Chase3P behind-tail cinematic camera with speed pullback & mouse look orbit
            float speedPull = Mathf.Clamp01(physics.Airspeed / 70f) * 2.4f;
            float dist = (AircraftId == "skywing_jetliner" ? 13.5f : 11.4f) + speedPull;
            float height = 3.55f + Mathf.Clamp(physics.PitchDeg * 0.04f, -0.8f, 1.0f);

            Quaternion chaseOrbit = Quaternion.Euler(lookPitchOffset, physics.YawDeg + lookYawOffset, 0f);
            Vector3 offset = chaseOrbit * new Vector3(0f, height, -dist);
            Vector3 chasePos = transform.position + offset;
            if (chasePos.y < 1.15f) chasePos.y = 1.15f;

            Vector3 chaseFocus = transform.position + transform.forward * 4.5f + Vector3.up * 1.65f;
            Quaternion chaseRot = Quaternion.LookRotation(chaseFocus - chasePos, Vector3.up);
            float targetFov = 58f + Mathf.Clamp01(physics.Airspeed / 75f) * 8f;
            ApplyCameraPose(cam, chasePos, chaseRot, targetFov, dt, snap || _camOrbitInitialized < 0.5f, 9.5f);
            _camOrbitInitialized = 1f;
        }

        private void ApplyCameraPose(Camera cam, Vector3 pos, Quaternion rot, float fov, float dt, bool snap, float followSpeed)
        {
            if (snap)
            {
                _smoothCamPos = pos;
                _smoothCamRot = rot;
                cam.fieldOfView = fov;
            }
            else
            {
                float t = 1f - Mathf.Exp(-followSpeed * dt);
                _smoothCamPos = Vector3.Lerp(_smoothCamPos, pos, t);
                _smoothCamRot = Quaternion.Slerp(_smoothCamRot, rot, t);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, t);
            }
            cam.transform.SetPositionAndRotation(_smoothCamPos, _smoothCamRot);
        }

        private void UpdateTotoVisibilityForCamera()
        {
            bool shouldShow = CameraMode != AircraftCameraMode.Cockpit1P;
            if (shouldShow == _totoVisible) return;
            _totoVisible = shouldShow;
            for (int i = 0; i < _totoRenderers.Count; i++)
            {
                if (_totoRenderers[i] != null) _totoRenderers[i].enabled = shouldShow;
            }
        }

        private static Transform MountWithPivot(GameObject part, Transform parent, string pivotName, float heightFraction)
        {
            Bounds b = ComputeLocalBounds(part, parent);
            var pivotGo = new GameObject(pivotName);
            pivotGo.transform.SetParent(parent, false);
            if (b.size.sqrMagnitude > 0.001f && b.center.magnitude > 0.20f)
            {
                Vector3 pivotPos = new Vector3(b.center.x, Mathf.Lerp(b.min.y, b.max.y, heightFraction), b.center.z);
                pivotGo.transform.localPosition = pivotPos;
                part.transform.SetParent(pivotGo.transform, false);
                part.transform.localPosition = -pivotPos;
            }
            else
            {
                pivotGo.transform.localPosition = part.transform.localPosition;
                part.transform.SetParent(pivotGo.transform, false);
                part.transform.localPosition = Vector3.zero;
            }
            return pivotGo.transform;
        }

        private static Bounds ComputeLocalBounds(GameObject go, Transform relativeTo)
        {
            bool hasAny = false;
            Bounds result = new Bounds(Vector3.zero, Vector3.zero);
            if (go == null) return result;
            var filters = go.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                Mesh m = filters[i].sharedMesh;
                if (m == null) continue;
                Bounds mb = m.bounds;
                Matrix4x4 toRel = relativeTo.worldToLocalMatrix * filters[i].transform.localToWorldMatrix;
                Vector3 c = mb.center;
                Vector3 e = mb.extents;
                for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 p = toRel.MultiplyPoint3x4(c + new Vector3(e.x * sx, e.y * sy, e.z * sz));
                    if (!hasAny) { result = new Bounds(p, Vector3.zero); hasAny = true; }
                    else result.Encapsulate(p);
                }
            }
            return result;
        }

        public static string CameraModeLabel(AircraftCameraMode mode)
        {
            switch (mode)
            {
                case AircraftCameraMode.Cockpit1P: return "驾驶舱";
                case AircraftCameraMode.WingHero: return "机翼特写";
                default: return "追尾";
            }
        }

        private void OnDestroy()
        {
            if (_wingTrailMat != null) Destroy(_wingTrailMat);
        }
    }
}
