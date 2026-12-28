// Toto 快跑 V2.0 - Unified ScriptableObject defining an independent playable campus map (Runner + Campus Walk).
using UnityEngine;

namespace Toto.Runtime
{
    [CreateAssetMenu(fileName = "MapDefinition", menuName = "TotoRun/Map Definition")]
    public sealed class MapDefinition : ScriptableObject
    {
        [Header("基本标识与分类")]
        public string mapId = "ZHKU_HAIZHU";
        public string schoolId = "ZHKU";
        public string schoolName = "仲恺农业工程学院";
        public string campusName = "海珠校区";
        public string displayName = "仲恺农业工程学院海珠校区";
        public string category = "广东高校"; // 广东高校 / 揭阳校园 / 普宁校园
        public string subtitle = "广州海珠 · 岭南校园环线";
        [TextArea(2, 4)]
        public string description = "以真实校园布局为蓝本的 3D 校园跑酷与漫步地图。";
        public string routeSummary = "全线闭环 · 三车道跑酷 & 自由漫步";
        public string verificationStatus = "OSM+官方/航拍核验（部分建筑 TBD）";

        [Header("模式支持与主题")]
        public bool supportsRunner = true;
        public bool supportsCampusWalk = true;
        public bool isPoliceTheme = false;

        [Header("场景与数据资源")]
        public string gameplaySceneName = "11_HaizhuCampus_Gameplay";
        public string walkSceneName = "13_HaizhuCampus_Walk";
        public string blockoutSceneName = "10_HaizhuCampus_Blockout";
        public string landmarksSceneName = "12_HaizhuCampus_Landmarks";
        public string campusJsonResourcePath = "Maps/Haizhu/haizhu_campus";
        public string routeJsonResourcePath = "Maps/Haizhu/haizhu_route";

        [Header("校园漫步出生点与预览")]
        public Vector3 walkSpawnPoint = new Vector3(36f, 0.1f, -124f);
        public float walkSpawnYaw = 0f;
        public Vector3 menuStagePoint = new Vector3(28.6f, 0.04f, -154.4f);
        public float menuStageYaw = 170f;
        public int expectedLandmarkCount = 8;
        int indoorCount=-1;
        public int TotalWalkPoints
        {
            get
            {
                if(indoorCount<0)
                {
                    indoorCount=0;
                    foreach(var bay in PublicBay.Load(mapId))indoorCount+=bay.floors;
                }
                return expectedLandmarkCount+indoorCount;
            }
        }

        [Header("预览图与解锁")]
        public string previewImageResourcePath = "MapPreviews/preview_haizhu";
        public Texture2D previewImage;
        public bool unlockedByDefault = true;
        public int unlockCherryCost = 0;

        public Texture2D ResolvePreviewTexture()
        {
            if (previewImage != null) return previewImage;
            if (!string.IsNullOrEmpty(previewImageResourcePath))
                previewImage = Resources.Load<Texture2D>(previewImageResourcePath);
            return previewImage;
        }
    }
}
