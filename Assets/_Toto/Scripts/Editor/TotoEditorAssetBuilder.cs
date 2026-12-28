// Toto 快跑 V2.0 - Editor automation: creates URP Asset, 17-clip Animator, Prefabs, 6 MapDefinitions, and all 27 Unity scenes (Runner + Campus Walk + Blockout + Landmarks).
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Toto.Runtime;
using Toto.Sim;

namespace Toto.Editor
{
    public static class TotoEditorAssetBuilder
    {
        private const string ScenesDir = "Assets/_Toto/Scenes";
        private const string AnimResDir = "Assets/_Toto/Resources/Animations";
        private const string PrefabCharDir = "Assets/_Toto/Prefabs/Characters";
        private const string PrefabObsDir = "Assets/_Toto/Prefabs/Obstacles";
        private const string PrefabColDir = "Assets/_Toto/Prefabs/Collectibles";

        private struct CampusSceneSpec
        {
            public string MapId;
            public string Prefix;
            public string CampusJson;
            public string RouteJson;
            public string BlockoutScene;
            public string GameplayScene;
            public string WalkScene;
            public string LandmarksScene;
            public Vector3 BlockoutCamPos;
            public Vector3 BlockoutLookAt;
            public float BlockoutFov;
            public Vector3 LandmarkCamPos;
            public Vector3 LandmarkLookAt;
        }

        private static readonly CampusSceneSpec[] V2NewCampuses =
        {
            new CampusSceneSpec
            {
                MapId = "GuangdongPoliceCollege_Jiahe",
                Prefix = "GDPoliceJiahe",
                CampusJson = "Assets/_Toto/Maps/GDPolice/Jiahe/Definitions/gdpolice_jiahe_campus.json",
                RouteJson = "Assets/_Toto/Maps/GDPolice/Jiahe/Route/gdpolice_jiahe_route.json",
                BlockoutScene = "30_GDPolice_Jiahe_Blockout",
                GameplayScene = "31_GDPolice_Jiahe_Gameplay",
                WalkScene = "32_GDPolice_Jiahe_Walk",
                LandmarksScene = "33_GDPolice_Jiahe_Landmarks",
                BlockoutCamPos = new Vector3(0f, 1180f, -5f),
                BlockoutLookAt = new Vector3(0f, 0f, 0f),
                BlockoutFov = 42f,
                LandmarkCamPos = new Vector3(-232f, 12f, -274f),
                LandmarkLookAt = new Vector3(-190f, 6f, -225f),
            },
            new CampusSceneSpec
            {
                MapId = "GuangdongPoliceCollege_Binjiang",
                Prefix = "GDPoliceBinjiang",
                CampusJson = "Assets/_Toto/Maps/GDPolice/Binjiang/Definitions/gdpolice_binjiang_campus.json",
                RouteJson = "Assets/_Toto/Maps/GDPolice/Binjiang/Route/gdpolice_binjiang_route.json",
                BlockoutScene = "34_GDPolice_Binjiang_Blockout",
                GameplayScene = "35_GDPolice_Binjiang_Gameplay",
                WalkScene = "36_GDPolice_Binjiang_Walk",
                LandmarksScene = "37_GDPolice_Binjiang_Landmarks",
                BlockoutCamPos = new Vector3(0f, 640f, 15f),
                BlockoutLookAt = new Vector3(0f, 0f, 18f),
                BlockoutFov = 40f,
                LandmarkCamPos = new Vector3(16f, 11f, 182f),
                LandmarkLookAt = new Vector3(18f, 6f, 130f),
            },
            new CampusSceneSpec
            {
                MapId = "JieyangZhenliMiddleSchool",
                Prefix = "JieyangZhenli",
                CampusJson = "Assets/_Toto/Maps/JieyangZhenli/Definitions/zhenli_campus.json",
                RouteJson = "Assets/_Toto/Maps/JieyangZhenli/Route/zhenli_route.json",
                BlockoutScene = "40_JieyangZhenli_Blockout",
                GameplayScene = "41_JieyangZhenli_Gameplay",
                WalkScene = "42_JieyangZhenli_Walk",
                LandmarksScene = "43_JieyangZhenli_Landmarks",
                BlockoutCamPos = new Vector3(0f, 290f, -2f),
                BlockoutLookAt = new Vector3(0f, 0f, 0f),
                BlockoutFov = 40f,
                LandmarkCamPos = new Vector3(-56f, 8.5f, 62f),
                LandmarkLookAt = new Vector3(-34f, 4.5f, 16f),
            },
            new CampusSceneSpec
            {
                MapId = "PuningChaosShiHighSchool",
                Prefix = "PuningChaosShi",
                CampusJson = "Assets/_Toto/Maps/PuningChaosShi/Definitions/chaoshi_campus.json",
                RouteJson = "Assets/_Toto/Maps/PuningChaosShi/Route/chaoshi_route.json",
                BlockoutScene = "50_PuningChaosShi_Blockout",
                GameplayScene = "51_PuningChaosShi_Gameplay",
                WalkScene = "52_PuningChaosShi_Walk",
                LandmarksScene = "53_PuningChaosShi_Landmarks",
                BlockoutCamPos = new Vector3(0f, 540f, -2f),
                BlockoutLookAt = new Vector3(0f, 0f, 0f),
                BlockoutFov = 40f,
                LandmarkCamPos = new Vector3(-84f, 11f, -118f),
                LandmarkLookAt = new Vector3(-60f, 7f, -58f),
            },
            new CampusSceneSpec
            {
                MapId = "ZhongkaiBaiyunCampus",
                Prefix = "ZhongkaiBaiyun",
                CampusJson = "Assets/_Toto/Maps/ZhongkaiBaiyun/Definitions/baiyun_campus.json",
                RouteJson = "Assets/_Toto/Maps/ZhongkaiBaiyun/Route/baiyun_route.json",
                BlockoutScene = "60_ZhongkaiBaiyun_Blockout",
                GameplayScene = "61_ZhongkaiBaiyun_Gameplay",
                WalkScene = "62_ZhongkaiBaiyun_Walk",
                LandmarksScene = "63_ZhongkaiBaiyun_Landmarks",
                BlockoutCamPos = new Vector3(0f, 3200f, 0f),
                BlockoutLookAt = new Vector3(0f, 0f, 0f),
                BlockoutFov = 48f,
                LandmarkCamPos = new Vector3(-498f, 12f, 1368f),
                LandmarkLookAt = new Vector3(-470f, 7f, 1300f),
            },
        };

