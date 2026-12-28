// Toto 快跑 V2.0 - Campus Walk Photo Mode (hide HUD, adjust angle/distance/DoF, save local PNG to Documents/TotoRun/Screenshots).
using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Toto.Runtime
{
    public sealed class PhotoModeController : MonoBehaviour
    {
        public bool IsActive { get; private set; }
        public bool DepthOfFieldEnabled { get; private set; }
        public string LastSavedPath { get; private set; }

        private Camera _cam;
        private CampusWalkController _player;
        private CampusWalkCamera _walkCam;
        private string _mapId;

        public void Initialize(Camera cam, CampusWalkController player, CampusWalkCamera walkCam, string mapId)
        {
            _cam = cam;
            _player = player;
            _walkCam = walkCam;
            _mapId = string.IsNullOrEmpty(mapId) ? "Campus" : mapId;
        }

        public void SetPhotoMode(bool active)
        {
            IsActive = active;
            if (_player != null)
            {
                _player.MovementLocked = active;
                _player.PhotoPoseActive = active;
            }
            if (_walkCam != null)
            {
                _walkCam.SetPhotoMode(active, _player);
            }
            if (!active) SetDepthOfField(false);
        }

        public void ToggleDepthOfField()
        {
            SetDepthOfField(!DepthOfFieldEnabled);
        }

        public void SetDepthOfField(bool enabled)
        {
            DepthOfFieldEnabled = enabled;
            if (_cam == null) return;
            var vol = _cam.GetComponent<Volume>();
            if (vol == null || vol.profile == null) return;
            DepthOfField dof;
            if (!vol.profile.TryGet(out dof)) dof = vol.profile.Add<DepthOfField>();
            dof.active = enabled;
            if (enabled)
            {
                dof.mode.Override(DepthOfFieldMode.Gaussian);
                dof.gaussianStart.Override(6.5f);
                dof.gaussianEnd.Override(28.0f);
                dof.gaussianMaxRadius.Override(0.85f);
            }
        }

        /// <summary>Captures a clean HUD-free PNG straight from the active camera into Documents/TotoRun/Screenshots.</summary>
        public string CaptureScreenshot(string customDirectory = null)
        {
            if (_cam == null) return null;
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string dir = !string.IsNullOrEmpty(customDirectory)
                ? customDirectory
                : Path.Combine(string.IsNullOrEmpty(docs) ? Application.persistentDataPath : docs, "TotoRun", "Screenshots");
            Directory.CreateDirectory(dir);

            string filename = string.Format("TotoRun_{0}_{1}.png", _mapId, DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            string fullPath = Path.Combine(dir, filename);

            int w = Mathf.Clamp(Screen.width, 1280, 1920);
            int h = Mathf.Clamp(Screen.height, 720, 1080);
            var prevTarget = _cam.targetTexture;
            var rt = new RenderTexture(w, h, 24);
            _cam.targetTexture = rt;
            _cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            _cam.targetTexture = prevTarget;
            RenderTexture.active = null;
            Destroy(rt);

            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Destroy(tex);
            LastSavedPath = fullPath;
            Debug.Log("[TotoRun] Photo Mode screenshot saved -> " + fullPath);
            return fullPath;
        }
    }
}
