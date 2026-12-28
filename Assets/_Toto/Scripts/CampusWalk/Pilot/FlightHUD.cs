// Toto 快跑 V2.4 - Aviation Flight HUD (Telemetry, Attitude Horizon, Waypoint Compass, Toast, Pause & Settlement Modals).
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class FlightHUD : MonoBehaviour
    {
        private GameSession _session;
        private Action _onTogglePause;
        private Action _onResume;
        private Action _onRestart;
        private Action<int> _onSwitchMission;
        private Action _onToggleAssist;
        private Action _onSwitchAircraft;
        private Action _onCycleCamera;
        private Action _onNextMission;
        private Action _onReturnWalk;
        private Action _onReturnMenu;
        private bool _hasReturnToWalk;

        // Top-Left Telemetry Card
        private Text _speedText;
        private Text _altText;
        private Text _headingText;
        private Text _vsText;
        private Text _throttleLabel;
        private RectTransform _throttleFillRt;
        private Image _throttleFillImg;
        private Text _statusLineText;

        // Top-Center Mission + Attitude Horizon Card
        private Text _missionTitleText;
        private Text _missionStageText;
        private Text _missionHintText;
        private Text _waypointDistText;
        private RectTransform _horizonRotorRt;
        private RectTransform _horizonPitchRt;
        private Text _attitudeText;

        // Boarding & Callout Toasts
        private GameObject _boardingBanner;
        private GameObject _toastGo;
        private RectTransform _toastRt;
        private Image _toastBg;
        private Text _toastText;
        private float _toastTimer;

        // Pause Modal
        private GameObject _pausePanel;
        private readonly Image[] _missionBtnBgs = new Image[6];
        private readonly Text[] _missionBtnLabels = new Text[6];
        private Text _assistBtnLabel;
        private Text _aircraftBtnLabel;

        // Settlement Modal
        private GameObject _resultPanel;
        private Text _resultMissionText;
        private Text _resultGradeText;
        private Text _resultScoreText;
        private Text _resultBreakdownText;
        private Text _resultRewardsText;

        public bool IsPauseOpen { get { return _pausePanel != null && _pausePanel.activeSelf; } }
        public bool IsResultOpen { get { return _resultPanel != null && _resultPanel.activeSelf; } }

        public void Initialize(
            GameSession session,
            Action onTogglePause,
            Action onResume,
            Action onRestart,
            Action<int> onSwitchMission,
            Action onToggleAssist,
            Action onSwitchAircraft,
            Action onCycleCamera,
            Action onNextMission,
            Action onReturnWalk,
            Action onReturnMenu,
            bool hasReturnToWalk)
        {
            _session = session;
            _onTogglePause = onTogglePause;
            _onResume = onResume;
            _onRestart = onRestart;
            _onSwitchMission = onSwitchMission;
            _onToggleAssist = onToggleAssist;
            _onSwitchAircraft = onSwitchAircraft;
            _onCycleCamera = onCycleCamera;
            _onNextMission = onNextMission;
            _onReturnWalk = onReturnWalk;
            _onReturnMenu = onReturnMenu;
            _hasReturnToWalk = hasReturnToWalk;

            BuildAll();
        }

        private void BuildAll()
        {
            var canvas = UiBuilderUtil.CreateCanvas("PilotFlightCanvas", 24);
            var root = canvas.transform;

            BuildTelemetryCard(root);
            BuildMissionAndHorizonCard(root);
            BuildTopRightButtons(root);
            BuildToastAndBoardingBanners(root);
            BuildBottomKeyLegend(root);
            BuildPauseModal(root);
            BuildSettlementModal(root);
        }

        private void BuildTelemetryCard(Transform parent)
        {
            var card = UiBuilderUtil.CreatePanel(parent, "TelemetryCard", new Color(0.036f, 0.135f, 0.228f, 0.88f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -246f), new Vector2(390f, -16f));

            UiBuilderUtil.CreatePanel(card, "AccentStrip", new Color(0.14f, 0.78f, 0.98f, 0.96f),
                new Vector2(0f, 0.08f), new Vector2(0.016f, 0.92f), Vector2.zero, Vector2.zero);

            UiBuilderUtil.CreateText(card, "Header", "✈ 天翔航空飞行仪表", 20, new Color(0.68f, 0.94f, 1f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.84f), new Vector2(0.96f, 0.97f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            _speedText = UiBuilderUtil.CreateText(card, "SpeedVal", "空速  0 km/h (0 kt)", 22, new Color(1f, 0.92f, 0.42f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.68f), new Vector2(0.96f, 0.84f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            _altText = UiBuilderUtil.CreateText(card, "AltVal", "高度  0 m", 21, Color.white,
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.54f), new Vector2(0.52f, 0.69f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            _headingText = UiBuilderUtil.CreateText(card, "HeadingVal", "航向 000°", 21, new Color(0.76f, 0.96f, 1f),
                TextAnchor.MiddleRight, new Vector2(0.50f, 0.54f), new Vector2(0.96f, 0.69f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            _vsText = UiBuilderUtil.CreateText(card, "VsVal", "垂直速度  +0.0 m/s", 18, new Color(0.84f, 0.94f, 1f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.42f), new Vector2(0.96f, 0.54f), Vector2.zero, Vector2.zero);

            _throttleLabel = UiBuilderUtil.CreateText(card, "ThrottleLbl", "油门  0%", 18, new Color(1f, 0.95f, 0.72f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.27f), new Vector2(0.36f, 0.41f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            var track = UiBuilderUtil.CreatePanel(card, "ThrottleTrack", new Color(0.08f, 0.16f, 0.24f, 0.95f),
                new Vector2(0.36f, 0.30f), new Vector2(0.95f, 0.38f), Vector2.zero, Vector2.zero);
            _throttleFillRt = UiBuilderUtil.CreatePanel(track, "ThrottleFill", new Color(0.20f, 0.86f, 1f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            _throttleFillImg = _throttleFillRt.GetComponent<Image>();

            _statusLineText = UiBuilderUtil.CreateText(card, "StatusLine", "起落架: 放下 | 模式: 新手辅助 | 视角: 追尾", 16, new Color(0.82f, 0.95f, 0.88f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.25f), Vector2.zero, Vector2.zero, FontStyle.Bold);
        }

        private void BuildMissionAndHorizonCard(Transform parent)
        {
            var card = UiBuilderUtil.CreatePanel(parent, "MissionCard", new Color(0.036f, 0.135f, 0.228f, 0.88f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-360f, -172f), new Vector2(360f, -16f));

            _missionTitleText = UiBuilderUtil.CreateText(card, "MissionTitle", "任务 F · 完整飞行任务", 24, new Color(1f, 0.88f, 0.26f),
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.72f), new Vector2(0.73f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            _missionStageText = UiBuilderUtil.CreateText(card, "MissionStage", "阶段 1/4 · 跑道起飞  |  航点 0/4", 18, new Color(0.66f, 0.94f, 1f),
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.50f), new Vector2(0.73f, 0.72f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            _missionHintText = UiBuilderUtil.CreateText(card, "MissionHint", "按 W 推油门滑跑加速，按 ↓ 拉起离地", 17, Color.white,
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.25f), new Vector2(0.73f, 0.50f), Vector2.zero, Vector2.zero);

            _waypointDistText = UiBuilderUtil.CreateText(card, "WaypointNav", "▲ 下一航点：前方 455 m", 18, new Color(1f, 0.94f, 0.54f),
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.04f), new Vector2(0.73f, 0.25f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            // Live Mini Attitude Horizon Indicator (Right side of Mission Card)
            var frame = UiBuilderUtil.CreatePanel(card, "HorizonFrame", new Color(0.06f, 0.12f, 0.18f, 0.96f),
                new Vector2(0.75f, 0.20f), new Vector2(0.97f, 0.92f), Vector2.zero, Vector2.zero);
            frame.gameObject.AddComponent<RectMask2D>();

            var rotorGo = new GameObject("HorizonRotor");
            rotorGo.transform.SetParent(frame, false);
            _horizonRotorRt = rotorGo.AddComponent<RectTransform>();
            _horizonRotorRt.anchorMin = new Vector2(0.5f, 0.5f);
            _horizonRotorRt.anchorMax = new Vector2(0.5f, 0.5f);
            _horizonRotorRt.sizeDelta = new Vector2(220f, 220f);

            var pitchGo = new GameObject("HorizonPitch");
            pitchGo.transform.SetParent(_horizonRotorRt, false);
            _horizonPitchRt = pitchGo.AddComponent<RectTransform>();
            _horizonPitchRt.anchorMin = Vector2.zero;
            _horizonPitchRt.anchorMax = Vector2.one;
            _horizonPitchRt.offsetMin = Vector2.zero;
            _horizonPitchRt.offsetMax = Vector2.zero;

            // Sky upper half & Ground lower half + crisp white horizon line
            UiBuilderUtil.CreatePanel(_horizonPitchRt, "SkyHalf", new Color(0.16f, 0.62f, 0.94f, 0.92f),
                new Vector2(0f, 0.5f), new Vector2(1f, 1.3f), Vector2.zero, Vector2.zero);
            UiBuilderUtil.CreatePanel(_horizonPitchRt, "GroundHalf", new Color(0.42f, 0.30f, 0.16f, 0.92f),
                new Vector2(0f, -0.3f), new Vector2(1f, 0.5f), Vector2.zero, Vector2.zero);
            UiBuilderUtil.CreatePanel(_horizonPitchRt, "HorizonLine", new Color(1f, 1f, 1f, 0.95f),
                new Vector2(0f, 0.49f), new Vector2(1f, 0.51f), Vector2.zero, Vector2.zero);

            // Fixed golden aircraft wings reference reticle
            UiBuilderUtil.CreatePanel(frame, "WingRefL", new Color(1f, 0.84f, 0.18f, 1f),
                new Vector2(0.22f, 0.48f), new Vector2(0.44f, 0.53f), Vector2.zero, Vector2.zero);
            UiBuilderUtil.CreatePanel(frame, "WingRefR", new Color(1f, 0.84f, 0.18f, 1f),
                new Vector2(0.56f, 0.48f), new Vector2(0.78f, 0.53f), Vector2.zero, Vector2.zero);
            UiBuilderUtil.CreatePanel(frame, "WingRefDot", new Color(1f, 0.94f, 0.32f, 1f),
                new Vector2(0.47f, 0.46f), new Vector2(0.53f, 0.55f), Vector2.zero, Vector2.zero);

            _attitudeText = UiBuilderUtil.CreateText(card, "AttitudeReadout", "俯仰 +0° | 滚转 0°", 14, new Color(0.84f, 0.95f, 1f),
                TextAnchor.MiddleCenter, new Vector2(0.74f, 0.03f), new Vector2(0.98f, 0.20f), Vector2.zero, Vector2.zero, FontStyle.Bold);
        }

        private void BuildTopRightButtons(Transform parent)
        {
            var camBtn = UiBuilderUtil.CreateButton(parent, "BtnCamera", "视角 (V)", new Color(0.08f, 0.34f, 0.50f, 0.92f), Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-346f, -72f), new Vector2(-206f, -16f),
                () => { if (_onCycleCamera != null) _onCycleCamera(); }, 20);
            camBtn.image.color = new Color(0.08f, 0.38f, 0.54f, 0.92f);

            UiBuilderUtil.CreateButton(parent, "BtnPause", "暂停 (Esc)", new Color(0.07f, 0.22f, 0.34f, 0.92f), Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-194f, -72f), new Vector2(-20f, -16f),
                () => { if (_onTogglePause != null) _onTogglePause(); }, 21);
        }

        private void BuildToastAndBoardingBanners(Transform parent)
        {
            var boardRt = UiBuilderUtil.CreatePanel(parent, "BoardingBanner", new Color(0.06f, 0.32f, 0.50f, 0.92f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-320f, 82f), new Vector2(320f, 136f));
            _boardingBanner = boardRt.gameObject;
            UiBuilderUtil.CreateText(boardRt, "BoardText", "✈ 王牌飞行员 Toto 正在登机检查仪表...（按 Space 立即进入驾驶）", 20, new Color(1f, 0.95f, 0.58f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(14f, 0f), new Vector2(-14f, 0f), FontStyle.Bold);
            _boardingBanner.SetActive(false);

            _toastRt = UiBuilderUtil.CreatePanel(parent, "FlightToastBanner", new Color(0.07f, 0.42f, 0.34f, 0.95f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-270f, -242f), new Vector2(270f, -184f));
            _toastGo = _toastRt.gameObject;
            _toastBg = _toastRt.GetComponent<Image>();
            _toastText = UiBuilderUtil.CreateText(_toastRt, "ToastText", "", 26, new Color(1f, 0.96f, 0.58f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(16f, 0f), new Vector2(-16f, 0f), FontStyle.Bold);
            _toastGo.SetActive(false);
        }

        private void BuildBottomKeyLegend(Transform parent)
        {
            var bar = UiBuilderUtil.CreatePanel(parent, "KeyLegendBar", new Color(0.036f, 0.135f, 0.228f, 0.78f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 16f), new Vector2(1140f, 56f));
            UiBuilderUtil.CreateText(bar, "KeyLegendText",
                "W/S 油门 | A/D 转向 | ↑/↓ 俯仰(↓拉升) | ←/→ 滚转 | G 起落架 | Space 刹车 | V 视角 | H 辅助 | 鼠标 观察 | Esc 暂停",
                16, new Color(0.90f, 0.96f, 1f), TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(16f, 0f), new Vector2(-16f, 0f), FontStyle.Bold);
        }

        private void BuildPauseModal(Transform parent)
        {
            _pausePanel = UiBuilderUtil.CreatePanel(parent, "FlightPausePanel", new Color(0.036f, 0.14f, 0.234f, 0.95f),
                new Vector2(0.24f, 0.06f), new Vector2(0.76f, 0.80f), Vector2.zero, Vector2.zero).gameObject;

            UiBuilderUtil.CreateText(_pausePanel.transform, "Title", "✈ 飞行体验暂停菜单", 38, new Color(1f, 0.88f, 0.26f),
                TextAnchor.MiddleCenter, new Vector2(0f, 0.87f), new Vector2(1f, 0.97f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnResume", "继续飞行 (Esc)", new Color(1f, 0.77f, 0.17f), Color.white,
                new Vector2(0.08f, 0.75f), new Vector2(0.49f, 0.85f), Vector2.zero, Vector2.zero,
                () => { if (_onResume != null) _onResume(); }, 24);

            UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnRestart", "重新开始当前任务", new Color(0.08f, 0.46f, 0.62f), Color.white,
                new Vector2(0.51f, 0.75f), new Vector2(0.92f, 0.85f), Vector2.zero, Vector2.zero,
                () => { if (_onRestart != null) _onRestart(); }, 22);

            // Switch Mission A..F grid (6 buttons)
            UiBuilderUtil.CreateText(_pausePanel.transform, "MissionHeader", "选择 / 切换飞行任务（A–F 全部开放体验）", 19, new Color(0.74f, 0.94f, 1f),
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.66f), new Vector2(0.94f, 0.73f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                int col = i % 3;
                int row = i / 3;
                float x0 = 0.08f + col * 0.285f;
                float x1 = x0 + 0.265f;
                float yTop = row == 0 ? 0.65f : 0.545f;
                float yBot = yTop - 0.09f;
                var def = FlightMissionManager.GetDefinition(idx);
                var btn = UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnDiff_Mission_" + idx, def.ShortName,
                    new Color(0.10f, 0.28f, 0.42f, 0.96f), Color.white,
                    new Vector2(x0, yBot), new Vector2(x1, yTop), Vector2.zero, Vector2.zero,
                    () => { if (_onSwitchMission != null) _onSwitchMission(idx); }, 20);
                _missionBtnBgs[idx] = btn.GetComponent<Image>();
                _missionBtnLabels[idx] = btn.GetComponentInChildren<Text>();
            }

            // Assist Toggle & Aircraft Switch buttons
            var assistBtn = UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnToggleAssist", "操控模式：新手辅助 (H)",
                new Color(0.10f, 0.44f, 0.58f), Color.white,
                new Vector2(0.08f, 0.34f), new Vector2(0.92f, 0.43f), Vector2.zero, Vector2.zero,
                () => { if (_onToggleAssist != null) _onToggleAssist(); }, 21);
            _assistBtnLabel = assistBtn.GetComponentInChildren<Text>();

            var acBtn = UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnSwitchAircraft", "当前机型：天翔教练机",
                new Color(0.14f, 0.38f, 0.56f), Color.white,
                new Vector2(0.08f, 0.23f), new Vector2(0.92f, 0.32f), Vector2.zero, Vector2.zero,
                () => { if (_onSwitchAircraft != null) _onSwitchAircraft(); }, 21);
            _aircraftBtnLabel = acBtn.GetComponentInChildren<Text>();

            // Return to Campus Walk + Return to Main Menu
            var walkBtn = UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnReturnWalk",
                _hasReturnToWalk ? "返回校园漫步（恢复默认服装与原位）" : "返回校园漫步",
                new Color(0.12f, 0.64f, 0.46f), Color.white,
                new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.21f), Vector2.zero, Vector2.zero,
                () => { if (_onReturnWalk != null) _onReturnWalk(); }, 22);
            walkBtn.image.color = new Color(0.12f, 0.64f, 0.46f);

            UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnMenu", "返回主菜单", new Color(0.20f, 0.28f, 0.38f), Color.white,
                new Vector2(0.08f, 0.03f), new Vector2(0.92f, 0.105f), Vector2.zero, Vector2.zero,
                () => { if (_onReturnMenu != null) _onReturnMenu(); }, 20);

            _pausePanel.SetActive(false);
        }

        private void BuildSettlementModal(Transform parent)
        {
            _resultPanel = UiBuilderUtil.CreatePanel(parent, "FlightResultPanel", new Color(0.036f, 0.14f, 0.234f, 0.96f),
                new Vector2(0.22f, 0.08f), new Vector2(0.78f, 0.92f), Vector2.zero, Vector2.zero).gameObject;

            UiBuilderUtil.CreateText(_resultPanel.transform, "Title", "★ 飞行任务完成！★", 42, new Color(1f, 0.88f, 0.24f),
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.85f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            _resultMissionText = UiBuilderUtil.CreateText(_resultPanel.transform, "MissionSub", "任务 F · 完整飞行任务", 24, new Color(0.74f, 0.96f, 1f),
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.77f), new Vector2(0.96f, 0.85f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            // Grade Badge + Total Score
            var gradeCard = UiBuilderUtil.CreatePanel(_resultPanel.transform, "Card_Grade", new Color(0.076f, 0.239f, 0.336f, 0.96f),
                new Vector2(0.08f, 0.62f), new Vector2(0.92f, 0.76f), Vector2.zero, Vector2.zero);
            _resultGradeText = UiBuilderUtil.CreateText(gradeCard, "GradeBadge", "评级 S", 46, new Color(1f, 0.86f, 0.20f),
                TextAnchor.MiddleCenter, new Vector2(0.02f, 0f), new Vector2(0.42f, 1f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            _resultScoreText = UiBuilderUtil.CreateText(gradeCard, "TotalScore", "总分 935 / 1000", 36, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0.42f, 0f), new Vector2(0.98f, 1f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            var breakCard = UiBuilderUtil.CreatePanel(_resultPanel.transform, "Card_Breakdown", new Color(0.076f, 0.239f, 0.336f, 0.95f),
                new Vector2(0.08f, 0.38f), new Vector2(0.92f, 0.60f), Vector2.zero, Vector2.zero);
            _resultBreakdownText = UiBuilderUtil.CreateText(breakCard, "BreakdownText", "", 21, new Color(0.92f, 0.97f, 1f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(18f, 8f), new Vector2(-18f, -8f));

            var rewCard = UiBuilderUtil.CreatePanel(_resultPanel.transform, "Card_Rewards", new Color(0.076f, 0.239f, 0.336f, 0.95f),
                new Vector2(0.08f, 0.21f), new Vector2(0.92f, 0.36f), Vector2.zero, Vector2.zero);
            _resultRewardsText = UiBuilderUtil.CreateText(rewCard, "RewardsText", "", 20, new Color(1f, 0.92f, 0.50f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(16f, 6f), new Vector2(-16f, -6f), FontStyle.Bold);

            // Bottom action buttons: 再飞一次 | 下一任务 | 返回校园漫步
            UiBuilderUtil.CreateButton(_resultPanel.transform, "BtnRetry", "再飞一次", new Color(1f, 0.77f, 0.17f), Color.white,
                new Vector2(0.06f, 0.05f), new Vector2(0.34f, 0.17f), Vector2.zero, Vector2.zero,
                () => { if (_onRestart != null) _onRestart(); }, 23);

            var nextBtn = UiBuilderUtil.CreateButton(_resultPanel.transform, "BtnNextMission", "下一任务", new Color(0.08f, 0.52f, 0.74f), Color.white,
                new Vector2(0.36f, 0.05f), new Vector2(0.64f, 0.17f), Vector2.zero, Vector2.zero,
                () => { if (_onNextMission != null) _onNextMission(); }, 23);
            nextBtn.image.color = new Color(0.08f, 0.52f, 0.74f);

            var walkBtn = UiBuilderUtil.CreateButton(_resultPanel.transform, "BtnReturnWalk",
                _hasReturnToWalk ? "返回校园漫步" : "返回主菜单",
                new Color(0.12f, 0.64f, 0.46f), Color.white,
                new Vector2(0.66f, 0.05f), new Vector2(0.94f, 0.17f), Vector2.zero, Vector2.zero,
                () =>
                {
                    if (_hasReturnToWalk) { if (_onReturnWalk != null) _onReturnWalk(); }
                    else { if (_onReturnMenu != null) _onReturnMenu(); }
                }, 23);
            walkBtn.image.color = new Color(0.12f, 0.64f, 0.46f);

            _resultPanel.SetActive(false);
        }

        public void ShowToast(string message, Color bgColor, float duration = 1.85f)
        {
            if (_toastGo == null || string.IsNullOrEmpty(message)) return;
            _toastText.text = message;
            _toastBg.color = bgColor;
            _toastTimer = Mathf.Max(0.45f, duration);
            _toastRt.localScale = Vector3.one * 1.14f;
            _toastGo.SetActive(true);
        }

        public void SetPauseOpen(bool open, int activeMissionIndex, bool assistMode, string aircraftId)
        {
            if (_pausePanel != null) _pausePanel.SetActive(open);
            if (open) RefreshPauseState(activeMissionIndex, assistMode, aircraftId);
        }

        public void RefreshPauseState(int activeMissionIndex, bool assistMode, string aircraftId)
        {
            for (int i = 0; i < 6; i++)
            {
                bool active = (i == activeMissionIndex);
                if (_missionBtnBgs[i] != null)
                    _missionBtnBgs[i].color = active ? new Color(1f, 0.77f, 0.17f, 1f) : new Color(0.10f, 0.28f, 0.42f, 0.96f);
                if (_missionBtnLabels[i] != null)
                    _missionBtnLabels[i].color = active ? new Color(0.06f, 0.16f, 0.23f) : Color.white;
            }
            if (_assistBtnLabel != null)
                _assistBtnLabel.text = assistMode ? "操控模式：新手辅助（自动回正防失速 · 按 H 切换）" : "操控模式：进阶手动控制（全俯仰滚转权 · 按 H 切换）";

            if (_aircraftBtnLabel != null)
            {
                bool jetUnlocked = _session != null && _session.Save != null &&
                    _session.Save.Data.Pilot.UnlockedAircraft.Contains("skywing_jetliner");
                string curName = aircraftId == "skywing_jetliner" ? "天翔高速客机" : "天翔教练机";
                _aircraftBtnLabel.text = jetUnlocked
                    ? ("切换机型：当前【" + curName + "】（点击切换）")
                    : ("当前机型：【" + curName + "】（完成 2 项任务或 800+ 分解锁天翔客机）");
            }
        }

        public void ShowSettlement(FlightMissionManager missions, List<string> newUnlocks)
        {
            if (_resultPanel == null || missions == null) return;
            if (_pausePanel != null) _pausePanel.SetActive(false);

            _resultMissionText.text = missions.ActiveDefinition != null ? missions.ActiveDefinition.DisplayName : "飞行任务";
            _resultGradeText.text = "评级 " + missions.Rank;
            _resultGradeText.color = missions.Rank == "S" ? new Color(1f, 0.86f, 0.18f)
                : (missions.Rank == "A" ? new Color(0.32f, 0.94f, 0.66f) : new Color(0.68f, 0.90f, 1f));
            _resultScoreText.text = string.Format("总分 {0} / 1000", missions.TotalScore);

            _resultBreakdownText.text = string.Format(
                "起飞评分：{0} 分    |    航线完成度：{1} 分    |    检查点：{2}/{3}\n飞行稳定性：{4} 分    |    着陆平稳度：{5} 分    |    用时：{6:F1} 秒",
                missions.TakeoffScore,
                missions.RouteScore,
                missions.CheckpointsPassed,
                missions.TotalCheckpoints,
                missions.StabilityScore,
                missions.LandingScore,
                missions.ElapsedTime);

            var sb = new StringBuilder();
            sb.AppendFormat("任务奖励：车厘子 +{0}", missions.CherryReward);
            if (newUnlocks != null && newUnlocks.Count > 0)
            {
                sb.Append("\n★ 新解锁内容：");
                for (int i = 0; i < newUnlocks.Count; i++)
                {
                    if (i > 0) sb.Append("、");
                    sb.Append(FormatUnlockName(newUnlocks[i]));
                }
            }
            else if (_session != null && _session.Save != null)
            {
                var p = _session.Save.Data.Pilot;
                sb.AppendFormat("\n飞行生涯：已完成 {0} 次任务  |  飞行徽章 {1} 枚  |  最高分 {2}",
                    p.MissionsCompleted, p.FlightBadges.Count, p.BestFlightScore);
            }
            _resultRewardsText.text = sb.ToString();

            _resultPanel.SetActive(true);
        }

        public void HideSettlement()
        {
            if (_resultPanel != null) _resultPanel.SetActive(false);
        }

        public void UpdateHud(
            FlightPhysicsModel physics,
            FlightMissionManager missions,
            AircraftController aircraft,
            float unscaledDt)
        {
            if (physics == null || missions == null) return;

            // 1. Telemetry
            float kmh = physics.Airspeed * 3.6f;
            float knots = physics.Airspeed * 1.94384f;
            _speedText.text = string.Format("空速  {0:F0} km/h  ({1:F0} kt)", kmh, knots);
            _altText.text = string.Format("高度  {0:F0} m", physics.Altitude);
            _headingText.text = string.Format("航向 {0:000}°", Mathf.RoundToInt(physics.HeadingDeg) % 360);

            string vsSign = physics.VerticalSpeed >= 0f ? "+" : "";
            _vsText.text = string.Format("垂直速度  {0}{1:F1} m/s  ·  {2}", vsSign, physics.VerticalSpeed, FlightPhysicsModel.PhaseLabel(physics.Phase));

            float thr = Mathf.Clamp01(physics.Throttle);
            _throttleLabel.text = string.Format("油门  {0:F0}%", thr * 100f);
            _throttleFillRt.anchorMax = new Vector2(thr, 1f);
            _throttleFillImg.color = thr > 0.85f
                ? new Color(1f, 0.56f, 0.16f, 1f)
                : (thr > 0.45f ? new Color(1f, 0.84f, 0.22f, 1f) : new Color(0.20f, 0.86f, 1f, 1f));

            string gearTxt = physics.GearDown ? "放下" : "收起";
            string assistTxt = physics.AssistMode ? "新手辅助" : "进阶控制";
            string camTxt = aircraft != null ? AircraftController.CameraModeLabel(aircraft.CameraMode) : "追尾";
            _statusLineText.text = string.Format("起落架: {0} | 模式: {1} | 视角: {2}", gearTxt, assistTxt, camTxt);

            // 2. Mission Card + Waypoint Direction Arrow + Attitude Horizon
            _missionTitleText.text = missions.ActiveDefinition != null ? missions.ActiveDefinition.DisplayName : "飞行任务";
            _missionStageText.text = string.Format("{0}   |   航点 {1}/{2}",
                missions.StageLabel, missions.CheckpointsPassed, missions.TotalCheckpoints);
            _missionHintText.text = missions.ObjectiveHint;

            float dist = missions.DistanceToActiveTarget(physics);
            float relBearing = missions.RelativeBearingDeg(physics);
            if (missions.IsCompleted)
            {
                _waypointDistText.text = "★ 全部航点与着陆目标已达成！";
            }
            else if (dist > 1f)
            {
                string arrow = BearingArrow(relBearing);
                string dirWord = BearingDirectionLabel(relBearing);
                _waypointDistText.text = string.Format("{0} 下一航点：{1} {2:F0} m", arrow, dirWord, dist);
            }
            else
            {
                _waypointDistText.text = "▲ 准备起飞或进近";
            }

            if (_horizonRotorRt != null)
                _horizonRotorRt.localRotation = Quaternion.Euler(0f, 0f, physics.RollDeg);
            if (_horizonPitchRt != null)
                _horizonPitchRt.anchoredPosition = new Vector2(0f, Mathf.Clamp(-physics.PitchDeg * 1.35f, -42f, 42f));
            if (_attitudeText != null)
                _attitudeText.text = string.Format("俯仰 {0:+0;-0;0}° | 滚转 {1:+0;-0;0}°",
                    Mathf.RoundToInt(physics.PitchDeg), Mathf.RoundToInt(physics.RollDeg));

            // 3. Boarding Banner & Toast Pop-in
            if (_boardingBanner != null)
            {
                bool showBoarding = aircraft != null && !aircraft.IsBoardingComplete && !IsPauseOpen && !IsResultOpen;
                _boardingBanner.SetActive(showBoarding);
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= unscaledDt;
                _toastRt.localScale = Vector3.Lerp(_toastRt.localScale, Vector3.one, Mathf.Clamp01(unscaledDt * 14f));
                if (_toastTimer <= 0f) _toastGo.SetActive(false);
            }
        }

        private static string BearingArrow(float relDeg)
        {
            if (relDeg >= -22.5f && relDeg <= 22.5f) return "▲";
            if (relDeg > 22.5f && relDeg <= 67.5f) return "↗";
            if (relDeg > 67.5f && relDeg <= 112.5f) return "→";
            if (relDeg > 112.5f && relDeg <= 157.5f) return "↘";
            if (relDeg < -22.5f && relDeg >= -67.5f) return "↖";
            if (relDeg < -67.5f && relDeg >= -112.5f) return "←";
            if (relDeg < -112.5f && relDeg >= -157.5f) return "↙";
            return "▼";
        }

        private static string BearingDirectionLabel(float relDeg)
        {
            if (Mathf.Abs(relDeg) <= 22.5f) return "正前方";
            if (relDeg > 22.5f && relDeg <= 67.5f) return "右前方";
            if (relDeg > 67.5f && relDeg <= 112.5f) return "右侧";
            if (relDeg > 112.5f && relDeg <= 157.5f) return "右后方";
            if (relDeg < -22.5f && relDeg >= -67.5f) return "左前方";
            if (relDeg < -67.5f && relDeg >= -112.5f) return "左侧";
            if (relDeg < -112.5f && relDeg >= -157.5f) return "左后方";
            return "正后方";
        }

        private static string FormatUnlockName(string id)
        {
            switch (id)
            {
                case "skywing_jetliner": return "新机型「天翔高速客机」";
                case "pilot_captain": return "王牌机长四杠礼服";
                case "pilot_ace_shades": return "王牌金框航空墨镜";
                default: return id;
            }
        }
    }
}