        public static void SetupEverything()
        {
            EnsureFolders();
            SetupUrpPipelineAsset();
            SyncCampusMapsToResources();
            CreateConfigAsset();
            CreateMapDefinitions();
            CreateActivityDefinitions();
            ArtBake.Character();
            BuildAllScenes();
            ConfigureBuildAndPlayerSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TotoRun] V2.4 Full project setup completed: URP ToonLit, 62-clip Toto, 17-clip Minotaur, 8-clip SuspectNPC, 7 MapDefinitions, 4 Campus Activity Sub-Scenes (80/81/82/83), 36 Scenes & PlayerSettings ready.");
        }

        private static void SetupUrpPipelineAsset()
        {
            const string assetPath = "Assets/_Toto/Settings/TotoURPAsset.asset";
            const string rendererPath = "Assets/_Toto/Settings/TotoURP_Renderer.asset";
            try
            {
                Type urpAssetType = FindTypeAcrossAssemblies("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset");
                Type rendererDataType = FindTypeAcrossAssemblies("UnityEngine.Rendering.Universal.UniversalRendererData");
                Type baseRendererType = FindTypeAcrossAssemblies("UnityEngine.Rendering.Universal.ScriptableRendererData");
                Type graphicsSettingsType = FindTypeAcrossAssemblies("UnityEngine.Rendering.GraphicsSettings");
                if (urpAssetType == null || rendererDataType == null || graphicsSettingsType == null)
                {
                    Debug.LogWarning("[TotoRun] URP types not loaded; skipping URP asset wiring.");
                    return;
                }

                UnityEngine.Object urpAsset = AssetDatabase.LoadAssetAtPath(assetPath, urpAssetType);
                if (urpAsset == null)
                {
                    var rendererData = ScriptableObject.CreateInstance(rendererDataType);
                    AssetDatabase.CreateAsset(rendererData, rendererPath);

                    var createMethod = urpAssetType.GetMethod("Create", new[] { baseRendererType ?? rendererDataType });
                    if (createMethod != null)
                        urpAsset = (UnityEngine.Object)createMethod.Invoke(null, new object[] { rendererData });
                    else
                        urpAsset = ScriptableObject.CreateInstance(urpAssetType);

                    AssetDatabase.CreateAsset(urpAsset, assetPath);
                    AssetDatabase.SaveAssets();
                }

                var defProp = graphicsSettingsType.GetProperty("defaultRenderPipeline");
                if (defProp != null && defProp.CanWrite) defProp.SetValue(null, urpAsset);

                var qProp = typeof(QualitySettings).GetProperty("renderPipeline");
                if (qProp != null && qProp.CanWrite && QualitySettings.names != null)
                {
                    int orig = QualitySettings.GetQualityLevel();
                    for (int i = 0; i < QualitySettings.names.Length; i++)
                    {
                        QualitySettings.SetQualityLevel(i, false);
                        qProp.SetValue(null, urpAsset);
                    }
                    QualitySettings.SetQualityLevel(orig, false);
                }
                Debug.Log("[TotoRun] URP Pipeline Asset active: " + assetPath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[TotoRun] URP setup warning: " + ex.Message);
            }
        }

        private static Type FindTypeAcrossAssemblies(string fullName)
        {
            var asms = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < asms.Length; i++)
            {
                Type t = asms[i].GetType(fullName);
                if (t != null) return t;
            }
            return null;
        }

        private static void EnsureFolders()
        {
            string[] dirs =
            {
                ScenesDir, AnimResDir, PrefabCharDir, PrefabObsDir, PrefabColDir,
                "Assets/_Toto/Resources/Maps/Haizhu",
                "Assets/_Toto/Resources/Maps/ZhongkaiBaiyun",
                "Assets/_Toto/Resources/Maps/JiedongNo1",
                "Assets/_Toto/Resources/Maps/GDPolice/Jiahe",
                "Assets/_Toto/Resources/Maps/GDPolice/Binjiang",
                "Assets/_Toto/Resources/Maps/JieyangZhenli",
                "Assets/_Toto/Resources/Maps/PuningChaosShi",
                "Assets/_Toto/Resources/MapDefinitions",
                "Assets/_Toto/Resources/MapPreviews",
                "Assets/_Toto/Resources/ActivityDefinitions",
                "Assets/_Toto/Resources/ActivityPreviews",
                "Assets/_Toto/Resources/Materials",
                "Assets/_Toto/ScriptableObjects",
                "Assets/_Toto/Settings"
            };
            foreach (var d in dirs) Directory.CreateDirectory(d);
            EnsureUrpTemplateMaterial();
        }

        private static void EnsureUrpTemplateMaterial()
        {
            const string matPath = "Assets/_Toto/Resources/Materials/URP_Lit_Template.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(matPath) != null) return;
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(s) { name = "URP_Lit_Template", enableInstancing = false };
            AssetDatabase.CreateAsset(mat, matPath);
        }

