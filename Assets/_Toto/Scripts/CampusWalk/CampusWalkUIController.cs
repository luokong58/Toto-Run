// Toto 快跑 V2.2 - Campus Walk HUD, Minimap, Full-Screen Map, Checkpoint Boss Challenge Modal, Badminton Activity Modal, Photo Mode & Pause UI.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class CampusWalkUIController : MonoBehaviour
    {
        private GameSession _session;
        private CampusMapData _map;
        private LandmarkExplorationSystem _exploration;
        private CampusMapNavigator _navigator;
        private PhotoModeController _photo;

        private Action _onResume;
        private Action _onSwitchToRunner;
        private Action _onReturnMenu;
        private Action _onTogglePause;
        private Action _onToggleMap;
        private Action _onTogglePhoto;
        private Action _onInteract;
        private Action<CheckpointDefinition> _onChallengeBoss;
        private Action<int> _onEnterBadminton;
        private Action<int, bool, string> _onEnterPilot;
        private Action<int> _onEnterPolice;

        // HUD
        private GameObject _hudRoot;
        private Text _campusHeaderText;
        private Text _progressText;
        private Text _modeStatusText;
        private Text _navTargetText;
        private GameObject _nearbyCard;
        private Text _nearbyTitleText;
        private Text _nearbyDescText;
        private Text _nearbyPromptText;
        private Text _nearbyBtnLabel;
        private GameObject _toastPanel;
        private Text _toastText;
        private float _toastTimer;

        // Minimap
        private RectTransform _miniPlayerDot;
        private RectTransform _miniBadmDot;
        private RectTransform _miniPilotDot;
        private RectTransform _miniPoliceDot;
        private readonly List<RectTransform> _miniPoiDots = new List<RectTransform>();
        private readonly List<Image> _miniPoiImgs = new List<Image>();

        // Fullscreen Map Panel (M)
        private GameObject _fullMapPanel;
        private RectTransform _fullPlayerDot;
        private RectTransform _fullBadmDot;
        private RectTransform _fullPilotDot;
        private RectTransform _fullPoliceDot;
        private readonly List<RectTransform> _fullPoiDots = new List<RectTransform>();
        private readonly List<Image> _fullPoiImgs = new List<Image>();
        private const int MapPageSize = 9;
        private int _mapPage;
        private Text _mapPageLabel;
        private Button _mapPrevious, _mapNext;
        private readonly List<Text> _fullListLabels = new List<Text>();

        // Checkpoint Landmark + Hong Quan Boss Challenge Modal (after F check-in)
        private GameObject _infoModal;
        private Text _infoTitleText;
        private Text _infoBadgeText;
        private Text _infoBodyText;
        private Text _infoBossHeaderText;
        private Text _infoBossDetailText;
        private Text _infoBossBtnLabel;
        private ExplorationPoint _modalPoint;

        // Campus Badminton Activity Entry Modal (after F at Badminton Zone)
        private GameObject _badmEntryModal;
        private Text _badmEntryTitleText;
        private Text _badmEntrySubText;
        private Text _badmEntryDescText;
        private int _selectedBadmAiDiff = 2; // 1=Easy, 2=Normal, 3=Hard
        private readonly Image[] _badmAiDiffBgs = new Image[3];

        // Campus Pilot Flight Experience Entry Modal (after F at Pilot Zone)
        private GameObject _pilotEntryModal;
        private Text _pilotEntryTitleText;
        private Text _pilotEntrySubText;
        private Text _pilotEntryDescText;
        private int _selectedPilotMission = 5; // 0..5 (A..F), default F Full Flight
        private bool _pilotAssistMode = true;
        private string _selectedAircraftId = "skywing_trainer";
        private readonly Image[] _pilotMissionBgs = new Image[6];
        private Text _pilotAssistBtnLabel;
        private Text _pilotAircraftBtnLabel;

        // Campus Police Patrol & Arrest Entry Modal (after F at Police Zone)
        private GameObject _policeEntryModal;
        private Text _policeEntryTitleText;
        private Text _policeEntrySubText;
        private Text _policeEntryDescText;
        private int _selectedPoliceMission = 5; // 0..5 (A..F), default F Full Tactical Drill
        private readonly Image[] _policeMissionBgs = new Image[6];

        // Campus Exploration Complete Celebration Modal
        private GameObject _completedBanner;
        private Text _completedBodyText;

        // Photo Mode Bar (P)
        private GameObject _photoBar;
        private Text _photoDofLabel;

        // Pause & Walk Camera Settings
        private GameObject _pausePanel;
        private GameObject _settingsPanel;
        private Text _invertBtnLabel;
        private Text _shakeBtnLabel;

        public bool IsFullMapOpen { get { return _fullMapPanel != null && _fullMapPanel.activeSelf; } }
        public bool IsInfoModalOpen { get { return _infoModal != null && _infoModal.activeSelf; } }
        public bool IsBadmintonModalOpen { get { return _badmEntryModal != null && _badmEntryModal.activeSelf; } }
        public bool IsPilotModalOpen { get { return _pilotEntryModal != null && _pilotEntryModal.activeSelf; } }
        public bool IsPoliceModalOpen { get { return _policeEntryModal != null && _policeEntryModal.activeSelf; } }
        public bool IsCompletedBannerOpen { get { return _completedBanner != null && _completedBanner.activeSelf; } }
        public bool IsAnyOverlayOpen { get { return IsFullMapOpen || IsInfoModalOpen || IsBadmintonModalOpen || IsPilotModalOpen || IsPoliceModalOpen || IsCompletedBannerOpen; } }
        public bool IsPauseOpen { get { return (_pausePanel != null && _pausePanel.activeSelf) || (_settingsPanel != null && _settingsPanel.activeSelf); } }

        public void Initialize(
            GameSession session,
            CampusMapData map,
            LandmarkExplorationSystem exploration,
            CampusMapNavigator navigator,
            PhotoModeController photo,
            Action onTogglePause,
            Action onResume,
            Action onSwitchToRunner,
            Action onReturnMenu,
            Action onToggleMap,
            Action onTogglePhoto,
            Action onInteract,
            Action<CheckpointDefinition> onChallengeBoss,
            Action<int> onEnterBadminton,
            Action<int, bool, string> onEnterPilot = null,
            Action<int> onEnterPolice = null)
        {
            _session = session;
            _map = map;
            _exploration = exploration;
            _navigator = navigator;
            _photo = photo;
            _onTogglePause = onTogglePause;
            _onResume = onResume;
            _onSwitchToRunner = onSwitchToRunner;
            _onReturnMenu = onReturnMenu;
            _onToggleMap = onToggleMap;
            _onTogglePhoto = onTogglePhoto;
            _onInteract = onInteract;
            _onChallengeBoss = onChallengeBoss;
            _onEnterBadminton = onEnterBadminton;
            _onEnterPilot = onEnterPilot;
            _onEnterPolice = onEnterPolice;
            BuildAll();
        }

        private void BuildAll()
        {
            var canvas = UiBuilderUtil.CreateCanvas("CampusWalkCanvas", 20);
            var ink = new Color(0.036f, 0.14f, 0.234f, 0.88f);

            // ---------------- HUD ----------------
            _hudRoot = new GameObject("WalkHUD");
            _hudRoot.transform.SetParent(canvas.transform, false);
            var hrt = _hudRoot.AddComponent<RectTransform>();
            hrt.anchorMin = Vector2.zero; hrt.anchorMax = Vector2.one; hrt.offsetMin = Vector2.zero; hrt.offsetMax = Vector2.zero;

            // Top-left Campus, Checkpoint & Boss Progress Card
            var topLeft = UiBuilderUtil.CreatePanel(_hudRoot.transform, "WalkHeaderCard", ink,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -162f), new Vector2(510f, -20f));
            _campusHeaderText = UiBuilderUtil.CreateText(topLeft, "CampusName",
                "校园漫步 · " + (_map != null ? _map.Name : "校园"), 25, new Color(1f, 0.88f, 0.26f),
                TextAnchor.MiddleLeft, new Vector2(0f, 0.62f), new Vector2(1f, 1f), new Vector2(18f, 0f), new Vector2(-12f, 0f), FontStyle.Bold);
            _progressText = UiBuilderUtil.CreateText(topLeft, "Progress", "打卡进度：0 / 0   |   洪拳 Boss：0 / 0", 20, new Color(0.68f, 0.96f, 0.82f),
                TextAnchor.MiddleLeft, new Vector2(0f, 0.30f), new Vector2(1f, 0.64f), new Vector2(18f, 0f), Vector2.zero, FontStyle.Bold);
            _modeStatusText = UiBuilderUtil.CreateText(topLeft, "WalkState", "步行中  |  第三人称视角  |  体育区含羽毛球活动", 17, Color.white,
                TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(1f, 0.34f), new Vector2(18f, 4f), Vector2.zero);

            // Top-center active navigation target banner
            var navPanel = UiBuilderUtil.CreatePanel(_hudRoot.transform, "NavBanner", ink,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-245f, -84f), new Vector2(245f, -20f));
            _navTargetText = UiBuilderUtil.CreateText(navPanel, "NavText", "", 21, new Color(0.56f, 0.96f, 1f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-12f, 0f), FontStyle.Bold);
            navPanel.gameObject.SetActive(false);

            // Top-right Minimap Frame + Quick Buttons
            var miniFrame = UiBuilderUtil.CreatePanel(_hudRoot.transform, "MinimapFrame", ink,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-252f, -252f), new Vector2(-24f, -20f));
            var miniRawGo = new GameObject("MinimapImage");
            miniRawGo.transform.SetParent(miniFrame, false);
            var miniRt = miniRawGo.AddComponent<RectTransform>();
            miniRt.anchorMin = new Vector2(0.05f, 0.05f); miniRt.anchorMax = new Vector2(0.95f, 0.95f);
            miniRt.offsetMin = Vector2.zero; miniRt.offsetMax = Vector2.zero;
            var miniImg = miniRawGo.AddComponent<RawImage>();
            if (_navigator != null) miniImg.texture = _navigator.MapTexture;

            // Checkpoint & Badminton pins on minimap
            _miniPoiDots.Clear();
            _miniPoiImgs.Clear();
            if (_exploration != null)
            {
                for (int i = 0; i < _exploration.Points.Count; i++)
                {
                    var dot = CreateMapPin(miniRt, "MiniPoi_" + i, 10f, PinColor(_exploration.Points[i], false));
                    _miniPoiDots.Add(dot);
                    _miniPoiImgs.Add(dot.GetComponent<Image>());
                }
                if (_exploration.BadmintonZone != null)
                    _miniBadmDot = CreateMapPin(miniRt, "MiniBadmintonPin", 13f, new Color(0.14f, 0.88f, 1.0f));
                if (_exploration.PilotZone != null)
                    _miniPilotDot = CreateMapPin(miniRt, "MiniPilotPin", 13f, new Color(0.28f, 0.72f, 1.0f));
                if (_exploration.PoliceZone != null)
                    _miniPoliceDot = CreateMapPin(miniRt, "MiniPolicePin", 13f, new Color(0.32f, 0.46f, 1.0f));
            }
            _miniPlayerDot = CreateMapPin(miniRt, "MiniPlayer", 14f, new Color(1f, 0.25f, 0.30f));

            // Quick action buttons below minimap
            UiBuilderUtil.CreateButton(_hudRoot.transform, "BtnOpenMap", "地图 (M)", ink, Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-252f, -304f), new Vector2(-142f, -260f), () => _onToggleMap?.Invoke(), 18);
            UiBuilderUtil.CreateButton(_hudRoot.transform, "BtnPhoto", "拍照 (P)", ink, Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-134f, -304f), new Vector2(-24f, -260f), () => _onTogglePhoto?.Invoke(), 18);
            UiBuilderUtil.CreateButton(_hudRoot.transform, "BtnWalkPause", "暂停 (Esc)", ink, Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-252f, -354f), new Vector2(-24f, -312f), () => _onTogglePause?.Invoke(), 18);

            // Bottom-left compact controls legend
            var ctrlCard = UiBuilderUtil.CreatePanel(_hudRoot.transform, "ControlsLegend", new Color(0.036f, 0.14f, 0.234f, 0.74f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 20f), new Vector2(690f, 82f));
            UiBuilderUtil.CreateText(ctrlCard, "Text",
                "WASD 移动   Shift 跑   空格 跳   C 视角   E 门   F 互动   I 导览   M 地图   P 拍照",
                16, new Color(0.88f, 0.95f, 1f), TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(14f, 0f), new Vector2(-10f, 0f));

            // Bottom-center Nearby Checkpoint / Activity Prompt Card
            _nearbyCard = UiBuilderUtil.CreatePanel(_hudRoot.transform, "NearbyLandmarkCard", ink,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-325f, 100f), new Vector2(325f, 240f)).gameObject;
            _nearbyTitleText = UiBuilderUtil.CreateText(_nearbyCard.transform, "Title", "", 22, new Color(1f, 0.88f, 0.26f),
                TextAnchor.MiddleLeft, new Vector2(0f, 0.67f), new Vector2(1f, 1f), new Vector2(18f, 0f), new Vector2(-18f, 0f), FontStyle.Bold);
            _nearbyTitleText.resizeTextForBestFit = true; _nearbyTitleText.resizeTextMinSize = 13; _nearbyTitleText.resizeTextMaxSize = 22;
            _nearbyDescText = UiBuilderUtil.CreateText(_nearbyCard.transform, "Desc", "", 15, new Color(0.88f, 0.94f, 1f),
                TextAnchor.UpperLeft, new Vector2(0f, 0.31f), new Vector2(1f, 0.66f), new Vector2(18f, 0f), new Vector2(-18f, 0f));
            _nearbyPromptText = UiBuilderUtil.CreateText(_nearbyCard.transform, "Prompt", "按 [F] 互动", 18, new Color(0.54f, 0.98f, 0.78f),
                TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0.66f, 0.31f), new Vector2(18f, 6f), Vector2.zero, FontStyle.Bold);
            _nearbyPromptText.resizeTextForBestFit = true; _nearbyPromptText.resizeTextMinSize = 12; _nearbyPromptText.resizeTextMaxSize = 18;
            var nBtn = UiBuilderUtil.CreateButton(_nearbyCard.transform, "BtnCheckIn", "互动 (F)", new Color(0.18f, 0.62f, 0.42f), Color.white,
                new Vector2(0.67f, 0.07f), new Vector2(0.97f, 0.34f), Vector2.zero, Vector2.zero, () => _onInteract?.Invoke(), 17);
            _nearbyBtnLabel = nBtn.GetComponentInChildren<Text>();
            _nearbyCard.SetActive(false);

            // Toast notification banner
            _toastPanel = UiBuilderUtil.CreatePanel(canvas.transform, "ToastBanner", new Color(0.06f, 0.36f, 0.28f, 0.95f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-430f, -152f), new Vector2(430f, -94f)).gameObject;
            _toastText = UiBuilderUtil.CreateText(_toastPanel.transform, "ToastText", "", 21, new Color(1f, 0.96f, 0.72f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(18f, 4f), new Vector2(-18f, -4f), FontStyle.Bold);
            _toastText.resizeTextForBestFit = true; _toastText.resizeTextMinSize = 13; _toastText.resizeTextMaxSize = 21;
            _toastPanel.SetActive(false);

            BuildFullMapPanel(canvas.transform);
            BuildInfoAndBossModal(canvas.transform);
            BuildBadmintonEntryModal(canvas.transform);
            BuildPilotEntryModal(canvas.transform);
            BuildPoliceEntryModal(canvas.transform);
            BuildCompletedBanner(canvas.transform);
            BuildPhotoModeBar(canvas.transform);
            BuildPauseAndSettings(canvas.transform);
        }

        private void BuildFullMapPanel(Transform parent)
        {
            _fullMapPanel = UiBuilderUtil.CreatePanel(parent, "FullMapPanel", new Color(0.04f, 0.12f, 0.20f, 0.96f),
                new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero).gameObject;

            UiBuilderUtil.CreateText(_fullMapPanel.transform, "Title",
                "校园导航地图 — " + (_map != null ? _map.Name : ""), 29, new Color(1f, 0.88f, 0.26f),
                TextAnchor.MiddleLeft, new Vector2(0f, 0.90f), new Vector2(0.75f, 1f), new Vector2(28f, 0f), Vector2.zero, FontStyle.Bold);
            UiBuilderUtil.CreateText(_fullMapPanel.transform, "Legend",
                "金点：未打卡 | 橙点：Boss待战 | 绿点：已击败 | 青点：羽毛球 | 天蓝：飞行体验 | 警蓝：警务巡逻 | 红点：我",
                15, new Color(0.84f, 0.92f, 1f), TextAnchor.MiddleLeft, new Vector2(0f, 0.84f), new Vector2(0.97f, 0.91f), new Vector2(28f, 0f), Vector2.zero);

            var mapHolder = UiBuilderUtil.CreatePanel(_fullMapPanel.transform, "MapImageFrame", new Color(0.02f, 0.08f, 0.14f, 1f),
                new Vector2(0.025f, 0.11f), new Vector2(0.56f, 0.83f), Vector2.zero, Vector2.zero);
            var rawGo = new GameObject("FullMapRaw");
            rawGo.transform.SetParent(mapHolder, false);
            var mapRt = rawGo.AddComponent<RectTransform>();
            mapRt.anchorMin = new Vector2(0.02f, 0.02f); mapRt.anchorMax = new Vector2(0.98f, 0.98f);
            mapRt.offsetMin = Vector2.zero; mapRt.offsetMax = Vector2.zero;
            var rawImg = rawGo.AddComponent<RawImage>();
            if (_navigator != null) rawImg.texture = _navigator.MapTexture;

            _fullPoiDots.Clear();
            _fullPoiImgs.Clear();
            _fullListLabels.Clear();

            UiBuilderUtil.CreateText(_fullMapPanel.transform, "ListHead", "校园活动与打卡点　·　点击导航", 19, new Color(0.68f, 0.96f, 0.86f),
                TextAnchor.MiddleLeft, new Vector2(0.58f, 0.785f), new Vector2(0.975f, 0.840f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            // Rows 0..2: Campus Activities (Badminton, Pilot Flight Experience, Police Patrol & Arrest)
            float listTop = 0.780f;
            if (_exploration != null && _exploration.BadmintonZone != null)
            {
                _fullBadmDot = CreateMapPin(mapRt, "FullBadmintonPin", 16f, new Color(0.14f, 0.88f, 1.0f));
                var bBtn = UiBuilderUtil.CreateButton(_fullMapPanel.transform, "NavItem_Badminton",
                    "【羽毛球活动区】校园体育馆入口 · 自由练习 / 21分 AI 对战",
                    new Color(0.08f, 0.36f, 0.50f), new Color(0.84f, 0.98f, 1f),
                    new Vector2(0.58f, listTop - 0.052f), new Vector2(0.975f, listTop), Vector2.zero, Vector2.zero, () =>
                    {
                        _exploration.SetNavigationToBadminton();
                        _session.Audio.PlaySfx("sfx_ui_click");
                        SetFullMapOpen(false);
                        ShowToast("已导航至：校园羽毛球活动区（到达后按 F 进入）");
                    }, 15);
                bBtn.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
                listTop -= 0.058f;
            }
            if (_exploration != null && _exploration.PilotZone != null)
            {
                _fullPilotDot = CreateMapPin(mapRt, "FullPilotPin", 16f, new Color(0.28f, 0.72f, 1.0f));
                var pBtn = UiBuilderUtil.CreateButton(_fullMapPanel.transform, "NavItem_Pilot",
                    "【飞行员体验馆】佩戴墨镜驾驶 3D 飞机 · 6 大飞行任务",
                    new Color(0.10f, 0.34f, 0.58f), new Color(0.92f, 0.97f, 1f),
                    new Vector2(0.58f, listTop - 0.052f), new Vector2(0.975f, listTop), Vector2.zero, Vector2.zero, () =>
                    {
                        _exploration.SetNavigationToPilot();
                        _session.Audio.PlaySfx("sfx_ui_click");
                        SetFullMapOpen(false);
                        ShowToast("已导航至：天翔飞行体验馆（到达后按 F 换装飞行员）");
                    }, 15);
                pBtn.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
                listTop -= 0.058f;
            }
            if (_exploration != null && _exploration.PoliceZone != null)
            {
                _fullPoliceDot = CreateMapPin(mapRt, "FullPolicePin", 16f, new Color(0.32f, 0.46f, 1.0f));
                var qBtn = UiBuilderUtil.CreateButton(_fullMapPanel.transform, "NavItem_Police",
                    "【警务巡逻中心】换装警官巡逻勘察 · 追缉逮捕演练",
                    new Color(0.12f, 0.24f, 0.52f), new Color(1f, 0.94f, 0.72f),
                    new Vector2(0.58f, listTop - 0.052f), new Vector2(0.975f, listTop), Vector2.zero, Vector2.zero, () =>
                    {
                        _exploration.SetNavigationToPolice();
                        _session.Audio.PlaySfx("sfx_ui_click");
                        SetFullMapOpen(false);
                        ShowToast("已导航至：" + _exploration.PoliceZone.ActivityName + "（到达后按 F 出勤）");
                    }, 15);
                qBtn.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
                listTop -= 0.062f;
            }

            if (_exploration != null)
            {
                int count = Mathf.Min(_exploration.Points.Count, MapPageSize);
                float availH = listTop - 0.173f;
                float rowH = availH / Mathf.Max(1, count);
                for (int i = 0; i < _exploration.Points.Count; i++)
                {
                    var pt = _exploration.Points[i];
                    var dot = CreateMapPin(mapRt, "FullPoi_" + i, 14f, PinColor(pt, false));
                    _fullPoiDots.Add(dot);
                    _fullPoiImgs.Add(dot.GetComponent<Image>());

                    if (i < count)
                    {
                        float yTop = listTop - i * rowH;
                        float yBot = yTop - rowH + 0.006f;
                        int row = i;
                        var btn = UiBuilderUtil.CreateButton(_fullMapPanel.transform, "NavItem_" + i, "", new Color(0.08f, 0.24f, 0.34f), Color.white,
                            new Vector2(0.58f, yBot), new Vector2(0.975f, yTop), Vector2.zero, Vector2.zero, () =>
                            {
                                int index = _mapPage * MapPageSize + row;
                                if (index >= _exploration.Points.Count) return;
                                var captured = _exploration.Points[index];
                                _exploration.SetNavigationTarget(captured);
                                _session.Audio.PlaySfx("sfx_ui_click");
                                SetFullMapOpen(false);
                                ShowToast("已设置导航目标：" + captured.Name);
                            }, 15);
                        var lbl = btn.GetComponentInChildren<Text>();
                        lbl.alignment = TextAnchor.MiddleLeft;
                        _fullListLabels.Add(lbl);
                    }
                }
            }
            _mapPrevious = UiBuilderUtil.CreateButton(_fullMapPanel.transform, "MapPrevious", "上一页",
                new Color(.10f,.32f,.38f),Color.white,new Vector2(.58f,.112f),new Vector2(.70f,.164f),Vector2.zero,Vector2.zero,()=>SetMapPage(_mapPage-1),16);
            _mapNext = UiBuilderUtil.CreateButton(_fullMapPanel.transform, "MapNext", "下一页",
                new Color(.10f,.32f,.38f),Color.white,new Vector2(.855f,.112f),new Vector2(.975f,.164f),Vector2.zero,Vector2.zero,()=>SetMapPage(_mapPage+1),16);
            _mapPageLabel = UiBuilderUtil.CreateText(_fullMapPanel.transform, "MapPage", "", 17, Color.white,
                TextAnchor.MiddleCenter,new Vector2(.70f,.112f),new Vector2(.855f,.164f),Vector2.zero,Vector2.zero);
            _fullPlayerDot = CreateMapPin(mapRt, "FullPlayer", 18f, new Color(1f, 0.25f, 0.30f));

            UiBuilderUtil.CreateButton(_fullMapPanel.transform, "BtnClearNav", "清除导航", new Color(0.22f, 0.32f, 0.42f), Color.white,
                new Vector2(0.58f, 0.03f), new Vector2(0.76f, 0.10f), Vector2.zero, Vector2.zero, () =>
                {
                    _exploration?.ClearNavigation();
                    SetMapPage(_mapPage);
                    ShowToast("已清除当前导航目标");
                }, 19);
            UiBuilderUtil.CreateButton(_fullMapPanel.transform, "BtnCloseMap", "关闭地图 (M)", new Color(0.18f, 0.50f, 0.68f), Color.white,
                new Vector2(0.78f, 0.03f), new Vector2(0.975f, 0.10f), Vector2.zero, Vector2.zero, () => SetFullMapOpen(false), 19);

            _fullMapPanel.SetActive(false);
        }

        private void BuildInfoAndBossModal(Transform parent)
        {
            _infoModal = UiBuilderUtil.CreatePanel(parent, "LandmarkInfoModal", new Color(0.04f, 0.11f, 0.19f, 0.96f),
                new Vector2(0.20f, 0.17f), new Vector2(0.80f, 0.83f), Vector2.zero, Vector2.zero).gameObject;

            _infoTitleText = UiBuilderUtil.CreateText(_infoModal.transform, "Title", "发现校园地标", 30, new Color(1f, 0.88f, 0.26f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.84f), new Vector2(0.96f, 0.97f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _infoBadgeText = UiBuilderUtil.CreateText(_infoModal.transform, "Badge", "打卡成功！", 20, new Color(0.45f, 0.98f, 0.72f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.74f), new Vector2(0.96f, 0.84f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _infoBodyText = UiBuilderUtil.CreateText(_infoModal.transform, "Body", "", 19, Color.white,
                TextAnchor.UpperLeft, new Vector2(0.04f, 0.50f), new Vector2(0.96f, 0.73f), Vector2.zero, Vector2.zero);

            // Dedicated Hong Quan Boss Encounter Card inside Checkpoint Modal
            var bossCard = UiBuilderUtil.CreatePanel(_infoModal.transform, "BossChallengeCard", new Color(0.18f, 0.08f, 0.10f, 0.96f),
                new Vector2(0.04f, 0.21f), new Vector2(0.96f, 0.49f), Vector2.zero, Vector2.zero);
            _infoBossHeaderText = UiBuilderUtil.CreateText(bossCard, "BossHeader", "⚔ 发现强大的牛头人！", 24, new Color(1f, 0.62f, 0.24f),
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.62f), new Vector2(0.97f, 0.95f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _infoBossDetailText = UiBuilderUtil.CreateText(bossCard, "BossDetail", "", 17, new Color(0.98f, 0.92f, 0.82f),
                TextAnchor.UpperLeft, new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.62f), Vector2.zero, Vector2.zero);

            var challengeBtn = UiBuilderUtil.CreateButton(_infoModal.transform, "BtnChallengeBoss", "挑战 Boss", new Color(0.84f, 0.22f, 0.18f), Color.white,
                new Vector2(0.06f, 0.05f), new Vector2(0.50f, 0.17f), Vector2.zero, Vector2.zero, () =>
                {
                    var cp = _modalPoint != null ? _modalPoint.Checkpoint : null;
                    _infoModal.SetActive(false);
                    if (cp != null) _onChallengeBoss?.Invoke(cp);
                }, 24);
            _infoBossBtnLabel = challengeBtn.GetComponentInChildren<Text>();

            UiBuilderUtil.CreateButton(_infoModal.transform, "BtnCloseInfo", "暂时离开 (Esc)", new Color(0.24f, 0.34f, 0.44f), Color.white,
                new Vector2(0.54f, 0.05f), new Vector2(0.94f, 0.17f), Vector2.zero, Vector2.zero, () => _infoModal.SetActive(false), 22);

            _infoModal.SetActive(false);
        }

        private void BuildBadmintonEntryModal(Transform parent)
        {
            _badmEntryModal = UiBuilderUtil.CreatePanel(parent, "BadmintonEntryModal", new Color(0.04f, 0.12f, 0.22f, 0.96f),
                new Vector2(0.22f, 0.20f), new Vector2(0.78f, 0.80f), Vector2.zero, Vector2.zero).gameObject;

            _badmEntryTitleText = UiBuilderUtil.CreateText(_badmEntryModal.transform, "Title", "发现羽毛球活动！", 32, new Color(0.40f, 0.95f, 1.0f),
                TextAnchor.MiddleLeft, new Vector2(0.05f, 0.83f), new Vector2(0.95f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _badmEntrySubText = UiBuilderUtil.CreateText(_badmEntryModal.transform, "Sub", "校园体育活动区 · 自由练习 / 21分单打 AI 对战", 19, new Color(1f, 0.88f, 0.32f),
                TextAnchor.MiddleLeft, new Vector2(0.05f, 0.73f), new Vector2(0.95f, 0.83f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _badmEntryDescText = UiBuilderUtil.CreateText(_badmEntryModal.transform, "Desc", "", 19, Color.white,
                TextAnchor.UpperLeft, new Vector2(0.05f, 0.49f), new Vector2(0.95f, 0.72f), Vector2.zero, Vector2.zero);

            UiBuilderUtil.CreateText(_badmEntryModal.transform, "DiffLabel", "选择 AI 对战难度（进入后亦可随时切换）：", 17, new Color(0.76f, 0.94f, 1f),
                TextAnchor.MiddleLeft, new Vector2(0.05f, 0.39f), new Vector2(0.95f, 0.47f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            string[] aiNames = { "简单 AI", "普通 AI", "困难 AI" };
            for (int i = 0; i < 3; i++)
            {
                int diffVal = i + 1;
                float x0 = 0.05f + i * 0.31f;
                float x1 = x0 + 0.28f;
                var b = UiBuilderUtil.CreateButton(_badmEntryModal.transform, "BtnBadmDiff_" + diffVal, aiNames[i],
                    new Color(0.10f, 0.30f, 0.44f), Color.white,
                    new Vector2(x0, 0.28f), new Vector2(x1, 0.38f), Vector2.zero, Vector2.zero, () =>
                    {
                        _selectedBadmAiDiff = diffVal;
                        _session?.Audio?.PlaySfx("sfx_ui_click");
                        RefreshBadmDiffButtons();
                    }, 19);
                _badmAiDiffBgs[i] = b.GetComponent<Image>();
            }
            RefreshBadmDiffButtons();

            // Three required actions: 自由练习, AI 对战, 返回校园漫步
            UiBuilderUtil.CreateButton(_badmEntryModal.transform, "BtnBadmPractice", "自由练习", new Color(0.14f, 0.56f, 0.44f), Color.white,
                new Vector2(0.05f, 0.07f), new Vector2(0.33f, 0.21f), Vector2.zero, Vector2.zero, () =>
                {
                    _badmEntryModal.SetActive(false);
                    _onEnterBadminton?.Invoke(0);
                }, 22);

            UiBuilderUtil.CreateButton(_badmEntryModal.transform, "BtnBadmAi", "AI 对战", new Color(1f, 0.77f, 0.17f), Color.white,
                new Vector2(0.36f, 0.07f), new Vector2(0.64f, 0.21f), Vector2.zero, Vector2.zero, () =>
                {
                    _badmEntryModal.SetActive(false);
                    _onEnterBadminton?.Invoke(_selectedBadmAiDiff);
                }, 22);

            UiBuilderUtil.CreateButton(_badmEntryModal.transform, "BtnCloseBadmEntry", "返回校园漫步", new Color(0.24f, 0.34f, 0.44f), Color.white,
                new Vector2(0.67f, 0.07f), new Vector2(0.95f, 0.21f), Vector2.zero, Vector2.zero, () => _badmEntryModal.SetActive(false), 20);

            _badmEntryModal.SetActive(false);
        }

        private void RefreshBadmDiffButtons()
        {
            for (int i = 0; i < 3; i++)
            {
                if (_badmAiDiffBgs[i] != null)
                    _badmAiDiffBgs[i].color = (_selectedBadmAiDiff == i + 1) ? new Color(0.12f, 0.64f, 0.86f) : new Color(0.10f, 0.26f, 0.38f);
            }
        }

        private void BuildPilotEntryModal(Transform parent)
        {
            _pilotEntryModal = UiBuilderUtil.CreatePanel(parent, "PilotEntryModal", new Color(0.04f, 0.12f, 0.24f, 0.96f),
                new Vector2(0.17f, 0.14f), new Vector2(0.83f, 0.86f), Vector2.zero, Vector2.zero).gameObject;

            _pilotEntryTitleText = UiBuilderUtil.CreateText(_pilotEntryModal.transform, "Title", "发现航空飞行体验中心！", 30, new Color(0.45f, 0.88f, 1.0f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.85f), new Vector2(0.96f, 0.97f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _pilotEntrySubText = UiBuilderUtil.CreateText(_pilotEntryModal.transform, "Sub", "职业变身：王牌飞行员 Toto（标志性墨镜 + 航空制服 + 机长肩章）", 18, new Color(1f, 0.88f, 0.32f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.76f), new Vector2(0.96f, 0.85f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _pilotEntryDescText = UiBuilderUtil.CreateText(_pilotEntryModal.transform, "Desc", "", 16, Color.white,
                TextAnchor.UpperLeft, new Vector2(0.04f, 0.59f), new Vector2(0.96f, 0.75f), Vector2.zero, Vector2.zero);

            UiBuilderUtil.CreateText(_pilotEntryModal.transform, "MissionLabel", "选择飞行任务（A–F）：", 17, new Color(0.76f, 0.94f, 1f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.51f), new Vector2(0.96f, 0.58f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            string[] missionLabels =
            {
                "A. 起飞训练", "B. 航线检查点", "C. 空中穿环",
                "D. 指定航线飞行", "E. 平稳着陆", "F. 完整飞行任务"
            };
            for (int i = 0; i < 6; i++)
            {
                int captured = i;
                int row = i / 3;
                int col = i % 3;
                float x0 = 0.04f + col * 0.312f;
                float x1 = x0 + 0.296f;
                float yTop = row == 0 ? 0.500f : 0.402f;
                float yBot = yTop - 0.086f;
                var btn = UiBuilderUtil.CreateButton(_pilotEntryModal.transform, "BtnPilotMission_" + i, missionLabels[i],
                    new Color(0.10f, 0.28f, 0.44f), Color.white,
                    new Vector2(x0, yBot), new Vector2(x1, yTop), Vector2.zero, Vector2.zero, () =>
                    {
                        _selectedPilotMission = captured;
                        _session?.Audio?.PlaySfx("sfx_ui_click");
                        RefreshPilotModalSelections();
                    }, 17);
                _pilotMissionBgs[i] = btn.GetComponentInChildren<Image>();
            }

            var assistBtn = UiBuilderUtil.CreateButton(_pilotEntryModal.transform, "BtnPilotAssist", "操作模式：新手辅助（推荐）",
                new Color(0.12f, 0.44f, 0.54f), Color.white,
                new Vector2(0.04f, 0.21f), new Vector2(0.49f, 0.30f), Vector2.zero, Vector2.zero, () =>
                {
                    _pilotAssistMode = !_pilotAssistMode;
                    _session?.Audio?.PlaySfx("sfx_ui_click");
                    RefreshPilotModalSelections();
                }, 17);
            _pilotAssistBtnLabel = assistBtn.GetComponentInChildren<Text>();

            var acBtn = UiBuilderUtil.CreateButton(_pilotEntryModal.transform, "BtnPilotAircraft", "机型：天翔教练机",
                new Color(0.12f, 0.44f, 0.54f), Color.white,
                new Vector2(0.51f, 0.21f), new Vector2(0.96f, 0.30f), Vector2.zero, Vector2.zero, () =>
                {
                    bool hasJet = _session != null && _session.Save.Data.Pilot.UnlockedAircraft.Contains("skywing_jetliner");
                    if (hasJet)
                        _selectedAircraftId = _selectedAircraftId == "skywing_trainer" ? "skywing_jetliner" : "skywing_trainer";
                    else
                        ShowToast("完成 3 次飞行任务即可解锁「天翔 730 客机」！当前驾驶天翔教练机。");
                    _session?.Audio?.PlaySfx("sfx_ui_click");
                    RefreshPilotModalSelections();
                }, 17);
            _pilotAircraftBtnLabel = acBtn.GetComponentInChildren<Text>();

            UiBuilderUtil.CreateButton(_pilotEntryModal.transform, "BtnPilotStart", "换装飞行员并起飞",
                new Color(0.14f, 0.56f, 0.88f), Color.white,
                new Vector2(0.04f, 0.05f), new Vector2(0.58f, 0.17f), Vector2.zero, Vector2.zero, () =>
                {
                    _pilotEntryModal.SetActive(false);
                    _onEnterPilot?.Invoke(_selectedPilotMission, _pilotAssistMode, _selectedAircraftId);
                }, 23);

            UiBuilderUtil.CreateButton(_pilotEntryModal.transform, "BtnClosePilotEntry", "返回校园漫步",
                new Color(0.24f, 0.34f, 0.44f), Color.white,
                new Vector2(0.61f, 0.05f), new Vector2(0.96f, 0.17f), Vector2.zero, Vector2.zero, () => _pilotEntryModal.SetActive(false), 20);

            RefreshPilotModalSelections();
            _pilotEntryModal.SetActive(false);
        }

        private void RefreshPilotModalSelections()
        {
            for (int i = 0; i < 6; i++)
            {
                if (_pilotMissionBgs[i] != null)
                    _pilotMissionBgs[i].color = (_selectedPilotMission == i) ? new Color(0.14f, 0.62f, 0.88f) : new Color(0.10f, 0.26f, 0.40f);
            }
            if (_pilotAssistBtnLabel != null)
                _pilotAssistBtnLabel.text = _pilotAssistMode ? "飞控模式：新手辅助（自动平飞）" : "飞控模式：进阶拟真（自由俯仰滚转）";
            if (_pilotAircraftBtnLabel != null)
            {
                bool hasJet = _session != null && _session.Save.Data.Pilot.UnlockedAircraft.Contains("skywing_jetliner");
                _pilotAircraftBtnLabel.text = _selectedAircraftId == "skywing_jetliner"
                    ? "机型：天翔 730 客机（已解锁）"
                    : (hasJet ? "机型：天翔教练机（点击切客机）" : "机型：天翔教练机（完成3次解锁客机）");
            }
        }

        private void BuildPoliceEntryModal(Transform parent)
        {
            _policeEntryModal = UiBuilderUtil.CreatePanel(parent, "PoliceEntryModal", new Color(0.04f, 0.10f, 0.22f, 0.96f),
                new Vector2(0.17f, 0.16f), new Vector2(0.83f, 0.84f), Vector2.zero, Vector2.zero).gameObject;

            _policeEntryTitleText = UiBuilderUtil.CreateText(_policeEntryModal.transform, "Title", "发现警务巡逻特训中心！", 30, new Color(1f, 0.86f, 0.28f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.84f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _policeEntrySubText = UiBuilderUtil.CreateText(_policeEntryModal.transform, "Sub", "职业变身：铁血警官 Toto（原创警官制服 + 警帽 + 金星警徽 + 战术电击枪）", 18, new Color(0.56f, 0.88f, 1.0f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.74f), new Vector2(0.96f, 0.84f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _policeEntryDescText = UiBuilderUtil.CreateText(_policeEntryModal.transform, "Desc", "", 16, Color.white,
                TextAnchor.UpperLeft, new Vector2(0.04f, 0.56f), new Vector2(0.96f, 0.73f), Vector2.zero, Vector2.zero);

            UiBuilderUtil.CreateText(_policeEntryModal.transform, "MissionLabel", "选择警务特训任务（A–F）：", 17, new Color(0.76f, 0.94f, 1f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.47f), new Vector2(0.96f, 0.55f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            string[] policeLabels =
            {
                "A. 校园巡逻", "B. 失窃物品调查", "C. 寻找任务目标",
                "D. 追踪虚构嫌犯", "E. 战术逮捕任务", "F. 完整警务特训"
            };
            for (int i = 0; i < 6; i++)
            {
                int captured = i;
                int row = i / 3;
                int col = i % 3;
                float x0 = 0.04f + col * 0.312f;
                float x1 = x0 + 0.296f;
                float yTop = row == 0 ? 0.460f : 0.348f;
                float yBot = yTop - 0.098f;
                var btn = UiBuilderUtil.CreateButton(_policeEntryModal.transform, "BtnPoliceMission_" + i, policeLabels[i],
                    new Color(0.10f, 0.22f, 0.44f), Color.white,
                    new Vector2(x0, yBot), new Vector2(x1, yTop), Vector2.zero, Vector2.zero, () =>
                    {
                        _selectedPoliceMission = captured;
                        _session?.Audio?.PlaySfx("sfx_ui_click");
                        RefreshPoliceModalSelections();
                    }, 17);
                _policeMissionBgs[i] = btn.GetComponentInChildren<Image>();
            }

            UiBuilderUtil.CreateButton(_policeEntryModal.transform, "BtnPoliceStart", "换装警官并出勤",
                new Color(0.18f, 0.48f, 0.92f), Color.white,
                new Vector2(0.04f, 0.06f), new Vector2(0.58f, 0.19f), Vector2.zero, Vector2.zero, () =>
                {
                    _policeEntryModal.SetActive(false);
                    _onEnterPolice?.Invoke(_selectedPoliceMission);
                }, 23);

            UiBuilderUtil.CreateButton(_policeEntryModal.transform, "BtnClosePoliceEntry", "返回校园漫步",
                new Color(0.24f, 0.34f, 0.44f), Color.white,
                new Vector2(0.61f, 0.06f), new Vector2(0.96f, 0.19f), Vector2.zero, Vector2.zero, () => _policeEntryModal.SetActive(false), 20);

            RefreshPoliceModalSelections();
            _policeEntryModal.SetActive(false);
        }

        private void RefreshPoliceModalSelections()
        {
            for (int i = 0; i < 6; i++)
            {
                if (_policeMissionBgs[i] != null)
                    _policeMissionBgs[i].color = (_selectedPoliceMission == i) ? new Color(0.20f, 0.50f, 0.92f) : new Color(0.10f, 0.22f, 0.40f);
            }
        }

        private void BuildCompletedBanner(Transform parent)
        {
            _completedBanner = UiBuilderUtil.CreatePanel(parent, "CampusCompletedBanner", new Color(0.08f, 0.16f, 0.14f, 0.96f),
                new Vector2(0.24f, 0.30f), new Vector2(0.76f, 0.72f), Vector2.zero, Vector2.zero).gameObject;
            UiBuilderUtil.CreateText(_completedBanner.transform, "Title", "★ 校园探索完成！★", 42, new Color(1f, 0.88f, 0.24f),
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.68f), new Vector2(0.95f, 0.94f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _completedBodyText = UiBuilderUtil.CreateText(_completedBanner.transform, "Body", "", 22, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.68f), Vector2.zero, Vector2.zero);
            UiBuilderUtil.CreateButton(_completedBanner.transform, "BtnCloseCompleted", "继续漫步校园", new Color(1f, 0.77f, 0.17f), new Color(0.06f, 0.16f, 0.23f),
                new Vector2(0.26f, 0.08f), new Vector2(0.74f, 0.24f), Vector2.zero, Vector2.zero, () => _completedBanner.SetActive(false), 24);
            _completedBanner.SetActive(false);
        }

        private void BuildPhotoModeBar(Transform parent)
        {
            _photoBar = UiBuilderUtil.CreatePanel(parent, "PhotoModeBar", new Color(0.04f, 0.12f, 0.20f, 0.86f),
                new Vector2(0.16f, 0.03f), new Vector2(0.84f, 0.13f), Vector2.zero, Vector2.zero).gameObject;
            UiBuilderUtil.CreateText(_photoBar.transform, "Hint",
                "拍照模式：拖动鼠标旋转视角 | 滚轮缩放 | R/F 调高度 | 截图保存至 Documents/TotoRun/Screenshots",
                17, new Color(0.90f, 0.96f, 1f), TextAnchor.MiddleLeft, new Vector2(0.02f, 0f), new Vector2(0.56f, 1f), Vector2.zero, Vector2.zero);

            var dofBtn = UiBuilderUtil.CreateButton(_photoBar.transform, "BtnPhotoDof", "景深：关", new Color(0.18f, 0.44f, 0.56f), Color.white,
                new Vector2(0.57f, 0.16f), new Vector2(0.71f, 0.84f), Vector2.zero, Vector2.zero, () =>
                {
                    if (_photo != null)
                    {
                        _photo.ToggleDepthOfField();
                        _photoDofLabel.text = _photo.DepthOfFieldEnabled ? "景深：开" : "景深：关";
                    }
                }, 18);
            _photoDofLabel = dofBtn.GetComponentInChildren<Text>();

            UiBuilderUtil.CreateButton(_photoBar.transform, "BtnTakePhoto", "拍摄保存 (Space)", new Color(1f, 0.77f, 0.17f), new Color(0.06f, 0.16f, 0.23f),
                new Vector2(0.72f, 0.16f), new Vector2(0.88f, 0.84f), Vector2.zero, Vector2.zero, TriggerCapturePhoto, 18);
            UiBuilderUtil.CreateButton(_photoBar.transform, "BtnExitPhoto", "退出 (P)", new Color(0.28f, 0.36f, 0.44f), Color.white,
                new Vector2(0.89f, 0.16f), new Vector2(0.985f, 0.84f), Vector2.zero, Vector2.zero, () => _onTogglePhoto?.Invoke(), 18);
            _photoBar.SetActive(false);
        }

        private void BuildPauseAndSettings(Transform parent)
        {
            _pausePanel = UiBuilderUtil.CreatePanel(parent, "WalkPausePanel", new Color(0.06f, 0.10f, 0.16f, 0.92f),
                new Vector2(0.32f, 0.18f), new Vector2(0.68f, 0.82f), Vector2.zero, Vector2.zero).gameObject;
            UiBuilderUtil.CreateText(_pausePanel.transform, "Title", "校园漫步暂停", 40, new Color(1f, 0.88f, 0.24f),
                TextAnchor.MiddleCenter, new Vector2(0f, 0.82f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnResume", "继续漫步", new Color(0.20f, 0.62f, 0.36f), Color.white,
                new Vector2(0.12f, 0.65f), new Vector2(0.88f, 0.77f), Vector2.zero, Vector2.zero, () => _onResume?.Invoke(), 26);
            UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnSwitchRunner", "切换至本校园跑酷模式", new Color(0.12f, 0.48f, 0.64f), Color.white,
                new Vector2(0.12f, 0.49f), new Vector2(0.88f, 0.61f), Vector2.zero, Vector2.zero, () => _onSwitchToRunner?.Invoke(), 24);
            UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnWalkSettings", "镜头与音频设置", new Color(0.22f, 0.44f, 0.66f), Color.white,
                new Vector2(0.12f, 0.33f), new Vector2(0.88f, 0.45f), Vector2.zero, Vector2.zero, () =>
                {
                    _pausePanel.SetActive(false);
                    _settingsPanel.SetActive(true);
                }, 24);
            UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnMenu", "返回主菜单", new Color(0.36f, 0.40f, 0.46f), Color.white,
                new Vector2(0.12f, 0.15f), new Vector2(0.88f, 0.27f), Vector2.zero, Vector2.zero, () => _onReturnMenu?.Invoke(), 24);
            _pausePanel.SetActive(false);

            _settingsPanel = UiBuilderUtil.CreatePanel(parent, "WalkSettingsPanel", new Color(0.06f, 0.10f, 0.16f, 0.94f),
                new Vector2(0.24f, 0.14f), new Vector2(0.76f, 0.86f), Vector2.zero, Vector2.zero).gameObject;
            UiBuilderUtil.CreateText(_settingsPanel.transform, "Title", "镜头与音频设置", 32, new Color(1f, 0.88f, 0.24f),
                TextAnchor.MiddleCenter, new Vector2(0f, 0.86f), new Vector2(1f, 0.98f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            var s = _session.Save.Data.Settings;
            UiBuilderUtil.CreateSliderRow(_settingsPanel.transform, "鼠标灵敏度", Mathf.InverseLerp(0.2f, 3.0f, s.MouseSensitivity), -96f, v => { s.MouseSensitivity = Mathf.Lerp(0.2f, 3.0f, v); _session.SaveAndApplySettings(); });
            UiBuilderUtil.CreateSliderRow(_settingsPanel.transform, "镜头距离", Mathf.InverseLerp(2.5f, 11.0f, s.WalkCameraDistance), -154f, v => { s.WalkCameraDistance = Mathf.Lerp(2.5f, 11.0f, v); _session.SaveAndApplySettings(); });
            UiBuilderUtil.CreateSliderRow(_settingsPanel.transform, "镜头跟随速度", Mathf.InverseLerp(0.3f, 2.5f, s.WalkCameraSpeed), -212f, v => { s.WalkCameraSpeed = Mathf.Lerp(0.3f, 2.5f, v); _session.SaveAndApplySettings(); });
            UiBuilderUtil.CreateSliderRow(_settingsPanel.transform, "主音量", s.MasterVolume, -270f, v => { s.MasterVolume = v; _session.SaveAndApplySettings(); });

            var invBtn = UiBuilderUtil.CreateButton(_settingsPanel.transform, "BtnInvertY", "", new Color(0.18f, 0.42f, 0.56f), Color.white,
                new Vector2(0.06f, 0.22f), new Vector2(0.48f, 0.32f), Vector2.zero, Vector2.zero, () =>
                {
                    s.InvertCameraY = !s.InvertCameraY;
                    _session.SaveAndApplySettings();
                    RefreshSettingsLabels();
                }, 20);
            _invertBtnLabel = invBtn.GetComponentInChildren<Text>();

            var shBtn = UiBuilderUtil.CreateButton(_settingsPanel.transform, "BtnWalkShake", "", new Color(0.18f, 0.42f, 0.56f), Color.white,
                new Vector2(0.52f, 0.22f), new Vector2(0.94f, 0.32f), Vector2.zero, Vector2.zero, () =>
                {
                    s.CameraShakeEnabled = !s.CameraShakeEnabled;
                    RunnerCameraController.ShakeEnabled = s.CameraShakeEnabled;
                    _session.SaveAndApplySettings();
                    RefreshSettingsLabels();
                }, 20);
            _shakeBtnLabel = shBtn.GetComponentInChildren<Text>();
            RefreshSettingsLabels();

            UiBuilderUtil.CreateButton(_settingsPanel.transform, "BtnBackPause", "保存并返回", new Color(0.24f, 0.50f, 0.76f), Color.white,
                new Vector2(0.24f, 0.06f), new Vector2(0.76f, 0.16f), Vector2.zero, Vector2.zero, () =>
                {
                    _session.SaveAndApplySettings();
                    _settingsPanel.SetActive(false);
                    _pausePanel.SetActive(true);
                }, 22);
            _settingsPanel.SetActive(false);
        }

        private void RefreshSettingsLabels()
        {
            var s = _session.Save.Data.Settings;
            if (_invertBtnLabel != null) _invertBtnLabel.text = s.InvertCameraY ? "镜头垂直反转：开" : "镜头垂直反转：关";
            if (_shakeBtnLabel != null) _shakeBtnLabel.text = s.CameraShakeEnabled ? "镜头抖动：开" : "镜头抖动：关";
        }

        public void TriggerCapturePhoto()
        {
            if (_photo == null) return;
            _photoBar.SetActive(false);
            string saved = _photo.CaptureScreenshot();
            _photoBar.SetActive(true);
            _session.Audio.PlaySfx("sfx_special", 0.7f);
            if (!string.IsNullOrEmpty(saved))
                ShowToast("拍照已保存：" + System.IO.Path.GetFileName(saved));
        }

        public void ShowToast(string msg)
        {
            if (_toastPanel == null || string.IsNullOrEmpty(msg)) return;
            _toastText.text = msg;
            _toastPanel.SetActive(true);
            _toastTimer = 3.6f;
        }

        public void ShowLandmarkModal(ExplorationPoint pt, bool newlyDiscovered)
        {
            if (_infoModal == null || pt == null || pt.Checkpoint == null) return;
            _modalPoint = pt;
            var cp = pt.Checkpoint;
            var boss = cp.Boss;

            _infoTitleText.text = "发现校园地标 — " + cp.DisplayName;
            _infoBadgeText.text = newlyDiscovered
                ? string.Format("★ 打卡成功！（{0} · 地标进度 {1}/{2}）", cp.Category, _exploration.ExploredCount, _exploration.TotalCount)
                : string.Format("✓ 打卡成功 · 已记录地标（{0} · {1}）", cp.Category, cp.Verified ? "已核实资料" : "航拍/规划参考");
            _infoBodyText.text = cp.Description;

            if (boss != null)
            {
                string tierStr = BossEncounterConfig.TierDisplayName(boss.Tier);
                _infoBossHeaderText.text = pt.BossDefeated
                    ? string.Format("✓ 已击败守关牛头人：{0}（{1}）", boss.BossName, tierStr)
                    : string.Format("⚔ 发现强大的牛头人！{0}（{1}）", boss.BossName, tierStr);
                _infoBossDetailText.text = string.Format(
                    "生命值：{0}   |   招式特征：{1}\n首通奖励：+{2} 车厘子 & Boss图鉴   |   重复切磋：+{3} 车厘子\n提示：进入独立洪拳演武副场景决战，战后自动回到本打卡点。",
                    boss.MaxHp, boss.SkillsSummary, cp.FirstClearReward, cp.RepeatReward);
                _infoBossBtnLabel.text = pt.BossDefeated ? "再次挑战 Boss" : "挑战 Boss";
            }

            _badmEntryModal.SetActive(false);
            _fullMapPanel.SetActive(false);
            _infoModal.SetActive(true);
        }

        public void ShowBadmintonEntryModal(CampusActivityPoint zone)
        {
            if (_badmEntryModal == null || zone == null) return;
            _badmEntryTitleText.text = "发现羽毛球活动！";
            _badmEntrySubText.text = zone.ActivityName + "  ·  " + zone.Subtitle;
            _badmEntryDescText.text = zone.Description + "\n\n支持单人自由练习与 21 分制单打 AI 对战（简单 / 普通 / 困难），赛后自动返回当前校园位置。";
            RefreshBadmDiffButtons();
            _infoModal.SetActive(false);
            _pilotEntryModal.SetActive(false);
            _policeEntryModal.SetActive(false);
            _fullMapPanel.SetActive(false);
            _badmEntryModal.SetActive(true);
        }

        public void ShowPilotEntryModal(CampusActivityPoint zone)
        {
            if (_pilotEntryModal == null || zone == null) return;
            _pilotEntryTitleText.text = "发现航空飞行体验中心！";
            _pilotEntrySubText.text = zone.ActivityName + "  ·  " + zone.Subtitle;
            _pilotEntryDescText.text = zone.Description + "\n操作：W/S 油门 | A/D 转向 | ↑/↓ 俯仰 | ←/→ 滚转 | G 起落架 | 鼠标 观察驾驶舱 | Space 刹车/互动。任务结束后自动脱下制服并返回原校园位置！";
            RefreshPilotModalSelections();
            _infoModal.SetActive(false);
            _badmEntryModal.SetActive(false);
            _policeEntryModal.SetActive(false);
            _fullMapPanel.SetActive(false);
            _pilotEntryModal.SetActive(true);
        }

        public void ShowPoliceEntryModal(CampusActivityPoint zone)
        {
            if (_policeEntryModal == null || zone == null) return;
            _policeEntryTitleText.text = "发现警务巡逻特训中心！";
            _policeEntrySubText.text = zone.ActivityName + "  ·  " + zone.Subtitle;
            _policeEntryDescText.text = zone.Description + "\n操作：WASD 巡逻移动 | Shift 冲刺追缉 | 左键/J 战术电击交火 | F 勘察线索与逮捕已识别嫌犯（禁止误抓普通市民！）。结束后自动返回原校园位置！";
            RefreshPoliceModalSelections();
            _infoModal.SetActive(false);
            _badmEntryModal.SetActive(false);
            _pilotEntryModal.SetActive(false);
            _fullMapPanel.SetActive(false);
            _policeEntryModal.SetActive(true);
        }

        public void ShowCampusCompletedBanner(string campusName, int totalCheckpoints)
        {
            if (_completedBanner == null) return;
            _completedBodyText.text = string.Format(
                "恭喜完成【{0}】全部 {1} 处校园地标打卡与洪拳牛头人 Boss 挑战！\n已收录校园制霸成就与全图鉴纪录。",
                campusName, totalCheckpoints);
            _completedBanner.SetActive(true);
        }

        public void CloseActiveModals()
        {
            if (_infoModal != null) _infoModal.SetActive(false);
            if (_badmEntryModal != null) _badmEntryModal.SetActive(false);
            if (_pilotEntryModal != null) _pilotEntryModal.SetActive(false);
            if (_policeEntryModal != null) _policeEntryModal.SetActive(false);
            if (_completedBanner != null) _completedBanner.SetActive(false);
        }

        public void SetPhotoModeUi(bool active)
        {
            _hudRoot.SetActive(!active);
            _photoBar.SetActive(active);
            if (active)
            {
                _fullMapPanel.SetActive(false);
                CloseActiveModals();
                _pausePanel.SetActive(false);
                _settingsPanel.SetActive(false);
            }
        }

        private void SetMapPage(int requested)
        {
            if (_exploration == null) return;
            int n=_exploration.Points.Count;
            int pages=Mathf.Max(1,(n+MapPageSize-1)/MapPageSize);
            _mapPage = Mathf.Clamp(requested,0,pages-1);
            _mapPageLabel.text=string.Format("{0} / {1}",_mapPage+1,pages);
            _mapPrevious.interactable=_mapPage>0;
            _mapNext.interactable=_mapPage+1<pages;
            for(int i=0;i<_fullListLabels.Count;i++)
            {
                int index=_mapPage*MapPageSize+i;
                var label=_fullListLabels[i];
                label.transform.parent.gameObject.SetActive(index<n);
                if(index>=n)continue;
                var pt=_exploration.Points[index];
                string status=pt.BossDefeated?"已通关":pt.Explored?"待挑战":"未打卡";
                var boss=pt.Checkpoint?.Boss;
                label.text=(pt==_exploration.ActiveNavTarget?" ▶ ":"  ")+"["+status+"]  "+pt.Name+
                    (boss==null?"":"  ·  "+BossEncounterConfig.TierDisplayName(boss.Tier));
            }
        }

        public void SetFullMapOpen(bool open)
        {
            _fullMapPanel.SetActive(open);
            _hudRoot.SetActive(!open && (_photo == null || !_photo.IsActive));
            if (open)
            {
                SetMapPage(_mapPage);
                CloseActiveModals();
                if (_toastPanel != null) _toastPanel.SetActive(false);
            }
        }

        public void SetPauseOpen(bool open)
        {
            _pausePanel.SetActive(open);
            if (!open) _settingsPanel.SetActive(false);
            if (open)
            {
                _fullMapPanel.SetActive(false);
                CloseActiveModals();
            }
        }

        public void UpdateUi(CampusWalkController player, CampusWalkCamera cam, float dt)
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= dt;
                if (_toastTimer <= 0f) _toastPanel.SetActive(false);
            }

            if (_exploration != null)
            {
                string doneTag = _exploration.IsAllCompleted ? "  ★ 探索完成！" : "";
                _campusHeaderText.text = "校园漫步 · " + (_map != null ? _map.Name : "校园") + doneTag;
                _progressText.text = string.Format("地标打卡：{0} / {1}   |   洪拳 Boss：{2} / {1}",
                    _exploration.ExploredCount, _exploration.TotalCount, _exploration.DefeatedBossCount);
            }

            if (player != null && cam != null)
            {
                string moveLabel = player.CurrentSpeed > 0.25f ? (player.IsJogging ? "慢跑中" : "步行中") : "驻足观察";
                string viewLabel = cam.isFirstPerson ? "第一人称" : "第三人称";
                _modeStatusText.text = moveLabel + "  |  " + viewLabel + "视角  |  M 地图导航：飞行 / 警务 / 羽毛球 / Boss";
            }

            // Navigation target banner
            var navPanel = _navTargetText.transform.parent.gameObject;
            if (_exploration != null && player != null && (_exploration.IsNavigatingToBadminton || _exploration.IsNavigatingToPilot || _exploration.IsNavigatingToPolice || _exploration.ActiveNavTarget != null))
            {
                Vector3 target = _exploration.IsNavigatingToBadminton ? _exploration.BadmintonWorldPos
                    : (_exploration.IsNavigatingToPilot ? _exploration.PilotWorldPos
                    : (_exploration.IsNavigatingToPolice ? _exploration.PoliceWorldPos
                    : _exploration.ActiveNavTarget.WorldPos));
                string label = _exploration.IsNavigatingToBadminton ? "校园羽毛球活动区"
                    : (_exploration.IsNavigatingToPilot ? "天翔飞行体验馆"
                    : (_exploration.IsNavigatingToPolice ? (_exploration.PoliceZone != null ? _exploration.PoliceZone.ActivityName : "警务巡逻中心")
                    : _exploration.ActiveNavTarget.Name));
                float d = Vector2.Distance(new Vector2(player.transform.position.x, player.transform.position.z), new Vector2(target.x, target.z));
                navPanel.SetActive(true);
                _navTargetText.text = string.Format("导航目标：{0}（约 {1:F0} 米）", label, d);
            }
            else
            {
                navPanel.SetActive(false);
            }

            // Nearby prompt card (Badminton, Pilot Flight, Police Patrol, or Checkpoint + Boss)
            bool hideNearby = IsAnyOverlayOpen || (_photoBar != null && _photoBar.activeSelf);
            if (_exploration != null && !hideNearby && _exploration.NearbyBadmintonZone != null)
            {
                var z = _exploration.NearbyBadmintonZone;
                _nearbyCard.SetActive(true);
                _nearbyTitleText.text = "◆ 发现羽毛球活动！";
                _nearbyDescText.text = z.ActivityName + " — " + z.Description;
                _nearbyPromptText.text = "★  校园体育活动区  ·  羽毛球";
                _nearbyBtnLabel.text = "进入羽毛球 (F)";
            }
            else if (_exploration != null && !hideNearby && _exploration.NearbyPilotZone != null)
            {
                var z = _exploration.NearbyPilotZone;
                _nearbyCard.SetActive(true);
                _nearbyTitleText.text = "◆ 发现航空飞行体验中心！";
                _nearbyDescText.text = z.ActivityName + " — " + z.Description;
                _nearbyPromptText.text = "✈  佩戴墨镜驾驶 3D 飞机 · 6 大任务";
                _nearbyBtnLabel.text = "换装飞行员 (F)";
            }
            else if (_exploration != null && !hideNearby && _exploration.NearbyPoliceZone != null)
            {
                var z = _exploration.NearbyPoliceZone;
                _nearbyCard.SetActive(true);
                _nearbyTitleText.text = "◆ 发现警务巡逻特训中心！";
                _nearbyDescText.text = z.ActivityName + " — " + z.Description;
                _nearbyPromptText.text = "★  警官制服巡逻 · 线索勘察 · 追缉逮捕";
                _nearbyBtnLabel.text = "换装警官 (F)";
            }
            else if (_exploration != null && !hideNearby && _exploration.NearbyPoint != null)
            {
                var pt = _exploration.NearbyPoint;
                var boss = pt.Checkpoint != null ? pt.Checkpoint.Boss : null;
                _nearbyCard.SetActive(true);
                _nearbyTitleText.text = string.Format("◆ {0}（{1}）", pt.Name, pt.Category);
                _nearbyDescText.text = pt.Description;
                string bossHint = boss != null
                    ? string.Format("{0}({1}) · {2}", boss.BossName, BossEncounterConfig.TierDisplayName(boss.Tier), pt.BossDefeated ? "已击败" : "待挑战")
                    : "可打卡";
                _nearbyPromptText.text = string.Format("⚔  {0}", bossHint);
                _nearbyBtnLabel.text = "打卡 / Boss (F)";
            }
            else
            {
                _nearbyCard.SetActive(false);
            }

            // Live player, Badminton & Checkpoint pins on Minimap + Fullscreen Map
            if (_navigator != null && player != null)
            {
                Vector2 puv = _navigator.WorldToNormalized(player.transform.position);
                PlacePin(_miniPlayerDot, puv);
                PlacePin(_fullPlayerDot, puv);

                if (_exploration != null)
                {
                    if (_exploration.BadmintonZone != null)
                    {
                        Vector2 buv = _navigator.WorldToNormalized(_exploration.BadmintonWorldPos);
                        PlacePin(_miniBadmDot, buv);
                        PlacePin(_fullBadmDot, buv);
                    }
                    if (_exploration.PilotZone != null)
                    {
                        Vector2 puv2 = _navigator.WorldToNormalized(_exploration.PilotWorldPos);
                        PlacePin(_miniPilotDot, puv2);
                        PlacePin(_fullPilotDot, puv2);
                    }
                    if (_exploration.PoliceZone != null)
                    {
                        Vector2 quv = _navigator.WorldToNormalized(_exploration.PoliceWorldPos);
                        PlacePin(_miniPoliceDot, quv);
                        PlacePin(_fullPoliceDot, quv);
                    }

                    for (int i = 0; i < _exploration.Points.Count; i++)
                    {
                        var pt = _exploration.Points[i];
                        bool showPoint=pt.Checkpoint.Floor<2 || pt==_exploration.ActiveNavTarget;
                        if(i<_miniPoiDots.Count && _miniPoiDots[i].gameObject.activeSelf!=showPoint)_miniPoiDots[i].gameObject.SetActive(showPoint);
                        if(i<_fullPoiDots.Count && _fullPoiDots[i].gameObject.activeSelf!=showPoint)_fullPoiDots[i].gameObject.SetActive(showPoint);
                        if(!showPoint)continue;
                        Vector2 uv = _navigator.WorldToNormalized(pt.WorldPos);
                        Color col = PinColor(pt, pt == _exploration.ActiveNavTarget);
                        if (i < _miniPoiDots.Count) { PlacePin(_miniPoiDots[i], uv); _miniPoiImgs[i].color = col; }
                        if (i < _fullPoiDots.Count) { PlacePin(_fullPoiDots[i], uv); _fullPoiImgs[i].color = col; }

                    }
                }
            }
        }

        private static Color PinColor(ExplorationPoint pt, bool isNavTarget)
        {
            if (isNavTarget) return new Color(0.20f, 0.92f, 1.0f);
            if (pt.BossDefeated) return new Color(0.20f, 0.90f, 0.56f);
            if (pt.Explored) return new Color(1.0f, 0.42f, 0.20f);
            return new Color(1.0f, 0.82f, 0.18f);
        }

        private static RectTransform CreateMapPin(Transform parent, string name, float size, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(size, size);
            var img = go.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            return rt;
        }

        private static void PlacePin(RectTransform rt, Vector2 uv)
        {
            if (rt == null) return;
            Vector2 c = new Vector2(Mathf.Clamp01(uv.x), Mathf.Clamp01(uv.y));
            rt.anchorMin = c;
            rt.anchorMax = c;
            rt.anchoredPosition = Vector2.zero;
        }
    }
}
