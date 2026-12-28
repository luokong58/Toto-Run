// Toto 快跑 V2.1 - Championship Broadcast Badminton HUD, Shot Callouts, Pause, Custom Keybinds Modal & Settlement UI.
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class BadmintonUIController : MonoBehaviour
    {
        private enum RebindSlot
        {
            None = 0,
            Normal = 1,
            Smash = 2,
            Drop = 3,
            Clear = 4,
            Dash = 5,
        }

        private GameSession _session;
        private Action _onTogglePause;
        private Action _onResume;
        private Action _onRestart;
        private Action<BadmintonDifficulty> _onSwitchDifficulty;
        private Action _onReturnWalk;
        private Action _onReturnMenu;
        private bool _hasReturnToWalk;

        // HUD
        private GameObject _hudRoot;
        private Text _playerScoreText;
        private Text _aiScoreText;
        private Text _aiNameText;
        private Text _serverBadgeText;
        private Image _serverBadgeBg;
        private Text _diffPillText;
        private Text _rallyCountText;
        private Text _controlsLegendText;

        // Live Callout Banner
        private GameObject _calloutGo;
        private RectTransform _calloutRt;
        private Image _calloutBg;
        private Text _calloutText;
        private float _calloutTimer;
        private float _calloutDuration = 1.35f;

        // Bottom-Center Timing / Charge Bar
        private GameObject _timingBarGo;
        private RectTransform _chargeFillRt;
        private Image _chargeFillImg;
        private Text _timingStatusText;

        // Pause & Difficulty Switch
        private GameObject _pausePanel;
        private readonly Image[] _diffBtnBgs = new Image[4];
        private readonly Text[] _diffBtnLabels = new Text[4];

        // Custom Keybinding Modal
        private GameObject _keyBindPanel;
        private Text _keyBindHintText;
        private RebindSlot _listeningSlot = RebindSlot.None;
        private readonly Dictionary<RebindSlot, Image> _rebindBtnBgs = new Dictionary<RebindSlot, Image>();
        private readonly Dictionary<RebindSlot, Text> _rebindBtnLabels = new Dictionary<RebindSlot, Text>();

        // Match Settlement Modal
        private GameObject _resultPanel;
        private Text _resultWinnerText;
        private Text _resultScoreText;
        private Text _resultStatsText;
        private Text _resultRewardsText;
        private GameObject _outfitUnlockBadge;
        private Text _outfitUnlockText;

        public bool IsPauseOpen { get { return _pausePanel != null && _pausePanel.activeSelf; } }
        public bool IsKeyBindOpen { get { return _keyBindPanel != null && _keyBindPanel.activeSelf; } }
        public bool IsListeningForRebind { get { return _listeningSlot != RebindSlot.None; } }
        public bool IsResultOpen { get { return _resultPanel != null && _resultPanel.activeSelf; } }

        public void Initialize(
            GameSession session,
            Action onTogglePause,
            Action onResume,
            Action onRestart,
            Action<BadmintonDifficulty> onSwitchDifficulty,
            Action onReturnWalk,
            Action onReturnMenu,
            bool hasReturnToWalk = false)
        {
            _session = session;
            _onTogglePause = onTogglePause;
            _onResume = onResume;
            _onRestart = onRestart;
            _onSwitchDifficulty = onSwitchDifficulty;
            _onReturnWalk = onReturnWalk;
            _onReturnMenu = onReturnMenu;
            _hasReturnToWalk = hasReturnToWalk;

            BuildAll();
            RefreshControlsLegend();
            RefreshKeyBindButtons();
        }

        private void BuildAll()
        {
            var canvas = UiBuilderUtil.CreateCanvas("BadmintonCanvas", 22);

            _hudRoot = new GameObject("HUD");
            _hudRoot.transform.SetParent(canvas.transform, false);
            var hrt = _hudRoot.AddComponent<RectTransform>();
            hrt.anchorMin = Vector2.zero;
            hrt.anchorMax = Vector2.one;
            hrt.offsetMin = Vector2.zero;
            hrt.offsetMax = Vector2.zero;

            BuildScoreboard(_hudRoot.transform);
            BuildCalloutAndTimingBar(_hudRoot.transform);
            BuildPausePanel(canvas.transform);
            BuildKeyBindPanel(canvas.transform);
            BuildResultPanel(canvas.transform);
        }

        private void BuildScoreboard(Transform parent)
        {
            // Championship broadcast top-center scoreboard bar
            var bar = UiBuilderUtil.CreatePanel(parent, "TopBar", new Color(0.036f, 0.14f, 0.234f, 0.90f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-430f, -112f), new Vector2(430f, -16f));

            // Player side accent stripe
            UiBuilderUtil.CreatePanel(bar, "PlayerAccent", new Color(0.08f, 0.72f, 0.94f, 0.96f),
                new Vector2(0f, 0.14f), new Vector2(0.014f, 0.86f), Vector2.zero, Vector2.zero);
            UiBuilderUtil.CreateText(bar, "PlayerTag", "Toto", 28, new Color(0.70f, 0.96f, 1f),
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.42f), new Vector2(0.24f, 0.95f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _playerScoreText = UiBuilderUtil.CreateText(bar, "PlayerScore", "0", 52, new Color(1f, 0.88f, 0.24f),
                TextAnchor.MiddleCenter, new Vector2(0.21f, 0.14f), new Vector2(0.36f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            // Center divider + VS / Rally + Mode pill
            UiBuilderUtil.CreateText(bar, "VsColon", ":", 44, new Color(0.86f, 0.93f, 1f),
                TextAnchor.MiddleCenter, new Vector2(0.36f, 0.34f), new Vector2(0.64f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            var diffPill = UiBuilderUtil.CreatePanel(bar, "DiffPill", new Color(0.09f, 0.32f, 0.48f, 0.95f),
                new Vector2(0.38f, 0.08f), new Vector2(0.62f, 0.42f), Vector2.zero, Vector2.zero);
            _diffPillText = UiBuilderUtil.CreateText(diffPill, "DiffText", "普通 AI · 21分制", 17, new Color(0.92f, 0.97f, 1f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(6f, 0f), new Vector2(-6f, 0f), FontStyle.Bold);

            // AI side score & accent stripe
            _aiScoreText = UiBuilderUtil.CreateText(bar, "AiScore", "0", 52, new Color(1f, 0.62f, 0.30f),
                TextAnchor.MiddleCenter, new Vector2(0.64f, 0.14f), new Vector2(0.79f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _aiNameText = UiBuilderUtil.CreateText(bar, "AiTag", "劲敌 AI", 28, new Color(0.88f, 0.86f, 1f),
                TextAnchor.MiddleRight, new Vector2(0.76f, 0.42f), new Vector2(0.97f, 0.95f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            UiBuilderUtil.CreatePanel(bar, "AiAccent", new Color(0.96f, 0.46f, 0.16f, 0.96f),
                new Vector2(0.986f, 0.14f), new Vector2(1f, 0.86f), Vector2.zero, Vector2.zero);

            // Top-Left Server Indicator Badge + Current Rally Counter
            var srvRt = UiBuilderUtil.CreatePanel(parent, "ServerBadge", new Color(0.07f, 0.46f, 0.36f, 0.92f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -68f), new Vector2(268f, -18f));
            _serverBadgeBg = srvRt.GetComponent<Image>();
            _serverBadgeText = UiBuilderUtil.CreateText(srvRt, "ServerText", "● 发球方：Toto", 22, new Color(1f, 0.96f, 0.72f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, 0f), FontStyle.Bold);

            var rallyRt = UiBuilderUtil.CreatePanel(parent, "RallyBadge", new Color(0.036f, 0.14f, 0.234f, 0.86f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -118f), new Vector2(268f, -74f));
            _rallyCountText = UiBuilderUtil.CreateText(rallyRt, "RallyText", "当前回合：0 拍", 21, new Color(0.68f, 0.94f, 1f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, 0f), FontStyle.Bold);

            // Top-Right Pause button
            UiBuilderUtil.CreateButton(parent, "BtnPause", "暂停 (Esc)", new Color(0.07f, 0.22f, 0.34f, 0.90f), Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-196f, -76f), new Vector2(-24f, -18f),
                () => { if (_onTogglePause != null) _onTogglePause(); }, 22);
        }

        private void BuildCalloutAndTimingBar(Transform parent)
        {
            // Center-upper live shot & point callout banner
            _calloutRt = UiBuilderUtil.CreatePanel(parent, "CalloutBanner", new Color(0.06f, 0.28f, 0.42f, 0.92f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-240f, -196f), new Vector2(240f, -128f));
            _calloutGo = _calloutRt.gameObject;
            _calloutBg = _calloutRt.GetComponent<Image>();
            _calloutText = UiBuilderUtil.CreateText(_calloutRt, "CalloutText", "发球准备", 30, new Color(1f, 0.94f, 0.56f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(16f, 0f), new Vector2(-16f, 0f), FontStyle.Bold);
            _calloutGo.SetActive(false);

            // Bottom-center subtle timing / power-charge gauge
            var timingRt = UiBuilderUtil.CreatePanel(parent, "TimingGauge", new Color(0.036f, 0.14f, 0.234f, 0.80f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-210f, 76f), new Vector2(210f, 128f));
            _timingBarGo = timingRt.gameObject;

            _timingStatusText = UiBuilderUtil.CreateText(timingRt, "TimingLabel", "发球准备 · 按击球键发球", 19, new Color(0.92f, 0.98f, 1f),
                TextAnchor.MiddleCenter, new Vector2(0f, 0.42f), new Vector2(1f, 0.98f), new Vector2(12f, 0f), new Vector2(-12f, 0f), FontStyle.Bold);

            var trackRt = UiBuilderUtil.CreatePanel(timingRt, "ChargeTrack", new Color(0.10f, 0.18f, 0.26f, 0.95f),
                new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.38f), Vector2.zero, Vector2.zero);
            _chargeFillRt = UiBuilderUtil.CreatePanel(trackRt, "ChargeFill", new Color(0.18f, 0.85f, 1f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            _chargeFillImg = _chargeFillRt.GetComponent<Image>();

            // Bottom-center compact controls legend (dynamically mirrors SaveData.Settings keybinds)
            var ctrlRt = UiBuilderUtil.CreatePanel(parent, "ControlsLegend", new Color(0.036f, 0.14f, 0.234f, 0.78f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-500f, 18f), new Vector2(500f, 64f));
            _controlsLegendText = UiBuilderUtil.CreateText(ctrlRt, "LegendText", "", 17, new Color(0.88f, 0.95f, 1f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(16f, 0f), new Vector2(-16f, 0f));
        }

        private void BuildPausePanel(Transform parent)
        {
            _pausePanel = UiBuilderUtil.CreatePanel(parent, "BadmPausePanel", new Color(0.04f, 0.12f, 0.20f, 0.94f),
                new Vector2(0.28f, 0.12f), new Vector2(0.72f, 0.88f), Vector2.zero, Vector2.zero).gameObject;

            UiBuilderUtil.CreateText(_pausePanel.transform, "Title", "羽毛球比赛暂停", 40, new Color(1f, 0.88f, 0.24f),
                TextAnchor.MiddleCenter, new Vector2(0f, 0.85f), new Vector2(1f, 0.97f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnResume", "继续比赛 (Esc)", new Color(1f, 0.77f, 0.17f), Color.white,
                new Vector2(0.12f, 0.70f), new Vector2(0.88f, 0.81f), Vector2.zero, Vector2.zero,
                () => { if (_onResume != null) _onResume(); }, 26);

            UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnRestart", "重新开始本场", new Color(0.10f, 0.50f, 0.66f), Color.white,
                new Vector2(0.12f, 0.57f), new Vector2(0.88f, 0.67f), Vector2.zero, Vector2.zero,
                () => { if (_onRestart != null) _onRestart(); }, 24);

            // Difficulty switch row
            UiBuilderUtil.CreateText(_pausePanel.transform, "DiffHeader", "切换对战模式 / AI 难度（立即生效重开）", 19, new Color(0.74f, 0.94f, 1f),
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.48f), new Vector2(0.94f, 0.55f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            string[] diffNames = { "单人练习", "简单", "普通", "困难" };
            for (int i = 0; i < 4; i++)
            {
                int capturedIdx = i;
                float x0 = 0.08f + i * 0.215f;
                float x1 = x0 + 0.195f;
                var btn = UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnDiff_" + i, diffNames[i],
                    new Color(0.10f, 0.28f, 0.40f, 0.96f), Color.white,
                    new Vector2(x0, 0.37f), new Vector2(x1, 0.47f), Vector2.zero, Vector2.zero,
                    () =>
                    {
                        if (_onSwitchDifficulty != null) _onSwitchDifficulty((BadmintonDifficulty)capturedIdx);
                    }, 20);
                _diffBtnBgs[i] = btn.GetComponent<Image>();
                _diffBtnLabels[i] = btn.GetComponentInChildren<Text>();
            }

            UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnKeyBindings", "自定义键位设置", new Color(0.12f, 0.46f, 0.62f), Color.white,
                new Vector2(0.12f, 0.25f), new Vector2(0.88f, 0.34f), Vector2.zero, Vector2.zero,
                () =>
                {
                    if (_session != null && _session.Audio != null) _session.Audio.PlaySfx("sfx_ui_click");
                    OpenKeyBindModal();
                }, 22);

            if (_hasReturnToWalk)
            {
                UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnReturnWalk", "返回校园漫步（恢复原位）", new Color(0.12f, 0.62f, 0.46f), Color.white,
                    new Vector2(0.12f, 0.14f), new Vector2(0.88f, 0.23f), Vector2.zero, Vector2.zero,
                    () => { if (_onReturnWalk != null) _onReturnWalk(); }, 22);
                UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnMenu", "返回主菜单", new Color(0.22f, 0.30f, 0.38f), Color.white,
                    new Vector2(0.12f, 0.04f), new Vector2(0.88f, 0.12f), Vector2.zero, Vector2.zero,
                    () => { if (_onReturnMenu != null) _onReturnMenu(); }, 20);
            }
            else
            {
                UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnMenu", "返回主菜单", new Color(0.22f, 0.30f, 0.38f), Color.white,
                    new Vector2(0.12f, 0.08f), new Vector2(0.88f, 0.19f), Vector2.zero, Vector2.zero,
                    () => { if (_onReturnMenu != null) _onReturnMenu(); }, 24);
            }

            _pausePanel.SetActive(false);
        }

        private void BuildKeyBindPanel(Transform parent)
        {
            _keyBindPanel = UiBuilderUtil.CreatePanel(parent, "KeyBindPanel", new Color(0.04f, 0.12f, 0.20f, 0.96f),
                new Vector2(0.24f, 0.12f), new Vector2(0.76f, 0.88f), Vector2.zero, Vector2.zero).gameObject;

            UiBuilderUtil.CreateText(_keyBindPanel.transform, "Title", "羽毛球自定义键位", 36, new Color(1f, 0.88f, 0.24f),
                TextAnchor.MiddleCenter, new Vector2(0f, 0.86f), new Vector2(1f, 0.97f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            _keyBindHintText = UiBuilderUtil.CreateText(_keyBindPanel.transform, "Hint",
                "点击任一按键按钮后按下键盘新按键完成绑定，或再次点击切换常用预设（自动保存）",
                18, new Color(0.78f, 0.94f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.86f), Vector2.zero, Vector2.zero);

            CreateKeyBindRow(_keyBindPanel.transform, RebindSlot.Normal, "普通击球 / 发球", 0);
            CreateKeyBindRow(_keyBindPanel.transform, RebindSlot.Smash, "大力扣杀 / 扑杀", 1);
            CreateKeyBindRow(_keyBindPanel.transform, RebindSlot.Drop, "网前轻巧吊球", 2);
            CreateKeyBindRow(_keyBindPanel.transform, RebindSlot.Clear, "后场高远 / 挑球", 3);
            CreateKeyBindRow(_keyBindPanel.transform, RebindSlot.Dash, "跨步扑救冲刺", 4);

            UiBuilderUtil.CreateButton(_keyBindPanel.transform, "BtnResetKeys", "恢复默认键位", new Color(0.32f, 0.36f, 0.44f), Color.white,
                new Vector2(0.08f, 0.06f), new Vector2(0.46f, 0.16f), Vector2.zero, Vector2.zero, ResetDefaultKeys, 22);

            UiBuilderUtil.CreateButton(_keyBindPanel.transform, "BtnCloseKeys", "保存并返回", new Color(0.14f, 0.56f, 0.44f), Color.white,
                new Vector2(0.54f, 0.06f), new Vector2(0.92f, 0.16f), Vector2.zero, Vector2.zero, CloseKeyBindModal, 22);

            _keyBindPanel.SetActive(false);
        }

        private void CreateKeyBindRow(Transform parent, RebindSlot slot, string actionName, int rowIdx)
        {
            float yTop = 0.75f - rowIdx * 0.112f;
            float yBot = yTop - 0.095f;

            var row = UiBuilderUtil.CreatePanel(parent, "KeyRow_" + slot, new Color(0.07f, 0.21f, 0.31f, 0.92f),
                new Vector2(0.08f, yBot), new Vector2(0.92f, yTop), Vector2.zero, Vector2.zero);

            UiBuilderUtil.CreateText(row, "ActionLbl", actionName, 23, Color.white,
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0f), new Vector2(0.56f, 1f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            RebindSlot captured = slot;
            // Named KeyBind_* (not Btn*) so UiBuilderUtil preserves our highlight colors!
            var btn = UiBuilderUtil.CreateButton(row, "KeyBind_" + slot, "J",
                new Color(0.12f, 0.44f, 0.60f, 1f), Color.white,
                new Vector2(0.58f, 0.12f), new Vector2(0.96f, 0.88f), Vector2.zero, Vector2.zero,
                () => OnClickKeyBindSlot(captured), 22);

            _rebindBtnBgs[slot] = btn.GetComponent<Image>();
            _rebindBtnLabels[slot] = btn.GetComponentInChildren<Text>();
        }

        private void BuildResultPanel(Transform parent)
        {
            _resultPanel = UiBuilderUtil.CreatePanel(parent, "BadmResultPanel", new Color(0.04f, 0.12f, 0.20f, 0.96f),
                new Vector2(0.24f, 0.10f), new Vector2(0.76f, 0.90f), Vector2.zero, Vector2.zero).gameObject;

            _resultWinnerText = UiBuilderUtil.CreateText(_resultPanel.transform, "WinnerTitle", "★ 比赛胜利！★", 44, new Color(1f, 0.88f, 0.24f),
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.83f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            _resultScoreText = UiBuilderUtil.CreateText(_resultPanel.transform, "FinalScore", "21  :  14", 60, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.68f), new Vector2(0.96f, 0.83f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            var statsCard = UiBuilderUtil.CreatePanel(_resultPanel.transform, "Card_MatchStats", new Color(0.076f, 0.239f, 0.336f, 0.95f),
                new Vector2(0.08f, 0.44f), new Vector2(0.92f, 0.66f), Vector2.zero, Vector2.zero);
            _resultStatsText = UiBuilderUtil.CreateText(statsCard, "StatsBody", "", 22, new Color(0.92f, 0.97f, 1f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(18f, 10f), new Vector2(-18f, -10f));

            var rewCard = UiBuilderUtil.CreatePanel(_resultPanel.transform, "Card_Rewards", new Color(0.076f, 0.239f, 0.336f, 0.95f),
                new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.42f), Vector2.zero, Vector2.zero);
            _resultRewardsText = UiBuilderUtil.CreateText(rewCard, "RewardsBody", "", 21, new Color(1f, 0.92f, 0.52f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(16f, 6f), new Vector2(-16f, -6f), FontStyle.Bold);

            var outfitRt = UiBuilderUtil.CreatePanel(_resultPanel.transform, "OutfitUnlockBadge", new Color(0.08f, 0.56f, 0.72f, 0.98f),
                new Vector2(0.10f, 0.19f), new Vector2(0.90f, 0.265f), Vector2.zero, Vector2.zero);
            _outfitUnlockBadge = outfitRt.gameObject;
            _outfitUnlockText = UiBuilderUtil.CreateText(outfitRt, "OutfitText", "★ 解锁专属外观：「羽球战袍 Toto」！", 21, new Color(1f, 0.96f, 0.48f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, FontStyle.Bold);
            _outfitUnlockBadge.SetActive(false);

            if (_hasReturnToWalk)
            {
                UiBuilderUtil.CreateButton(_resultPanel.transform, "BtnContinuePractice", "继续练习", new Color(0.14f, 0.50f, 0.66f), Color.white,
                    new Vector2(0.05f, 0.05f), new Vector2(0.32f, 0.16f), Vector2.zero, Vector2.zero,
                    () => { if (_onSwitchDifficulty != null) _onSwitchDifficulty(BadmintonDifficulty.Practice); }, 22);

                UiBuilderUtil.CreateButton(_resultPanel.transform, "BtnRetry", "再打一局", new Color(1f, 0.77f, 0.17f), Color.white,
                    new Vector2(0.34f, 0.05f), new Vector2(0.61f, 0.16f), Vector2.zero, Vector2.zero,
                    () => { if (_onRestart != null) _onRestart(); }, 22);

                UiBuilderUtil.CreateButton(_resultPanel.transform, "BtnReturnWalk", "返回校园漫步", new Color(0.12f, 0.64f, 0.46f), Color.white,
                    new Vector2(0.63f, 0.05f), new Vector2(0.95f, 0.16f), Vector2.zero, Vector2.zero,
                    () => { if (_onReturnWalk != null) _onReturnWalk(); }, 22);
            }
            else
            {
                UiBuilderUtil.CreateButton(_resultPanel.transform, "BtnRetry", "再来一局", new Color(1f, 0.77f, 0.17f), Color.white,
                    new Vector2(0.08f, 0.05f), new Vector2(0.47f, 0.16f), Vector2.zero, Vector2.zero,
                    () => { if (_onRestart != null) _onRestart(); }, 26);

                UiBuilderUtil.CreateButton(_resultPanel.transform, "BtnMenu", "返回主菜单", new Color(0.22f, 0.30f, 0.38f), Color.white,
                    new Vector2(0.53f, 0.05f), new Vector2(0.92f, 0.16f), Vector2.zero, Vector2.zero,
                    () => { if (_onReturnMenu != null) _onReturnMenu(); }, 26);
            }

            _resultPanel.SetActive(false);
        }

        private void OnClickKeyBindSlot(RebindSlot slot)
        {
            if (_session != null && _session.Audio != null) _session.Audio.PlaySfx("sfx_ui_click");
            if (_listeningSlot == slot)
            {
                // Clicking again cycles preset keys cleanly (handy for mouse-only or QA testing)
                string cur = GetBoundKey(slot);
                SetBoundKey(slot, BadmintonKeyUtil.CyclePresetKey(cur));
                _listeningSlot = RebindSlot.None;
                SaveKeyBindings();
                RefreshKeyBindButtons();
                RefreshControlsLegend();
                return;
            }
            _listeningSlot = slot;
            RefreshKeyBindButtons();
        }

        private void ResetDefaultKeys()
        {
            if (_session == null || _session.Save == null) return;
            var s = _session.Save.Data.Settings;
            s.BadmKeyNormal = "J";
            s.BadmKeySmash = "K";
            s.BadmKeyDrop = "L";
            s.BadmKeyClear = "U";
            s.BadmKeyDash = "Space";
            _listeningSlot = RebindSlot.None;
            SaveKeyBindings();
            RefreshKeyBindButtons();
            RefreshControlsLegend();
            if (_session.Audio != null) _session.Audio.PlaySfx("sfx_ui_click");
        }

        public void OpenKeyBindModal()
        {
            _listeningSlot = RebindSlot.None;
            if (_pausePanel != null) _pausePanel.SetActive(false);
            if (_keyBindPanel != null) _keyBindPanel.SetActive(true);
            RefreshKeyBindButtons();
        }

        public void CloseKeyBindModal()
        {
            _listeningSlot = RebindSlot.None;
            SaveKeyBindings();
            if (_keyBindPanel != null) _keyBindPanel.SetActive(false);
            if (_pausePanel != null) _pausePanel.SetActive(true);
            RefreshControlsLegend();
            if (_session != null && _session.Audio != null) _session.Audio.PlaySfx("sfx_ui_click");
        }

        public void CancelRebindListening()
        {
            _listeningSlot = RebindSlot.None;
            RefreshKeyBindButtons();
        }

        private void SaveKeyBindings()
        {
            if (_session != null) _session.SaveAndApplySettings();
        }

        private string GetBoundKey(RebindSlot slot)
        {
            if (_session == null || _session.Save == null) return "J";
            var s = _session.Save.Data.Settings;
            switch (slot)
            {
                case RebindSlot.Normal: return s.BadmKeyNormal;
                case RebindSlot.Smash: return s.BadmKeySmash;
                case RebindSlot.Drop: return s.BadmKeyDrop;
                case RebindSlot.Clear: return s.BadmKeyClear;
                case RebindSlot.Dash: return s.BadmKeyDash;
                default: return "J";
            }
        }

        private void SetBoundKey(RebindSlot slot, string keyName)
        {
            if (_session == null || _session.Save == null) return;
            var s = _session.Save.Data.Settings;
            string clean = BadmintonKeyUtil.NormalizeKeyName(keyName, "J");
            switch (slot)
            {
                case RebindSlot.Normal: s.BadmKeyNormal = clean; break;
                case RebindSlot.Smash: s.BadmKeySmash = clean; break;
                case RebindSlot.Drop: s.BadmKeyDrop = clean; break;
                case RebindSlot.Clear: s.BadmKeyClear = clean; break;
                case RebindSlot.Dash: s.BadmKeyDash = clean; break;
            }
        }

        private void RefreshKeyBindButtons()
        {
            foreach (var kv in _rebindBtnLabels)
            {
                RebindSlot slot = kv.Key;
                bool active = (_listeningSlot == slot);
                kv.Value.text = active ? "请按键... (再点切换)" : "[ " + BadmintonKeyUtil.DisplayLabel(GetBoundKey(slot)) + " ]";
                if (_rebindBtnBgs.TryGetValue(slot, out Image bg) && bg != null)
                {
                    bg.color = active ? new Color(0.96f, 0.72f, 0.14f, 1f) : new Color(0.12f, 0.44f, 0.60f, 1f);
                }
                kv.Value.color = active ? new Color(0.06f, 0.14f, 0.22f) : Color.white;
            }
            if (_keyBindHintText != null)
            {
                _keyBindHintText.text = _listeningSlot != RebindSlot.None
                    ? "正在监听按键：请按下新键位完成修改（Esc 取消，再次点击循环预设）"
                    : "点击任一按键按钮后按下键盘新按键完成绑定，或再次点击切换常用预设（自动保存）";
            }
        }

        public void RefreshControlsLegend()
        {
            if (_controlsLegendText == null) return;
            var s = (_session != null && _session.Save != null) ? _session.Save.Data.Settings : null;
            string kN = BadmintonKeyUtil.DisplayLabel(s != null ? s.BadmKeyNormal : "J");
            string kS = BadmintonKeyUtil.DisplayLabel(s != null ? s.BadmKeySmash : "K");
            string kD = BadmintonKeyUtil.DisplayLabel(s != null ? s.BadmKeyDrop : "L");
            string kC = BadmintonKeyUtil.DisplayLabel(s != null ? s.BadmKeyClear : "U");
            string kDash = BadmintonKeyUtil.DisplayLabel(s != null ? s.BadmKeyDash : "Space");

            _controlsLegendText.text = string.Format(
                "WASD 移动 | Shift 冲刺 | 鼠标瞄准落点 | [{0}] 击球 | [{1}] 扣杀 | [{2}] 吊球 | [{3}] 高远球 | [{4}] 跨步扑救",
                kN, kS, kD, kC, kDash);
        }

        public void ShowCallout(string text, Color bannerColor, float duration = 1.35f)
        {
            if (_calloutGo == null || string.IsNullOrEmpty(text)) return;
            _calloutText.text = text;
            _calloutBg.color = bannerColor;
            _calloutDuration = Mathf.Max(0.35f, duration);
            _calloutTimer = _calloutDuration;
            _calloutRt.localScale = Vector3.one * 1.18f;
            _calloutGo.SetActive(true);
        }

        public void SetPauseOpen(bool open, BadmintonDifficulty currentDiff)
        {
            if (_pausePanel != null) _pausePanel.SetActive(open);
            if (!open && _keyBindPanel != null)
            {
                _keyBindPanel.SetActive(false);
                _listeningSlot = RebindSlot.None;
            }
            if (open) RefreshDifficultyHighlights(currentDiff);
        }

        public void RefreshDifficultyHighlights(BadmintonDifficulty currentDiff)
        {
            int activeIdx = (int)currentDiff;
            for (int i = 0; i < 4; i++)
            {
                bool active = (i == activeIdx);
                if (_diffBtnBgs[i] != null)
                    _diffBtnBgs[i].color = active ? new Color(1f, 0.77f, 0.17f, 1f) : new Color(0.10f, 0.28f, 0.40f, 0.96f);
                if (_diffBtnLabels[i] != null)
                    _diffBtnLabels[i].color = active ? new Color(0.06f, 0.16f, 0.23f) : Color.white;
            }
        }

        public void ShowMatchResult(
            BadmintonMatchSim sim,
            int cherryReward,
            List<string> newAchievements,
            bool unlockedOutfit)
        {
            if (_resultPanel == null || sim == null) return;
            if (_pausePanel != null) _pausePanel.SetActive(false);
            if (_keyBindPanel != null) _keyBindPanel.SetActive(false);

            _resultWinnerText.text = sim.PlayerWon ? "★ 冠军胜出！Toto 获胜！★" : "比赛结束 · 再接再厉！";
            _resultWinnerText.color = sim.PlayerWon ? new Color(1f, 0.88f, 0.24f) : new Color(0.76f, 0.88f, 1f);
            _resultScoreText.text = string.Format("{0}   :   {1}", sim.PlayerScore, sim.AiScore);

            _resultStatsText.text = string.Format(
                "对战难度：{0}    |    比赛用时：{1:F0} 秒\n最长回合：{2} 拍    |    扣杀/扑杀：{3} 次    |    完美击球：{4} 次",
                BadmintonMatchSim.DifficultyLabel(sim.Difficulty),
                sim.MatchElapsedTime,
                sim.LongestRally,
                sim.Smashes,
                sim.PerfectHits);

            var sb = new StringBuilder();
            sb.AppendFormat("本场奖励：车厘子 +{0}", cherryReward);
            if (newAchievements != null && newAchievements.Count > 0)
            {
                sb.Append("\n★ 新解锁成就：");
                for (int i = 0; i < newAchievements.Count; i++)
                {
                    if (i > 0) sb.Append("、");
                    sb.Append(newAchievements[i]);
                }
            }
            else if (_session != null && _session.Save != null)
            {
                var b = _session.Save.Data.Badminton;
                sb.AppendFormat("\n羽球生涯：{0} 胜 / {1} 场  |  羽球战袍进度：{2}/3", b.Wins, b.MatchesPlayed, b.OutfitProgress);
            }
            _resultRewardsText.text = sb.ToString();

            if (_outfitUnlockBadge != null)
            {
                _outfitUnlockBadge.SetActive(unlockedOutfit);
                if (unlockedOutfit && _outfitUnlockText != null)
                    _outfitUnlockText.text = "★ 专属外观解锁：「羽球战袍 Toto」已入衣柜！";
            }

            _resultPanel.SetActive(true);
        }

        public void HideMatchResult()
        {
            if (_resultPanel != null) _resultPanel.SetActive(false);
        }

        public void UpdateUi(BadmintonMatchSim sim, BadmintonPlayerController player, float unscaledDt)
        {
            // Listen for custom key rebind input when modal is open
            if (IsKeyBindOpen && _listeningSlot != RebindSlot.None)
            {
                if (BadmintonKeyUtil.TryCaptureAnyRebindKey(out string captured))
                {
                    SetBoundKey(_listeningSlot, captured);
                    _listeningSlot = RebindSlot.None;
                    SaveKeyBindings();
                    RefreshKeyBindButtons();
                    RefreshControlsLegend();
                    if (_session != null && _session.Audio != null) _session.Audio.PlaySfx("sfx_special", 0.65f);
                }
            }

            if (sim == null) return;

            // Scoreboard numbers & badges
            _playerScoreText.text = sim.PlayerScore.ToString();
            _aiScoreText.text = sim.AiScore.ToString();
            _aiNameText.text = sim.Difficulty == BadmintonDifficulty.Practice ? "陪练搭档" : "劲敌 AI";
            _diffPillText.text = string.Format("{0} · {1}分制", BadmintonMatchSim.DifficultyLabel(sim.Difficulty), sim.TargetPoints);

            _serverBadgeText.text = sim.ServerIsPlayer ? "● 发球方：Toto" : "● 发球方：对手";
            _serverBadgeBg.color = sim.ServerIsPlayer
                ? new Color(0.07f, 0.48f, 0.38f, 0.94f)
                : new Color(0.18f, 0.28f, 0.62f, 0.94f);

            _rallyCountText.text = string.Format("当前回合：{0} 拍", sim.RallyCount);
            _rallyCountText.color = sim.RallyCount >= 8 ? new Color(1f, 0.88f, 0.28f) : new Color(0.68f, 0.94f, 1f);

            // Callout pop-in & fade
            if (_calloutTimer > 0f)
            {
                _calloutTimer -= unscaledDt;
                _calloutRt.localScale = Vector3.Lerp(_calloutRt.localScale, Vector3.one, Mathf.Clamp01(unscaledDt * 14f));
                if (_calloutTimer <= 0f) _calloutGo.SetActive(false);
            }

            // Bottom-center timing & charge bar
            if (_timingBarGo != null && player != null)
            {
                bool showGauge = sim.State == BadmintonMatchState.WaitingServe || sim.State == BadmintonMatchState.Rally;
                _timingBarGo.SetActive(showGauge);
                if (showGauge)
                {
                    float fill = 0f;
                    Color fillCol = new Color(0.18f, 0.85f, 1f, 1f);
                    string status = "";

                    if (player.IsCharging)
                    {
                        fill = player.PowerCharge;
                        fillCol = player.ChargingShot == ShotKind.Smash
                            ? Color.Lerp(new Color(1f, 0.62f, 0.14f), new Color(1f, 0.24f, 0.10f), fill)
                            : Color.Lerp(new Color(0.20f, 0.82f, 1f), new Color(1f, 0.88f, 0.22f), fill);
                        status = string.Format("蓄力中：{0:F0}%（松开出拍）", fill * 100f);
                    }
                    else if (sim.State == BadmintonMatchState.WaitingServe)
                    {
                        if (sim.ServerIsPlayer)
                        {
                            var s = (_session != null && _session.Save != null) ? _session.Save.Data.Settings : null;
                            string kN = BadmintonKeyUtil.DisplayLabel(s != null ? s.BadmKeyNormal : "J");
                            fill = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
                            fillCol = new Color(0.20f, 0.92f, 0.62f, 0.95f);
                            status = string.Format("准备发球 · 按 [{0}] 或鼠标左键开球！", kN);
                        }
                        else
                        {
                            fill = 0.25f;
                            fillCol = new Color(0.45f, 0.65f, 0.92f, 0.85f);
                            status = "对手准备发球，注意接球站位！";
                        }
                    }
                    else if (!sim.Shuttle.LastHitByPlayer && sim.Shuttle.Active && sim.Shuttle.Z <= 0.35f)
                    {
                        float d3 = player.ComputeShuttleDist3D();
                        if (d3 <= BadmintonCourt.PerfectReach)
                        {
                            fill = 1.0f;
                            fillCol = new Color(1f, 0.86f, 0.18f, 1f);
                            status = sim.Shuttle.Y >= BadmintonCourt.SmashMinHeight ? "★ 完美扣杀时机！(K)" : "★ 最佳击球点！";
                        }
                        else if (d3 <= BadmintonCourt.MaxReach)
                        {
                            fill = Mathf.Clamp01(1f - (d3 - BadmintonCourt.PerfectReach) / (BadmintonCourt.MaxReach - BadmintonCourt.PerfectReach));
                            fillCol = new Color(0.24f, 0.92f, 0.66f, 1f);
                            status = "进入挥拍范围 · 可击球";
                        }
                        else
                        {
                            fill = Mathf.Clamp01(1f - (d3 - BadmintonCourt.MaxReach) / 4.5f) * 0.4f;
                            fillCol = new Color(0.32f, 0.62f, 0.85f, 0.85f);
                            status = "跑位迎球中...";
                        }
                    }
                    else
                    {
                        fill = player.LungeCooldownRatio;
                        fillCol = new Color(0.22f, 0.72f, 0.90f, 0.85f);
                        status = fill >= 0.99f ? "回位备战 · 跨步扑救已就绪" : "回位备战 · 跨步充能中";
                    }

                    _chargeFillRt.anchorMax = new Vector2(Mathf.Clamp01(fill), 1f);
                    _chargeFillImg.color = fillCol;
                    _timingStatusText.text = status;
                }
            }
        }
    }
}