        private static void SyncCampusMapsToResources()
        {
            var copies = new[]
            {
                ("Assets/_Toto/Maps/Haizhu/Definitions/haizhu_campus.json", "Assets/_Toto/Resources/Maps/Haizhu/haizhu_campus.json"),
                ("Assets/_Toto/Maps/Haizhu/Route/haizhu_route.json", "Assets/_Toto/Resources/Maps/Haizhu/haizhu_route.json"),
                ("Assets/_Toto/Maps/ZhongkaiBaiyun/Definitions/baiyun_campus.json", "Assets/_Toto/Resources/Maps/ZhongkaiBaiyun/baiyun_campus.json"),
                ("Assets/_Toto/Maps/ZhongkaiBaiyun/Route/baiyun_route.json", "Assets/_Toto/Resources/Maps/ZhongkaiBaiyun/baiyun_route.json"),
                ("Assets/_Toto/Maps/JiedongNo1/Definitions/jiedong_no1_campus.json", "Assets/_Toto/Resources/Maps/JiedongNo1/jiedong_no1_campus.json"),
                ("Assets/_Toto/Maps/JiedongNo1/Route/jiedong_no1_route.json", "Assets/_Toto/Resources/Maps/JiedongNo1/jiedong_no1_route.json"),
                ("Assets/_Toto/Maps/GDPolice/Jiahe/Definitions/gdpolice_jiahe_campus.json", "Assets/_Toto/Resources/Maps/GDPolice/Jiahe/gdpolice_jiahe_campus.json"),
                ("Assets/_Toto/Maps/GDPolice/Jiahe/Route/gdpolice_jiahe_route.json", "Assets/_Toto/Resources/Maps/GDPolice/Jiahe/gdpolice_jiahe_route.json"),
                ("Assets/_Toto/Maps/GDPolice/Binjiang/Definitions/gdpolice_binjiang_campus.json", "Assets/_Toto/Resources/Maps/GDPolice/Binjiang/gdpolice_binjiang_campus.json"),
                ("Assets/_Toto/Maps/GDPolice/Binjiang/Route/gdpolice_binjiang_route.json", "Assets/_Toto/Resources/Maps/GDPolice/Binjiang/gdpolice_binjiang_route.json"),
                ("Assets/_Toto/Maps/JieyangZhenli/Definitions/zhenli_campus.json", "Assets/_Toto/Resources/Maps/JieyangZhenli/zhenli_campus.json"),
                ("Assets/_Toto/Maps/JieyangZhenli/Route/zhenli_route.json", "Assets/_Toto/Resources/Maps/JieyangZhenli/zhenli_route.json"),
                ("Assets/_Toto/Maps/PuningChaosShi/Definitions/chaoshi_campus.json", "Assets/_Toto/Resources/Maps/PuningChaosShi/chaoshi_campus.json"),
                ("Assets/_Toto/Maps/PuningChaosShi/Route/chaoshi_route.json", "Assets/_Toto/Resources/Maps/PuningChaosShi/chaoshi_route.json"),
            };
            foreach (var (src, dst) in copies)
                if (File.Exists(src)) File.Copy(src, dst, true);
            AssetDatabase.Refresh();
        }

        private static void CreateConfigAsset()
        {
            string path = "Assets/_Toto/Resources/CampusGameConfig.asset";
            if (AssetDatabase.LoadAssetAtPath<CampusGameConfigSO>(path) != null) return;
            var cfg = ScriptableObject.CreateInstance<CampusGameConfigSO>();
            AssetDatabase.CreateAsset(cfg, path);
        }

        private static int CountExpectedExplorationPoints(string campusJson, string routeJson)
        {
            return LandmarkExplorationSystem.CountExpectedPoints(LoadMapFromFiles(campusJson, routeJson));
        }

