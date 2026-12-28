// Toto 快跑 V2.4 - PoliceHUD: stylized cartoon Police Tactical HUD, live pursuit tracker, hit-marker, dynamic [F] prompt, Pause + Mission A-F switcher & Settlement modal.
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class PoliceHUD : MonoBehaviour
    {
        private Action _onTogglePause;
        private Action _onResume;
        private Action _onRestart;
        private Action<int> _onSwitchMission;
        private Action _onNextMission;
        private Action _onReturnWalk;
        private Action _onReturnMenu;
        private bool _hasReturnToWalk;

        private GameObject _hudRoot;

        // Top-Left: Officer Card
        private Text _officerTitleText;
        private Text _flavorSubtitleText;
        private RectTransform _hpFill;
        private Image _hpFillImg;
        private Text _hpText;
        private RectTransform _stamFill;
        private Text _stamText;
        private Image _blasterPillBg;
        private Text _blasterPillText;
        private Text _countersText;
        private float _shownHpRatio = 1f;
        private float _shownStamRatio = 1f;

        // Top-Center: Objective & Pursuit Tracker
        private Image _stageBadgeBg;
        private Text _stageBadgeText;
        private Text _objectiveText;
        private Text _trackerText;
        private GameObject _suspectBadgeObj;
        private Image _suspectBadgeBg;
        private Text _suspectBadgeText;
        private GameObject _resolveBarRoot;
        private RectTransform _resolveBarFill;
        private Image _resolveBarImg;

        // Top-Right: Timer & Shield Flash
        private Text _timerText;
        private Image _damageFlashImg;
        private float _damageFlashTimer;

        // Center Crosshair + Hit-Marker
        private GameObject _reticleRoot;
        private GameObject _hitMarkerRoot;
        private float _hitMarkerTimer;

        // Bottom-Center Dynamic Interact Prompt
        private GameObject _promptObj;
        private Image _promptBg;
        private Text _promptText;

        // Center-Top Toast Banner
        private GameObject _toastObj;
        private Image _toastBg;
        private Text _toastText;
        private float _toastTimer;

        // Pause Modal
        private GameObject _pausePanel;
        private readonly Button[] _missionButtons = new Button[6];

        // Settlement Modal
        private GameObject _settlementPanel;
        private Text _settleTitleText;
        private Text _settleSubtitleText;
        private Image _settleRankBg;
        private Text _settleRankText;
        private Text _settleBreakdownText;
        private Text _settleRewardsText;

        public bool IsPauseVisible { get { return _pausePanel != null && _pausePanel.activeSelf; } }
        public bool IsSettlementVisible { get { return _settlementPanel != null && _settlementPanel.activeSelf; } }

        public void Initialize(
            Action onTogglePause,
            Action onResume,
            Action onRestart,
            Action<int> onSwitchMission,
            Action onNextMission,
            Action onReturnWalk,
            Action onReturnMenu,
            bool hasReturnToWalk)
        {
            _onTogglePause = onTogglePause;
            _onResume = onResume;
            _onRestart = onRestart;
            _onSwitchMission = onSwitchMission;
            _onNextMission = onNextMission;
            _onReturnWalk = onReturnWalk;
            _onReturnMenu = onReturnMenu;
            _hasReturnToWalk = hasReturnToWalk;
            BuildUi();
        }

        private void BuildUi()
        {
            Canvas canvas = UiBuilderUtil.CreateCanvas("PoliceTacticalCanvas", 22);

            // Screen-edge red tactical shield hit vignette
            var dmgRt = CreateStyledPanel(canvas.transform, "DamageFlash", new Color(0.92f, 0.16f, 0.14f, 0f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _damageFlashImg = dmgRt.GetComponent<Image>();
            _damageFlashImg.raycastTarget = false;
            _damageFlashImg.gameObject.SetActive(false);

            _hudRoot = new GameObject("PoliceHUD");
            _hudRoot.transform.SetParent(canvas.transform, false);
            var hrt = _hudRoot.AddComponent<RectTransform>();
            hrt.anchorMin = Vector2.zero; hrt.anchorMax = Vector2.one;
            hrt.offsetMin = Vector2.zero; hrt.offsetMax = Vector2.zero;

            Color cardBg = new Color(0.05f, 0.10f, 0.19f, 0.88f);
            Color trackBg = new Color(0.08f, 0.14f, 0.24f, 0.95f);
            Color goldCol = new Color(1.00f, 0.86f, 0.24f);
            Color cyanCol = new Color(0.38f, 0.92f, 1.00f);

            // ================= TOP-LEFT: OFFICER TACTICAL CARD =================
            var officerCard = CreateStyledPanel(_hudRoot.transform, "OfficerCard", cardBg,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -228f), new Vector2(456f, -18f));

            _officerTitleText = UiBuilderUtil.CreateText(officerCard, "OfficerTitle", "★ 铁血警官 Toto · 完整警务特训", 22, goldCol,
                TextAnchor.MiddleLeft, new Vector2(0f, 0.78f), new Vector2(1f, 0.98f), new Vector2(16f, 0f), new Vector2(-14f, 0f), FontStyle.Bold);
            _officerTitleText.resizeTextForBestFit = true; _officerTitleText.resizeTextMinSize = 15; _officerTitleText.resizeTextMaxSize = 22;

            _flavorSubtitleText = UiBuilderUtil.CreateText(officerCard, "DrillTag", "原创游戏化警务特训演练（虚构演练目标 NPC）", 14, new Color(0.70f, 0.86f, 1.0f),
                TextAnchor.MiddleLeft, new Vector2(0f, 0.64f), new Vector2(1f, 0.79f), new Vector2(16f, 0f), new Vector2(-14f, 0f));

            // Tactical HP Bar
            UiBuilderUtil.CreateText(officerCard, "HpLbl", "护盾", 16, new Color(0.72f, 1.0f, 0.80f),
                TextAnchor.MiddleLeft, new Vector2(0f, 0.44f), new Vector2(0.16f, 0.62f), new Vector2(16f, 0f), Vector2.zero, FontStyle.Bold);
            var hpTrack = CreateStyledPanel(officerCard, "HpTrack", trackBg,
                new Vector2(0.17f, 0.47f), new Vector2(0.80f, 0.59f), Vector2.zero, Vector2.zero);
            _hpFill = CreateStyledPanel(hpTrack, "HpFill", new Color(0.18f, 0.84f, 0.48f, 1f),
                Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            _hpFillImg = _hpFill.GetComponent<Image>();
            _hpText = UiBuilderUtil.CreateText(officerCard, "HpVal", "100", 17, Color.white,
                TextAnchor.MiddleRight, new Vector2(0.81f, 0.44f), new Vector2(0.96f, 0.62f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            // Sprint Stamina Bar
            UiBuilderUtil.CreateText(officerCard, "StamLbl", "体力", 16, cyanCol,
                TextAnchor.MiddleLeft, new Vector2(0f, 0.25f), new Vector2(0.16f, 0.43f), new Vector2(16f, 0f), Vector2.zero, FontStyle.Bold);
            var stamTrack = CreateStyledPanel(officerCard, "StamTrack", trackBg,
                new Vector2(0.17f, 0.28f), new Vector2(0.80f, 0.40f), Vector2.zero, Vector2.zero);
            _stamFill = CreateStyledPanel(stamTrack, "StamFill", new Color(0.16f, 0.78f, 0.98f, 1f),
                Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            _stamText = UiBuilderUtil.CreateText(officerCard, "StamVal", "100", 17, cyanCol,
                TextAnchor.MiddleRight, new Vector2(0.81f, 0.25f), new Vector2(0.96f, 0.43f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            // Blaster Ready Indicator + Clues/Arrests Counter Row
            var blasterPill = CreateStyledPanel(officerCard, "BlasterPill", new Color(0.10f, 0.42f, 0.68f, 0.96f),
                new Vector2(0.03f, 0.05f), new Vector2(0.51f, 0.22f), Vector2.zero, Vector2.zero);
            _blasterPillBg = blasterPill.GetComponent<Image>();
            _blasterPillText = UiBuilderUtil.CreateText(blasterPill, "BlasterTxt", "[J/左键] 战术发射 · 就绪", 14, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(6f, 0f), new Vector2(-6f, 0f), FontStyle.Bold);

            _countersText = UiBuilderUtil.CreateText(officerCard, "CountersTxt", "线索 0/2 | 逮捕 0/1", 15, new Color(1.0f, 0.94f, 0.72f),
                TextAnchor.MiddleRight, new Vector2(0.52f, 0.05f), new Vector2(0.97f, 0.22f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            // ================= TOP-CENTER: OBJECTIVE & PURSUIT TRACKER =================
            var trackerCard = CreateStyledPanel(_hudRoot.transform, "PursuitTrackerCard", cardBg,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-370f, -166f), new Vector2(370f, -18f));

            var stageBadge = CreateStyledPanel(trackerCard, "StageBadge", new Color(0.12f, 0.44f, 0.80f, 0.96f),
                new Vector2(0.02f, 0.64f), new Vector2(0.22f, 0.92f), Vector2.zero, Vector2.zero);
            _stageBadgeBg = stageBadge.GetComponent<Image>();
            _stageBadgeText = UiBuilderUtil.CreateText(stageBadge, "StageTxt", "巡逻执勤", 17, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(4f, 0f), new Vector2(-4f, 0f), FontStyle.Bold);

            _objectiveText = UiBuilderUtil.CreateText(trackerCard, "ObjectiveTxt", "巡逻进度 0/2：前往西侧大道警戒点", 19, Color.white,
                TextAnchor.MiddleLeft, new Vector2(0.24f, 0.62f), new Vector2(0.98f, 0.94f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _objectiveText.resizeTextForBestFit = true; _objectiveText.resizeTextMinSize = 14; _objectiveText.resizeTextMaxSize = 19;

            _trackerText = UiBuilderUtil.CreateText(trackerCard, "TrackerTxt", "目标方位：前方 24 m", 17, cyanCol,
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.28f), new Vector2(0.62f, 0.58f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            var suspBadge = CreateStyledPanel(trackerCard, "SuspectStateBadge", new Color(0.76f, 0.28f, 0.14f, 0.96f),
                new Vector2(0.63f, 0.29f), new Vector2(0.98f, 0.57f), Vector2.zero, Vector2.zero);
            _suspectBadgeObj = suspBadge.gameObject;
            _suspectBadgeBg = suspBadge.GetComponent<Image>();
            _suspectBadgeText = UiBuilderUtil.CreateText(suspBadge, "SuspectStateTxt", "逃跑中", 15, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(6f, 0f), new Vector2(-6f, 0f), FontStyle.Bold);
            _suspectBadgeObj.SetActive(false);

            // Suspect Resolve Bar inside Tracker
            var resRoot = new GameObject("SuspectResolveRow");
            resRoot.transform.SetParent(trackerCard, false);
            var resRt = resRoot.AddComponent<RectTransform>();
            resRt.anchorMin = new Vector2(0.03f, 0.06f); resRt.anchorMax = new Vector2(0.98f, 0.23f);
            resRt.offsetMin = Vector2.zero; resRt.offsetMax = Vector2.zero;
            _resolveBarRoot = resRoot;

            UiBuilderUtil.CreateText(resRt, "ResLbl", "目标压制值", 14, new Color(1.0f, 0.84f, 0.54f),
                TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0.16f, 1f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            var resTrack = CreateStyledPanel(resRt, "ResTrack", trackBg,
                new Vector2(0.17f, 0.16f), new Vector2(1f, 0.84f), Vector2.zero, Vector2.zero);
            _resolveBarFill = CreateStyledPanel(resTrack, "ResFill", new Color(0.96f, 0.42f, 0.18f, 1f),
                Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            _resolveBarImg = _resolveBarFill.GetComponent<Image>();
            _resolveBarRoot.SetActive(false);

            // ================= CENTER-TOP TOAST BANNER =================
            var toastRt = CreateStyledPanel(_hudRoot.transform, "PoliceToast", new Color(0.08f, 0.14f, 0.24f, 0.94f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-370f, -228f), new Vector2(370f, -176f));
            _toastObj = toastRt.gameObject;
            _toastBg = toastRt.GetComponent<Image>();
            _toastText = UiBuilderUtil.CreateText(toastRt, "ToastTxt", "", 19, goldCol,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(16f, 4f), new Vector2(-16f, -4f), FontStyle.Bold);
            _toastText.resizeTextForBestFit = true; _toastText.resizeTextMinSize = 13; _toastText.resizeTextMaxSize = 19;
            _toastObj.SetActive(false);

            // ================= TOP-RIGHT: PAUSE + TIMER =================
            UiBuilderUtil.CreateButton(_hudRoot.transform, "BtnPause", "暂停 (Esc)", new Color(0.10f, 0.18f, 0.30f, 0.90f), Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-190f, -76f), new Vector2(-22f, -18f),
                () => { if (_onTogglePause != null) _onTogglePause(); }, 21);

            var timerCard = CreateStyledPanel(_hudRoot.transform, "TimerChip", cardBg,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-190f, -124f), new Vector2(-22f, -84f));
            _timerText = UiBuilderUtil.CreateText(timerCard, "TimerTxt", "⏱ 00:00", 19, new Color(0.88f, 0.95f, 1.0f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, FontStyle.Bold);

            // ================= CENTER TACTICAL RETICLE & HIT-MARKER =================
            BuildTacticalReticle(_hudRoot.transform);

            // ================= BOTTOM-CENTER: DYNAMIC INTERACT PROMPT =================
            var promptRt = CreateStyledPanel(_hudRoot.transform, "InteractPromptBanner", new Color(0.08f, 0.46f, 0.34f, 0.94f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-290f, 84f), new Vector2(290f, 142f));
            _promptObj = promptRt.gameObject;
            _promptBg = promptRt.GetComponent<Image>();
            _promptText = UiBuilderUtil.CreateText(promptRt, "PromptTxt", "[F] 调查线索", 23, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(16f, 4f), new Vector2(-16f, -4f), FontStyle.Bold);
            _promptText.resizeTextForBestFit = true; _promptText.resizeTextMinSize = 15; _promptText.resizeTextMaxSize = 23;
            _promptObj.SetActive(false);

            // ================= BOTTOM-LEFT: COMPACT CONTROLS LEGEND =================
            var legendCard = CreateStyledPanel(_hudRoot.transform, "ControlsLegend", new Color(0.04f, 0.08f, 0.16f, 0.80f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(22f, 18f), new Vector2(780f, 62f));
            UiBuilderUtil.CreateText(legendCard, "ControlsTxt",
                "WASD 移动  |  Shift 冲刺追逐  |  鼠标右键/QE 转向  |  J/左键 战术压制射击  |  F 调查/逮捕  |  Esc 暂停",
                16, new Color(0.90f, 0.95f, 1.0f), TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(16f, 0f), new Vector2(-12f, 0f), FontStyle.Bold);

            // ================= PAUSE MODAL (WITH MISSION A-F SWITCHER) =================
            BuildPauseModal(canvas.transform, goldCol);

            // ================= SETTLEMENT MODAL =================
            BuildSettlementModal(canvas.transform, goldCol);
        }

        private void BuildTacticalReticle(Transform parent)
        {
            _reticleRoot = new GameObject("TacticalReticle");
            _reticleRoot.transform.SetParent(parent, false);
            var rrt = _reticleRoot.AddComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.5f, 0.5f); rrt.anchorMax = new Vector2(0.5f, 0.5f);
            rrt.sizeDelta = new Vector2(44f, 44f);

            Color retCol = new Color(0.45f, 0.94f, 1.0f, 0.72f);
            CreateReticleBar(rrt, "Dot", new Vector2(0f, 0f), new Vector2(4f, 4f), 0f, retCol);
            CreateReticleBar(rrt, "Top", new Vector2(0f, 12f), new Vector2(2.5f, 10f), 0f, retCol);
            CreateReticleBar(rrt, "Bot", new Vector2(0f, -12f), new Vector2(2.5f, 10f), 0f, retCol);
            CreateReticleBar(rrt, "Left", new Vector2(-12f, 0f), new Vector2(10f, 2.5f), 0f, retCol);
            CreateReticleBar(rrt, "Right", new Vector2(12f, 0f), new Vector2(10f, 2.5f), 0f, retCol);

            _hitMarkerRoot = new GameObject("HitMarker");
            _hitMarkerRoot.transform.SetParent(rrt, false);
            var hrt = _hitMarkerRoot.AddComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0.5f, 0.5f); hrt.anchorMax = new Vector2(0.5f, 0.5f);
            hrt.sizeDelta = new Vector2(44f, 44f);
            Color hitCol = new Color(1.0f, 0.36f, 0.18f, 0.98f);
            CreateReticleBar(hrt, "HM1", new Vector2(9f, 9f), new Vector2(12f, 3.2f), 45f, hitCol);
            CreateReticleBar(hrt, "HM2", new Vector2(-9f, 9f), new Vector2(12f, 3.2f), -45f, hitCol);
            CreateReticleBar(hrt, "HM3", new Vector2(9f, -9f), new Vector2(12f, 3.2f), -45f, hitCol);
            CreateReticleBar(hrt, "HM4", new Vector2(-9f, -9f), new Vector2(12f, 3.2f), 45f, hitCol);
            _hitMarkerRoot.SetActive(false);
        }

        private static void CreateReticleBar(Transform parent, string name, Vector2 pos, Vector2 size, float angleDeg, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            rt.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            var img = go.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
        }

        private void BuildPauseModal(Transform canvasTransform, Color goldCol)
        {
            var prt = CreateStyledPanel(canvasTransform, "PausePanel", new Color(0.05f, 0.11f, 0.21f, 0.96f),
                new Vector2(0.24f, 0.12f), new Vector2(0.76f, 0.88f), Vector2.zero, Vector2.zero);
            _pausePanel = prt.gameObject;

            UiBuilderUtil.CreateText(prt, "PauseTitle", "★ 警务特训演练暂停 ★", 38, goldCol,
                TextAnchor.MiddleCenter, new Vector2(0f, 0.84f), new Vector2(1f, 0.97f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            UiBuilderUtil.CreateText(prt, "SwitchLbl", "切换警务特训任务（A – F）：", 19, new Color(0.76f, 0.90f, 1.0f),
                TextAnchor.MiddleLeft, new Vector2(0.06f, 0.74f), new Vector2(0.94f, 0.83f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            // 6 Mission Switcher Buttons in a crisp 2 x 3 grid
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                var desc = PoliceMissionManager.GetDescriptor(i);
                int col = i % 3;
                int row = i / 3;
                float xMin = 0.06f + col * 0.30f;
                float xMax = xMin + 0.28f;
                float yMax = row == 0 ? 0.73f : 0.61f;
                float yMin = yMax - 0.105f;
                string label = string.Format("{0}. {1}", desc.ShortCode, desc.Title);
                var btn = UiBuilderUtil.CreateButton(prt, "BtnMission_" + i, label,
                    new Color(0.11f, 0.24f, 0.42f), Color.white,
                    new Vector2(xMin, yMin), new Vector2(xMax, yMax), Vector2.zero, Vector2.zero,
                    () => { if (_onSwitchMission != null) _onSwitchMission(idx); }, 18);
                btn.image.color = new Color(0.11f, 0.24f, 0.42f);
                _missionButtons[i] = btn;
            }

            // Primary Pause Action Buttons
            UiBuilderUtil.CreateButton(prt, "BtnResume", "继续巡逻", new Color(0.98f, 0.76f, 0.16f), new Color(0.06f, 0.14f, 0.22f),
                new Vector2(0.12f, 0.37f), new Vector2(0.88f, 0.48f), Vector2.zero, Vector2.zero,
                () => { if (_onResume != null) _onResume(); }, 25);

            UiBuilderUtil.CreateButton(prt, "BtnRestart", "重新开始本任务", new Color(0.12f, 0.46f, 0.72f), Color.white,
                new Vector2(0.12f, 0.25f), new Vector2(0.88f, 0.35f), Vector2.zero, Vector2.zero,
                () => { if (_onRestart != null) _onRestart(); }, 23);

            var walkBtn = UiBuilderUtil.CreateButton(prt, "BtnReturnWalk", _hasReturnToWalk ? "返回校园漫步（恢复原位置）" : "返回校园漫步",
                new Color(0.12f, 0.64f, 0.46f), Color.white,
                new Vector2(0.12f, 0.13f), new Vector2(0.88f, 0.23f), Vector2.zero, Vector2.zero,
                () => { if (_onReturnWalk != null) _onReturnWalk(); }, 23);
            walkBtn.image.color = new Color(0.12f, 0.64f, 0.46f);

            UiBuilderUtil.CreateButton(prt, "BtnMenu", "返回主菜单", new Color(0.20f, 0.27f, 0.37f), Color.white,
                new Vector2(0.12f, 0.03f), new Vector2(0.88f, 0.11f), Vector2.zero, Vector2.zero,
                () => { if (_onReturnMenu != null) _onReturnMenu(); }, 20);

            _pausePanel.SetActive(false);
        }

        private void BuildSettlementModal(Transform canvasTransform, Color goldCol)
        {
            var srt = CreateStyledPanel(canvasTransform, "SettlementPanel", new Color(0.05f, 0.11f, 0.22f, 0.96f),
                new Vector2(0.19f, 0.10f), new Vector2(0.81f, 0.90f), Vector2.zero, Vector2.zero);
            _settlementPanel = srt.gameObject;

            _settleTitleText = UiBuilderUtil.CreateText(srt, "SettleTitle", "★ 警务特训任务圆满完成！★", 38, goldCol,
                TextAnchor.MiddleCenter, new Vector2(0f, 0.85f), new Vector2(1f, 0.97f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            _settleSubtitleText = UiBuilderUtil.CreateText(srt, "SettleSubtitle", "原创游戏化警务特训演练（虚构演练目标 NPC）", 17, new Color(0.72f, 0.88f, 1.0f),
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.78f), new Vector2(0.96f, 0.85f), Vector2.zero, Vector2.zero);

            // Grade Badge
            var rankRt = CreateStyledPanel(srt, "GradeBadge", new Color(1.0f, 0.78f, 0.16f, 1f),
                new Vector2(0.05f, 0.49f), new Vector2(0.25f, 0.76f), Vector2.zero, Vector2.zero);
            _settleRankBg = rankRt.GetComponent<Image>();
            UiBuilderUtil.CreateText(rankRt, "RankLbl", "特训评级", 18, new Color(0.08f, 0.14f, 0.24f),
                TextAnchor.UpperCenter, new Vector2(0f, 0.72f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _settleRankText = UiBuilderUtil.CreateText(rankRt, "RankVal", "S", 74, new Color(0.06f, 0.12f, 0.22f),
                TextAnchor.MiddleCenter, new Vector2(0f, 0.04f), new Vector2(1f, 0.78f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            // Score Breakdown Box
            var statsBox = CreateStyledPanel(srt, "ScoreBreakdownBox", new Color(0.08f, 0.16f, 0.30f, 0.94f),
                new Vector2(0.28f, 0.49f), new Vector2(0.95f, 0.76f), Vector2.zero, Vector2.zero);
            _settleBreakdownText = UiBuilderUtil.CreateText(statsBox, "BreakdownTxt", "", 20, Color.white,
                TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(18f, 12f), new Vector2(-16f, -12f));

            // Rewards & Unlocks Box
            var rewBox = CreateStyledPanel(srt, "RewardsBox", new Color(0.08f, 0.18f, 0.28f, 0.94f),
                new Vector2(0.05f, 0.21f), new Vector2(0.95f, 0.46f), Vector2.zero, Vector2.zero);
            _settleRewardsText = UiBuilderUtil.CreateText(rewBox, "RewardsTxt", "", 20, new Color(1.0f, 0.94f, 0.68f),
                TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(18f, 12f), new Vector2(-18f, -12f));

            // Action Buttons Row: 再战一次 / 下一任务 / 返回校园漫步 / 主菜单
            UiBuilderUtil.CreateButton(srt, "BtnRetry", "再战一次", new Color(0.98f, 0.76f, 0.16f), new Color(0.06f, 0.14f, 0.22f),
                new Vector2(0.05f, 0.06f), new Vector2(0.27f, 0.17f), Vector2.zero, Vector2.zero,
                () => { if (_onRestart != null) _onRestart(); }, 22);

            var nextBtn = UiBuilderUtil.CreateButton(srt, "BtnNextMission", "下一任务", new Color(0.12f, 0.48f, 0.84f), Color.white,
                new Vector2(0.29f, 0.06f), new Vector2(0.51f, 0.17f), Vector2.zero, Vector2.zero,
                () => { if (_onNextMission != null) _onNextMission(); }, 22);
            nextBtn.image.color = new Color(0.12f, 0.48f, 0.84f);

            var walkBtn = UiBuilderUtil.CreateButton(srt, "BtnReturnWalk", "返回校园漫步", new Color(0.12f, 0.64f, 0.46f), Color.white,
                new Vector2(0.53f, 0.06f), new Vector2(0.79f, 0.17f), Vector2.zero, Vector2.zero,
                () => { if (_onReturnWalk != null) _onReturnWalk(); }, 22);
            walkBtn.image.color = new Color(0.12f, 0.64f, 0.46f);

            UiBuilderUtil.CreateButton(srt, "BtnMenu", "主菜单", new Color(0.20f, 0.27f, 0.37f), Color.white,
                new Vector2(0.81f, 0.06f), new Vector2(0.95f, 0.17f), Vector2.zero, Vector2.zero,
                () => { if (_onReturnMenu != null) _onReturnMenu(); }, 20);

            _settlementPanel.SetActive(false);
        }

        public void ShowToast(string message, Color textColor, float duration = 2.6f, Color? bgTint = null)
        {
            if (_toastObj == null || string.IsNullOrEmpty(message)) return;
            _toastObj.SetActive(true);
            _toastText.text = message;
            _toastText.color = textColor;
            if (_toastBg != null) _toastBg.color = bgTint ?? new Color(0.08f, 0.14f, 0.24f, 0.94f);
            _toastTimer = duration;
        }

        public void ShowHitMarker()
        {
            if (_hitMarkerRoot == null) return;
            _hitMarkerRoot.SetActive(true);
            _hitMarkerTimer = 0.18f;
        }

        public void TriggerDamageFlash()
        {
            if (_damageFlashImg == null) return;
            _damageFlashImg.gameObject.SetActive(true);
            _damageFlashTimer = 0.28f;
        }

        public void UpdateHud(
            PoliceMissionManager missions,
            Vector3 playerPos,
            Vector3 cameraForward,
            SuspectNPCController primarySuspect,
            InteractPromptInfo prompt,
            bool blasterReady,
            float dt)
        {
            if (missions == null) return;
            float smooth = 1f - Mathf.Exp(-12f * Mathf.Max(0.001f, dt));

            // 1. Officer Card
            string missionTitle = missions.Descriptor != null
                ? string.Format("{0} · {1}", missions.Descriptor.ShortCode, missions.Descriptor.Title)
                : "警务特训";
            _officerTitleText.text = "★ 铁血警官 Toto · " + missionTitle;
            _flavorSubtitleText.text = missions.GetFlavorNotice();

            float hpRatio = Mathf.Clamp01(missions.PlayerTacticalHp / PoliceMissionManager.MaxTacticalHp);
            _shownHpRatio = Mathf.Lerp(_shownHpRatio, hpRatio, smooth);
            _hpFill.anchorMax = new Vector2(_shownHpRatio, 1f);
            _hpText.text = Mathf.RoundToInt(missions.PlayerTacticalHp).ToString();
            _hpFillImg.color = hpRatio > 0.50f
                ? new Color(0.18f, 0.84f, 0.48f, 1f)
                : (hpRatio > 0.25f ? new Color(0.96f, 0.72f, 0.16f, 1f) : new Color(0.94f, 0.22f, 0.20f, 1f));

            float stamRatio = Mathf.Clamp01(missions.PlayerStamina / PoliceMissionManager.MaxStamina);
            _shownStamRatio = Mathf.Lerp(_shownStamRatio, stamRatio, smooth);
            _stamFill.anchorMax = new Vector2(_shownStamRatio, 1f);
            _stamText.text = Mathf.RoundToInt(missions.PlayerStamina).ToString();

            if (_blasterPillBg != null)
                _blasterPillBg.color = blasterReady ? new Color(0.10f, 0.46f, 0.74f, 0.96f) : new Color(0.28f, 0.34f, 0.44f, 0.90f);
            _blasterPillText.text = blasterReady ? "[J/左键] 战术发射 · 就绪" : "[J/左键] 战术充能中...";

            string falseTag = missions.FalseArrestAttempts == 0 ? "零误抓 ✓" : ("误抓 " + missions.FalseArrestAttempts);
            if (missions.Evidence != null && missions.Evidence.TotalCount > 0)
            {
                _countersText.text = string.Format("线索 {0}/{1} | 逮捕 {2}/{3} | {4}",
                    missions.Evidence.CollectedCount, missions.Evidence.TotalCount,
                    missions.SuccessfulArrests, missions.RequiredArrests, falseTag);
            }
            else if (missions.ActivePatrol != null && missions.ActivePatrol.TotalCount > 0)
            {
                _countersText.text = string.Format("哨点 {0}/{1} | {2}",
                    missions.ActivePatrol.VisitedCount, missions.ActivePatrol.TotalCount, falseTag);
            }
            else
            {
                _countersText.text = string.Format("逮捕 {0}/{1} | 命中 {2} | {3}",
                    missions.SuccessfulArrests, missions.RequiredArrests, missions.BlasterHitsLanded, falseTag);
            }

            // 2. Objective & Pursuit Tracker
            _stageBadgeText.text = missions.GetStageDisplayName();
            _stageBadgeBg.color = GetStageColor(missions.Stage);
            _objectiveText.text = missions.GetObjectiveText();

            UpdateTargetDirectionAndSuspectBadge(missions, playerPos, cameraForward, primarySuspect);

            // 3. Timer
            int mins = Mathf.FloorToInt(missions.ElapsedTime / 60f);
            int secs = Mathf.FloorToInt(missions.ElapsedTime % 60f);
            _timerText.text = string.Format("⏱ {0:00}:{1:00}", mins, secs);

            // 4. Bottom-Center Dynamic Interact Prompt
            if (prompt != null && prompt.Visible)
            {
                _promptObj.SetActive(true);
                _promptText.text = prompt.PromptText;
                switch (prompt.PreviewKind)
                {
                    case ArrestOutcome.Success:
                        _promptBg.color = new Color(0.10f, 0.62f, 0.38f, 0.96f);
                        break;
                    case ArrestOutcome.EvidenceCollected:
                    case ArrestOutcome.HqReported:
                        _promptBg.color = new Color(0.12f, 0.44f, 0.78f, 0.95f);
                        break;
                    case ArrestOutcome.WrongCivilian:
                        _promptBg.color = new Color(0.56f, 0.24f, 0.16f, 0.92f);
                        break;
                    default:
                        _promptBg.color = new Color(0.68f, 0.42f, 0.10f, 0.94f);
                        break;
                }
            }
            else if (_promptObj.activeSelf)
            {
                _promptObj.SetActive(false);
            }

            // 5. Timers (Toast, Hit-Marker, Damage Flash)
            if (_toastTimer > 0f)
            {
                _toastTimer -= dt;
                if (_toastTimer <= 0f) _toastObj.SetActive(false);
            }
            if (_hitMarkerTimer > 0f)
            {
                _hitMarkerTimer -= dt;
                if (_hitMarkerTimer <= 0f && _hitMarkerRoot != null) _hitMarkerRoot.SetActive(false);
            }
            if (_damageFlashTimer > 0f && _damageFlashImg != null)
            {
                _damageFlashTimer = Mathf.Max(0f, _damageFlashTimer - dt);
                float alpha = (_damageFlashTimer / 0.28f) * 0.34f;
                _damageFlashImg.color = new Color(0.92f, 0.14f, 0.12f, alpha);
                if (_damageFlashTimer <= 0f) _damageFlashImg.gameObject.SetActive(false);
            }
        }

        private void UpdateTargetDirectionAndSuspectBadge(
            PoliceMissionManager missions,
            Vector3 playerPos,
            Vector3 cameraForward,
            SuspectNPCController primarySuspect)
        {
            Vector3 targetPos;
            string targetLabel;
            bool hasTarget = false;
            bool showSuspectState = false;

            if (missions.Stage == PoliceMissionStage.Patrolling && missions.ActivePatrol != null)
            {
                PatrolWaypoint wp = missions.ActivePatrol.SampleNextWaypoint();
                if (wp != null)
                {
                    targetPos = new Vector3(wp.X, 0f, wp.Z);
                    targetLabel = "巡逻哨点";
                    hasTarget = true;
                }
                else
                {
                    targetPos = Vector3.zero;
                    targetLabel = "";
                }
            }
            else if (missions.Stage == PoliceMissionStage.Investigating && missions.Evidence != null)
            {
                EvidenceClue clue = missions.Evidence.FindNearestUncollected(playerPos.x, playerPos.z, out float _);
                if (clue != null)
                {
                    targetPos = new Vector3(clue.X, 0f, clue.Z);
                    targetLabel = clue.IsBriefcase ? "演练手提箱" : "发光物证";
                    hasTarget = true;
                }
                else
                {
                    targetPos = Vector3.zero;
                    targetLabel = "";
                }
            }
            else if (missions.Stage == PoliceMissionStage.ReturnToHQ)
            {
                targetPos = new Vector3(missions.HqX, 0f, missions.HqZ);
                targetLabel = "警务训练中心 HQ";
                hasTarget = true;
            }
            else if (primarySuspect != null && !primarySuspect.IsArrested)
            {
                targetPos = primarySuspect.WorldPos;
                targetLabel = "追踪目标";
                hasTarget = true;
                showSuspectState = true;
            }
            else
            {
                targetPos = Vector3.zero;
                targetLabel = "";
            }

            if (hasTarget)
            {
                float dist = PatrolRouteData.Distance2D(playerPos.x, playerPos.z, targetPos.x, targetPos.z);
                string dirLabel = DescribeRelativeDirection(playerPos, cameraForward, targetPos);
                if (showSuspectState && primarySuspect != null)
                {
                    int pct = Mathf.RoundToInt(primarySuspect.ResolveRatio * 100f);
                    _trackerText.text = string.Format("{0}：{1} {2:F0} m  |  压制值 {3}%", targetLabel, dirLabel, dist, pct);
                }
                else
                {
                    _trackerText.text = string.Format("{0}：{1} {2:F0} m", targetLabel, dirLabel, dist);
                }
            }
            else
            {
                _trackerText.text = "演练场通讯正常 · 准备就绪";
            }

            if (showSuspectState && primarySuspect != null)
            {
                _suspectBadgeObj.SetActive(true);
                _resolveBarRoot.SetActive(true);
                _resolveBarFill.anchorMax = new Vector2(primarySuspect.ResolveRatio, 1f);
                _resolveBarImg.color = primarySuspect.State == SuspectAiState.Surrender
                    ? new Color(0.18f, 0.88f, 0.50f, 1f)
                    : (primarySuspect.ResolveRatio <= 0.35f ? new Color(1.0f, 0.78f, 0.16f, 1f) : new Color(0.96f, 0.34f, 0.18f, 1f));

                switch (primarySuspect.State)
                {
                    case SuspectAiState.Idle:
                    case SuspectAiState.Patrol:
                        _suspectBadgeText.text = "巡逻中";
                        _suspectBadgeBg.color = new Color(0.24f, 0.42f, 0.64f, 0.96f);
                        break;
                    case SuspectAiState.Alert:
                        _suspectBadgeText.text = "⚠ 警戒中！";
                        _suspectBadgeBg.color = new Color(0.86f, 0.56f, 0.10f, 0.96f);
                        break;
                    case SuspectAiState.Escape:
                        _suspectBadgeText.text = primarySuspect.IsArmed ? "逃跑中（武装）" : "逃跑中";
                        _suspectBadgeBg.color = new Color(0.84f, 0.20f, 0.16f, 0.96f);
                        break;
                    case SuspectAiState.Surrender:
                        _suspectBadgeText.text = "已举手投降 — 按 F 逮捕!";
                        _suspectBadgeBg.color = new Color(0.12f, 0.66f, 0.38f, 0.98f);
                        break;
                    case SuspectAiState.Arrested:
                        _suspectBadgeText.text = "已佩戴手铐归案";
                        _suspectBadgeBg.color = new Color(0.12f, 0.52f, 0.68f, 0.96f);
                        break;
                }
            }
            else
            {
                if (_suspectBadgeObj.activeSelf) _suspectBadgeObj.SetActive(false);
                if (_resolveBarRoot.activeSelf) _resolveBarRoot.SetActive(false);
            }
        }

        public void ShowActive(int activeMissionIndex)
        {
            if (_hudRoot != null) _hudRoot.SetActive(true);
            if (_pausePanel != null) _pausePanel.SetActive(false);
            if (_settlementPanel != null) _settlementPanel.SetActive(false);
            if (_promptObj != null) _promptObj.SetActive(false);
            _shownHpRatio = 1f;
            _shownStamRatio = 1f;
            HighlightMissionButton(activeMissionIndex);
        }

        public void ShowPaused(int activeMissionIndex)
        {
            if (_hudRoot != null) _hudRoot.SetActive(false);
            if (_pausePanel != null) _pausePanel.SetActive(true);
            if (_settlementPanel != null) _settlementPanel.SetActive(false);
            HighlightMissionButton(activeMissionIndex);
        }

        public void ShowSettlement(PoliceMissionManager missions, List<string> newUnlocks)
        {
            if (_hudRoot != null) _hudRoot.SetActive(false);
            if (_pausePanel != null) _pausePanel.SetActive(false);
            if (_settlementPanel != null) _settlementPanel.SetActive(true);

            bool succeeded = missions.Stage == PoliceMissionStage.Completed;
            string mName = missions.Descriptor != null
                ? string.Format("任务 {0} · {1}", missions.Descriptor.ShortCode, missions.Descriptor.Title)
                : "警务特训";

            _settleTitleText.text = succeeded
                ? string.Format("★ {0} — 圆满完成！★", mName)
                : string.Format("{0} — 演练中止", mName);
            _settleTitleText.color = succeeded ? new Color(1.0f, 0.88f, 0.24f) : new Color(1.0f, 0.50f, 0.42f);
            _settleSubtitleText.text = missions.GetFlavorNotice();

            string rank = string.IsNullOrEmpty(missions.Rank) ? "C" : missions.Rank;
            _settleRankText.text = rank;
            switch (rank)
            {
                case "S": _settleRankBg.color = new Color(1.00f, 0.80f, 0.16f, 1f); break;
                case "A": _settleRankBg.color = new Color(0.24f, 0.72f, 0.96f, 1f); break;
                case "B": _settleRankBg.color = new Color(0.24f, 0.78f, 0.54f, 1f); break;
                default:  _settleRankBg.color = new Color(0.64f, 0.58f, 0.48f, 1f); break;
            }

            int mins = Mathf.FloorToInt(missions.ElapsedTime / 60f);
            float secs = missions.ElapsedTime - mins * 60f;
            string timeStr = mins > 0 ? string.Format("{0}分{1:00.0}秒", mins, secs) : string.Format("{0:F1} 秒", secs);

            _settleBreakdownText.text = string.Format(
                "综合评分：{0} / 1000\n" +
                "• 识别准确度：{1} 分   |   • 线索与巡逻：{2} 分\n" +
                "• 零误抓奖励：{3} 分（误抓 {4} 次）\n" +
                "• 成功逮捕：{5} / {6}（+{7} 分）   |   • 任务用时：{8}（+{9} 分）",
                missions.Score,
                missions.IdentificationScore, missions.EvidenceScore,
                missions.ZeroFalseArrestBonus, missions.FalseArrestAttempts,
                missions.SuccessfulArrests, missions.RequiredArrests, missions.ArrestBonus,
                timeStr, missions.SpeedBonus);

            var sb = new StringBuilder();
            sb.AppendFormat("★ 奖励车厘子：+{0} 颗", missions.CherryReward);
            if (succeeded && missions.SuccessfulArrests > 0)
                sb.Append("   |   ★ 警官徽章 +1");
            sb.AppendLine();
            sb.AppendFormat("★ 本次演练评定称号：【{0}】\n", missions.TitleEarned);
            if (newUnlocks != null && newUnlocks.Count > 0)
            {
                sb.Append("★ 新解锁警官荣誉/配饰：");
                for (int i = 0; i < newUnlocks.Count; i++)
                {
                    if (i > 0) sb.Append("、");
                    sb.Append("「").Append(newUnlocks[i]).Append("」");
                }
                sb.AppendLine();
            }
            else if (succeeded)
            {
                sb.AppendLine("★ 提示：点击【下一任务】可体验全部 A–F 六大警务特训任务，返回校园将自动恢复默认服装与原坐标！");
            }
            else
            {
                sb.AppendLine("★ 提示：利用建筑物掩体躲避武装演练弹丸，连射耗尽压制值即可安全逮捕！");
            }
            _settleRewardsText.text = sb.ToString().TrimEnd();
        }

        private void HighlightMissionButton(int activeIdx)
        {
            for (int i = 0; i < _missionButtons.Length; i++)
            {
                if (_missionButtons[i] == null) continue;
                bool active = i == activeIdx;
                _missionButtons[i].image.color = active
                    ? new Color(0.96f, 0.72f, 0.16f)
                    : new Color(0.11f, 0.24f, 0.42f);
                var lbl = _missionButtons[i].GetComponentInChildren<Text>();
                if (lbl != null)
                    lbl.color = active ? new Color(0.06f, 0.14f, 0.24f) : Color.white;
            }
        }

        private static string DescribeRelativeDirection(Vector3 from, Vector3 forward, Vector3 to)
        {
            Vector3 f = new Vector3(forward.x, 0f, forward.z);
            if (f.sqrMagnitude < 0.001f) f = Vector3.forward;
            f.Normalize();
            Vector3 d = new Vector3(to.x - from.x, 0f, to.z - from.z);
            if (d.sqrMagnitude < 0.01f) return "脚下";
            d.Normalize();

            float angle = Vector3.SignedAngle(f, d, Vector3.up);
            if (angle >= -25f && angle <= 25f) return "↑ 前方";
            if (angle > 25f && angle <= 70f) return "↗ 右前方";
            if (angle > 70f && angle <= 115f) return "→ 右侧";
            if (angle < -25f && angle >= -70f) return "↖ 左前方";
            if (angle < -70f && angle >= -115f) return "← 左侧";
            return "↓ 后方";
        }

        private static Color GetStageColor(PoliceMissionStage stage)
        {
            switch (stage)
            {
                case PoliceMissionStage.Patrolling: return new Color(0.12f, 0.44f, 0.80f, 0.96f);
                case PoliceMissionStage.Investigating: return new Color(0.76f, 0.52f, 0.10f, 0.96f);
                case PoliceMissionStage.Identifying: return new Color(0.56f, 0.28f, 0.78f, 0.96f);
                case PoliceMissionStage.Chasing: return new Color(0.84f, 0.22f, 0.16f, 0.96f);
                case PoliceMissionStage.Arresting: return new Color(0.10f, 0.64f, 0.38f, 0.98f);
                case PoliceMissionStage.ReturnToHQ: return new Color(0.14f, 0.54f, 0.72f, 0.96f);
                case PoliceMissionStage.Completed: return new Color(0.14f, 0.68f, 0.44f, 0.96f);
                default: return new Color(0.52f, 0.20f, 0.22f, 0.96f);
            }
        }

        private static RectTransform CreateStyledPanel(Transform parent, string name, Color bg, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rt = UiBuilderUtil.CreatePanel(parent, name, bg, anchorMin, anchorMax, offsetMin, offsetMax);
            var img = rt.GetComponent<Image>();
            if (img != null) img.color = bg;
            return rt;
        }
    }
}
