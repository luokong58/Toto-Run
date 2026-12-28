// Toto 快跑 - In-game HUD, Pause Menu, Game Over Settlement & Settings Overlay (Cherries / 车厘子 currency).
using System;
using UnityEngine;
using UnityEngine.UI;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class GameplayUIController : MonoBehaviour
    {
        private Action _onResume;
        private Action _onRestart;
        private Action _onBackMenu;
        private Action _onTogglePause;
        private GameSession _session;

        // HUD
        private GameObject _hudRoot;
        private Text _scoreText;
        private Text _distText;
        private Text _cherryText;
        private Text _zoneBannerText;
        private Text _powerUpText;
        private Text _hintText;
        private float _zoneBannerTimer;

        // Overlays
        private GameObject _pausePanel;
        private GameObject _settingsPanel;
        private GameObject _gameOverPanel;
        private Text _goTitleText;
        private Text _goStatsText;
        private GameObject _goNewRecordBadge;
        private Text _goNewRecordLabel;

        public void Initialize(GameSession session, Action onTogglePause, Action onResume, Action onRestart, Action onBackMenu)
        {
            _session = session;
            _onTogglePause = onTogglePause;
            _onResume = onResume;
            _onRestart = onRestart;
            _onBackMenu = onBackMenu;
            BuildAll();
        }

        private void BuildAll()
        {
            var canvas = UiBuilderUtil.CreateCanvas("GameplayCanvas", 20);

            // ---------------- HUD ----------------
            _hudRoot = new GameObject("HUD");
            _hudRoot.transform.SetParent(canvas.transform, false);
            var hrt = _hudRoot.AddComponent<RectTransform>();
            hrt.anchorMin = Vector2.zero; hrt.anchorMax = Vector2.one; hrt.offsetMin = Vector2.zero; hrt.offsetMax = Vector2.zero;

            var topLeft = UiBuilderUtil.CreatePanel(_hudRoot.transform, "StatsCard", new Color(0.08f, 0.14f, 0.22f, 0.72f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -156f), new Vector2(387f, -20f));
            _scoreText = UiBuilderUtil.CreateText(topLeft, "Score", "分数：0", 30, new Color(1f, 0.90f, 0.26f),
                TextAnchor.MiddleLeft, new Vector2(0f, 0.62f), new Vector2(1f, 1f), new Vector2(18f, 0f), Vector2.zero, FontStyle.Bold);
            _distText = UiBuilderUtil.CreateText(topLeft, "Dist", "距离：0 m", 24, Color.white,
                TextAnchor.MiddleLeft, new Vector2(0f, 0.30f), new Vector2(1f, 0.64f), new Vector2(18f, 0f), Vector2.zero);
            _cherryText = UiBuilderUtil.CreateText(topLeft, "Cherries", "车厘子：0   警徽：0", 24, new Color(1f, 0.62f, 0.68f),
                TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(1f, 0.34f), new Vector2(18f, 4f), Vector2.zero, FontStyle.Bold);

            var ink=new Color(.028f,.14f,.216f,.87f);
            var zone=UiBuilderUtil.CreatePanel(_hudRoot.transform,"Location",ink,
                new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-202,-85),new Vector2(202,-22));
            _zoneBannerText=UiBuilderUtil.CreateText(zone,"ZoneBanner","",26,new Color(1,.944f,.735f),
                TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,FontStyle.Bold);
            zone.gameObject.SetActive(false);

            // Top right pause button + active power-ups
            UiBuilderUtil.CreateButton(_hudRoot.transform, "BtnPause", "暂停 (Esc)", new Color(0.12f, 0.20f, 0.30f, 0.85f), Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-190f, -84f), new Vector2(-24f, -22f), () =>
                {
                    if (_onTogglePause != null) _onTogglePause();
                }, 22);

            var buffs=UiBuilderUtil.CreatePanel(_hudRoot.transform,"Effects",ink,Vector2.one,Vector2.one,
                new Vector2(-330,-218),new Vector2(-24,-96));
            buffs.pivot=Vector2.one;
            buffs.anchoredPosition=new Vector2(-24,-96);
            _powerUpText=UiBuilderUtil.CreateText(buffs,"PowerUps","",24,new Color(.58f,.98f,1),
                TextAnchor.MiddleRight,Vector2.zero,Vector2.one,new Vector2(10,0),new Vector2(-18,0),FontStyle.Bold);
            buffs.gameObject.SetActive(false);

            // Bottom center tutorial hint
            var hint=UiBuilderUtil.CreatePanel(_hudRoot.transform,"Help",ink,new Vector2(.5f,0),new Vector2(.5f,0),
                new Vector2(-275,61),new Vector2(275,133));
            _hintText=UiBuilderUtil.CreateText(hint,"TutorialHint","",28,new Color(1,.95f,.45f),
                TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,FontStyle.Bold);
            hint.gameObject.SetActive(false);

            // ---------------- Pause Panel ----------------
            _pausePanel = UiBuilderUtil.CreatePanel(canvas.transform, "PausePanel", new Color(0.06f, 0.10f, 0.16f, 0.88f),
                new Vector2(0.32f, 0.20f), new Vector2(0.68f, 0.80f), Vector2.zero, Vector2.zero).gameObject;
            UiBuilderUtil.CreateText(_pausePanel.transform, "Title", "游戏暂停", 42, new Color(1f, 0.88f, 0.24f),
                TextAnchor.MiddleCenter, new Vector2(0f, 0.80f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnResume", "继续奔跑", new Color(0.20f, 0.62f, 0.36f), Color.white,
                new Vector2(0.14f, 0.62f), new Vector2(0.86f, 0.75f), Vector2.zero, Vector2.zero, () => _onResume?.Invoke());
            UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnRestart", "重新开始", new Color(0.82f, 0.22f, 0.26f), Color.white,
                new Vector2(0.14f, 0.44f), new Vector2(0.86f, 0.57f), Vector2.zero, Vector2.zero, () => _onRestart?.Invoke());
            UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnSet", "设置", new Color(0.22f, 0.46f, 0.72f), Color.white,
                new Vector2(0.14f, 0.26f), new Vector2(0.86f, 0.39f), Vector2.zero, Vector2.zero, () =>
                {
                    _pausePanel.SetActive(false);
                    _settingsPanel.SetActive(true);
                });
            UiBuilderUtil.CreateButton(_pausePanel.transform, "BtnMenu", "返回主菜单", new Color(0.36f, 0.40f, 0.46f), Color.white,
                new Vector2(0.14f, 0.08f), new Vector2(0.86f, 0.21f), Vector2.zero, Vector2.zero, () => _onBackMenu?.Invoke());
            _pausePanel.SetActive(false);

            // ---------------- In-Game Settings Panel ----------------
            _settingsPanel = UiBuilderUtil.CreatePanel(canvas.transform, "PauseSettings", new Color(0.06f, 0.10f, 0.16f, 0.92f),
                new Vector2(0.26f, 0.22f), new Vector2(0.74f, 0.80f), Vector2.zero, Vector2.zero).gameObject;
            UiBuilderUtil.CreateText(_settingsPanel.transform, "Title", "音频与键位设置", 34, new Color(1f, 0.88f, 0.24f),
                TextAnchor.MiddleCenter, new Vector2(0f, 0.84f), new Vector2(1f, 0.98f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            var s = _session.Save.Data.Settings;
            UiBuilderUtil.CreateSliderRow(_settingsPanel.transform, "主音量", s.MasterVolume, -100f, v => { s.MasterVolume = v; _session.SaveAndApplySettings(); });
            UiBuilderUtil.CreateSliderRow(_settingsPanel.transform, "音乐音量", s.MusicVolume, -162f, v => { s.MusicVolume = v; _session.SaveAndApplySettings(); });
            UiBuilderUtil.CreateSliderRow(_settingsPanel.transform, "音效音量", s.SfxVolume, -224f, v => { s.SfxVolume = v; _session.SaveAndApplySettings(); });
            UiBuilderUtil.CreateText(_settingsPanel.transform, "Keys",
                "A/← 左移 | D/→ 右移 | W/↑/Space 跳跃 | S/↓ 滑铲 | Esc 暂停 | Enter 重试",
                20, new Color(0.86f, 0.92f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.20f), new Vector2(0.95f, 0.36f), Vector2.zero, Vector2.zero);
            UiBuilderUtil.CreateButton(_settingsPanel.transform, "BtnBackPause", "返回暂停界面", new Color(0.24f, 0.50f, 0.76f), Color.white,
                new Vector2(0.24f, 0.06f), new Vector2(0.76f, 0.17f), Vector2.zero, Vector2.zero, () =>
                {
                    _session.SaveAndApplySettings();
                    _settingsPanel.SetActive(false);
                    _pausePanel.SetActive(true);
                }, 24);
            _settingsPanel.SetActive(false);

            // ---------------- Game Over Settlement Panel ----------------
            _gameOverPanel = UiBuilderUtil.CreatePanel(canvas.transform, "GameOverPanel", new Color(0.08f, 0.12f, 0.20f, 0.92f),
                new Vector2(0.522f, 0.14f), new Vector2(0.964f, 0.86f), Vector2.zero, Vector2.zero).gameObject;
            _goTitleText = UiBuilderUtil.CreateText(_gameOverPanel.transform, "Title", "本局结算", 44, new Color(1f, 0.86f, 0.24f),
                TextAnchor.MiddleCenter, new Vector2(0f, 0.82f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero, FontStyle.Bold);

            var badgeRt = UiBuilderUtil.CreatePanel(_gameOverPanel.transform, "NewRecordBadge", new Color(0.86f, 0.16f, 0.24f),
                new Vector2(0.18f, 0.72f), new Vector2(0.82f, 0.81f), Vector2.zero, Vector2.zero);
            _goNewRecordLabel = UiBuilderUtil.CreateText(badgeRt, "Lbl", "★ 刷新最高纪录！★", 23, new Color(1f, 0.95f, 0.45f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, FontStyle.Bold);
            _goNewRecordBadge = badgeRt.gameObject;

            _goStatsText = UiBuilderUtil.CreateText(_gameOverPanel.transform, "Stats", "", 26, Color.white,
                TextAnchor.UpperCenter, new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.70f), Vector2.zero, Vector2.zero);

            UiBuilderUtil.CreateButton(_gameOverPanel.transform, "BtnRetry", "再次挑战 (Enter)", new Color(0.82f, 0.18f, 0.26f), Color.white,
                new Vector2(0.08f, 0.08f), new Vector2(0.48f, 0.21f), Vector2.zero, Vector2.zero, () => _onRestart?.Invoke(), 26);
            UiBuilderUtil.CreateButton(_gameOverPanel.transform, "BtnMenu", "返回主菜单", new Color(0.28f, 0.36f, 0.46f), Color.white,
                new Vector2(0.52f, 0.08f), new Vector2(0.92f, 0.21f), Vector2.zero, Vector2.zero, () => _onBackMenu?.Invoke(), 26);
            _gameOverPanel.SetActive(false);
        }

        public void ShowZoneBanner(string label)
        {
            if (_zoneBannerText == null) return;
            _zoneBannerText.transform.parent.gameObject.SetActive(true);
            _zoneBannerText.text = "◆   " + label;
            _zoneBannerTimer = 3.2f;
        }

        public void UpdateHud(RunSimulation sim, float dt)
        {
            if (sim == null) return;
            _scoreText.text = "分数：" + sim.Score;
            _distText.text = string.Format("距离：{0:F0} 米  ({1:F1} m/s)", sim.Distance, sim.Speed);
            _cherryText.text = string.Format("车厘子：{0}   警徽：{1}", sim.Cherries, sim.Badges);

            // Power-up timers
            string pwr = "";
            if (sim.PowerUps.HasShield) pwr += "【护盾已激活】\n";
            if (sim.PowerUps.HasMagnet) pwr += string.Format("【车厘子磁铁】{0:F1}s\n", sim.PowerUps.MagnetTimer);
            if (sim.PowerUps.HasCherryBoost) pwr += string.Format("【双倍车厘子】{0:F1}s\n", sim.PowerUps.CherryBoostTimer);
            var effects=(RectTransform)_powerUpText.transform.parent;
            effects.gameObject.SetActive(pwr.Length!=0);
            if(pwr.Length!=0)
            {
                _powerUpText.text=pwr.TrimEnd();
                effects.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,_powerUpText.preferredHeight+24);
            }

            // Zone banner fade
            if (_zoneBannerTimer > 0f)
            {
                _zoneBannerTimer -= dt;
                if (_zoneBannerTimer <= 0f) _zoneBannerText.transform.parent.gameObject.SetActive(false);
            }

            // Contextual tutorial hint on upcoming row
            string hint = "";
            for (int i = 0; i < sim.ActiveRows.Count; i++)
            {
                var r = sim.ActiveRows[i];
                double d = r.Distance - sim.Distance;
                if (d > -1.0 && d < 26.0 && r.Hint != TutorialHint.None)
                {
                    switch (r.Hint)
                    {
                        case TutorialHint.Jump:    hint = "W   /   ↑   /   空格     跳跃"; break;
                        case TutorialHint.Lane:    hint = "A   /   D     左右换道"; break;
                        case TutorialHint.Slide:   hint = "S   /   ↓     滑铲"; break;
                        case TutorialHint.Collect: hint = "收集车厘子与护盾道具，挑战最高分！"; break;
                    }
                    break;
                }
            }
            _hintText.transform.parent.gameObject.SetActive(hint.Length!=0);
            _hintText.text = hint;
        }

        public void ShowPlaying()
        {
            _hudRoot.SetActive(true);
            _pausePanel.SetActive(false);
            _settingsPanel.SetActive(false);
            _gameOverPanel.SetActive(false);
        }

        public void ShowPaused()
        {
            _pausePanel.SetActive(true);
            _settingsPanel.SetActive(false);
            _gameOverPanel.SetActive(false);
        }

        public void ShowGameOver(RunSimulation sim, SaveData save, bool newRecord, string mapName = "校园")
        {
            _pausePanel.SetActive(false);
            _settingsPanel.SetActive(false);
            _hudRoot.SetActive(false);
            _gameOverPanel.SetActive(true);
            _goNewRecordBadge.SetActive(newRecord);
            if (_goNewRecordLabel != null)
                _goNewRecordLabel.text = string.Format("★ 刷新{0}最高纪录！★", mapName);
            _goTitleText.text = newRecord ? "新纪录达成！" : "本局结束";
            _goStatsText.text = string.Format(
                "当前地图：{0}\n本局奔跑距离：{1:F1} 米   |   本局最终得分：{2}\n\n" +
                "收集车厘子：{3} 颗   |   警徽：{4} 枚\n" +
                "特殊奖励：{5} 个   |   隐藏彩蛋：{6} 个\n\n" +
                "历史最高分：{7}   |   累计车厘子：{8} 颗",
                mapName, sim.Distance, sim.Score,
                sim.Cherries, sim.Badges,
                sim.Specials, sim.HiddenEggs,
                save.HighScore, save.TotalCherries);
        }
    }
}