        public static void CreateMapDefinitions()
        {
            UpsertMapDef("Assets/_Toto/Resources/MapDefinitions/Map_HaizhuCampus.asset", d =>
            {
                d.mapId = "ZHKU_HAIZHU";
                d.schoolId = "ZHKU";
                d.schoolName = "仲恺农业工程学院";
                d.campusName = "海珠校区";
                d.displayName = "仲恺农业工程学院海珠校区";
                d.category = "仲恺双校区";
                d.subtitle = "广州海珠 · 岭南校园环线";
                d.description = "以官方校园规划总平面与实拍风光为依据构建，途径西南门、行政楼、教学楼、图书馆与廖仲恺纪念馆。";
                d.routeSummary = "每圈 1.53 km · 7 大校园区域";
                d.verificationStatus = "已核验：官方总平图 + 校园风光实拍";
                d.supportsRunner = true;
                d.supportsCampusWalk = true;
                d.isPoliceTheme = false;
                d.gameplaySceneName = "11_HaizhuCampus_Gameplay";
                d.walkSceneName = "13_HaizhuCampus_Walk";
                d.blockoutSceneName = "10_HaizhuCampus_Blockout";
                d.landmarksSceneName = "12_HaizhuCampus_Landmarks";
                d.campusJsonResourcePath = "Maps/Haizhu/haizhu_campus";
                d.routeJsonResourcePath = "Maps/Haizhu/haizhu_route";
                d.walkSpawnPoint = new Vector3(36f, 0.1f, -124f);
                d.walkSpawnYaw = 0f;
                d.menuStagePoint = new Vector3(28.6f, 0.04f, -154.4f);
                d.menuStageYaw = 170f;
                d.expectedLandmarkCount = CountExpectedExplorationPoints(
                    "Assets/_Toto/Maps/Haizhu/Definitions/haizhu_campus.json",
                    "Assets/_Toto/Maps/Haizhu/Route/haizhu_route.json");
                d.previewImageResourcePath = "MapPreviews/preview_haizhu";
                d.previewImage = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Toto/Resources/MapPreviews/preview_haizhu.png");
                d.unlockedByDefault = true;
                d.unlockCherryCost = 0;
            });

            UpsertMapDef("Assets/_Toto/Resources/MapDefinitions/Map_ZhongkaiBaiyun.asset", d =>
            {
                d.mapId = "ZhongkaiBaiyunCampus";
                d.schoolId = "ZHKU";
                d.schoolName = "仲恺农业工程学院";
                d.campusName = "白云校区";
                d.displayName = "仲恺农业工程学院白云校区";
                d.category = "仲恺双校区";
                d.subtitle = "广州白云 · 广从八路1188号 / 东一门广新路388号";
                d.description = "独立构建的仲恺白云生态园林大校区（约1570亩），依据 OSM way 399938599、Esri z17 航拍与官网二期竣工资料重建行政楼、图书馆、教学实验楼、体育馆、学生活动中心、运河水系与400米运动场。";
                d.routeSummary = "每圈 2.23 km · 7 大校园区域";
                d.verificationStatus = "已核验：OSM校界/65栋楼 + 官网二期资料 + z17航拍（38栋TBD）";
                d.supportsRunner = true;
                d.supportsCampusWalk = true;
                d.isPoliceTheme = false;
                d.gameplaySceneName = "61_ZhongkaiBaiyun_Gameplay";
                d.walkSceneName = "62_ZhongkaiBaiyun_Walk";
                d.blockoutSceneName = "60_ZhongkaiBaiyun_Blockout";
                d.landmarksSceneName = "63_ZhongkaiBaiyun_Landmarks";
                d.campusJsonResourcePath = "Maps/ZhongkaiBaiyun/baiyun_campus";
                d.routeJsonResourcePath = "Maps/ZhongkaiBaiyun/baiyun_route";
                d.walkSpawnPoint = new Vector3(-474.0f, 0.1f, 1296.0f);
                d.walkSpawnYaw = 149.74f;
                d.menuStagePoint = new Vector3(-488.50f, 0.04f, 1350.39f);
                d.menuStageYaw = 330.0f;
                d.expectedLandmarkCount = CountExpectedExplorationPoints(
                    "Assets/_Toto/Maps/ZhongkaiBaiyun/Definitions/baiyun_campus.json",
                    "Assets/_Toto/Maps/ZhongkaiBaiyun/Route/baiyun_route.json");
                d.previewImageResourcePath = "MapPreviews/preview_baiyun";
                d.previewImage = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Toto/Resources/MapPreviews/preview_baiyun.png");
                d.unlockedByDefault = true;
                d.unlockCherryCost = 0;
            });

            UpsertMapDef("Assets/_Toto/Resources/MapDefinitions/Map_GDPolice_Jiahe.asset", d =>
            {
                d.mapId = "GuangdongPoliceCollege_Jiahe";
                d.schoolId = "GDPolice";
                d.schoolName = "广东警官学院";
                d.campusName = "嘉禾校区";
                d.displayName = "广东警官学院嘉禾校区";
                d.category = "广警双校区";
                d.subtitle = "广州白云 · 东平文盛庄路118号";
                d.description = "华南公安本科主校区，依 OSM relation 6675219 校界与 Esri z18 航拍构建正门、双湖景、一/二食堂、警体训练场与田径场（跑酷含警校训练障碍主题）。";
                d.routeSummary = "每圈 2.20 km · 警校训练主题";
                d.verificationStatus = "已核验：OSM校界/16栋楼 + z18航拍（部分TBD）";
                d.supportsRunner = true;
                d.supportsCampusWalk = true;
                d.isPoliceTheme = true;
                d.gameplaySceneName = "31_GDPolice_Jiahe_Gameplay";
                d.walkSceneName = "32_GDPolice_Jiahe_Walk";
                d.blockoutSceneName = "30_GDPolice_Jiahe_Blockout";
                d.landmarksSceneName = "33_GDPolice_Jiahe_Landmarks";
                d.campusJsonResourcePath = "Maps/GDPolice/Jiahe/gdpolice_jiahe_campus";
                d.routeJsonResourcePath = "Maps/GDPolice/Jiahe/gdpolice_jiahe_route";
                d.walkSpawnPoint = new Vector3(-162f, 0.1f, -214f);
                d.walkSpawnYaw = 30.1f;
                d.menuStagePoint = new Vector3(-222.7f, 0.04f, -261.7f);
                d.menuStageYaw = 222f;
                d.expectedLandmarkCount = CountExpectedExplorationPoints(
                    "Assets/_Toto/Maps/GDPolice/Jiahe/Definitions/gdpolice_jiahe_campus.json",
                    "Assets/_Toto/Maps/GDPolice/Jiahe/Route/gdpolice_jiahe_route.json");
                d.previewImageResourcePath = "MapPreviews/preview_gdpolice_jiahe";
                d.previewImage = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Toto/Resources/MapPreviews/preview_gdpolice_jiahe.png");
                d.unlockedByDefault = true;
                d.unlockCherryCost = 0;
            });

            UpsertMapDef("Assets/_Toto/Resources/MapDefinitions/Map_GDPolice_Binjiang.asset", d =>
            {
                d.mapId = "GuangdongPoliceCollege_Binjiang";
                d.schoolId = "GDPolice";
                d.schoolName = "广东警官学院";
                d.campusName = "滨江校区";
                d.displayName = "广东警官学院滨江校区";
                d.category = "广警双校区";
                d.subtitle = "广州海珠 · 滨江东路500号（珠江南岸）";
                d.description = "与嘉禾校区严格独立的珠江滨江培训校区，依 OSM way 514922725 实测29栋建筑轮廓与珠江/海印桥周边构建，含警校跑酷与漫步探索。";
                d.routeSummary = "每圈 0.80 km · 滨江独立校区";
                d.verificationStatus = "已核验：OSM校界/29栋楼 + z18航拍（楼名TBD）";
                d.supportsRunner = true;
                d.supportsCampusWalk = true;
                d.isPoliceTheme = true;
                d.gameplaySceneName = "35_GDPolice_Binjiang_Gameplay";
                d.walkSceneName = "36_GDPolice_Binjiang_Walk";
                d.blockoutSceneName = "34_GDPolice_Binjiang_Blockout";
                d.landmarksSceneName = "37_GDPolice_Binjiang_Landmarks";
                d.campusJsonResourcePath = "Maps/GDPolice/Binjiang/gdpolice_binjiang_campus";
                d.routeJsonResourcePath = "Maps/GDPolice/Binjiang/gdpolice_binjiang_route";
                d.walkSpawnPoint = new Vector3(24f, 0.1f, 144f);
                d.walkSpawnYaw = 138.4f;
                d.menuStagePoint = new Vector3(16.0f, 0.04f, 166.0f);
                d.menuStageYaw = 0f;
                d.expectedLandmarkCount = CountExpectedExplorationPoints(
                    "Assets/_Toto/Maps/GDPolice/Binjiang/Definitions/gdpolice_binjiang_campus.json",
                    "Assets/_Toto/Maps/GDPolice/Binjiang/Route/gdpolice_binjiang_route.json");
                d.previewImageResourcePath = "MapPreviews/preview_gdpolice_binjiang";
                d.previewImage = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Toto/Resources/MapPreviews/preview_gdpolice_binjiang.png");
                d.unlockedByDefault = true;
                d.unlockCherryCost = 0;
            });

            UpsertMapDef("Assets/_Toto/Resources/MapDefinitions/Map_JiedongNo1.asset", d =>
            {
                d.mapId = "JiedongNo1HighSchool";
                d.schoolId = "JiedongNo1";
                d.schoolName = "揭阳市揭东第一中学";
                d.campusName = "主校区";
                d.displayName = "揭阳市揭东第一中学";
                d.category = "揭阳校园";
                d.subtitle = "广东揭阳 · 揭东一中校园环线";
                d.description = "以揭东一中真实卫星影像与 OSM 实测矢量描线构建，途径南门大道、400米标准田径场、风雨礼堂、科技楼、思源楼、弘道楼与弘文楼。";
                d.routeSummary = "每圈 0.99 km · 7 大校园区域";
                d.verificationStatus = "已核验：OSM实测轮廓 + z18航拍 + 实拍核对";
                d.supportsRunner = true;
                d.supportsCampusWalk = true;
                d.isPoliceTheme = false;
                d.gameplaySceneName = "21_JiedongNo1_Gameplay";
                d.walkSceneName = "23_JiedongNo1_Walk";
                d.blockoutSceneName = "20_JiedongNo1_Blockout";
                d.landmarksSceneName = "22_JiedongNo1_Landmarks";
                d.campusJsonResourcePath = "Maps/JiedongNo1/jiedong_no1_campus";
                d.routeJsonResourcePath = "Maps/JiedongNo1/jiedong_no1_route";
                d.walkSpawnPoint = new Vector3(84.4f, 0.1f, -97.7f);
                d.walkSpawnYaw = -26.77f;
                d.menuStagePoint = new Vector3(99.02f, 0.04f, -126.70f);
                d.menuStageYaw = 153.23f;
                d.expectedLandmarkCount = CountExpectedExplorationPoints(
                    "Assets/_Toto/Maps/JiedongNo1/Definitions/jiedong_no1_campus.json",
                    "Assets/_Toto/Maps/JiedongNo1/Route/jiedong_no1_route.json");
                d.previewImageResourcePath = "MapPreviews/preview_jiedong_no1";
                d.previewImage = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Toto/Resources/MapPreviews/preview_jiedong_no1.png");
                d.unlockedByDefault = true;
                d.unlockCherryCost = 0;
            });

            UpsertMapDef("Assets/_Toto/Resources/MapDefinitions/Map_JieyangZhenli.asset", d =>
            {
                d.mapId = "JieyangZhenliMiddleSchool";
                d.schoolId = "JieyangZhenli";
                d.schoolName = "揭阳市真理中学";
                d.campusName = "主校区";
                d.displayName = "揭阳市真理中学（主校区）";
                d.category = "揭阳校园";
                d.subtitle = "揭阳榕城 · 马牙街14号（始创于1906年）";
                d.description = "严格区分主校区（OSM way 1051188322）与分教处，毗邻榕江北河，复原校门、“追求真理，学做真人”校训广场、教学楼群与南枝拳操场。";
                d.routeSummary = "每圈 0.26 km · 百年榕江名校";
                d.verificationStatus = "已核验：OSM主校区校界 + z18航拍（楼名TBD）";
                d.supportsRunner = true;
                d.supportsCampusWalk = true;
                d.isPoliceTheme = false;
                d.gameplaySceneName = "41_JieyangZhenli_Gameplay";
                d.walkSceneName = "42_JieyangZhenli_Walk";
                d.blockoutSceneName = "40_JieyangZhenli_Blockout";
                d.landmarksSceneName = "43_JieyangZhenli_Landmarks";
                d.campusJsonResourcePath = "Maps/JieyangZhenli/zhenli_campus";
                d.routeJsonResourcePath = "Maps/JieyangZhenli/zhenli_route";
                d.walkSpawnPoint = new Vector3(-4f, 0.1f, 18f);
                d.walkSpawnYaw = 63.4f;
                d.menuStagePoint = new Vector3(-50.1f, 0.04f, 48.3f);
                d.menuStageYaw = 340f;
                d.expectedLandmarkCount = CountExpectedExplorationPoints(
                    "Assets/_Toto/Maps/JieyangZhenli/Definitions/zhenli_campus.json",
                    "Assets/_Toto/Maps/JieyangZhenli/Route/zhenli_route.json");
                d.previewImageResourcePath = "MapPreviews/preview_zhenli";
                d.previewImage = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Toto/Resources/MapPreviews/preview_zhenli.png");
                d.unlockedByDefault = true;
                d.unlockCherryCost = 0;
            });

            UpsertMapDef("Assets/_Toto/Resources/MapDefinitions/Map_PuningChaosShi.asset", d =>
            {
                d.mapId = "PuningChaosShiHighSchool";
                d.schoolId = "PuningChaosShi";
                d.schoolName = "普宁市潮实高级中学";
                d.campusName = "英歌山校区";
                d.displayName = "普宁市潮实高级中学";
                d.category = "普宁校园";
                d.subtitle = "普宁大坝镇 · 英歌山大道1号（73亩新校区）";
                d.description = "真实锚定于 OSM 英歌山大道，依据2024年7月落成报道建筑规模（两栋教学综合楼、三栋学生宿舍、12层教师宿舍、礼堂体育馆食堂与运动场）构建规划参考模型。";
                d.routeSummary = "每圈 0.68 km · 规划参考模型(TBD)";
                d.verificationStatus = "部分核验：校址与规模核实 · 楼位规划估算TBD";
                d.supportsRunner = true;
                d.supportsCampusWalk = true;
                d.isPoliceTheme = false;
                d.gameplaySceneName = "51_PuningChaosShi_Gameplay";
                d.walkSceneName = "52_PuningChaosShi_Walk";
                d.blockoutSceneName = "50_PuningChaosShi_Blockout";
                d.landmarksSceneName = "53_PuningChaosShi_Landmarks";
                d.campusJsonResourcePath = "Maps/PuningChaosShi/chaoshi_campus";
                d.routeJsonResourcePath = "Maps/PuningChaosShi/chaoshi_route";
                d.walkSpawnPoint = new Vector3(-64.62f, 0.1f, -71.28f);
                d.walkSpawnYaw = -66.6f;
                d.menuStagePoint = new Vector3(-74.9f, 0.04f, -97.3f);
                d.menuStageYaw = 201.5f;
                d.expectedLandmarkCount = CountExpectedExplorationPoints(
                    "Assets/_Toto/Maps/PuningChaosShi/Definitions/chaoshi_campus.json",
                    "Assets/_Toto/Maps/PuningChaosShi/Route/chaoshi_route.json");
                d.previewImageResourcePath = "MapPreviews/preview_chaoshi";
                d.previewImage = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Toto/Resources/MapPreviews/preview_chaoshi.png");
                d.unlockedByDefault = true;
                d.unlockCherryCost = 0;
            });

            AssetDatabase.SaveAssets();
        }

