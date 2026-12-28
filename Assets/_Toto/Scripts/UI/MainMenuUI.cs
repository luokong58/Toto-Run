// Toto 快跑 V2.2 - Strictly TWO Primary Modes on Home (Runner Mode + Campus Walk Exploration Hub; Badminton & Hong Quan Bosses triggered inside Campus Walk!), School-Categorized 7-Campus Selector, 6 Skins, Boss Codex & Settings.
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class MainMenuUI : MonoBehaviour
    {
        private sealed class MapCardRefs
        {
            public MapDefinition Def;
            public GameObject Root;
            public Image CardBg;
            public RawImage Preview;
            public Text RecordText;
            public Button ActionButton;
            public Text ActionLabel;
        }

        private GameSession _session;
        private Camera _menuCam;
        private Transform _showcaseStage;
        private Transform _showcaseAnchor;
        private CampusBlockoutBuilder _menuCampus;
        private string _builtBackdropMapId = "";
        private TotoRigRefs _showcaseToto;
        private TotoAnimatorDriver _showcaseAnim;

        private GameObject _homePanel;
        private GameObject _mapPanel;
        private GameObject _charPanel;
        private GameObject _collectPanel;
        private GameObject _settingsPanel;

        private Text _logoSubText;
        private Text _homeCampusTitle;
        private Text _homeRoutePillText;
        private Text _walletText;
        private Text _collectBodyText;

        // 7-Campus Map selection state (grouped by school/region)
        private string _activeCategory = "全部";
        private Text _mapPanelTitle;
        private Text _mapSelectedSummary;
        private Image _modeRunnerBg;
        private Image _modeWalkBg;
        private readonly Dictionary<string, Image> _catTabBgs = new Dictionary<string, Image>();
        private readonly List<MapCardRefs> _mapCards = new List<MapCardRefs>();
        private readonly List<MapCardRefs> _visibleCards = new List<MapCardRefs>();

        // Character panel (6 skins)
        private readonly List<Button> _charButtons = new List<Button>();
        private readonly List<Text> _charStatusTexts = new List<Text>();

        // Settings panel
        private static readonly Vector2Int[] Resolutions =
        {
            new Vector2Int(1280, 720),
            new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080),
        };
        private static readonly string[] QualityLabels = { "流畅 (低)", "平衡 (中)", "精致 (高)", "极致 (Ultra)" };

        private Text _resBtnLabel;
        private Text _fsBtnLabel;
        private Text _qualBtnLabel;
        private Text _tutBtnLabel;
        private Text _invertBtnLabel;
        private Text _shakeBtnLabel;

        private void Start()
        {
            _session = GameSession.EnsureExists();
            SetupShowcaseStage();
            BuildUi();
            RefreshShowcaseToto();
            ApplyCategoryFilter("全部");
            RefreshDynamicTexts();
            ShowPanel(_homePanel);
        }

        private void Update()
        {
            if (_showcaseAnchor != null)
                _showcaseAnchor.localRotation = Quaternion.Euler(0f, _charPanel.activeSelf ? Time.time * 28f : -11f + Mathf.Sin(Time.time * 0.8f) * 10f, 0f);

            if (_showcaseAnim != null)
            {
                _showcaseAnim.UpdateVisuals(PlayerAnimState.Idle, 0f, 0f, false, false, false, Time.deltaTime);
            }

            HandleKeyboardNavigation();
        }

        private void HandleKeyboardNavigation()
        {
            if (_homePanel != null && _homePanel.activeSelf)
            {
                if (KeyPressed(KeyCode.Return)) _session.StartSelectedMode();
                return;
            }

            if (_mapPanel != null && _mapPanel.activeSelf)
            {
                if (KeyPressed(KeyCode.Escape)) { _session.Audio.PlaySfx("sfx_ui_click"); ShowPanel(_homePanel); return; }
                if (KeyPressed(KeyCode.Return)) { _session.Audio.PlaySfx("sfx_ui_start"); _session.StartSelectedMode(); return; }

                int delta = 0;
                if (KeyPressed(KeyCode.RightArrow) || KeyPressed(KeyCode.D)) delta = 1;
                else if (KeyPressed(KeyCode.LeftArrow) || KeyPressed(KeyCode.A)) delta = -1;
                else if (KeyPressed(KeyCode.DownArrow) || KeyPressed(KeyCode.S)) delta = 2;
                else if (KeyPressed(KeyCode.UpArrow) || KeyPressed(KeyCode.W)) delta = -2;

                if (delta != 0 && _visibleCards.Count > 0)
                {
                    string curId = _session.Save.Data.SelectedMapId;
                    int idx = _visibleCards.FindIndex(c => c.Def.mapId == curId);
                    if (idx < 0) idx = 0;
                    int next = (idx + delta) % _visibleCards.Count;
                    if (next < 0) next += _visibleCards.Count;
                    OnMapCardAction(_visibleCards[next].Def.mapId);
                }
                return;
            }

            if (KeyPressed(KeyCode.Escape) && !_homePanel.activeSelf)
            {
                _session.Audio.PlaySfx("sfx_ui_click");
                ShowPanel(_homePanel);
            }
        }

        private static bool KeyPressed(KeyCode kc)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                switch (kc)
                {
                    case KeyCode.Return: return kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
                    case KeyCode.Escape: return kb.escapeKey.wasPressedThisFrame;
                    case KeyCode.LeftArrow: return kb.leftArrowKey.wasPressedThisFrame;
                    case KeyCode.RightArrow: return kb.rightArrowKey.wasPressedThisFrame;
                    case KeyCode.UpArrow: return kb.upArrowKey.wasPressedThisFrame;
                    case KeyCode.DownArrow: return kb.downArrowKey.wasPressedThisFrame;
                    case KeyCode.A: return kb.aKey.wasPressedThisFrame;
                    case KeyCode.D: return kb.dKey.wasPressedThisFrame;
                    case KeyCode.W: return kb.wKey.wasPressedThisFrame;
                    case KeyCode.S: return kb.sKey.wasPressedThisFrame;
                }
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(kc);
#else
            return false;
