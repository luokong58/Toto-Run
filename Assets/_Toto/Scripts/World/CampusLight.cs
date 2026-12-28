// Toto 快跑 V2.1 - Unified URP lighting, stylized sky presets, bloom/ACES grading & arena atmosphere.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Toto.Runtime
{
    public static class CampusLight
    {
        static UniversalRenderPipelineAsset profile;
        static int level = 2;

        public static void Quality(int q)
        {
            level = Mathf.Clamp(q, 0, 3);
            if (!profile && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset source)
                profile = Object.Instantiate(source);
            if (!profile) return;
            QualitySettings.renderPipeline = profile;
            profile.shadowDistance = new float[] { 30f, 52f, 75f, 105f }[level];
            profile.shadowCascadeCount = level >= 2 ? 4 : 2;
            profile.msaaSampleCount = level >= 2 ? 4 : (level == 0 ? 1 : 2);
            profile.renderScale = level == 0 ? 0.85f : 1.0f;
            profile.supportsHDR = true;
            QualitySettings.lodBias = new float[] { 0.65f, 0.9f, 1.15f, 1.5f }[level];
        }

        public static void Day(Camera cam)
        {
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 520f;
            cam.allowHDR = true;

            var sun = FindOrCreateSun();
            sun.color = new Color(1.0f, 0.965f, 0.89f);
            sun.intensity = 1.32f;
            sun.transform.rotation = Quaternion.Euler(44f, -32f, 0f);
            ConfigureShadows(sun, 0.72f);

            var sky = CampusArt.Surface("SkyDay");
            if (sky != null)
            {
                var inst = new Material(sky);
                inst.SetColor("_Zenith", new Color(0.10f, 0.46f, 0.88f, 1f));
                inst.SetColor("_Horizon", new Color(0.84f, 0.95f, 1.0f, 1f));
                inst.SetColor("_SunColor", new Color(1.0f, 0.95f, 0.78f, 1f));
                inst.SetVector("_SunDir", -sun.transform.forward);
                RenderSettings.skybox = inst;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.76f, 0.88f, 1.0f);
            RenderSettings.ambientEquatorColor = new Color(0.68f, 0.74f, 0.82f);
            RenderSettings.ambientGroundColor = new Color(0.56f, 0.49f, 0.44f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 42f;
            RenderSettings.fogEndDistance = 210f;
            RenderSettings.fogColor = new Color(0.78f, 0.90f, 0.96f);

            ApplyPostProcessing(cam, contrast: 12f, saturation: 14f, bloomThreshold: 0.98f, bloomIntensity: 0.28f, vignetteIntensity: 0.14f, warmShift: 2f);
            EnsureReflectionProbe(new Vector3(22f, 4f, -49f), new Vector3(500f, 110f, 865f), 0.55f);

            // Drifting sunlit blossom petals & golden sun-motes during live PlayMode (kept clear during Editor batch previews)
            if (Application.isPlaying && GameObject.Find(CampusAtmosphereFx.CampusPetalsName) == null)
            {
                var playerGo = GameObject.Find("TotoPlayer") ?? GameObject.Find("TotoWalkPlayer");
                Transform follow = playerGo != null ? playerGo.transform : (cam != null ? cam.transform : null);
                CampusAtmosphereFx.SpawnCampusPetals(null, follow);
            }
        }

        /// <summary>Vibrant championship indoor stadium lighting for Badminton Arena (bright overhead spotlights + crisp court contrast).</summary>
        public static void BadmintonHall(Camera cam)
        {
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 180f;
            cam.allowHDR = true;

            var sun = FindOrCreateSun();
            sun.color = new Color(0.98f, 0.99f, 1.0f);
            sun.intensity = 1.38f;
            sun.transform.rotation = Quaternion.Euler(58f, -24f, 0f);
            ConfigureShadows(sun, 0.60f);

            var sky = CampusArt.Surface("SkyDay");
            if (sky != null)
            {
                var inst = new Material(sky);
                inst.SetColor("_Zenith", new Color(0.08f, 0.16f, 0.28f, 1f));
                inst.SetColor("_Horizon", new Color(0.18f, 0.34f, 0.48f, 1f));
                inst.SetColor("_SunColor", new Color(0.75f, 0.92f, 1.0f, 1f));
                inst.SetVector("_SunDir", new Vector4(0f, 1f, 0f, 0f));
                RenderSettings.skybox = inst;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.84f, 0.92f, 1.0f);
            RenderSettings.ambientEquatorColor = new Color(0.66f, 0.76f, 0.84f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.54f, 0.44f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 24f;
            RenderSettings.fogEndDistance = 78f;
            RenderSettings.fogColor = new Color(0.16f, 0.27f, 0.38f);

            // Overhead stadium floodlights for crisp specular court highlights
            SpawnArenaPointLight("StadiumLight_NW", new Vector3(-4.5f, 8.8f, 4.5f), new Color(0.96f, 0.98f, 1.0f), 14f, 22f);
            SpawnArenaPointLight("StadiumLight_NE", new Vector3(4.5f, 8.8f, 4.5f), new Color(0.96f, 0.98f, 1.0f), 14f, 22f);
            SpawnArenaPointLight("StadiumLight_SW", new Vector3(-4.5f, 8.8f, -4.5f), new Color(1.0f, 0.96f, 0.90f), 14f, 22f);
            SpawnArenaPointLight("StadiumLight_SE", new Vector3(4.5f, 8.8f, -4.5f), new Color(1.0f, 0.96f, 0.90f), 14f, 22f);

            ApplyPostProcessing(cam, contrast: 14f, saturation: 16f, bloomThreshold: 0.92f, bloomIntensity: 0.38f, vignetteIntensity: 0.18f, warmShift: 0f);
            EnsureReflectionProbe(new Vector3(0f, 4f, 0f), new Vector3(36f, 16f, 36f), 0.65f);

            // 8 overhead translucent volumetric LED spotlight cones descending toward the championship court
            if (GameObject.Find(CampusAtmosphereFx.StadiumBeamsName) == null)
                CampusAtmosphereFx.SpawnStadiumLightBeams(null);
        }

        /// <summary>Epic golden-hour sunset martial arts arena lighting for Hong Quan Challenge vs Minotaur.</summary>
        public static void HongQuanDojo(Camera cam)
        {
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 260f;
            cam.allowHDR = true;

            var sun = FindOrCreateSun();
            sun.color = new Color(1.0f, 0.80f, 0.52f);
            sun.intensity = 1.55f;
            sun.transform.rotation = Quaternion.Euler(26f, -38f, 0f);
            ConfigureShadows(sun, 0.78f);

            var sky = CampusArt.Surface("SkyDay");
            if (sky != null)
            {
                var inst = new Material(sky);
                inst.SetColor("_Zenith", new Color(0.14f, 0.22f, 0.48f, 1f));
                inst.SetColor("_Horizon", new Color(0.98f, 0.62f, 0.34f, 1f));
                inst.SetColor("_SunColor", new Color(1.0f, 0.82f, 0.40f, 1f));
                inst.SetColor("_CloudTint", new Color(1.0f, 0.86f, 0.62f, 1f));
                inst.SetColor("_CloudShadow", new Color(0.46f, 0.34f, 0.54f, 1f));
                inst.SetVector("_SunDir", -sun.transform.forward);
                RenderSettings.skybox = inst;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.60f, 0.84f);
            RenderSettings.ambientEquatorColor = new Color(0.86f, 0.62f, 0.46f);
            RenderSettings.ambientGroundColor = new Color(0.44f, 0.30f, 0.24f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 26f;
            RenderSettings.fogEndDistance = 120f;
            RenderSettings.fogColor = new Color(0.88f, 0.58f, 0.42f);

            // Warm glowing brazier lights around the 14m octagonal combat platform
            for (int i = 0; i < 4; i++)
            {
                float ang = (i * 90f + 45f) * Mathf.Deg2Rad;
                SpawnArenaPointLight("DojoBrazier_" + i,
                    new Vector3(Mathf.Cos(ang) * 14.2f, 4.6f, Mathf.Sin(ang) * 14.2f),
                    new Color(1.0f, 0.54f, 0.16f), 18f, 18f);
            }

            ApplyPostProcessing(cam, contrast: 18f, saturation: 18f, bloomThreshold: 0.88f, bloomIntensity: 0.46f, vignetteIntensity: 0.22f, warmShift: 8f);
            EnsureReflectionProbe(new Vector3(0f, 4f, 0f), new Vector3(60f, 25f, 60f), 0.60f);

            // Rising golden-orange fire embers & incense sparks from the 8 octagonal stone braziers
            if (GameObject.Find(CampusAtmosphereFx.DojoEmbersName) == null)
                CampusAtmosphereFx.SpawnDojoEmbers(null);
        }

        private static Light FindOrCreateSun()
        {
            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
                if (lights[i].type == LightType.Directional) { RenderSettings.sun = lights[i]; return lights[i]; }
            var sun = new GameObject("CampusSun").AddComponent<Light>();
            sun.type = LightType.Directional;
            RenderSettings.sun = sun;
            return sun;
        }

        private static void ConfigureShadows(Light sun, float strength)
        {
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = strength;
            sun.shadowBias = 0.08f;
            sun.shadowNormalBias = 0.28f;
        }

        private static void SpawnArenaPointLight(string name, Vector3 pos, Color color, float intensity, float range)
        {
            if (GameObject.Find(name) != null) return;
            var go = new GameObject(name);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        private static void ApplyPostProcessing(Camera cam, float contrast, float saturation, float bloomThreshold, float bloomIntensity, float vignetteIntensity, float warmShift)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = level > 0;
            data.antialiasing = level >= 2 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;

            var vol = cam.gameObject.GetComponent<Volume>() ?? cam.gameObject.AddComponent<Volume>();
            vol.isGlobal = true;
            if (vol.profile == null) vol.profile = ScriptableObject.CreateInstance<VolumeProfile>();

            if (!vol.profile.TryGet(out ColorAdjustments grading)) grading = vol.profile.Add<ColorAdjustments>();
            grading.active = true;
            grading.contrast.Override(contrast);
            grading.saturation.Override(saturation);
            grading.postExposure.Override(0.08f);

            if (!vol.profile.TryGet(out WhiteBalance wb)) wb = vol.profile.Add<WhiteBalance>();
            wb.active = Mathf.Abs(warmShift) > 0.1f;
            wb.temperature.Override(warmShift);

            if (!vol.profile.TryGet(out Bloom bloom)) bloom = vol.profile.Add<Bloom>();
            bloom.active = true;
            bloom.threshold.Override(bloomThreshold);
            bloom.intensity.Override(bloomIntensity);
            bloom.scatter.Override(0.64f);

            if (!vol.profile.TryGet(out Vignette vig)) vig = vol.profile.Add<Vignette>();
            vig.active = vignetteIntensity > 0.01f;
            vig.intensity.Override(vignetteIntensity);
            vig.smoothness.Override(0.45f);

            if (!vol.profile.TryGet(out Tonemapping tone)) tone = vol.profile.Add<Tonemapping>();
            tone.active = true;
            tone.mode.Override(TonemappingMode.ACES);
        }

        private static void EnsureReflectionProbe(Vector3 pos, Vector3 size, float intensity)
        {
            if (GameObject.Find("Courtyard reflection")) return;
            var probe = new GameObject("Courtyard reflection").AddComponent<ReflectionProbe>();
            probe.transform.position = pos;
            probe.size = size;
            probe.resolution = 128;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.enabled = level > 1;
            probe.intensity = intensity;
        }
    }
}
