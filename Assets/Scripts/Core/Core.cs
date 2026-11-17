using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace FriendExe
{
    /// <summary>Scene names (must match the files in Assets/Scenes and Build Settings).</summary>
    public static class Scenes
    {
        public const string Title = "Title";
        public const string Setup = "Setup";
        public const string Desktop = "Desktop";
        public const string Memory = "Game_Memory";
        public const string Sound = "Game_Sound";
        public const string Candy = "Game_Candy";
        public const string Dog = "Game_Dog";
        public const string Smell = "Game_Smell";
        public const string Dinner = "Dinner";
        public const string EndOfDay = "EndOfDay";
        /// <summary>Morning of Day 2/3: pay to reconnect, or force it when Bahb refuses.</summary>
        public const string Connect = "Connect";
        /// <summary>After Night 3: Bahb begs you to disconnect.</summary>
        public const string Ending = "Ending";

        public static string ForGame(string id)
        {
            switch (id)
            {
                case "memory": return Memory;
                case "sound": return Sound;
                case "candy": return Candy;
                case "dog": return Dog;
                case "smell": return Smell;
            }
            return Desktop;
        }

        /// <summary>Fade out (hard drive grinding) and load a scene.</summary>
        public static void Go(string scene) => Overlay.I.Go(scene);
    }

    /// <summary>Input helpers built on the new Input System (the old Input Manager is disabled in this project).</summary>
    public static class Inp
    {
        public static bool Pressed(Key k)
        {
            var kb = Keyboard.current;
            return kb != null && kb[k].wasPressedThisFrame;
        }

        public static bool Click => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        /// <summary>Advance dialogue: click, space or enter.</summary>
        public static bool Confirm => Click || Pressed(Key.Space) || Pressed(Key.Enter) || Pressed(Key.NumpadEnter);

        public static bool Pause => Pressed(Key.Escape);
        public static bool Left => Pressed(Key.LeftArrow) || Pressed(Key.A);
        public static bool Right => Pressed(Key.RightArrow) || Pressed(Key.D);

        /// <summary>Rhythm game hit: space, arrows, F/J or click.</summary>
        public static bool Beat => Click || Pressed(Key.Space) || Pressed(Key.UpArrow) || Pressed(Key.DownArrow) ||
                                   Pressed(Key.LeftArrow) || Pressed(Key.RightArrow) || Pressed(Key.F) || Pressed(Key.J);
    }

    /// <summary>Loads sprites from Resources/Art by name (e.g. "bahb_happy", "UI/ui_raised") and caches them.</summary>
    public static class Art
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string name)
        {
            if (cache.TryGetValue(name, out var s) && s != null) return s;
            // pixel-art direction: a Resources/Art/Pixel/<name> replacement wins (Tools/graphics/gen_icons.py)
            s = Resources.Load<Sprite>("Art/Pixel/" + name);
            if (s == null) s = Resources.Load<Sprite>("Art/" + name);
            if (s == null) Debug.LogWarning("[friend.exe] missing sprite Resources/Art/" + name + " (is it imported as a Sprite?)");
            cache[name] = s;
            return s;
        }
    }

    /// <summary>
    /// Fonts (Assets/Resources/Fonts, all SIL Open Font License):
    /// PT Sans for the retro UI, Comic Neue for Bahb, Courier Prime for terminals.
    /// </summary>
    public static class Fonts
    {
        public static Font UI => Load("PT_Sans-Web-Regular");
        public static Font UIBold => Load("PT_Sans-Web-Bold");
        public static Font Kid => Load("ComicNeue-Regular");
        public static Font KidBold => Load("ComicNeue-Bold");
        public static Font Mono => Load("CourierPrime-Regular");

        static readonly Dictionary<string, Font> cache = new Dictionary<string, Font>();

        static Font Load(string name)
        {
            if (cache.TryGetValue(name, out var f) && f != null) return f;
            f = Resources.Load<Font>("Fonts/" + name);
            if (f == null) f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            cache[name] = f;
            return f;
        }
    }

    /// <summary>
    /// Spawns the DontDestroyOnLoad root (AudioManager + Overlay) from
    /// Resources/Prefabs/Persistent.prefab, or builds it in code if the prefab is missing.
    /// </summary>
    public static class Persistent
    {
        static GameObject root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { root = null; }

        public static void Ensure()
        {
            if (root != null) return;
            var prefab = Resources.Load<GameObject>("Prefabs/Persistent");
            if (prefab != null)
            {
                root = Object.Instantiate(prefab);
                root.name = "[friend.exe] Persistent";
            }
            else
            {
                root = new GameObject("[friend.exe] Persistent");
                root.AddComponent<AudioManager>();
                root.AddComponent<Overlay>();
            }
            Object.DontDestroyOnLoad(root);
            Settings.Apply();
        }
    }

    /// <summary>
    /// Base class for every scene.
    ///
    ///  Layout()  builds the scene's static UI. The editor tool "friend.exe > Rebuild Scene Layouts"
    ///            runs it in edit mode and saves the result into the scene, so every object is
    ///            visible and hand-editable. (If a scene was never baked, it runs at startup instead.)
    ///  Begin()   runs in play mode: hooks up buttons and starts the scene's logic.
    ///
    /// Re-baking overwrites manual edits to that scene's layout, so only re-bake on purpose.
    /// </summary>
    public abstract class SceneBase : MonoBehaviour
    {
        public static SceneBase Current { get; private set; }

        [Header("Baked layout (friend.exe > Rebuild Scene Layouts)")]
        [SerializeField] protected Canvas canvas;
        /// <summary>1280x720 design area, centred and letterboxed. Use rt.Place(x, y, w, h) with a top-left origin.</summary>
        [SerializeField] protected RectTransform stage;
        [SerializeField] protected Camera sceneCamera;
        [SerializeField] protected EventSystem eventSystem;

        public virtual bool AllowPause => true;
        public bool IsBaked => canvas != null && stage != null;

        protected virtual void Awake()
        {
            Current = this;
            Time.timeScale = 1f;
            Persistent.Ensure();
            if (!IsBaked) RebuildLayout();
            if (sceneCamera != null && sceneCamera.GetComponent<AudioListener>() == null)
                sceneCamera.gameObject.AddComponent<AudioListener>();
        }

        protected virtual void Start() => Begin();

        /// <summary>Delete and rebuild camera, event system and canvas for this scene.</summary>
        public void RebuildLayout()
        {
            // remove previous generated roots (also strays with the same names)
            foreach (var go in gameObject.scene.GetRootGameObjects())
                if (go != gameObject && (go.name == "Main Camera" || go.name == "EventSystem" || go.name == "Canvas"))
                    UI.Kill(go);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            sceneCamera = camGo.GetComponent<Camera>();
            sceneCamera.orthographic = true;
            sceneCamera.clearFlags = CameraClearFlags.SolidColor;
            sceneCamera.backgroundColor = Color.black;
            camGo.transform.position = new Vector3(0, 0, -10);

            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem = esGo.GetComponent<EventSystem>();

            canvas = UI.MakeCanvas("Canvas", 0);
            stage = UI.Stage(canvas.transform);
            Layout();
        }

        /// <summary>Build static UI under <see cref="stage"/> and store references in serialized fields. Must be edit-mode safe.</summary>
        protected abstract void Layout();

        /// <summary>Play-mode logic.</summary>
        protected abstract void Begin();
    }
}