#endif
        }

        private void SetupShowcaseStage()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            CampusLight.Day(cam);
            cam.fieldOfView = 36f;
            _menuCam = cam;

            var stageGo = new GameObject("ShowcaseStage");
            _showcaseStage = stageGo.transform;
            _menuCampus = new GameObject("MenuCampus").AddComponent<CampusBlockoutBuilder>();

            CampusArt.Spawn("Campus_Podium", _showcaseStage);
            for (int i = -1; i <= 1; i += 2)
            {
                var plant = CampusArt.Spawn("Campus_Bed", _showcaseStage);
                plant.transform.localPosition = new Vector3(2.47f * i, -0.05f, -0.84f);
                CampusArt.Spawn("Campus_Tree" + (i < 0 ? 3 : 2), _showcaseStage).transform.localPosition = new Vector3(3.9f * i, -0.08f, -2.8f);
            }
            var anchorGo = new GameObject("TotoShowcaseAnchor");
            anchorGo.transform.SetParent(_showcaseStage, false);
            anchorGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            _showcaseAnchor = anchorGo.transform;

            RefreshBackdropForSelectedMap();
        }

        private void RefreshBackdropForSelectedMap()
        {
            if (_menuCampus == null || _showcaseStage == null) return;
            var sel = _session.SelectedMap;
            string mapId = sel != null ? sel.mapId : "ZHKU_HAIZHU";
            if (_builtBackdropMapId == mapId) return;
            _builtBackdropMapId = mapId;

            _menuCampus.Build(_session.GetMapData(mapId), false);
            if (sel != null && sel.menuStagePoint.sqrMagnitude > 0.01f)
            {
                _showcaseStage.position = sel.menuStagePoint;
                _showcaseStage.rotation = Quaternion.Euler(0f, sel.menuStageYaw, 0f);
            }
            else
            {
                _showcaseStage.position = new Vector3(28.6f, 0.04f, -154.4f);
                _showcaseStage.rotation = Quaternion.Euler(0f, 170f, 0f);
            }

            var cam = _menuCam != null ? _menuCam : Camera.main;
            if (cam != null)
            {
                cam.transform.position = _showcaseStage.TransformPoint(new Vector3(0.21f, 1.42f, 4.37f));
                cam.transform.LookAt(_showcaseStage.TransformPoint(new Vector3(0.896f, 1.09f, 0f)));
            }
        }

        private void RefreshShowcaseToto()
        {
            if (_showcaseToto != null) Destroy(_showcaseToto.gameObject);
            string skin = _session.Save.Data.SelectedCharacter;
            _showcaseToto = TotoCharacterBuilder.BuildToto(_showcaseAnchor, skin);
            if (_showcaseAnim == null) _showcaseAnim = _showcaseAnchor.gameObject.AddComponent<TotoAnimatorDriver>();
            _showcaseAnim.Initialize(_showcaseToto);
        }

        private void BuildUi()
        {
            var canvas = UiBuilderUtil.CreateCanvas("MainMenuCanvas", 10);

            // Top bar
            var topBar = UiBuilderUtil.CreatePanel(canvas.transform, "TopBar", new Color(0.08f, 0.14f, 0.22f, 0.90f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(54f, -120f), new Vector2(-54f, -22f));
            UiBuilderUtil.CreateText(topBar, "LogoTitle", "TOTO   快跑", 42, new Color(1f, 0.88f, 0.24f),
                TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0.42f, 1f), new Vector2(112f, 22f), new Vector2(0f, -8f), FontStyle.Bold);
            _logoSubText = UiBuilderUtil.CreateText(topBar, "LogoSub", "T O T O   R U N   V 2 . 4   ·   七校漫步探索 / 飞行员 / 警官巡逻 / 洪拳 Boss / 羽毛球", 15, new Color(0.86f, 0.94f, 1f),
                TextAnchor.LowerLeft, new Vector2(0f, 0f), new Vector2(0.58f, 0.44f), new Vector2(114f, 6f), Vector2.zero);
            CampusIcon.Add(topBar, "Logo", 60f, new Color(1f, 0.8f, 0.15f), 60f);
            _walletText = UiBuilderUtil.CreateText(topBar, "Wallet", "", 20, Color.white,
                TextAnchor.MiddleRight, new Vector2(0.44f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-34f, 0f), FontStyle.Bold);

            // Home Panel — V2.2 Architecture: Strictly TWO Primary Mode Entries (Runner Mode & Campus Walk Hub)!
            // Badminton & Hong Quan Boss Challenges are discovered and launched INSIDE Campus Walk!
            _homePanel = UiBuilderUtil.CreatePanel(canvas.transform, "HomePanel", new Color(0.08f, 0.14f, 0.22f, 0.88f),
                new Vector2(0.048f, 0.055f), new Vector2(0.375f, 0.745f), Vector2.zero, Vector2.zero).gameObject;

            UiBuilderUtil.CreateButton(_homePanel.transform, "BtnStart", "跑酷挑战", new Color(1f, 0.77f, 0.17f), new Color(0.06f, 0.16f, 0.23f),
                new Vector2(0.06f, 0.790f), new Vector2(0.94f, 0.945f), Vector2.zero, Vector2.zero, () =>
                {
                    _session.Audio.PlaySfx("sfx_ui_click");
                    OpenMapSelectForMode(PlayModeKind.Runner);
                }, 32);

            UiBuilderUtil.CreateButton(_homePanel.transform, "BtnWalk", "校园漫步", new Color(0.12f, 0.68f, 0.50f), Color.white,
                new Vector2(0.06f, 0.610f), new Vector2(0.94f, 0.765f), Vector2.zero, Vector2.zero, () =>
                {
                    _session.Audio.PlaySfx("sfx_ui_click");
                    OpenMapSelectForMode(PlayModeKind.CampusWalk);
                }, 32);

            // Clear V2.4 World-Hub info pill explaining all four in-world Campus Walk activities (NO extra Main Menu modes!)
            var hubNote = UiBuilderUtil.CreatePanel(_homePanel.transform, "WalkHubNote", new Color(0.06f, 0.26f, 0.34f, 0.92f),
                new Vector2(0.06f, 0.485f), new Vector2(0.94f, 0.590f), Vector2.zero, Vector2.zero);
            UiBuilderUtil.CreateText(hubNote, "NoteText",
                "★ 校园漫步开放世界：探索七校地标与职业体验\n    内置【飞行员体验】【警官巡逻逮捕】【洪拳 Boss】【羽毛球】",
                14, new Color(0.76f, 0.98f, 0.90f), TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            // Compact 2x2 Utility Grid (Maps, Characters, Records & Boss Codex, Settings)
            UiBuilderUtil.CreateButton(_homePanel.transform, "BtnMaps", "七校地图 (7)", new Color(0.14f, 0.44f, 0.56f), Color.white,
                new Vector2(0.06f, 0.345f), new Vector2(0.485f, 0.455f), Vector2.zero, Vector2.zero, () =>
                {
                    _session.Audio.PlaySfx("sfx_ui_click");
                    RefreshDynamicTexts();
                    ShowPanel(_mapPanel);
                }, 21);

            UiBuilderUtil.CreateButton(_homePanel.transform, "BtnChars", "角色外观 (6)", new Color(0.14f, 0.44f, 0.56f), Color.white,
                new Vector2(0.515f, 0.345f), new Vector2(0.94f, 0.455f), Vector2.zero, Vector2.zero, () =>
                {
                    _session.Audio.PlaySfx("sfx_ui_click");
                    RefreshDynamicTexts();
                    ShowPanel(_charPanel);
                }, 21);

            UiBuilderUtil.CreateButton(_homePanel.transform, "BtnCollect", "探索与图鉴", new Color(0.14f, 0.44f, 0.56f), Color.white,
                new Vector2(0.06f, 0.215f), new Vector2(0.485f, 0.325f), Vector2.zero, Vector2.zero, () =>
                {
                    _session.Audio.PlaySfx("sfx_ui_click");
                    RefreshDynamicTexts();
                    ShowPanel(_collectPanel);
                }, 21);

            UiBuilderUtil.CreateButton(_homePanel.transform, "BtnSettings", "游戏设置", new Color(0.24f, 0.34f, 0.44f), Color.white,
                new Vector2(0.515f, 0.215f), new Vector2(0.94f, 0.325f), Vector2.zero, Vector2.zero, () =>
                {
                    _session.Audio.PlaySfx("sfx_ui_click");
                    RefreshDynamicTexts();
                    ShowPanel(_settingsPanel);
                }, 21);

            UiBuilderUtil.CreateButton(_homePanel.transform, "BtnQuit", "退出游戏", new Color(0.36f, 0.22f, 0.26f), Color.white,
                new Vector2(0.06f, 0.060f), new Vector2(0.94f, 0.175f), Vector2.zero, Vector2.zero, () =>
                {
                    _session.Audio.PlaySfx("sfx_ui_click");
                    _session.QuitGame();
                }, 24);

            _homeCampusTitle = UiBuilderUtil.CreateText(_homePanel.transform, "Campus", "海珠校区", 44, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.015f, 1f), new Vector2(0.58f, 1f), new Vector2(8f, 12f), new Vector2(0f, 102f), FontStyle.Bold);
            var label = UiBuilderUtil.CreatePanel(_homePanel.transform, "Length", new Color(1f, 0.754f, 0.173f),
                new Vector2(0.52f, 1f), new Vector2(0.97f, 1f), new Vector2(0f, 30f), new Vector2(0f, 84f));
            _homeRoutePillText = UiBuilderUtil.CreateText(label, "Route", "每圈 1.53 km", 19, new Color(0.035f, 0.149f, 0.244f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, FontStyle.Bold);

            foreach (var btnName in new[] { "BtnStart", "BtnWalk", "BtnQuit" })
            {
                var tr = _homePanel.transform.Find(btnName);
                if (tr == null) continue;
                Color tint = btnName == "BtnStart" ? new Color(0.06f, 0.158f, 0.23f) : new Color(0.92f, 1f, 1f);
                CampusIcon.Add(tr, btnName, 54f, tint, 34f);
            }

            BuildMapPanel(canvas.transform);
            BuildCharacterPanel(canvas.transform);
            BuildCollectionPanel(canvas.transform);
            BuildSettingsPanel(canvas.transform);
        }

        private void OpenMapSelectForMode(PlayModeKind mode)
        {
            _session.SelectedPlayMode = mode;
            RefreshDynamicTexts();
            ShowPanel(_mapPanel);
        }

        private void BuildMapPanel(Transform parent)
        {
            _mapPanel = UiBuilderUtil.CreatePanel(parent, "MapPanel", new Color(0.04f, 0.13f, 0.22f, 0.96f),
                new Vector2(0.025f, 0.040f), new Vector2(0.695f, 0.875f), Vector2.zero, Vector2.zero).gameObject;

            _mapPanelTitle = UiBuilderUtil.CreateText(_mapPanel.transform, "Title", "选择校园地图 · 跑酷挑战", 27, new Color(1f, 0.88f, 0.28f),
                TextAnchor.MiddleLeft, new Vector2(0.02f, 0.910f), new Vector2(0.58f, 0.985f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            var bRunner = UiBuilderUtil.CreateButton(_mapPanel.transform, "BtnMode_Runner", "跑酷挑战", new Color(1f, 0.77f, 0.17f), new Color(0.06f, 0.16f, 0.23f),
                new Vector2(0.60f, 0.918f), new Vector2(0.785f, 0.980f), Vector2.zero, Vector2.zero, () =>
                {
                    _session.SelectedPlayMode = PlayModeKind.Runner;
                    _session.Audio.PlaySfx("sfx_ui_click");
                    RefreshDynamicTexts();
                }, 19);
            _modeRunnerBg = bRunner.GetComponent<Image>();

            var bWalk = UiBuilderUtil.CreateButton(_mapPanel.transform, "BtnMode_Walk", "校园漫步", new Color(0.12f, 0.68f, 0.50f), Color.white,
                new Vector2(0.798f, 0.918f), new Vector2(0.980f, 0.980f), Vector2.zero, Vector2.zero, () =>
                {
                    _session.SelectedPlayMode = PlayModeKind.CampusWalk;
                    _session.Audio.PlaySfx("sfx_ui_click");
                    RefreshDynamicTexts();
                }, 19);
            _modeWalkBg = bWalk.GetComponent<Image>();

            // 5 School-Categorized Filter Tabs covering all 7 independent campuses!
            string[] cats = { "全部", "仲恺双校区", "广警双校区", "揭阳校园", "普宁校园" };
            string[] catNames = { "BtnCat_All", "BtnCat_ZK", "BtnCat_GP", "BtnCat_JY", "BtnCat_PN" };
            string[] catLabels = { "全部校园 (7)", "仲恺双校区 (2)", "广警双校区 (2)", "揭阳校园 (2)", "普宁校园 (1)" };
            _catTabBgs.Clear();
            for (int c = 0; c < cats.Length; c++)
            {
                string capturedCat = cats[c];
                float x0 = 0.020f + c * 0.193f;
                float x1 = x0 + 0.185f;
                var tab = UiBuilderUtil.CreateButton(_mapPanel.transform, catNames[c], catLabels[c], new Color(0.10f, 0.26f, 0.36f), Color.white,
                    new Vector2(x0, 0.844f), new Vector2(x1, 0.902f), Vector2.zero, Vector2.zero, () =>
                    {
                        _session.Audio.PlaySfx("sfx_ui_click");
                        ApplyCategoryFilter(capturedCat);
                        RefreshDynamicTexts();
                    }, 16);
                _catTabBgs[capturedCat] = tab.GetComponent<Image>();
            }

            _mapCards.Clear();
            var maps = _session.Maps;
            for (int i = 0; i < maps.Count; i++)
            {
                var def = maps[i];
                var cardRt = UiBuilderUtil.CreatePanel(_mapPanel.transform, "Card_Map_" + def.mapId, new Color(0.08f, 0.24f, 0.34f, 0.96f),
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

                var prevFrame = UiBuilderUtil.CreatePanel(cardRt, "PreviewFrame", new Color(0.03f, 0.09f, 0.15f, 1f),
                    new Vector2(0.018f, 0.18f), new Vector2(0.395f, 0.93f), Vector2.zero, Vector2.zero);
                var rawGo = new GameObject("PreviewImage");
                rawGo.transform.SetParent(prevFrame, false);
                var rawRt = rawGo.AddComponent<RectTransform>();
                rawRt.anchorMin = new Vector2(0.03f, 0.04f); rawRt.anchorMax = new Vector2(0.97f, 0.96f);
                rawRt.offsetMin = Vector2.zero; rawRt.offsetMax = Vector2.zero;
                var rawImg = rawGo.AddComponent<RawImage>();
                rawImg.texture = def.ResolvePreviewTexture();
                rawImg.color = rawImg.texture != null ? Color.white : new Color(0.24f, 0.44f, 0.58f);

                UiBuilderUtil.CreateText(cardRt, "ModeBadge", def.category + " | 跑酷·漫步·Boss·羽球", 11, new Color(0.68f, 0.94f, 1f),
                    TextAnchor.MiddleCenter, new Vector2(0.018f, 0.02f), new Vector2(0.395f, 0.17f), Vector2.zero, Vector2.zero, FontStyle.Bold);

                string header = string.IsNullOrEmpty(def.campusName) || def.campusName == "主校区" ? def.schoolName : (def.schoolName + " · " + def.campusName);
                UiBuilderUtil.CreateText(cardRt, "MapName", header, 17, Color.white, TextAnchor.UpperLeft,
                    new Vector2(0.415f, 0.72f), new Vector2(0.985f, 0.95f), Vector2.zero, Vector2.zero, FontStyle.Bold);
                UiBuilderUtil.CreateText(cardRt, "MapSub", def.subtitle, 12, new Color(1f, 0.86f, 0.36f), TextAnchor.MiddleLeft,
                    new Vector2(0.415f, 0.54f), new Vector2(0.985f, 0.73f), Vector2.zero, Vector2.zero, FontStyle.Bold);
                UiBuilderUtil.CreateText(cardRt, "MapDesc", def.routeSummary, 11, new Color(0.84f, 0.92f, 0.98f), TextAnchor.UpperLeft,
                    new Vector2(0.415f, 0.30f), new Vector2(0.985f, 0.54f), Vector2.zero, Vector2.zero);

                var recTxt = UiBuilderUtil.CreateText(cardRt, "MapRecord", "", 12, new Color(0.66f, 0.96f, 0.80f), TextAnchor.MiddleLeft,
                    new Vector2(0.415f, 0.04f), new Vector2(0.750f, 0.30f), Vector2.zero, Vector2.zero, FontStyle.Bold);

                string capturedId = def.mapId;
                var btn = UiBuilderUtil.CreateButton(cardRt, "BtnSelectMap_" + def.mapId, "选择", new Color(0.10f, 0.48f, 0.64f), Color.white,
                    new Vector2(0.755f, 0.06f), new Vector2(0.982f, 0.30f), Vector2.zero, Vector2.zero, () => OnMapCardAction(capturedId), 14);

                _mapCards.Add(new MapCardRefs
                {
                    Def = def, Root = cardRt.gameObject, CardBg = cardRt.GetComponent<Image>(),
                    Preview = rawImg, RecordText = recTxt, ActionButton = btn, ActionLabel = btn.GetComponentInChildren<Text>(),
                });
            }

            _mapSelectedSummary = UiBuilderUtil.CreateText(_mapPanel.transform, "SelectedSummary", "", 14, new Color(0.86f, 0.94f, 1f),
                TextAnchor.MiddleLeft, new Vector2(0.02f, 0.092f), new Vector2(0.98f, 0.128f), Vector2.zero, Vector2.zero);

            UiBuilderUtil.CreateButton(_mapPanel.transform, "BtnBack", "返回主菜单", new Color(0.24f, 0.34f, 0.44f), Color.white,
                new Vector2(0.02f, 0.016f), new Vector2(0.26f, 0.086f), Vector2.zero, Vector2.zero, () =>
                {
                    _session.Audio.PlaySfx("sfx_ui_click");
                    ShowPanel(_homePanel);
                }, 20);

            UiBuilderUtil.CreateButton(_mapPanel.transform, "BtnStartSelectedMap", "进入跑酷挑战", new Color(1f, 0.77f, 0.17f), new Color(0.06f, 0.16f, 0.23f),
                new Vector2(0.29f, 0.016f), new Vector2(0.625f, 0.086f), Vector2.zero, Vector2.zero, () =>
                {
                    _session.Audio.PlaySfx("sfx_ui_start");
                    _session.StartGameplay(false);
                }, 22);

            UiBuilderUtil.CreateButton(_mapPanel.transform, "BtnStartWalkMap", "进入校园漫步", new Color(0.12f, 0.68f, 0.50f), Color.white,
                new Vector2(0.645f, 0.016f), new Vector2(0.980f, 0.086f), Vector2.zero, Vector2.zero, () =>
                {
                    _session.Audio.PlaySfx("sfx_ui_start");
                    _session.StartCampusWalk();
                }, 22);
        }

        private void ApplyCategoryFilter(string category)
        {
            _activeCategory = category;
            _visibleCards.Clear();
            for (int i = 0; i < _mapCards.Count; i++)
            {
                bool show = category == "全部" || _mapCards[i].Def.category == category;
                _mapCards[i].Root.SetActive(show);
                if (show) _visibleCards.Add(_mapCards[i]);
            }

            const float gridTop = 0.832f;
            const float gridBot = 0.132f;
            int rows = Mathf.Max(2, (_visibleCards.Count + 1) / 2);
            float rowPitch = (gridTop - gridBot) / rows;
            float cardH = Mathf.Min(0.28f, rowPitch - 0.010f);

            for (int k = 0; k < _visibleCards.Count; k++)
            {
                int row = k / 2;
                int col = k % 2;
                float x0 = col == 0 ? 0.020f : 0.506f;
                float x1 = col == 0 ? 0.494f : 0.980f;
                float yTop = gridTop - row * rowPitch;
                float yBot = yTop - cardH;
                var rt = _visibleCards[k].Root.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(x0, yBot);
                rt.anchorMax = new Vector2(x1, yTop);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
        }

        private void OnMapCardAction(string mapId)
        {
            var data = _session.Save.Data;
            if (data.UnlockedMaps.Contains(mapId))
            {
                _session.SelectMap(mapId);
                _session.Audio.PlaySfx("sfx_ui_click");
            }
            else if (_session.TryUnlockMap(mapId))
            {
                _session.Audio.PlaySfx("sfx_special");
            }
            else
            {
                _session.Audio.PlaySfx("sfx_hit", 0.45f);
            }
            RefreshBackdropForSelectedMap();
            RefreshDynamicTexts();
        }

        private void BuildCharacterPanel(Transform parent)
        {
            _charPanel = UiBuilderUtil.CreatePanel(parent, "CharPanel", new Color(0.08f, 0.14f, 0.22f, 0.94f),
                new Vector2(0.028f, 0.06f), new Vector2(0.62f, 0.87f), Vector2.zero, Vector2.zero).gameObject;
            UiBuilderUtil.CreateText(_charPanel.transform, "Title", "角色外观选择（跑酷 · 漫步 · 羽毛球 · 洪拳共用）", 25, new Color(1f, 0.88f, 0.28f),
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.89f), new Vector2(0.97f, 0.99f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            _charButtons.Clear();
            _charStatusTexts.Clear();
            for (int i = 0; i < CharacterSkins.All.Length; i++)
            {
                var info = CharacterSkins.All[i];
                int row = i / 2;
                int col = i % 2;
                float x0 = col == 0 ? 0.03f : 0.51f;
                float x1 = col == 0 ? 0.49f : 0.97f;
                float yTop = 0.865f - row * 0.250f;
                float yBot = yTop - 0.225f;
                var card = UiBuilderUtil.CreatePanel(_charPanel.transform, "Card_" + info.Id, new Color(0.10f, 0.24f, 0.34f, 0.95f),
                    new Vector2(x0, yBot), new Vector2(x1, yTop), Vector2.zero, Vector2.zero);
                UiBuilderUtil.CreateText(card, "Name", info.Name, 21, Color.white, TextAnchor.UpperLeft,
                    new Vector2(0.05f, 0.62f), new Vector2(0.95f, 0.94f), Vector2.zero, Vector2.zero, FontStyle.Bold);
                UiBuilderUtil.CreateText(card, "Desc", info.Description, 14, new Color(0.84f, 0.92f, 0.98f), TextAnchor.UpperLeft,
                    new Vector2(0.05f, 0.32f), new Vector2(0.95f, 0.64f), Vector2.zero, Vector2.zero);

                string capturedId = info.Id;
                var btn = UiBuilderUtil.CreateButton(card, "Action", "", new Color(0.82f, 0.18f, 0.26f), Color.white,
                    new Vector2(0.05f, 0.07f), new Vector2(0.95f, 0.30f), Vector2.zero, Vector2.zero, () => OnCharButtonClicked(capturedId), 17);
                _charButtons.Add(btn);
                _charStatusTexts.Add(btn.GetComponentInChildren<Text>());
            }

            UiBuilderUtil.CreateButton(_charPanel.transform, "BtnBack", "返回主菜单", new Color(0.32f, 0.38f, 0.46f), Color.white,
                new Vector2(0.03f, 0.025f), new Vector2(0.36f, 0.105f), Vector2.zero, Vector2.zero, () =>
                {
                    _session.Audio.PlaySfx("sfx_ui_click");
                    ShowPanel(_homePanel);
                }, 21);
        }

        private void OnCharButtonClicked(string charId)
        {
            var data = _session.Save.Data;
            if (data.UnlockedCharacters.Contains(charId))
            {
                _session.Save.SelectCharacter(charId);
                _session.Audio.PlaySfx("sfx_ui_click");
            }
            else if (_session.Save.TryUnlockCharacter(charId))
            {
                _session.Audio.PlaySfx("sfx_special");
            }
            else
            {
                _session.Audio.PlaySfx("sfx_hit", 0.45f);
            }
            RefreshShowcaseToto();
            RefreshDynamicTexts();
        }

        private void BuildCollectionPanel(Transform parent)
        {
            _collectPanel = UiBuilderUtil.CreatePanel(parent, "CollectPanel", new Color(0.08f, 0.14f, 0.22f, 0.94f),
                new Vector2(0.028f, 0.055f), new Vector2(0.64f, 0.875f), Vector2.zero, Vector2.zero).gameObject;
            UiBuilderUtil.CreateText(_collectPanel.transform, "Title", "七校探索 · 飞行员 · 警官 · 洪拳 Boss · 羽毛球成就档案", 23, new Color(1f, 0.88f, 0.28f),
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.89f), new Vector2(0.97f, 0.99f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _collectBodyText = UiBuilderUtil.CreateText(_collectPanel.transform, "Body", "", 15, Color.white,
                TextAnchor.UpperLeft, new Vector2(0.04f, 0.11f), new Vector2(0.96f, 0.88f), Vector2.zero, Vector2.zero);
            UiBuilderUtil.CreateButton(_collectPanel.transform, "BtnBack", "返回主菜单", new Color(0.32f, 0.38f, 0.46f), Color.white,
                new Vector2(0.04f, 0.022f), new Vector2(0.38f, 0.098f), Vector2.zero, Vector2.zero, () =>
                {
                    _session.Audio.PlaySfx("sfx_ui_click");
                    ShowPanel(_homePanel);
                }, 21);
        }

        private void BuildSettingsPanel(Transform parent)
        {
            _settingsPanel = UiBuilderUtil.CreatePanel(parent, "SettingsPanel", new Color(0.08f, 0.14f, 0.22f, 0.94f),
                new Vector2(0f, 0.045f), new Vector2(0.56f, 0.88f), new Vector2(44f, 0f), Vector2.zero).gameObject;
            UiBuilderUtil.CreateText(_settingsPanel.transform, "Title", "全局设置与全玩法键位说明", 25, new Color(1f, 0.88f, 0.28f),
                TextAnchor.MiddleLeft, new Vector2(0f, 0.91f), new Vector2(1f, 1f), new Vector2(28f, 0f), Vector2.zero, FontStyle.Bold);

            var s = _session.Save.Data.Settings;
            UiBuilderUtil.CreateSliderRow(_settingsPanel.transform, "主音量", s.MasterVolume, -72f, v => { s.MasterVolume = v; _session.SaveAndApplySettings(); });
            UiBuilderUtil.CreateSliderRow(_settingsPanel.transform, "音乐音量", s.MusicVolume, -118f, v => { s.MusicVolume = v; _session.SaveAndApplySettings(); });
            UiBuilderUtil.CreateSliderRow(_settingsPanel.transform, "音效音量", s.SfxVolume, -164f, v => { s.SfxVolume = v; _session.SaveAndApplySettings(); });
            UiBuilderUtil.CreateSliderRow(_settingsPanel.transform, "漫步鼠标灵敏度", Mathf.InverseLerp(0.2f, 3.0f, s.MouseSensitivity), -210f, v => { s.MouseSensitivity = Mathf.Lerp(0.2f, 3.0f, v); _session.SaveAndApplySettings(); });
            UiBuilderUtil.CreateSliderRow(_settingsPanel.transform, "漫步镜头距离", Mathf.InverseLerp(2.5f, 11.0f, s.WalkCameraDistance), -256f, v => { s.WalkCameraDistance = Mathf.Lerp(2.5f, 11.0f, v); _session.SaveAndApplySettings(); });
            UiBuilderUtil.CreateSliderRow(_settingsPanel.transform, "漫步镜头速度", Mathf.InverseLerp(0.3f, 2.5f, s.WalkCameraSpeed), -302f, v => { s.WalkCameraSpeed = Mathf.Lerp(0.3f, 2.5f, v); _session.SaveAndApplySettings(); });

            var bRes = UiBuilderUtil.CreateButton(_settingsPanel.transform, "BtnRes", "", new Color(0.20f, 0.40f, 0.62f), Color.white,
                new Vector2(0.05f, 0.495f), new Vector2(0.48f, 0.562f), Vector2.zero, Vector2.zero, CycleResolution, 18);
            _resBtnLabel = bRes.GetComponentInChildren<Text>();

            var bFs = UiBuilderUtil.CreateButton(_settingsPanel.transform, "BtnFs", "", new Color(0.20f, 0.40f, 0.62f), Color.white,
                new Vector2(0.52f, 0.495f), new Vector2(0.95f, 0.562f), Vector2.zero, Vector2.zero, ToggleFullscreen, 18);
            _fsBtnLabel = bFs.GetComponentInChildren<Text>();

            var bQual = UiBuilderUtil.CreateButton(_settingsPanel.transform, "BtnQual", "", new Color(0.20f, 0.40f, 0.62f), Color.white,
                new Vector2(0.05f, 0.410f), new Vector2(0.48f, 0.477f), Vector2.zero, Vector2.zero, CycleQuality, 18);
            _qualBtnLabel = bQual.GetComponentInChildren<Text>();

            var bTut = UiBuilderUtil.CreateButton(_settingsPanel.transform, "BtnTut", "", new Color(0.22f, 0.50f, 0.36f), Color.white,
                new Vector2(0.52f, 0.410f), new Vector2(0.95f, 0.477f), Vector2.zero, Vector2.zero, ToggleTutorial, 18);
            _tutBtnLabel = bTut.GetComponentInChildren<Text>();

            var bInv = UiBuilderUtil.CreateButton(_settingsPanel.transform, "BtnInvertY", "", new Color(0.18f, 0.42f, 0.54f), Color.white,
                new Vector2(0.05f, 0.325f), new Vector2(0.48f, 0.392f), Vector2.zero, Vector2.zero, () =>
                {
                    s.InvertCameraY = !s.InvertCameraY;
                    _session.Audio.PlaySfx("sfx_ui_click");
                    _session.SaveAndApplySettings();
                    RefreshDynamicTexts();
                }, 18);
            _invertBtnLabel = bInv.GetComponentInChildren<Text>();

            var bShake = UiBuilderUtil.CreateButton(_settingsPanel.transform, "BtnShake", "", new Color(0.18f, 0.42f, 0.54f), Color.white,
                new Vector2(0.52f, 0.325f), new Vector2(0.95f, 0.392f), Vector2.zero, Vector2.zero, () =>
                {
                    s.CameraShakeEnabled = !s.CameraShakeEnabled;
                    RunnerCameraController.ShakeEnabled = s.CameraShakeEnabled;
                    _session.Audio.PlaySfx("sfx_ui_click");
                    _session.SaveAndApplySettings();
                    RefreshDynamicTexts();
                }, 18);
            _shakeBtnLabel = bShake.GetComponentInChildren<Text>();

            UiBuilderUtil.CreateText(_settingsPanel.transform, "ControlsHelp",
                "【跑酷】A/D 换道 | W/Space 跳跃 | S 滑铲   【漫步】WASD 移动 | M 地图 | F 互动 | P 拍照\n" +
                "【飞行员】W/S 油门 | A/D 转向 | ↑/↓ 俯仰 | ←/→ 滚转 | G 起落架 | 鼠标 观察驾驶舱 | Space 刹车\n" +
                "【警官巡逻】WASD 移动 | Shift 冲刺 | 左键/J 战术交火 | F 勘察线索与逮捕已识别嫌犯\n" +
                "【羽毛球】J 击球/K 扣杀/L 吊球/U 高远   【洪拳 Boss】J 轻拳/K 重拳/L 掌击/I 格挡/Space 闪避",
                14, new Color(0.88f, 0.94f, 1f), TextAnchor.UpperLeft,
                new Vector2(0.05f, 0.11f), new Vector2(0.95f, 0.31f), Vector2.zero, Vector2.zero);

            UiBuilderUtil.CreateButton(_settingsPanel.transform, "BtnBack", "保存并返回", new Color(0.32f, 0.38f, 0.46f), Color.white,
                new Vector2(0.05f, 0.025f), new Vector2(0.48f, 0.098f), Vector2.zero, Vector2.zero, () =>
                {
                    _session.Audio.PlaySfx("sfx_ui_click");
                    _session.SaveAndApplySettings();
                    ShowPanel(_homePanel);
                }, 20);
        }

        private void CycleResolution()
        {
            var s = _session.Save.Data.Settings;
            int idx = 0;
            for (int i = 0; i < Resolutions.Length; i++)
                if (Resolutions[i].x == s.ResolutionWidth && Resolutions[i].y == s.ResolutionHeight) { idx = i; break; }
            idx = (idx + 1) % Resolutions.Length;
            s.ResolutionWidth = Resolutions[idx].x;
            s.ResolutionHeight = Resolutions[idx].y;
            _session.Audio.PlaySfx("sfx_ui_click");
            _session.SaveAndApplySettings();
            RefreshDynamicTexts();
        }

        private void ToggleFullscreen()
        {
            _session.Save.Data.Settings.Fullscreen = !_session.Save.Data.Settings.Fullscreen;
            _session.Audio.PlaySfx("sfx_ui_click");
            _session.SaveAndApplySettings();
            RefreshDynamicTexts();
        }

        private void CycleQuality()
        {
            var s = _session.Save.Data.Settings;
            s.QualityLevel = (s.QualityLevel + 1) % 4;
            _session.Audio.PlaySfx("sfx_ui_click");
            _session.SaveAndApplySettings();
            RefreshDynamicTexts();
        }

        private void ToggleTutorial()
        {
            var s = _session.Save.Data.Settings;
            s.TutorialEnabled = !s.TutorialEnabled;
            _session.Audio.PlaySfx("sfx_ui_click");
            _session.SaveAndApplySettings();
            RefreshDynamicTexts();
        }

        private void ShowPanel(GameObject active)
        {
            _homePanel.SetActive(active == _homePanel);
            _mapPanel.SetActive(active == _mapPanel);
            _charPanel.SetActive(active == _charPanel);
            _collectPanel.SetActive(active == _collectPanel);
            _settingsPanel.SetActive(active == _settingsPanel);
        }

        private void RefreshDynamicTexts()
        {
            var d = _session.Save.Data;
            var sel = _session.SelectedMap;

            int totalExplored = 0, totalBosses = 0, totalExpected = 0;
            for (int i = 0; i < _session.Maps.Count; i++)
            {
                string mid = _session.Maps[i].mapId;
                totalExplored += _session.Save.GetExploredLandmarkCount(mid);
                totalBosses += _session.Save.GetDefeatedBossCount(mid);
                totalExpected += Mathf.Max(1, _session.Maps[i].TotalWalkPoints);
            }

            if (_logoSubText != null)
                _logoSubText.text = "T O T O   R U N   V 2 . 4   ·   " + (sel != null ? sel.displayName : "海珠校区") + " · 飞行员 / 警官 / Boss / 羽毛球";
            if (_homeCampusTitle != null)
                _homeCampusTitle.text = ShortCampusTitle(sel);
            if (_homeRoutePillText != null && sel != null)
                _homeRoutePillText.text = sel.routeSummary.Contains("·") ? sel.routeSummary.Split('·')[0].Trim() : sel.routeSummary;

            _walletText.text = string.Format("车厘子：{0}  |  最高：{1}  |  飞行：{2}  |  逮捕：{3}  |  Boss：{4}/{5}",
                d.TotalCherries, d.HighScore, d.Pilot.MissionsCompleted, d.Police.SuccessfulArrests, totalBosses, totalExpected);

            // Collection, Pilot, Police, Boss Codex & 7-Campus Records
            var sb = new StringBuilder();
            sb.AppendFormat("【跑酷与资源】总最高分：{0} | 最远：{1:F0} m | 车厘子：{2} | 警徽：{3} | 彩蛋：{4}\n",
                d.HighScore, d.BestDistance, d.TotalCherries, d.TotalBadges, d.TotalHiddenEggs);
            sb.AppendLine("【七所校园跑酷 · 打卡 · 洪拳 Boss 进度】");
            for (int i = 0; i < _session.Maps.Count; i++)
            {
                var m = _session.Maps[i];
                int exp = Mathf.Max(1, m.TotalWalkPoints);
                string done = _session.Save.IsCampusCompleted(m.mapId) ? " ★制霸" : "";
                sb.AppendFormat("  · {0}：最高 {1} | 打卡 {2}/{3} | Boss {4}/{3}{5}\n",
                    m.displayName, _session.Save.GetMapHighScore(m.mapId),
                    _session.Save.GetExploredLandmarkCount(m.mapId), exp,
                    _session.Save.GetDefeatedBossCount(m.mapId), done);
            }
            sb.AppendFormat("【飞行员职业体验】出航 {0} 次 / 完成 {1} 次 / 最佳评分 {2} / 着陆 {3} / 机型：{4}\n",
                d.Pilot.MissionsPlayed, d.Pilot.MissionsCompleted, d.Pilot.BestFlightScore,
                d.Pilot.BestLandingScore,
                d.Pilot.UnlockedAircraft.Count > 0 ? string.Join("、", d.Pilot.UnlockedAircraft) : "skywing_trainer");
            sb.AppendFormat("【警官巡逻与逮捕】出勤 {0} 次 / 成功逮捕 {1} 次 / 完成 {2} 次 / 最佳 {3} / 称号：{4}\n",
                d.Police.PatrolMissionsPlayed, d.Police.SuccessfulArrests, d.Police.MissionsCompleted, d.Police.BestMissionScore,
                d.Police.UnlockedTitles.Count > 0 ? string.Join("、", d.Police.UnlockedTitles) : "实习巡逻警官");
            sb.AppendFormat("【校园羽毛球】{0} 场 / {1} 胜 / 连胜 {2}   |   【洪拳 Boss】{3} 战 / 击败 {4} / 连击 {5}\n",
                d.Badminton.MatchesPlayed, d.Badminton.Wins, d.Badminton.BestWinStreak,
                d.HongQuan.ChallengesPlayed, d.HongQuan.BossDefeats, d.HongQuan.MaxCombo);
            sb.AppendFormat("外观：{0}/{1} | 校园：{2}/{3} | 飞行徽章：{4} | 警官徽章：{5}",
                d.UnlockedCharacters.Count, CharacterSkins.All.Length, d.UnlockedMaps.Count, _session.Maps.Count,
                d.Pilot.FlightBadges.Count, d.Police.UnlockedBadges.Count);
            _collectBodyText.text = sb.ToString();

            // Map panel headers & cards
            bool walkMode = _session.SelectedPlayMode == PlayModeKind.CampusWalk;
            if (_mapPanelTitle != null)
                _mapPanelTitle.text = walkMode ? "选择校园地图 · 校园漫步（飞行 · 警务 · Boss · 羽毛球）" : "选择校园地图 · 跑酷挑战（三车道无限）";
            if (_modeRunnerBg != null) _modeRunnerBg.color = !walkMode ? new Color(1f, 0.77f, 0.17f) : new Color(0.14f, 0.28f, 0.38f);
            if (_modeWalkBg != null) _modeWalkBg.color = walkMode ? new Color(0.12f, 0.68f, 0.50f) : new Color(0.14f, 0.28f, 0.38f);
            foreach (var kv in _catTabBgs)
                kv.Value.color = kv.Key == _activeCategory ? new Color(0.14f, 0.56f, 0.74f) : new Color(0.08f, 0.20f, 0.30f);

            if (_mapSelectedSummary != null && sel != null)
                _mapSelectedSummary.text = string.Format("当前已选：{0}（{1}） — {2}   [方向键切换 · Enter 启动]",
                    sel.displayName, sel.category, sel.description);

            for (int i = 0; i < _mapCards.Count; i++)
            {
                var card = _mapCards[i];
                var def = card.Def;
                bool unlocked = d.UnlockedMaps.Contains(def.mapId);
                bool selected = d.SelectedMapId == def.mapId;
                int exp = Mathf.Max(1, def.TotalWalkPoints);
                string doneTag = _session.Save.IsCampusCompleted(def.mapId) ? " ★完成" : "";
                card.RecordText.text = unlocked
                    ? string.Format("最高 {0} | 打卡 {1}/{2} | Boss {3}/{2}{4}",
                        _session.Save.GetMapHighScore(def.mapId),
                        _session.Save.GetExploredLandmarkCount(def.mapId), exp,
                        _session.Save.GetDefeatedBossCount(def.mapId), doneTag)
                    : string.Format("未解锁 | 需 {0} 车厘子", def.unlockCherryCost);

                var tex = def.ResolvePreviewTexture();
                if (tex != null) { card.Preview.texture = tex; card.Preview.color = Color.white; }
                card.CardBg.color = selected ? new Color(0.11f, 0.34f, 0.44f, 0.98f) : new Color(0.07f, 0.21f, 0.31f, 0.95f);
                var btnImg = card.ActionButton.GetComponent<Image>();
                if (selected) { card.ActionLabel.text = "当前地图"; btnImg.color = new Color(0.18f, 0.62f, 0.38f); }
                else if (unlocked) { card.ActionLabel.text = "切换地图"; btnImg.color = new Color(0.08f, 0.48f, 0.64f); }
                else { card.ActionLabel.text = string.Format("{0}解锁", def.unlockCherryCost); btnImg.color = new Color(0.76f, 0.22f, 0.26f); }
            }

            // 6 Character skins
            for (int i = 0; i < CharacterSkins.All.Length && i < _charStatusTexts.Count; i++)
            {
                var info = CharacterSkins.All[i];
                bool unlocked = d.UnlockedCharacters.Contains(info.Id);
                bool selected = d.SelectedCharacter == info.Id;
                var img = _charButtons[i].GetComponent<Image>();
                if (selected) { _charStatusTexts[i].text = "已装备"; img.color = new Color(0.20f, 0.62f, 0.36f); }
                else if (unlocked) { _charStatusTexts[i].text = "选择装备"; img.color = new Color(0.22f, 0.50f, 0.80f); }
                else
                {
                    _charStatusTexts[i].text = info.BadgeCost > 0
                        ? string.Format("{0}车厘子+{1}警徽解锁", info.CherryCost, info.BadgeCost)
                        : string.Format("{0} 车厘子 / 校园活动解锁", info.CherryCost);
                    img.color = new Color(0.76f, 0.20f, 0.26f);
                }
            }

            var s = d.Settings;
            if (_resBtnLabel != null) _resBtnLabel.text = string.Format("分辨率：{0}x{1}", s.ResolutionWidth, s.ResolutionHeight);
            if (_fsBtnLabel != null) _fsBtnLabel.text = s.Fullscreen ? "显示：全屏窗口" : "显示：窗口模式";
            if (_qualBtnLabel != null) _qualBtnLabel.text = "画质：" + QualityLabels[Mathf.Clamp(s.QualityLevel, 0, 3)];
            if (_tutBtnLabel != null) _tutBtnLabel.text = s.TutorialEnabled ? "新手引导：开启" : "新手引导：关闭";
            if (_invertBtnLabel != null) _invertBtnLabel.text = s.InvertCameraY ? "漫步垂直反转：开" : "漫步垂直反转：关";
            if (_shakeBtnLabel != null) _shakeBtnLabel.text = s.CameraShakeEnabled ? "镜头抖动：开" : "镜头抖动：关";
        }

        private static string ShortCampusTitle(MapDefinition def)
        {
            if (def == null) return "海珠校区";
            switch (def.mapId)
            {
                case "ZHKU_HAIZHU": return "海珠校区";
                case "ZhongkaiBaiyunCampus": return "白云校区";
                case "GuangdongPoliceCollege_Jiahe": return "警院 · 嘉禾";
                case "GuangdongPoliceCollege_Binjiang": return "警院 · 滨江";
                case "JiedongNo1HighSchool": return "揭东一中";
                case "JieyangZhenliMiddleSchool": return "真理中学";
                case "PuningChaosShiHighSchool": return "潮实高中";
                default: return def.campusName;
            }
        }
    }
}
