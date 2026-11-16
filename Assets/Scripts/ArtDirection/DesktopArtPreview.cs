using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Desktop proof of concept for the new art direction - EDITOR ONLY, off by default.
    /// Toggle: "friend.exe > Art Direction > Desktop Uses New Art (PoC)".
    ///
    /// When on, entering the Desktop scene in Play Mode hides the old wallpaper and Bahb image and
    /// draws the pixel-art basement bedroom (Looks/15_Desktop_PoC) underneath the untouched Win95
    /// desktop. Bahb's face mirrors whatever the production code sets on the old Bahb image
    /// (bahb_happy -> "happy", bahb_grin -> "too_wide", hidden when disabled), and the Day 5 night
    /// flash maps to the night palette. Desktop.unity, DesktopScene.cs and builds are not changed.
    /// </summary>
    public class DesktopArtPreview : MonoBehaviour
    {
        public const string PrefKey = "friendexe.artDirection.desktopPoC";
        const string LookPath = "Assets/ArtDirection/Looks/15_Desktop_PoC.asset";
        const string NightPalettePath = "Assets/ArtDirection/Palettes/env_subconscious.asset";

        public static bool Enabled
        {
#if UNITY_EDITOR
            get => UnityEditor.EditorPrefs.GetBool(PrefKey, false);
            set => UnityEditor.EditorPrefs.SetBool(PrefKey, value);
#else
            get => false;
            set { }
#endif
        }

        Image wallpaper, bahbImage;
        ArtDirector director;
        PaletteProfile night;
        string lastFace;
        bool lastShown = true, lastNight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!Application.isEditor || !Enabled || scene.name != Scenes.Desktop) return;
            new GameObject("[Art Direction] Desktop PoC").AddComponent<DesktopArtPreview>();
        }

        void Start()
        {
#if UNITY_EDITOR
            var profile = UnityEditor.AssetDatabase.LoadAssetAtPath<VisualProfile>(LookPath);
            night = UnityEditor.AssetDatabase.LoadAssetAtPath<PaletteProfile>(NightPalettePath);
            var stage = FindObjectsByType<RectTransform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == "Stage" && t.GetComponentInParent<Canvas>() != null && t.Find("Wallpaper (Bahb's room)") != null);
            if (profile == null || stage == null)
            {
                Debug.LogWarning("[friend.exe] Desktop PoC: missing " + (profile == null ? LookPath + " (run Art Direction > Import Art)" : "desktop stage"));
                Destroy(gameObject);
                return;
            }
            wallpaper = stage.Find("Wallpaper (Bahb's room)").GetComponent<Image>();
            bahbImage = stage.Find("Bahb")?.GetComponent<Image>();

            // art rig: camera + canvas rendering into a texture shown where the wallpaper was
            var camGo = new GameObject("Art Camera", typeof(Camera));
            camGo.transform.SetParent(transform, false);
            camGo.transform.position = new Vector3(10000, 0, -10);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.depth = -10;
            var cgo = new GameObject("Art Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            cgo.transform.SetParent(transform, false);
            var content = UI.Node(cgo.transform, "Content");

            var disp = new GameObject("Wallpaper (new art PoC)", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            disp.transform.SetParent(stage, false);
            disp.transform.SetSiblingIndex(wallpaper.transform.GetSiblingIndex() + 1);
            disp.raycastTarget = false;
            disp.RT().Fill();
            var fx = disp.gameObject.AddComponent<ScreenEffect>();
            fx.shader = Shader.Find("FriendExe/ScreenFX");

            wallpaper.enabled = false;
            director = gameObject.AddComponent<ArtDirector>();
            director.artCamera = cam;
            director.artCanvas = cgo.GetComponent<Canvas>();
            director.content = content;
            director.display = disp;
            director.screen = fx;
            director.paletteShader = Shader.Find("FriendExe/PaletteMap");
            director.presets.Add(profile);
            director.LoadPreset(0);
            director.look.faceOverride = true;
            director.look.faceTarget = "bahb";
            director.look.faceState = -1;
            Debug.Log("[friend.exe] Desktop PoC: new art active (toggle in friend.exe > Art Direction).");
#endif
        }

        void LateUpdate()
        {
            if (director == null) return;
            if (bahbImage != null) bahbImage.color = new Color(1, 1, 1, 0);   // keep its state, hide its pixels

            // mirror Bahb's production mood
            bool shown = bahbImage == null || bahbImage.enabled;
            string face = bahbImage != null && bahbImage.sprite != null ? bahbImage.sprite.name : "bahb_neutral";
            if (face != lastFace)
            {
                lastFace = face;
                var f = director.look.face;
                f.expression = Map(face);
                f.blink = BlinkMode.Natural;
                director.look.face = f;
                director.MarkDirty();
            }
            if (shown != lastShown)
            {
                lastShown = shown;
                foreach (var pc in director.Characters) if (pc.Id == "bahb") pc.gameObject.SetActive(shown);
            }

            // Day 5's momentary night flash (production Haunt()) becomes a palette swap
            bool isNight = wallpaper != null && wallpaper.sprite != null && wallpaper.sprite.name.Contains("night");
            if (isNight != lastNight)
            {
                lastNight = isNight;
                director.look.transitionPalette = night;
                director.look.transition = isNight ? 1f : 0f;
                director.MarkDirty();
            }
        }

        static string Map(string sprite)
        {
            string mood = sprite.StartsWith("bahb_") ? sprite.Substring(5) : sprite;
            switch (mood)
            {
                case "grin": return "too_wide";
                case "happy": case "neutral": case "unsure": case "sad": case "scared":
                case "cry": case "tired": case "still": return mood;
            }
            return "neutral";
        }

        void OnDestroy()
        {
            if (wallpaper != null) wallpaper.enabled = true;
            if (bahbImage != null) bahbImage.color = Color.white;
        }
    }
}