        private static void UpsertMapDef(string assetPath, Action<MapDefinition> fill)
        {
            var existing = AssetDatabase.LoadAssetAtPath<MapDefinition>(assetPath);
            if (existing == null)
            {
                existing = ScriptableObject.CreateInstance<MapDefinition>();
                fill(existing);
                AssetDatabase.CreateAsset(existing, assetPath);
            }
            else
            {
                fill(existing);
                EditorUtility.SetDirty(existing);
            }
        }

        public static void CreateActivityDefinitions()
        {
            UpsertActivityDef("Assets/_Toto/Resources/ActivityDefinitions/Activity_Badminton.asset", a =>
            {
                a.activityId = "BadmintonActivity";
                a.kind = ActivityKind.Badminton;
                a.displayName = "羽毛球";
                a.subtitle = "Toto 活力室内羽毛球馆 · 标准 21 分单打对决";
                a.description = "在独立打造的 3D 卡通室内羽毛球馆中操控 Toto 灵活步法、发球、高远球、吊球与跃起扣杀。配备真实空气阻力羽球物理与单人练习/简单/普通/困难四档模式（原创游戏化球馆，不冒充任何真实校园设施）。";
                a.rulesSummary = "WASD 移动 | 鼠标瞄准落点 | J 击球 / K 扣杀 / L 吊球 / U 高远球 | Space 跨步 | Shift 加速（暂停菜单支持自定义键位）";
                a.rewardsSummary = "车厘子奖励 + 羽毛球专属成就 + 解锁「羽球战袍 Toto」特殊外观";
                a.sceneName = "80_BadmintonActivity";
                a.controllerTypeName = "Toto.Runtime.BadmintonSceneController";
                a.previewImageResourcePath = "ActivityPreviews/preview_badminton";
                a.previewImage = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Toto/Resources/ActivityPreviews/preview_badminton.png");
                a.unlockedByDefault = true;
                a.unlockCost = 0;
            });

            UpsertActivityDef("Assets/_Toto/Resources/ActivityDefinitions/Activity_HongQuan.asset", a =>
            {
                a.activityId = "HongQuanActivity";
                a.kind = ActivityKind.HongQuan;
                a.displayName = "洪拳挑战";
                a.subtitle = "凌云幻想演武场 · 洪拳对决蛮角牛头人 Boss";
                a.description = "在原创东方幻想演武场中操控 Toto 运用四平马步、弓步冲拳、铁桥双推掌、沉桥格挡与梅花步闪避，以五套连招迎战三阶段原创 3D 牛头人 Boss（卡通非写实低血腥风格，绝不冒充真实学校建筑）。";
                a.rulesSummary = "WASD 走位 | J 轻拳 / K 重拳 / L 掌击 / I 格挡 / Space 闪避 | 连招：JJ K（工字三连）· J L（双推掌）· 格挡反击 · 闪避冲拳 · JJ L K（虎鹤四连）";
                a.rewardsSummary = "丰厚战绩奖励 + 洪拳专属成就 + 击败牛头人解锁「洪拳宗师 Toto」武道服";
                a.sceneName = "81_HongQuanBossArena";
                a.controllerTypeName = "Toto.Runtime.HongQuanSceneController";
                a.previewImageResourcePath = "ActivityPreviews/preview_hongquan";
                a.previewImage = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Toto/Resources/ActivityPreviews/preview_hongquan.png");
                a.unlockedByDefault = true;
                a.unlockCost = 0;
            });

            AssetDatabase.SaveAssets();
        }

