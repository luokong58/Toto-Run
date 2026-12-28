// Toto 快跑 V2.1 - Hong Quan martial arts HUD, Boss 3-phase bar, combo/move banner, pause & victory/defeat settlement.
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class HongQuanUIController : MonoBehaviour
    {
        private Action _onTogglePause;
        private Action _onResume;
        private Action _onRestart;
        private Action _onReturnWalk;
        private Action _onBackMenu;
        private bool _hasReturnToWalk;
        private string _bossHeaderLabel = "蛮角牛头人 · 演武霸主";

        private GameObject _hudRoot;

        // Top-Left: Toto HP / Stamina / Counter prompt
        private RectTransform _playerHpFill;
        private Image _playerHpFillImg;
        private Text _playerHpText;
        private RectTransform _playerStamFill;
        private Text _playerStamText;
        private GameObject _counterPromptObj;
        private Image _counterPromptBg;
        private Text _counterPromptText;
        private float _shownPlayerHpRatio = 1f;
        private float _shownPlayerStamRatio = 1f;

        // Top-Center: Minotaur Boss HP / 3-Phase / Stagger / Warning Callout
        private RectTransform _bossHpFill;
        private Image _bossHpFillImg;
        private Text _bossHpText;
        private RectTransform _bossStaggerFill;
        private Image _bossPhaseBadgeBg;
        private Text _bossPhaseText;
        private GameObject _bossWarningObj;
        private Image _bossWarningBg;
        private Text _bossWarningText;
        private float _shownBossHpRatio = 1f;

        // Right-Side: Dramatic Combo & Active Hong Quan Move Banner
        private GameObject _comboBannerObj;
        private RectTransform _comboBannerRt;
        private Text _comboCountText;
        private Text _moveNameText;
        private Text _moveSubText;
        private float _comboBannerTimer;
        private float _comboPopScale = 1f;

        // Floating Center-Top Callout Toast
        private GameObject _toastObj;
        private Text _toastText;
        private float _toastTimer;

        // Overlays
        private GameObject _pausePanel;
        private GameObject _settlementPanel;
        private Text _settleTitleText;
        private Text _settleRankText;
        private Image _settleRankBg;
        private Text _settleStatsText;
        private Text _settleRewardsText;
        private GameObject _outfitUnlockBadge;

        public bool IsPauseVisible { get { return _pausePanel != null && _pausePanel.activeSelf; } }
        public bool IsSettlementVisible { get { return _settlementPanel != null && _settlementPanel.activeSelf; } }

        public void Initialize(GameSession session, Action onTogglePause, Action onResume, Action onRestart, Action onReturnWalk, Action onBackMenu, bool hasReturnToWalk = false, string bossHeaderLabel = "蛮角牛头人 · 演武霸主")
        {
            _onTogglePause = onTogglePause;
            _onResume = onResume;
            _onRestart = onRestart;
            _onReturnWalk = onReturnWalk;
            _onBackMenu = onBackMenu;
            _hasReturnToWalk = hasReturnToWalk;
            if (!string.IsNullOrEmpty(bossHeaderLabel)) _bossHeaderLabel = bossHeaderLabel;
            BuildUi();
        }

        private void BuildUi()
        {
            var canvas = UiBuilderUtil.CreateCanvas("HongQuanCanvas", 20);

            _hudRoot = new GameObject("HongQuanHUD");
            _hudRoot.transform.SetParent(canvas.transform, false);
            var hrt = _hudRoot.AddComponent<RectTransform>();
            hrt.anchorMin = Vector2.zero; hrt.anchorMax = Vector2.one;
            hrt.offsetMin = Vector2.zero; hrt.offsetMax = Vector2.zero;

            Color cardBg = new Color(0.08f, 0.06f, 0.08f, 0.86f);
            Color barTrackBg = new Color(0.14f, 0.12f, 0.16f, 0.94f);
            Color goldText = new Color(1.0f, 0.88f, 0.34f);

            // ================= TOP-LEFT: TOTO STATUS =================
            var pCard = CreateStyledPanel(_hudRoot.transform, "TotoStatusCard", cardBg,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -182f), new Vector2(416f, -20f));

            UiBuilderUtil.CreateText(pCard, "TotoTitle", "Toto · 岭南洪拳", 26, goldText,
                TextAnchor.MiddleLeft, new Vector2(0f, 0.68f), new Vector2(0.62f, 1f), new Vector2(18f, 0f), Vector2.zero, FontStyle.Bold);
            _playerHpText = UiBuilderUtil.CreateText(pCard, "HpVal", "120 / 120", 22, new Color(0.62f, 1.0f, 0.72f),
                TextAnchor.MiddleRight, new Vector2(0.55f, 0.68f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-18f, 0f), FontStyle.Bold);

            // HP Bar
            UiBuilderUtil.CreateText(pCard, "HpLbl", "生命", 18, new Color(0.84f, 0.96f, 0.86f),
                TextAnchor.MiddleLeft, new Vector2(0f, 0.40f), new Vector2(0.16f, 0.66f), new Vector2(18f, 0f), Vector2.zero, FontStyle.Bold);
            var hpTrack = CreateStyledPanel(pCard, "HpTrack", barTrackBg,
                new Vector2(0.17f, 0.44f), new Vector2(0.95f, 0.62f), Vector2.zero, Vector2.zero);
            _playerHpFill = CreateStyledPanel(hpTrack, "HpFill", new Color(0.18f, 0.82f, 0.46f, 1f),
                Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            _playerHpFillImg = _playerHpFill.GetComponent<Image>();

            // Stamina Bar
            UiBuilderUtil.CreateText(pCard, "StamLbl", "体力", 18, new Color(0.68f, 0.94f, 1.0f),
                TextAnchor.MiddleLeft, new Vector2(0f, 0.10f), new Vector2(0.16f, 0.36f), new Vector2(18f, 0f), Vector2.zero, FontStyle.Bold);
            var stamTrack = CreateStyledPanel(pCard, "StamTrack", barTrackBg,
                new Vector2(0.17f, 0.15f), new Vector2(0.76f, 0.31f), Vector2.zero, Vector2.zero);
            _playerStamFill = CreateStyledPanel(stamTrack, "StamFill", new Color(0.16f, 0.78f, 0.96f, 1f),
                Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            _playerStamText = UiBuilderUtil.CreateText(pCard, "StamVal", "100", 19, new Color(0.68f, 0.96f, 1.0f),
                TextAnchor.MiddleRight, new Vector2(0.76f, 0.10f), new Vector2(0.95f, 0.36f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            // Active Counter / Block Buff Prompt
            var promptRt = CreateStyledPanel(_hudRoot.transform, "CounterPrompt", new Color(0.78f, 0.42f, 0.08f, 0.94f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -236f), new Vector2(450f, -190f));
            _counterPromptObj = promptRt.gameObject;
            _counterPromptBg = promptRt.GetComponent<Image>();
            _counterPromptText = UiBuilderUtil.CreateText(promptRt, "PromptTxt", "★ 铁桥反击就绪！", 21, new Color(1f, 0.97f, 0.80f),
                TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(16f, 0f), new Vector2(-12f, 0f), FontStyle.Bold);
            _counterPromptObj.SetActive(false);

            // ================= TOP-CENTER: MINOTAUR BOSS BAR =================
            var bCard = CreateStyledPanel(_hudRoot.transform, "BossHealthCard", cardBg,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-375f, -158f), new Vector2(375f, -18f));

            UiBuilderUtil.CreateText(bCard, "BossName", _bossHeaderLabel, 25, new Color(1.0f, 0.86f, 0.46f),
                TextAnchor.MiddleLeft, new Vector2(0f, 0.64f), new Vector2(0.52f, 1f), new Vector2(20f, 0f), Vector2.zero, FontStyle.Bold);

            var phaseBadge = CreateStyledPanel(bCard, "PhaseBadge", new Color(0.62f, 0.28f, 0.12f, 0.96f),
                new Vector2(0.50f, 0.68f), new Vector2(0.84f, 0.94f), Vector2.zero, Vector2.zero);
            _bossPhaseBadgeBg = phaseBadge.GetComponent<Image>();
            _bossPhaseText = UiBuilderUtil.CreateText(phaseBadge, "PhaseTxt", "第一阶段 · 蛮力试探", 18, new Color(1f, 0.95f, 0.82f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(6f, 0f), new Vector2(-6f, 0f), FontStyle.Bold);

            _bossHpText = UiBuilderUtil.CreateText(bCard, "BossHpVal", "600 / 600", 20, Color.white,
                TextAnchor.MiddleRight, new Vector2(0.84f, 0.64f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-18f, 0f), FontStyle.Bold);

            // Boss HP Track + Fill + 3-Phase Notches (at 33.3% and 66.7%)
            var bossTrack = CreateStyledPanel(bCard, "BossHpTrack", barTrackBg,
                new Vector2(0.03f, 0.30f), new Vector2(0.97f, 0.58f), Vector2.zero, Vector2.zero);
            _bossHpFill = CreateStyledPanel(bossTrack, "BossHpFill", new Color(0.86f, 0.16f, 0.18f, 1f),
                Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f));
            _bossHpFillImg = _bossHpFill.GetComponent<Image>();

            CreateNotchMarker(bossTrack, "PhaseNotch_33", 0.3333f);
            CreateNotchMarker(bossTrack, "PhaseNotch_66", 0.6667f);

            // Boss Stagger Bar (thin amber gauge beneath HP)
            UiBuilderUtil.CreateText(bCard, "StaggerLbl", "破防", 14, new Color(1.0f, 0.84f, 0.45f),
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.06f), new Vector2(0.11f, 0.26f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            var stagTrack = CreateStyledPanel(bCard, "BossStaggerTrack", barTrackBg,
                new Vector2(0.11f, 0.10f), new Vector2(0.97f, 0.22f), Vector2.zero, Vector2.zero);
            _bossStaggerFill = CreateStyledPanel(stagTrack, "BossStaggerFill", new Color(1.0f, 0.76f, 0.18f, 1f),
                Vector2.zero, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(-1f, -1f));

            // Boss Live Warning Callout Banner
            var warnRt = CreateStyledPanel(_hudRoot.transform, "BossWarningBanner", new Color(0.84f, 0.14f, 0.10f, 0.94f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-340f, -220f), new Vector2(340f, -168f));
            _bossWarningObj = warnRt.gameObject;
            _bossWarningBg = warnRt.GetComponent<Image>();
            _bossWarningText = UiBuilderUtil.CreateText(warnRt, "WarnTxt", "⚠ 预警：横扫挥击", 24, new Color(1f, 0.96f, 0.78f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(14f, 0f), new Vector2(-14f, 0f), FontStyle.Bold);
            _bossWarningObj.SetActive(false);

            // Center-Top Floating Toast (Parry / Dodge / Phase Change)
            var toastRt = CreateStyledPanel(_hudRoot.transform, "CombatToast", new Color(0.10f, 0.08f, 0.12f, 0.90f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-370f, -278f), new Vector2(370f, -228f));
            _toastObj = toastRt.gameObject;
            _toastText = UiBuilderUtil.CreateText(toastRt, "ToastTxt", "", 22, goldText,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(16f, 4f), new Vector2(-16f, -4f), FontStyle.Bold);
            _toastText.resizeTextForBestFit = true; _toastText.resizeTextMinSize = 13; _toastText.resizeTextMaxSize = 22;
            _toastObj.SetActive(false);

            // ================= TOP-RIGHT: PAUSE + COMBO & MOVE BANNER =================
            UiBuilderUtil.CreateButton(_hudRoot.transform, "BtnPause", "暂停 (Esc)", new Color(0.14f, 0.16f, 0.22f, 0.88f), Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-188f, -80f), new Vector2(-24f, -20f), () =>
                {
                    if (_onTogglePause != null) _onTogglePause();
                }, 22);

            _comboBannerRt = CreateStyledPanel(_hudRoot.transform, "ComboMoveBanner", new Color(0.14f, 0.06f, 0.08f, 0.88f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-380f, -264f), new Vector2(-24f, -110f));
            _comboBannerObj = _comboBannerRt.gameObject;
            _comboCountText = UiBuilderUtil.CreateText(_comboBannerRt, "ComboCount", "3 连击", 44, new Color(1.0f, 0.84f, 0.18f),
                TextAnchor.MiddleRight, new Vector2(0f, 0.48f), new Vector2(1f, 1f), new Vector2(14f, 0f), new Vector2(-20f, 0f), FontStyle.Bold);
            _moveNameText = UiBuilderUtil.CreateText(_comboBannerRt, "MoveName", "工字冲拳", 28, Color.white,
                TextAnchor.MiddleRight, new Vector2(0f, 0.18f), new Vector2(1f, 0.54f), new Vector2(14f, 0f), new Vector2(-20f, 0f), FontStyle.Bold);
            _moveSubText = UiBuilderUtil.CreateText(_comboBannerRt, "MoveSub", "", 18, new Color(0.56f, 0.98f, 0.84f),
                TextAnchor.MiddleRight, new Vector2(0f, 0f), new Vector2(1f, 0.24f), new Vector2(14f, 4f), new Vector2(-20f, 0f), FontStyle.Bold);
            _comboBannerObj.SetActive(false);

            // ================= BOTTOM-LEFT: CONTROLS & 5-COMBO CHEAT SHEET =================
            var helpCard = CreateStyledPanel(_hudRoot.transform, "ComboCheatSheet", new Color(0.06f, 0.06f, 0.10f, 0.78f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 20f), new Vector2(540f, 230f));
            UiBuilderUtil.CreateText(helpCard, "KeysHeader",
                "WASD 走位 · Shift 疾步 · J 轻拳 · K 重拳 · L 掌击 · I 格挡 · Space 闪避",
                17, goldText, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.80f), new Vector2(1f, 0.98f), new Vector2(16f, 0f), new Vector2(-12f, 0f), FontStyle.Bold);
            UiBuilderUtil.CreateText(helpCard, "ComboList",
                "• J → J → K ：猛虎出林重拳（48 伤 + 强硬直）\n" +
                "• J → L ：铁桥双推掌（38 伤 + 破防击退）\n" +
                "• I 完美格挡 → J/K/L ：沉桥化劲反击（52 伤 + 眩晕）\n" +
                "• Space 闪避 → J/K ：梅花步闪身冲拳（40 伤突进）\n" +
                "• J → J → L → K ：虎鹤双形四连击（68 伤终结技）",
                17, new Color(0.92f, 0.94f, 0.98f), TextAnchor.UpperLeft,
                new Vector2(0f, 0.04f), new Vector2(1f, 0.78f), new Vector2(16f, 0f), new Vector2(-12f, 0f));

            // ================= PAUSE OVERLAY =================
            _pausePanel = UiBuilderUtil.CreatePanel(canvas.transform, "PausePanel", new Color(0.08f, 0.06f, 0.10f, 0.92f),
                new Vector2(0.32f, 0.18f), new Vector2(0.68f, 0.82f), Vector2.zero, Vector2.zero).gameObject;
            _pausePanel.GetComponent<Image>().color = new Color(0.09f, 0.07f, 0.11f, 0.95f);

            UiBuilderUtil.CreateText(_pausePanel.transform, "PauseTitle", "演武暂停", 42, goldText,
                TextAnchor.MiddleCenter, new Vector2(0f, 0.80f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnResume", "继续战斗", new Color(0.96f, 0.74f, 0.16f), Color.black,
                new Vector2(0.14f, 0.62f), new Vector2(0.86f, 0.76f), Vector2.zero, Vector2.zero, () => _onResume?.Invoke(), 26);
            UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnRestart", "重新挑战", new Color(0.82f, 0.22f, 0.20f), Color.white,
                new Vector2(0.14f, 0.45f), new Vector2(0.86f, 0.59f), Vector2.zero, Vector2.zero, () => _onRestart?.Invoke(), 26);
            if (_hasReturnToWalk)
            {
                UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnReturnWalk", "返回校园漫步（回到打卡点）", new Color(0.12f, 0.62f, 0.46f), Color.white,
                    new Vector2(0.14f, 0.27f), new Vector2(0.86f, 0.41f), Vector2.zero, Vector2.zero, () => _onReturnWalk?.Invoke(), 24);
                UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnMenu", "返回主菜单", new Color(0.24f, 0.28f, 0.36f), Color.white,
                    new Vector2(0.14f, 0.10f), new Vector2(0.86f, 0.23f), Vector2.zero, Vector2.zero, () => _onBackMenu?.Invoke(), 22);
            }
            else
            {
                UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnMenu", "返回主菜单", new Color(0.24f, 0.28f, 0.36f), Color.white,
                    new Vector2(0.14f, 0.22f), new Vector2(0.86f, 0.36f), Vector2.zero, Vector2.zero, () => _onBackMenu?.Invoke(), 26);
            }
            _pausePanel.SetActive(false);

            // ================= VICTORY / DEFEAT SETTLEMENT OVERLAY =================
            var setRt = CreateStyledPanel(canvas.transform, "SettlementPanel", new Color(0.09f, 0.06f, 0.10f, 0.95f),
                new Vector2(0.22f, 0.12f), new Vector2(0.78f, 0.88f), Vector2.zero, Vector2.zero);
            _settlementPanel = setRt.gameObject;

            _settleTitleText = UiBuilderUtil.CreateText(setRt, "SettleTitle", "武道凯旋！", 42, goldText,
                TextAnchor.MiddleCenter, new Vector2(0f, 0.84f), new Vector2(1f, 0.97f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            // Grade Badge (Left upper inside settlement)
            var rankRt = CreateStyledPanel(setRt, "GradeBadge", new Color(0.92f, 0.68f, 0.12f, 1f),
                new Vector2(0.06f, 0.56f), new Vector2(0.26f, 0.82f), Vector2.zero, Vector2.zero);
            _settleRankBg = rankRt.GetComponent<Image>();
            UiBuilderUtil.CreateText(rankRt, "RankLbl", "战绩评级", 18, new Color(0.14f, 0.08f, 0.02f),
                TextAnchor.UpperCenter, new Vector2(0f, 0.72f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _settleRankText = UiBuilderUtil.CreateText(rankRt, "RankVal", "S", 76, new Color(0.12f, 0.06f, 0.02f),
                TextAnchor.MiddleCenter, new Vector2(0f, 0.02f), new Vector2(1f, 0.78f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            // Stats Block (Right of Grade Badge)
            _settleStatsText = UiBuilderUtil.CreateText(setRt, "SettleStats", "", 24, Color.white,
                TextAnchor.UpperLeft, new Vector2(0.30f, 0.54f), new Vector2(0.94f, 0.82f), Vector2.zero, Vector2.zero);

            // Rewards & Achievements Card
            var rewCard = CreateStyledPanel(setRt, "RewardsBox", new Color(0.14f, 0.10f, 0.16f, 0.92f),
                new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.52f), Vector2.zero, Vector2.zero);
            _settleRewardsText = UiBuilderUtil.CreateText(rewCard, "RewardsTxt", "", 22, new Color(1.0f, 0.92f, 0.66f),
                TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(20f, 14f), new Vector2(-20f, -12f));

            // Outfit Unlock Highlight Banner
            var outfitRt = CreateStyledPanel(setRt, "OutfitUnlockBadge", new Color(0.76f, 0.16f, 0.16f, 0.96f),
                new Vector2(0.06f, 0.19f), new Vector2(0.94f, 0.26f), Vector2.zero, Vector2.zero);
            _outfitUnlockBadge = outfitRt.gameObject;
            UiBuilderUtil.CreateText(outfitRt, "OutfitTxt", "★ 恭喜解锁专属外观：【洪拳宗师 Toto】岭南武道服！★", 22, new Color(1f, 0.95f, 0.48f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, FontStyle.Bold);
            _outfitUnlockBadge.SetActive(false);

            if (_hasReturnToWalk)
            {
                UiBuilderUtil.CreateButton(setRt, "BtnReturnWalk", "返回校园漫步", new Color(0.12f, 0.64f, 0.46f), Color.white,
                    new Vector2(0.06f, 0.05f), new Vector2(0.42f, 0.16f), Vector2.zero, Vector2.zero, () => _onReturnWalk?.Invoke(), 24);
                UiBuilderUtil.CreateButton(setRt, "BtnRetry", "再次挑战 (Enter)", new Color(0.96f, 0.74f, 0.16f), Color.black,
                    new Vector2(0.44f, 0.05f), new Vector2(0.71f, 0.16f), Vector2.zero, Vector2.zero, () => _onRestart?.Invoke(), 22);
                UiBuilderUtil.CreateButton(setRt, "BtnMenu", "主菜单", new Color(0.24f, 0.30f, 0.40f), Color.white,
                    new Vector2(0.73f, 0.05f), new Vector2(0.94f, 0.16f), Vector2.zero, Vector2.zero, () => _onBackMenu?.Invoke(), 21);
            }
            else
            {
                UiBuilderUtil.CreateButton(setRt, "BtnRetry", "重新挑战 (Enter)", new Color(0.96f, 0.74f, 0.16f), Color.black,
                    new Vector2(0.08f, 0.05f), new Vector2(0.48f, 0.16f), Vector2.zero, Vector2.zero, () => _onRestart?.Invoke(), 26);
                UiBuilderUtil.CreateButton(setRt, "BtnMenu", "返回主菜单", new Color(0.24f, 0.30f, 0.40f), Color.white,
                    new Vector2(0.52f, 0.05f), new Vector2(0.92f, 0.16f), Vector2.zero, Vector2.zero, () => _onBackMenu?.Invoke(), 26);
            }
            _settlementPanel.SetActive(false);
        }

        private static RectTransform CreateStyledPanel(Transform parent, string name, Color bg, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rt = UiBuilderUtil.CreatePanel(parent, name, bg, anchorMin, anchorMax, offsetMin, offsetMax);
            var img = rt.GetComponent<Image>();
            if (img != null) img.color = bg;
            return rt;
        }

        private static void CreateNotchMarker(Transform parent, string name, float normalizedX)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(normalizedX, 0f);
            rt.anchorMax = new Vector2(normalizedX, 1f);
            rt.offsetMin = new Vector2(-2f, -3f);
            rt.offsetMax = new Vector2(2f, 3f);
            var img = go.AddComponent<Image>();
            img.color = new Color(1.0f, 0.92f, 0.56f, 0.95f);
            img.raycastTarget = false;
        }

        public void ShowMoveBanner(string moveName, int comboCount, bool isSpecial, string subLabel = "")
        {
            if (_comboBannerObj == null) return;
            _comboBannerObj.SetActive(true);
            _comboBannerTimer = 2.6f;
            _comboPopScale = isSpecial ? 1.24f : 1.14f;
            _comboCountText.text = comboCount > 0 ? (comboCount + " 连击") : "出招!";
            _comboCountText.color = isSpecial ? new Color(1.0f, 0.88f, 0.22f) : new Color(1.0f, 0.72f, 0.26f);
            _moveNameText.text = moveName;
            _moveSubText.text = subLabel;
        }

        public void ShowCalloutToast(string message, Color color, float duration = 2.0f)
        {
            if (_toastObj == null || string.IsNullOrEmpty(message)) return;
            _toastObj.SetActive(true);
            _toastText.text = message;
            _toastText.color = color;
            _toastTimer = duration;
        }

        public void UpdateHud(HongQuanCombatSim sim, float dt)
        {
            if (sim == null) return;
            float smooth = 1f - Mathf.Exp(-12f * Mathf.Max(0.001f, dt));

            // 1. Player HP & Stamina bars
            float hpRatio = Mathf.Clamp01((float)sim.PlayerHp / HongQuanCombatSim.PlayerMaxHp);
            _shownPlayerHpRatio = Mathf.Lerp(_shownPlayerHpRatio, hpRatio, smooth);
            _playerHpFill.anchorMax = new Vector2(_shownPlayerHpRatio, 1f);
            _playerHpText.text = string.Format("{0} / {1}", sim.PlayerHp, HongQuanCombatSim.PlayerMaxHp);
            _playerHpFillImg.color = hpRatio > 0.50f
                ? new Color(0.18f, 0.84f, 0.46f, 1f)
                : (hpRatio > 0.25f ? new Color(0.96f, 0.72f, 0.16f, 1f) : new Color(0.94f, 0.22f, 0.20f, 1f));

            float stamRatio = Mathf.Clamp01(sim.PlayerStamina / HongQuanCombatSim.PlayerMaxStamina);
            _shownPlayerStamRatio = Mathf.Lerp(_shownPlayerStamRatio, stamRatio, smooth);
            _playerStamFill.anchorMax = new Vector2(_shownPlayerStamRatio, 1f);
            _playerStamText.text = Mathf.RoundToInt(sim.PlayerStamina).ToString();

            // Active Counter / Block prompt
            if (sim.BlockCounterWindow > 0f)
            {
                _counterPromptObj.SetActive(true);
                float p = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 16f);
                _counterPromptBg.color = new Color(0.88f * p, 0.52f * p, 0.08f, 0.96f);
                _counterPromptText.text = "★ 铁桥反击就绪！按 J / K / L 释放沉桥化劲反击！";
            }
            else if (sim.DodgeCounterWindow > 0f)
            {
                _counterPromptObj.SetActive(true);
                _counterPromptBg.color = new Color(0.10f, 0.56f, 0.52f, 0.94f);
                _counterPromptText.text = "★ 梅花闪身就绪！按 J / K 释放闪身冲拳！";
            }
            else if (sim.PlayerState == HQPlayerState.Blocking)
            {
                _counterPromptObj.SetActive(true);
                _counterPromptBg.color = new Color(0.12f, 0.40f, 0.48f, 0.88f);
                _counterPromptText.text = "🛡 沉桥格挡架势（减伤 75%）";
            }
            else
            {
                _counterPromptObj.SetActive(false);
            }

            // 2. Minotaur Boss HP, Phase, Stagger & Warning Callout
            int bossMax = Mathf.Max(1, sim.EffectiveBossMaxHp);
            float bossRatio = Mathf.Clamp01((float)sim.BossHp / bossMax);
            _shownBossHpRatio = Mathf.Lerp(_shownBossHpRatio, bossRatio, smooth);
            _bossHpFill.anchorMax = new Vector2(_shownBossHpRatio, 1f);
            _bossHpText.text = string.Format("{0} / {1}", sim.BossHp, bossMax);

            if (sim.BossPhase <= 1)
            {
                _bossHpFillImg.color = new Color(0.84f, 0.18f, 0.18f, 1f);
                _bossPhaseBadgeBg.color = new Color(0.58f, 0.32f, 0.14f, 0.96f);
            }
            else if (sim.BossPhase == 2)
            {
                _bossHpFillImg.color = new Color(0.94f, 0.36f, 0.12f, 1f);
                _bossPhaseBadgeBg.color = new Color(0.78f, 0.34f, 0.10f, 0.96f);
            }
            else
            {
                _bossHpFillImg.color = new Color(0.96f, 0.14f, 0.28f, 1f);
                _bossPhaseBadgeBg.color = new Color(0.82f, 0.12f, 0.22f, 0.96f);
            }
            _bossPhaseText.text = HongQuanCombatSim.GetBossPhaseTitle(sim.BossPhase);

            float stagRatio = sim.BossState == BossAiState.Stun
                ? 1f
                : Mathf.Clamp01(sim.BossStagger / HongQuanCombatSim.BossMaxStagger);
            _bossStaggerFill.anchorMax = new Vector2(stagRatio, 1f);

            // Live Warning / State Callout
            if (sim.BossState == BossAiState.Warning && sim.BossAttack != BossAttackKind.None)
            {
                _bossWarningObj.SetActive(true);
                float pulse = 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 18f);
                _bossWarningBg.color = new Color(0.88f * pulse, 0.14f, 0.10f, 0.95f);
                _bossWarningText.text = HongQuanCombatSim.GetBossWarningHint(sim.BossAttack);
            }
            else if (sim.BossState == BossAiState.Stun)
            {
                _bossWarningObj.SetActive(true);
                _bossWarningBg.color = new Color(0.78f, 0.56f, 0.08f, 0.94f);
                _bossWarningText.text = "★ 牛头人眩晕破防！全力施展洪拳连招（伤害 +25%）！";
            }
            else if (sim.BossState == BossAiState.Block)
            {
                _bossWarningObj.SetActive(true);
                _bossWarningBg.color = new Color(0.28f, 0.42f, 0.58f, 0.92f);
                _bossWarningText.text = "🛡 牛头人架势防御！按 L【铁桥双推掌】破防！";
            }
            else
            {
                _bossWarningObj.SetActive(false);
            }

            // 3. Combo / Move Banner decay & pop scale
            if (_comboBannerTimer > 0f)
            {
                _comboBannerTimer -= dt;
                _comboPopScale = Mathf.Lerp(_comboPopScale, 1f, 1f - Mathf.Exp(-14f * dt));
                _comboBannerRt.localScale = Vector3.one * _comboPopScale;
                if (_comboBannerTimer <= 0f) _comboBannerObj.SetActive(false);
            }

            // 4. Center Toast decay (hide cleanly while Boss Warning banner is flashing to prevent overlap!)
            if (_toastTimer > 0f)
            {
                _toastTimer -= dt;
                bool showToast = _toastTimer > 0f && (_bossWarningObj == null || !_bossWarningObj.activeSelf);
                _toastObj.SetActive(showToast);
            }
            else if (_toastObj.activeSelf)
            {
                _toastObj.SetActive(false);
            }
        }

        public void ShowFighting()
        {
            if (_hudRoot != null) _hudRoot.SetActive(true);
            if (_pausePanel != null) _pausePanel.SetActive(false);
            if (_settlementPanel != null) _settlementPanel.SetActive(false);
            if (_comboBannerObj != null) _comboBannerObj.SetActive(false);
            if (_toastObj != null) _toastObj.SetActive(false);
            _shownPlayerHpRatio = 1f;
            _shownPlayerStamRatio = 1f;
            _shownBossHpRatio = 1f;
        }

        public void ShowPaused()
        {
            if (_pausePanel != null) _pausePanel.SetActive(true);
            if (_settlementPanel != null) _settlementPanel.SetActive(false);
        }

        public void ShowSettlement(HongQuanCombatSim sim, int cherryReward, List<string> newAchievements, bool unlockedOutfit, bool isFirstClear = true, bool campusCompletedNow = false)
        {
            if (_hudRoot != null) _hudRoot.SetActive(false);
            if (_pausePanel != null) _pausePanel.SetActive(false);
            if (_settlementPanel != null) _settlementPanel.SetActive(true);

            bool victory = (sim.BattleState == HQBattleState.Victory);
            _settleTitleText.text = victory
                ? (campusCompletedNow ? "★ 校园探索完成！全打卡点制霸 ★" : "武道凯旋！降伏守关牛头人")
                : "演武惜败 · 养精蓄锐再战";
            _settleTitleText.color = victory ? new Color(1.0f, 0.88f, 0.28f) : new Color(1.0f, 0.54f, 0.44f);

            string rank = string.IsNullOrEmpty(sim.Rank) ? "C" : sim.Rank;
            _settleRankText.text = rank;
            switch (rank)
            {
                case "S": _settleRankBg.color = new Color(1.0f, 0.80f, 0.16f, 1f); break;
                case "A": _settleRankBg.color = new Color(0.92f, 0.34f, 0.22f, 1f); break;
                case "B": _settleRankBg.color = new Color(0.22f, 0.74f, 0.84f, 1f); break;
                default:  _settleRankBg.color = new Color(0.58f, 0.46f, 0.34f, 1f); break;
            }

            int mins = Mathf.FloorToInt(sim.ClearTime / 60f);
            float secs = sim.ClearTime - mins * 60f;
            string timeStr = mins > 0 ? string.Format("{0}分{1:00.0}秒", mins, secs) : string.Format("{0:F1} 秒", secs);

            _settleStatsText.text = string.Format(
                "战斗评分：{0}\n" +
                "最大连击：{1} 连击   |   破防次数：{2}\n" +
                "完美格挡：{3} 次   |   完美闪避：{4} 次\n" +
                "剩余生命：{5} / {6}   |   用时：{7}",
                sim.Score,
                sim.MaxCombo, sim.GuardBreaks,
                sim.Parries, sim.PerfectDodges,
                sim.PlayerHp, HongQuanCombatSim.PlayerMaxHp, timeStr);

            var sb = new StringBuilder();
            string rewardKind = victory ? (isFirstClear ? "首通丰厚奖励" : "重复切磋奖励") : "参战鼓励奖励";
            sb.AppendFormat("★ {0}：获得 +{1} 颗车厘子\n", rewardKind, cherryReward);
            if (victory)
                sb.AppendLine("★ 已录入 Boss 图鉴与校园探索进度（返回后恢复原打卡点位置）");
            if (campusCompletedNow)
                sb.AppendLine("★ 恭喜！本校园全部打卡点 Boss 已击败，解锁【校园制霸宗师】！");
            if (newAchievements != null && newAchievements.Count > 0)
            {
                sb.Append("★ 新达成洪拳成就：");
                for (int i = 0; i < newAchievements.Count; i++)
                {
                    if (i > 0) sb.Append("、");
                    sb.Append("「").Append(newAchievements[i]).Append("」");
                }
                sb.AppendLine();
            }
            else
            {
                sb.AppendLine(victory ? "★ 已创下演武佳绩，可尝试冲击 S 级无伤宗师评级！" : "★ 提示：善用 I 完美格挡与 L 铁桥双推掌破防可轻松制胜！");
            }
            _settleRewardsText.text = sb.ToString().TrimEnd();

            if (_outfitUnlockBadge != null)
                _outfitUnlockBadge.SetActive(unlockedOutfit);
        }
    }
}
