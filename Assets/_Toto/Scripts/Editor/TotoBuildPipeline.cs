// Toto 快跑 - Unity Editor menu & batchmode Windows x64 Release build pipeline.
#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Toto.Editor
{
    public static class TotoBuildPipeline
    {
        [MenuItem("TotoRun/1. Setup All Assets & V2.4 Scenes")]
        public static void SetupAll()
        {
            TotoEditorAssetBuilder.SetupEverything();
        }

        [MenuItem("TotoRun/2. Capture Unity Verification Screenshots")]
        public static void CaptureBlockoutTopDown()
        {
            bool prevAsync = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            try
            {
                // 1. Haizhu Main Gate + Statue + Admin Building Rotunda 3D URP landmark shot (warms URP pipeline)
                EditorSceneManager.OpenScene("Assets/_Toto/Scenes/12_HaizhuCampus_Landmarks.unity", OpenSceneMode.Single);
                RenderCameraToPng(Camera.main, 1600, 900, "Assets/_Toto/Maps/Haizhu/Traced/unity_landmarks_gate_view.png");

                // 2. Top-down Haizhu Campus 3D blockout (for comparison with jjc_plan_A.jpg)
                EditorSceneManager.OpenScene("Assets/_Toto/Scenes/10_HaizhuCampus_Blockout.unity", OpenSceneMode.Single);
                Toto.Runtime.ProceduralMeshUtil.ClearCache();
                var bo = UnityEngine.Object.FindFirstObjectByType<Toto.Runtime.CampusBlockoutBuilder>();
                if (bo != null)
                {
                    var map = Toto.Sim.CampusMapData.LoadFromJson(
                        File.ReadAllText("Assets/_Toto/Maps/Haizhu/Definitions/haizhu_campus.json"),
                        File.ReadAllText("Assets/_Toto/Maps/Haizhu/Route/haizhu_route.json"));
                    bo.Build(map, true);
                }
                var topCam = Camera.main;
                if (topCam != null)
                {
                    topCam.orthographic = false;
                    topCam.fieldOfView = 45f;
                    topCam.nearClipPlane = 5f;
                    topCam.farClipPlane = 2000f;
                    topCam.transform.position = new Vector3(-15f, 1080f, 20f);
                    topCam.transform.LookAt(new Vector3(-15f, 0f, 25f), Vector3.forward);
                }
                // Warm render once then capture
                if (topCam != null) topCam.Render();
                RenderCameraToPng(topCam, 1600, 2000, "Assets/_Toto/Maps/Haizhu/Traced/unity_blockout_topdown.png");

                // 3. Re-open Landmarks for Toto + Cherries close-up
                EditorSceneManager.OpenScene("Assets/_Toto/Scenes/12_HaizhuCampus_Landmarks.unity", OpenSceneMode.Single);

                // 3. In-engine URP close-up of 3D Toto + twin Cherries (车厘子) + Obstacles on Haizhu track
                var cam = Camera.main;
                if (cam != null)
                {
                    var stage = new GameObject("TempShowcase");
                    var toto = Toto.Runtime.TotoCharacterBuilder.BuildToto(stage.transform, "toto_classic");
                    toto.transform.position = new Vector3(36f, 0.04f, -124f);
                    toto.transform.rotation = Quaternion.Euler(0f, 155f, 0f);
                    var c1 = Toto.Runtime.PickupFactory.CreatePickup(Toto.Sim.PickupKind.Cherry, stage.transform);
                    c1.transform.position = new Vector3(33.4f, 0.95f, -120f);
                    var c2 = Toto.Runtime.PickupFactory.CreatePickup(Toto.Sim.PickupKind.GoldCherry, stage.transform);
                    c2.transform.position = new Vector3(38.6f, 0.95f, -120f);
                    var cone = Toto.Runtime.ObstacleFactory.CreateObstacle(Toto.Sim.ObstacleKind.Cone, stage.transform);
                    cone.transform.position = new Vector3(33.4f, 0.03f, -114f);
                    var bar = Toto.Runtime.ObstacleFactory.CreateObstacle(Toto.Sim.ObstacleKind.Bar, stage.transform);
                    bar.transform.position = new Vector3(36.0f, 0.03f, -110f);

                    cam.orthographic = false;
                    cam.fieldOfView = 45f;
                    cam.transform.position = new Vector3(37.5f, 2.5f, -130.5f);
                    cam.transform.LookAt(new Vector3(35.8f, 1.0f, -120f));
                    RenderCameraToPng(cam, 1600, 900, "Assets/_Toto/Maps/Haizhu/Traced/unity_toto_cherry_preview.png");
                    UnityEngine.Object.DestroyImmediate(stage);
                }
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = prevAsync;
            }
        }

        internal static void RenderCameraToPng(Camera cam, int width, int height, string outPath)
        {
            if (cam == null) { Debug.LogError("[TotoRun] Missing camera for " + outPath); return; }
            var rt = new RenderTexture(width, height, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);

            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log("[TotoRun] Captured Unity URP screenshot -> " + outPath);
        }

        [MenuItem("TotoRun/3. Build Windows x64 Release")]
        public static void BuildWindowsRelease()
        {
            ArtBake.Verify();
            BuildWindowsTo("Builds/Win64");
        }
        internal static void BuildWindowsTo(string buildDir)
        {
            Directory.CreateDirectory(buildDir);
            string exePath = Path.Combine(buildDir, "TotoRun.exe");

            var options = new BuildPlayerOptions
            {
                scenes = new[]
                {
                    "Assets/_Toto/Scenes/00_Bootstrap.unity",
                    "Assets/_Toto/Scenes/01_MainMenu.unity",
                    "Assets/_Toto/Scenes/11_HaizhuCampus_Gameplay.unity",
                    "Assets/_Toto/Scenes/13_HaizhuCampus_Walk.unity",
                    "Assets/_Toto/Scenes/21_JiedongNo1_Gameplay.unity",
                    "Assets/_Toto/Scenes/23_JiedongNo1_Walk.unity",
                    "Assets/_Toto/Scenes/31_GDPolice_Jiahe_Gameplay.unity",
                    "Assets/_Toto/Scenes/32_GDPolice_Jiahe_Walk.unity",
                    "Assets/_Toto/Scenes/35_GDPolice_Binjiang_Gameplay.unity",
                    "Assets/_Toto/Scenes/36_GDPolice_Binjiang_Walk.unity",
                    "Assets/_Toto/Scenes/41_JieyangZhenli_Gameplay.unity",
                    "Assets/_Toto/Scenes/42_JieyangZhenli_Walk.unity",
                    "Assets/_Toto/Scenes/51_PuningChaosShi_Gameplay.unity",
                    "Assets/_Toto/Scenes/52_PuningChaosShi_Walk.unity",
                    "Assets/_Toto/Scenes/61_ZhongkaiBaiyun_Gameplay.unity",
                    "Assets/_Toto/Scenes/62_ZhongkaiBaiyun_Walk.unity",
                    "Assets/_Toto/Scenes/80_BadmintonActivity.unity",
                    "Assets/_Toto/Scenes/81_HongQuanBossArena.unity",
                    "Assets/_Toto/Scenes/82_PilotFlightActivity.unity",
                    "Assets/_Toto/Scenes/83_PolicePatrolActivity.unity",
                    "Assets/_Toto/Scenes/90_TestTrack.unity",
                },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log(string.Format("[TotoRun] Windows x64 Release build SUCCEEDED: {0} ({1:F1} MB, {2:F1}s)",
                    exePath, summary.totalSize / (1024.0 * 1024.0), summary.totalTime.TotalSeconds));
            }
            else
            {
                Debug.LogError("[TotoRun] Windows x64 Release build FAILED: " + summary.result + " (errors=" + summary.totalErrors + ")");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }
    }
}
#endif
