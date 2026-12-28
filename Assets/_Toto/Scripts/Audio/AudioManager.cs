// Toto 快跑 V2.1 - Multi-mode BGM & pooled SFX audio controller (Runner + Walk + Badminton + Hong Quan).
using System.Collections.Generic;
using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class AudioManager : MonoBehaviour
    {
        private AudioSource _bgmSource;
        private AudioSource _sfxSource;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();

        private float _master = 0.85f;
        private float _music = 0.70f;
        private float _sfx = 0.90f;

        private void Awake()
        {
            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.loop = true;
            _bgmSource.playOnAwake = false;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.playOnAwake = false;

            PreloadClips();
        }

        private void PreloadClips()
        {
            string[] names =
            {
                // Core Runner + Walk
                "bgm_campus_loop",
                "sfx_footstep_1", "sfx_footstep_2",
                "sfx_jump", "sfx_land", "sfx_slide", "sfx_lane_swap",
                "sfx_cherry", "sfx_badge", "sfx_special",
                "sfx_powerup", "sfx_shield_break", "sfx_hit",
                "sfx_ui_click", "sfx_ui_start", "sfx_new_record",
                // V2.1 Badminton
                "bgm_badminton_loop",
                "sfx_racket_hit", "sfx_racket_smash", "sfx_racket_drop",
                "sfx_net_thud", "sfx_whistle_point", "sfx_crowd_cheer",
                // V2.1 Hong Quan Challenge
                "bgm_hongquan_loop",
                "sfx_hq_whoosh", "sfx_hq_punch_light", "sfx_hq_punch_heavy",
                "sfx_hq_palm", "sfx_hq_block", "sfx_hq_dodge",
                "sfx_boss_roar", "sfx_boss_stomp", "sfx_boss_defeat",
                // V2.4 Pilot Flight Experience & Police Patrol
                "bgm_pilot_loop", "bgm_police_loop",
                "sfx_plane_engine", "sfx_plane_ring", "sfx_plane_gear", "sfx_plane_touchdown",
                "sfx_police_siren", "sfx_police_clue", "sfx_police_blaster",
                "sfx_police_hit", "sfx_police_cuff", "sfx_police_wrong"
            };
            for (int i = 0; i < names.Length; i++)
            {
                var c = Resources.Load<AudioClip>("Audio/" + names[i]);
                if (c != null) _clips[names[i]] = c;
            }
        }

        public void ApplySettings(GameSettingsData settings)
        {
            if (settings == null) return;
            _master = Mathf.Clamp01(settings.MasterVolume);
            _music = Mathf.Clamp01(settings.MusicVolume);
            _sfx = Mathf.Clamp01(settings.SfxVolume);
            if (_bgmSource != null) _bgmSource.volume = _master * _music * 0.65f;
        }

        public void StartBgm()
        {
            PlayBgm("bgm_campus_loop");
        }

        public void PlayBgm(string bgmName)
        {
            if (_bgmSource == null) return;
            AudioClip clip;
            if (!_clips.TryGetValue(bgmName, out clip) || clip == null)
                if (!_clips.TryGetValue("bgm_campus_loop", out clip) || clip == null) return;
            if (_bgmSource.clip != clip)
            {
                _bgmSource.clip = clip;
                _bgmSource.Play();
            }
            else if (!_bgmSource.isPlaying)
            {
                _bgmSource.Play();
            }
            _bgmSource.volume = _master * _music * 0.65f;
        }

        public void SetBgmPaused(bool paused)
        {
            if (_bgmSource == null) return;
            if (paused) _bgmSource.Pause();
            else _bgmSource.UnPause();
        }

        public void PlaySfx(string clipName, float volumeScale = 1f)
        {
            if (_sfxSource == null) return;
            AudioClip clip;
            if (_clips.TryGetValue(clipName, out clip) && clip != null)
            {
                _sfxSource.PlayOneShot(clip, _master * _sfx * volumeScale);
            }
        }

        public void PlayFootstep(bool alt)
        {
            PlaySfx(alt ? "sfx_footstep_1" : "sfx_footstep_2", 0.35f);
        }

        public void PlaySimEvent(SimEventKind kind)
        {
            switch (kind)
            {
                case SimEventKind.LaneChanged: PlaySfx("sfx_lane_swap", 0.55f); break;
                case SimEventKind.Jumped: PlaySfx("sfx_jump", 0.75f); break;
                case SimEventKind.Landed: PlaySfx("sfx_land", 0.45f); break;
                case SimEventKind.Slid: PlaySfx("sfx_slide", 0.70f); break;
                case SimEventKind.CollectedCherry: PlaySfx("sfx_cherry", 0.80f); break;
                case SimEventKind.CollectedBadge: PlaySfx("sfx_badge", 0.90f); break;
                case SimEventKind.CollectedSpecial:
                case SimEventKind.CollectedHiddenEgg: PlaySfx("sfx_special", 0.95f); break;
                case SimEventKind.PowerUpActivated: PlaySfx("sfx_powerup", 0.90f); break;
                case SimEventKind.ShieldBlockedHit: PlaySfx("sfx_shield_break", 0.95f); break;
                case SimEventKind.GameOver: PlaySfx("sfx_hit", 0.95f); break;
                case SimEventKind.NewRecordBeat: PlaySfx("sfx_new_record", 0.90f); break;
            }
        }
    }
}
