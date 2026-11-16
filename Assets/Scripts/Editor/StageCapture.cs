using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe.EditorTools
{
    /// <summary>
    /// Renders every active canvas (including the persistent Overlay) into an exact-size PNG,
    /// independent of the Game view's window size. Works in Play Mode and Edit Mode; canvas
    /// settings are restored afterwards. Used for baseline / art-direction screenshots.
    /// Output: Temp/Captures (not in git) unless a path is given.
    /// </summary>
    public static class StageCapture
    {
        static readonly MethodInfo Handle = typeof(CanvasScaler).GetMethod("Handle", BindingFlags.Instance | BindingFlags.NonPublic);

        [MenuItem("friend.exe/Art Direction/Capture Screen (1280x720)", priority = 61)]
        static void CaptureMenu() => Debug.Log("[friend.exe] captured " + Capture(null));

        public static string Capture(string path, int width = 1280, int height = 720)
        {
            if (string.IsNullOrEmpty(path))
                path = "Temp/Captures/" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + "_" + System.DateTime.Now.ToString("HHmmss") + ".png";
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            var camGo = new GameObject("~CaptureCamera") { hideFlags = HideFlags.HideAndDontSave };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0, 0, -5000);
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 10000f;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;

            var saved = new List<(Canvas c, RenderMode m, Camera cam, float plane)>();
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || !c.isActiveAndEnabled || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                saved.Add((c, c.renderMode, c.worldCamera, c.planeDistance));
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = 100f;
            }
            try
            {
                foreach (var s in Object.FindObjectsByType<CanvasScaler>(FindObjectsSortMode.None))
                    if (s.isActiveAndEnabled) Handle?.Invoke(s, null);
                Canvas.ForceUpdateCanvases();
                cam.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            finally
            {
                foreach (var (c, m, wc, plane) in saved)
                {
                    if (c == null) continue;
                    c.renderMode = m;
                    c.worldCamera = wc;
                    c.planeDistance = plane;
                }
                foreach (var s in Object.FindObjectsByType<CanvasScaler>(FindObjectsSortMode.None))
                    if (s.isActiveAndEnabled) Handle?.Invoke(s, null);
                cam.targetTexture = null;
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(camGo);
            }
            return Path.GetFullPath(path);
        }
    }
}