        private static void UpsertActivityDef(string assetPath, Action<ActivityDefinition> fill)
        {
            var existing = AssetDatabase.LoadAssetAtPath<ActivityDefinition>(assetPath);
            if (existing == null)
            {
                existing = ScriptableObject.CreateInstance<ActivityDefinition>();
                fill(existing);
                AssetDatabase.CreateAsset(existing, assetPath);
            }
            else
            {
                fill(existing);
                EditorUtility.SetDirty(existing);
            }
        }

        private static void BuildAllScenes()
        {
            // Clean up legacy V2.1 activity scene filenames before writing V2.2 Baiyun (60-63) & Activities (80-81)
            foreach (var stale in new[] { ScenesDir + "/60_Badminton_Arena.unity", ScenesDir + "/70_HongQuan_Arena.unity" })
                if (File.Exists(stale)) AssetDatabase.DeleteAsset(stale);

            // 1. 00_Bootstrap.unity
            var s0 = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var boot = new GameObject("Bootstrap");
            boot.AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(s0, ScenesDir + "/00_Bootstrap.unity");

            // 2. 01_MainMenu.unity
            var s1 = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var menu = new GameObject("MainMenuController");
            menu.AddComponent<MainMenuUI>();
            EditorSceneManager.SaveScene(s1, ScenesDir + "/01_MainMenu.unity");

            // 3-6. Haizhu Campus (Blockout, Gameplay, Landmarks, Walk) — original scenes preserved + Walk added!
            var hzMap = LoadMapFromFiles("Assets/_Toto/Maps/Haizhu/Definitions/haizhu_campus.json", "Assets/_Toto/Maps/Haizhu/Route/haizhu_route.json");
            BuildBlockoutScene("HaizhuCampusBlockout", hzMap, "10_HaizhuCampus_Blockout", new Vector3(-15f, 2250f, 25f), new Vector3(-15f, 0f, 25f), 22f, true);
            BuildGameplayScene("GameplaySceneController", "ZHKU_HAIZHU", "11_HaizhuCampus_Gameplay", false, 0);
            BuildLandmarksScene("HaizhuLandmarks", hzMap, "12_HaizhuCampus_Landmarks", new Vector3(26f, 18f, -172f), new Vector3(13f, 8f, -15f));
            BuildWalkScene("HaizhuWalkController", "ZHKU_HAIZHU", "13_HaizhuCampus_Walk");

            // 7-10. Jiedong No.1 High School (Blockout, Gameplay, Landmarks, Walk) — original scenes preserved + Walk added!
            var jdMap = LoadMapFromFiles("Assets/_Toto/Maps/JiedongNo1/Definitions/jiedong_no1_campus.json", "Assets/_Toto/Maps/JiedongNo1/Route/jiedong_no1_route.json");
            BuildBlockoutScene("JiedongNo1Blockout", jdMap, "20_JiedongNo1_Blockout", new Vector3(2f, 760f, 28f), new Vector3(2f, 0f, 30f), 38f, false);
            BuildGameplayScene("JiedongNo1GameplayController", "JiedongNo1HighSchool", "21_JiedongNo1_Gameplay", false, 0);
            BuildLandmarksScene("JiedongNo1Landmarks", jdMap, "22_JiedongNo1_Landmarks", new Vector3(108f, 16f, -152f), new Vector3(68f, 8f, -60f));
            BuildWalkScene("JiedongNo1WalkController", "JiedongNo1HighSchool", "23_JiedongNo1_Walk");

            // 11-26. All 4 New V2.0 Campuses (Blockout, Gameplay, Walk, Landmarks each!)
            for (int i = 0; i < V2NewCampuses.Length; i++)
            {
                var sp = V2NewCampuses[i];
                var m = LoadMapFromFiles(sp.CampusJson, sp.RouteJson);
                BuildBlockoutScene(sp.Prefix + "Blockout", m, sp.BlockoutScene, sp.BlockoutCamPos, sp.BlockoutLookAt, sp.BlockoutFov, false);
                BuildGameplayScene(sp.Prefix + "GameplayController", sp.MapId, sp.GameplayScene, false, 0);
                BuildWalkScene(sp.Prefix + "WalkController", sp.MapId, sp.WalkScene);
                BuildLandmarksScene(sp.Prefix + "Landmarks", m, sp.LandmarksScene, sp.LandmarkCamPos, sp.LandmarkLookAt);
            }

            // 31. 90_TestTrack.unity
            BuildGameplayScene("TestTrackController", "", "90_TestTrack", true, 20261226);

            // 32. 80_BadmintonActivity.unity (V2.2 Campus Walk Sports Badminton Sub-Scene)
            var sBadm = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            TuneSceneDirectionalLight(1.30f, new Vector3(58f, -24f, 0f));
            var badmGo = new GameObject("BadmintonSceneController");
            badmGo.AddComponent<BadmintonSceneController>();
            EditorSceneManager.SaveScene(sBadm, ScenesDir + "/80_BadmintonActivity.unity");

            // 33. 81_HongQuanBossArena.unity (V2.2 Campus Checkpoint Hong Quan Boss Sub-Scene)
            var sHq = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            TuneSceneDirectionalLight(1.45f, new Vector3(26f, -38f, 0f));
            var hqGo = new GameObject("HongQuanSceneController");
            hqGo.AddComponent<HongQuanSceneController>();
            EditorSceneManager.SaveScene(sHq, ScenesDir + "/81_HongQuanBossArena.unity");

            // 34. 82_PilotFlightActivity.unity (V2.4 Campus Walk Pilot Flight Experience Sub-Scene)
            var sPilot = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            TuneSceneDirectionalLight(1.38f, new Vector3(44f, -32f, 0f));
            var pilotGo = new GameObject("PilotActivityController");
            pilotGo.AddComponent<PilotActivityController>();
            EditorSceneManager.SaveScene(sPilot, ScenesDir + "/82_PilotFlightActivity.unity");

            // 35. 83_PolicePatrolActivity.unity (V2.4 Campus Walk Police Patrol & Arrest Sub-Scene)
            var sPolice = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            TuneSceneDirectionalLight(1.26f, new Vector3(50f, -36f, 0f));
            var policeGo = new GameObject("PoliceActivityController");
            policeGo.AddComponent<PoliceActivityController>();
            EditorSceneManager.SaveScene(sPolice, ScenesDir + "/83_PolicePatrolActivity.unity");
        }

