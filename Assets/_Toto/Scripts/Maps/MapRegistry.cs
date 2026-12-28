// Toto 快跑 V2.2 - Unified 7-Campus MapRegistry (grouped by school/region, cached data, Runner & Walk scene resolution).
using System.Collections.Generic;
using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public enum PlayModeKind
    {
        Runner = 0,
        CampusWalk = 1,
    }

    public sealed class MapRegistry
    {
        public static readonly string[] CategoryOrder = { "仲恺双校区", "广警双校区", "揭阳校园", "普宁校园" };
        public static readonly string[] MapOrder =
        {
            "ZHKU_HAIZHU",
            "ZhongkaiBaiyunCampus",
            "GuangdongPoliceCollege_Jiahe",
            "GuangdongPoliceCollege_Binjiang",
            "JiedongNo1HighSchool",
            "JieyangZhenliMiddleSchool",
            "PuningChaosShiHighSchool",
        };

        private readonly List<MapDefinition> _maps = new List<MapDefinition>();
        private readonly Dictionary<string, CampusMapData> _cache = new Dictionary<string, CampusMapData>();

        public IReadOnlyList<MapDefinition> All { get { return _maps; } }

        public void LoadAll(SaveManager save)
        {
            _maps.Clear();
            var loaded = Resources.LoadAll<MapDefinition>("MapDefinitions");
            if (loaded != null && loaded.Length > 0)
            {
                _maps.AddRange(loaded);
                _maps.Sort((a, b) =>
                {
                    int ia = System.Array.IndexOf(MapOrder, a.mapId);
                    int ib = System.Array.IndexOf(MapOrder, b.mapId);
                    if (ia < 0) ia = 999;
                    if (ib < 0) ib = 999;
                    return ia != ib ? ia.CompareTo(ib) : string.CompareOrdinal(a.mapId, b.mapId);
                });
            }
            else
            {
                BuildFallbackDefaults();
            }

            if (save != null)
            {
                bool dirty = false;
                for (int i = 0; i < _maps.Count; i++)
                {
                    if (_maps[i].unlockedByDefault && !save.Data.UnlockedMaps.Contains(_maps[i].mapId))
                    {
                        save.Data.UnlockedMaps.Add(_maps[i].mapId);
                        dirty = true;
                    }
                }
                if (dirty) save.Save();
            }
        }

        public MapDefinition Find(string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) return null;
            for (int i = 0; i < _maps.Count; i++)
                if (_maps[i].mapId == mapId) return _maps[i];
            return null;
        }

        public List<MapDefinition> ByCategory(string category)
        {
            var res = new List<MapDefinition>();
            for (int i = 0; i < _maps.Count; i++)
            {
                if (string.IsNullOrEmpty(category) || category == "全部")
                {
                    res.Add(_maps[i]);
                }
                else if (category == "广东高校")
                {
                    if (_maps[i].category == "仲恺双校区" || _maps[i].category == "广警双校区" || _maps[i].category == "广东高校")
                        res.Add(_maps[i]);
                }
                else if (_maps[i].category == category)
                {
                    res.Add(_maps[i]);
                }
            }
            return res;
        }

        public CampusMapData GetMapData(string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) mapId = "ZHKU_HAIZHU";
            CampusMapData cached;
            if (_cache.TryGetValue(mapId, out cached) && cached != null) return cached;

            var def = Find(mapId);
            string cPath = def != null ? def.campusJsonResourcePath : "Maps/Haizhu/haizhu_campus";
            string rPath = def != null ? def.routeJsonResourcePath : "Maps/Haizhu/haizhu_route";
            var campusTxt = Resources.Load<TextAsset>(cPath);
            var routeTxt = Resources.Load<TextAsset>(rPath);
            if (campusTxt != null && routeTxt != null)
            {
                cached = CampusMapData.LoadFromJson(campusTxt.text, routeTxt.text);
            }
            else
            {
                Debug.LogWarning("[TotoRun] Campus JSON missing in Resources/" + cPath + "; using test track.");
                cached = CampusMapData.CreateStraightTestTrack();
            }
            _cache[mapId] = cached;
            return cached;
        }

        public string ResolveSceneName(MapDefinition def, PlayModeKind mode)
        {
            if (def == null) return mode == PlayModeKind.CampusWalk ? "13_HaizhuCampus_Walk" : "11_HaizhuCampus_Gameplay";
            if (mode == PlayModeKind.CampusWalk)
                return string.IsNullOrEmpty(def.walkSceneName) ? "13_HaizhuCampus_Walk" : def.walkSceneName;
            return string.IsNullOrEmpty(def.gameplaySceneName) ? "11_HaizhuCampus_Gameplay" : def.gameplaySceneName;
        }

        private void BuildFallbackDefaults()
        {
            AddFallback("ZHKU_HAIZHU", "ZHKU", "仲恺农业工程学院", "海珠校区", "仲恺双校区",
                "广州海珠 · 岭南校园环线",
                "以官方校园规划总平面与实拍风光为依据构建，途径西南门、行政楼、教学楼、图书馆与廖仲恺纪念馆。",
                "每圈 1.53 km · 7 大校园区域",
                "11_HaizhuCampus_Gameplay", "13_HaizhuCampus_Walk", "10_HaizhuCampus_Blockout", "12_HaizhuCampus_Landmarks",
                "Maps/Haizhu/haizhu_campus", "Maps/Haizhu/haizhu_route", "MapPreviews/preview_haizhu",
                new Vector3(36f, 0.1f, -124f), 0f, new Vector3(28.6f, 0.04f, -154.4f), 170f, false);

            AddFallback("ZhongkaiBaiyunCampus", "ZHKU", "仲恺农业工程学院", "白云校区", "仲恺双校区",
                "广州白云 · 广从八路1188号 / 东一门广新路388号",
                "独立构建的仲恺白云生态园林大校区，依据 OSM 实测校界、Esri 航拍与二期竣工资料重建教学实验楼、图书馆、体育馆、学生活动中心与运动场。",
                "每圈 2.23 km · 7 大校园区域",
                "61_ZhongkaiBaiyun_Gameplay", "62_ZhongkaiBaiyun_Walk", "60_ZhongkaiBaiyun_Blockout", "63_ZhongkaiBaiyun_Landmarks",
                "Maps/ZhongkaiBaiyun/baiyun_campus", "Maps/ZhongkaiBaiyun/baiyun_route", "MapPreviews/preview_baiyun",
                new Vector3(-474.0f, 0.1f, 1296.0f), 149.74f, new Vector3(-488.50f, 0.04f, 1350.39f), 330.0f, false);

            AddFallback("GuangdongPoliceCollege_Jiahe", "GDPolice", "广东警官学院", "嘉禾校区", "广警双校区",
                "广州白云 · 东平文盛庄路118号",
                "华南本科公安院校主校区，基于 OSM 实测校界与 Esri z18 航拍构建教学楼群、图书馆、警体训练场与运动场。",
                "警校环线 · 跑酷 & 漫步",
                "31_GDPolice_Jiahe_Gameplay", "32_GDPolice_Jiahe_Walk", "30_GDPolice_Jiahe_Blockout", "33_GDPolice_Jiahe_Landmarks",
                "Maps/GDPolice/Jiahe/gdpolice_jiahe_campus", "Maps/GDPolice/Jiahe/gdpolice_jiahe_route", "MapPreviews/preview_gdpolice_jiahe",
                new Vector3(-162f, 0.1f, -214f), 30.1f, new Vector3(-222.7f, 0.04f, -261.7f), 222f, true);

            AddFallback("GuangdongPoliceCollege_Binjiang", "GDPolice", "广东警官学院", "滨江校区", "广警双校区",
                "广州海珠 · 滨江东路500号（珠江南岸）",
                "毗邻珠江与海印大桥的警官学院滨江培训校区，独立城市滨江空间布局，基于 OSM 与航拍实测轮廓构建。",
                "滨江环线 · 跑酷 & 漫步",
                "35_GDPolice_Binjiang_Gameplay", "36_GDPolice_Binjiang_Walk", "34_GDPolice_Binjiang_Blockout", "37_GDPolice_Binjiang_Landmarks",
                "Maps/GDPolice/Binjiang/gdpolice_binjiang_campus", "Maps/GDPolice/Binjiang/gdpolice_binjiang_route", "MapPreviews/preview_gdpolice_binjiang",
                new Vector3(24f, 0.1f, 144f), 138.4f, new Vector3(16f, 0.04f, 166f), 0f, true);

            AddFallback("JiedongNo1HighSchool", "JiedongNo1", "揭阳市揭东第一中学", "主校区", "揭阳校园",
                "广东揭阳 · 揭东一中校园环线",
                "以真实卫星影像与 OSM 实测矢量描线构建，途径南门大道、400米标准田径场、风雨礼堂、科技楼、思源楼、弘道楼与弘文楼。",
                "每圈 0.99 km · 7 大校园区域",
                "21_JiedongNo1_Gameplay", "23_JiedongNo1_Walk", "20_JiedongNo1_Blockout", "22_JiedongNo1_Landmarks",
                "Maps/JiedongNo1/jiedong_no1_campus", "Maps/JiedongNo1/jiedong_no1_route", "MapPreviews/preview_jiedong_no1",
                new Vector3(84.4f, 0.1f, -97.7f), -26.77f, new Vector3(99.02f, 0.04f, -126.70f), 153.23f, false);

            AddFallback("JieyangZhenliMiddleSchool", "JieyangZhenli", "揭阳市真理中学", "主校区（马牙街14号）", "揭阳校园",
                "广东揭阳榕城 · 百年名校主校区",
                "始创于1906年的揭阳百年名校主校区（与分教处严格区分），基于 OSM 实测校界与 Esri z18 航拍构建教学楼群与操场。",
                "真中环线 · 跑酷 & 漫步",
                "41_JieyangZhenli_Gameplay", "42_JieyangZhenli_Walk", "40_JieyangZhenli_Blockout", "43_JieyangZhenli_Landmarks",
                "Maps/JieyangZhenli/zhenli_campus", "Maps/JieyangZhenli/zhenli_route", "MapPreviews/preview_zhenli",
                new Vector3(-4f, 0.1f, 18f), 63.4f, new Vector3(-50.1f, 0.04f, 48.3f), 340f, false);

            AddFallback("PuningChaosShiHighSchool", "PuningChaosShi", "普宁市潮实高级中学", "英歌山校区", "普宁校园",
                "广东普宁 · 大坝镇英歌山大道1号",
                "2024年建成的现代示范高中校园，依据英歌山工业园实测位置与公开建设规划构建。",
                "潮实环线 · 跑酷 & 漫步",
                "51_PuningChaosShi_Gameplay", "52_PuningChaosShi_Walk", "50_PuningChaosShi_Blockout", "53_PuningChaosShi_Landmarks",
                "Maps/PuningChaosShi/chaoshi_campus", "Maps/PuningChaosShi/chaoshi_route", "MapPreviews/preview_chaoshi",
                new Vector3(-64.62f, 0.1f, -71.28f), -66.6f, new Vector3(-74.9f, 0.04f, -97.3f), 201.5f, false);
        }

        private void AddFallback(
            string id, string schoolId, string schoolName, string campusName, string cat,
            string sub, string desc, string routeSum,
            string gpScene, string walkScene, string boScene, string lmScene,
            string cPath, string rPath, string prevPath,
            Vector3 walkSpawn, float walkYaw, Vector3 menuPt, float menuYaw, bool police)
        {
            var d = ScriptableObject.CreateInstance<MapDefinition>();
            d.mapId = id;
            d.schoolId = schoolId;
            d.schoolName = schoolName;
            d.campusName = campusName;
            d.displayName = schoolName + (campusName == "主校区" ? "" : campusName);
            d.category = cat;
            d.subtitle = sub;
            d.description = desc;
            d.routeSummary = routeSum;
            d.gameplaySceneName = gpScene;
            d.walkSceneName = walkScene;
            d.blockoutSceneName = boScene;
            d.landmarksSceneName = lmScene;
            d.campusJsonResourcePath = cPath;
            d.routeJsonResourcePath = rPath;
            d.previewImageResourcePath = prevPath;
            d.walkSpawnPoint = walkSpawn;
            d.walkSpawnYaw = walkYaw;
            d.menuStagePoint = menuPt;
            d.menuStageYaw = menuYaw;
            d.isPoliceTheme = police;
            d.supportsRunner = true;
            d.supportsCampusWalk = true;
            d.unlockedByDefault = true;
            d.unlockCherryCost = 0;
            _maps.Add(d);
        }
    }
}