        private static void BuildBlockoutScene(string rootName, CampusMapData map, string sceneName, Vector3 camPos, Vector3 lookAt, float fov, bool straightDown)
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.28f, 0.30f, 0.32f);
            TuneSceneDirectionalLight(0.85f, new Vector3(52f, -38f, 0f));
            var go = new GameObject(rootName);
            go.AddComponent<CampusBlockoutBuilder>().Build(map, true);
            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = false;
                cam.fieldOfView = fov;
                cam.nearClipPlane = straightDown ? 50f : 5f;
                cam.farClipPlane = 4500f;
                cam.allowHDR = false;
                cam.transform.position = camPos;
                if (straightDown) cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                else cam.transform.LookAt(lookAt, Vector3.forward);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.56f, 0.58f, 0.60f);
            }
            EditorSceneManager.SaveScene(s, ScenesDir + "/" + sceneName + ".unity");
        }

        private static void BuildGameplayScene(string rootName, string mapId, string sceneName, bool testTrack, int seed)
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            TuneSceneDirectionalLight(1.10f, new Vector3(48f, -35f, 0f));
            var go = new GameObject(rootName);
            var ctrl = go.AddComponent<GameplaySceneController>();
            ctrl.forceTestTrack = testTrack;
            ctrl.overrideMapId = mapId;
            ctrl.fixedSeed = seed;
            EditorSceneManager.SaveScene(s, ScenesDir + "/" + sceneName + ".unity");
        }

        private static void BuildWalkScene(string rootName, string mapId, string sceneName)
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            TuneSceneDirectionalLight(1.10f, new Vector3(48f, -35f, 0f));
            var go = new GameObject(rootName);
            var ctrl = go.AddComponent<CampusWalkSceneController>();
            ctrl.overrideMapId = mapId;
            EditorSceneManager.SaveScene(s, ScenesDir + "/" + sceneName + ".unity");
        }

        private static void BuildLandmarksScene(string rootName, CampusMapData map, string sceneName, Vector3 camPos, Vector3 lookAt)
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            TuneSceneDirectionalLight(1.05f, new Vector3(48f, -35f, 0f));
            var go = new GameObject(rootName);
            go.AddComponent<CampusBlockoutBuilder>().Build(map, false);
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = camPos;
                cam.transform.LookAt(lookAt);
            }
            var probes = new GameObject(rootName + " Light Probes").AddComponent<LightProbeGroup>();
            var points = new List<Vector3>();
            if (map.Path != null)
            {
                for (double d = 0; d < map.Path.Length; d += 22)
                {
                    map.Path.Sample(d, out var point, out var tangent);
                    foreach (int side in new[] { -1, 1 })
                    {
                        var p = point + tangent.Right * (side * 3.1);
                        points.Add(new Vector3((float)p.X, 0.4f, (float)p.Z));
                        points.Add(new Vector3((float)p.X, 4.4f, (float)p.Z));
                    }
                }
            }
            probes.probePositions = points.ToArray();
            EditorSceneManager.SaveScene(s, ScenesDir + "/" + sceneName + ".unity");
        }

        private static void TuneSceneDirectionalLight(float intensity, Vector3 euler)
        {
            var light = UnityEngine.Object.FindFirstObjectByType<Light>();
            if (light != null)
            {
                light.intensity = intensity;
                light.color = new Color(1.0f, 0.96f, 0.90f);
                light.transform.rotation = Quaternion.Euler(euler);
            }
        }

        private static CampusMapData LoadMapFromFiles(string cPath, string rPath)
        {
            if (File.Exists(cPath) && File.Exists(rPath))
                return CampusMapData.LoadFromJson(File.ReadAllText(cPath), File.ReadAllText(rPath));
            return CampusMapData.CreateStraightTestTrack();
        }

        private static void ConfigureBuildAndPlayerSettings()
        {
            var list = new List<EditorBuildSettingsScene>
            {
                // Playable runtime scenes (enabled in build)
                new EditorBuildSettingsScene(ScenesDir + "/00_Bootstrap.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/01_MainMenu.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/11_HaizhuCampus_Gameplay.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/13_HaizhuCampus_Walk.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/21_JiedongNo1_Gameplay.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/23_JiedongNo1_Walk.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/31_GDPolice_Jiahe_Gameplay.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/32_GDPolice_Jiahe_Walk.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/35_GDPolice_Binjiang_Gameplay.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/36_GDPolice_Binjiang_Walk.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/41_JieyangZhenli_Gameplay.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/42_JieyangZhenli_Walk.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/51_PuningChaosShi_Gameplay.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/52_PuningChaosShi_Walk.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/61_ZhongkaiBaiyun_Gameplay.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/62_ZhongkaiBaiyun_Walk.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/80_BadmintonActivity.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/81_HongQuanBossArena.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/82_PilotFlightActivity.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/83_PolicePatrolActivity.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/90_TestTrack.unity", true),
                // Editor verification scenes (disabled in player build)
                new EditorBuildSettingsScene(ScenesDir + "/10_HaizhuCampus_Blockout.unity", false),
                new EditorBuildSettingsScene(ScenesDir + "/12_HaizhuCampus_Landmarks.unity", false),
                new EditorBuildSettingsScene(ScenesDir + "/20_JiedongNo1_Blockout.unity", false),
                new EditorBuildSettingsScene(ScenesDir + "/22_JiedongNo1_Landmarks.unity", false),
                new EditorBuildSettingsScene(ScenesDir + "/30_GDPolice_Jiahe_Blockout.unity", false),
                new EditorBuildSettingsScene(ScenesDir + "/33_GDPolice_Jiahe_Landmarks.unity", false),
                new EditorBuildSettingsScene(ScenesDir + "/34_GDPolice_Binjiang_Blockout.unity", false),
                new EditorBuildSettingsScene(ScenesDir + "/37_GDPolice_Binjiang_Landmarks.unity", false),
                new EditorBuildSettingsScene(ScenesDir + "/40_JieyangZhenli_Blockout.unity", false),
                new EditorBuildSettingsScene(ScenesDir + "/43_JieyangZhenli_Landmarks.unity", false),
                new EditorBuildSettingsScene(ScenesDir + "/50_PuningChaosShi_Blockout.unity", false),
                new EditorBuildSettingsScene(ScenesDir + "/53_PuningChaosShi_Landmarks.unity", false),
                new EditorBuildSettingsScene(ScenesDir + "/60_ZhongkaiBaiyun_Blockout.unity", false),
                new EditorBuildSettingsScene(ScenesDir + "/63_ZhongkaiBaiyun_Landmarks.unity", false),
                new EditorBuildSettingsScene(ScenesDir + "/20_Toto_Showcase.unity", false),
            };
            EditorBuildSettings.scenes = list.ToArray();

            PlayerSettings.companyName = "TotoRunTeam";
            PlayerSettings.productName = "Toto 快跑";
            PlayerSettings.bundleVersion = "2.4.1";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
        }
    }
}
#endif
