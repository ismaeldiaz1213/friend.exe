using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FriendExe.EditorTools
{
    /// <summary>
    /// Editor helper for the friend.exe project.
    ///
    /// Menu "friend.exe":
    ///   Play From Title (Ctrl+Shift+P)
    ///   Build And Run (Linux)             - builds to Builds/Linux/ and launches it
    ///   Rebuild Layout In Open Scene      - re-bake just the scene you have open
    ///   Rebuild All Scene Layouts         - re-bake every scene (overwrites manual edits!)
    ///   Rebuild Persistent Prefab         - audio + overlay/pause/settings prefab
    ///   Reset Save Data
    ///
    /// On first load it automatically bakes any scene that has no layout yet, keeps
    /// Build Settings in sync, and sets the product name to friend.exe.
    /// </summary>
    [InitializeOnLoad]
    public static class FriendExeSetup
    {
        public static readonly string[] ScenePaths =
        {
            "Assets/Scenes/Title.unity",
            "Assets/Scenes/Setup.unity",
            "Assets/Scenes/Desktop.unity",
            "Assets/Scenes/Game_Memory.unity",
            "Assets/Scenes/Game_Sound.unity",
            "Assets/Scenes/Game_Candy.unity",
            "Assets/Scenes/Game_Dog.unity",
            "Assets/Scenes/Game_Smell.unity",
            "Assets/Scenes/Dinner.unity",
            "Assets/Scenes/EndOfDay.unity",
            "Assets/Scenes/Connect.unity",
            "Assets/Scenes/Ending.unity",
        };

        const string PrefabPath = "Assets/Resources/Prefabs/Persistent.prefab";

        // Bump LayoutVersion when a code change requires specific scenes to be re-baked,
        // and list those scenes in RebakeOnUpgrade. Stored in ProjectSettings so it's shared via git.
        const int LayoutVersion = 7;
        const string LayoutVersionFile = "ProjectSettings/FriendExeLayoutVersion.txt";
        static readonly string[] RebakeOnUpgrade =
        {
            "Assets/Scenes/Desktop.unity",      // v2/v3: Clickable moved to its own file (was a missing script)
            "Assets/Scenes/Game_Smell.unity",   // v2: CardDrag moved to its own file
            // v4: Days 2-3 (new serialized fields, dinner choices, keep-playing prompt, "Biskit"); v5: title credits text; v6: 5 days (all scenes); v7: title dev button
            "Assets/Scenes/Title.unity",
            "Assets/Scenes/Dinner.unity",
            "Assets/Scenes/EndOfDay.unity",
            "Assets/Scenes/Game_Memory.unity",
            "Assets/Scenes/Game_Sound.unity",
            "Assets/Scenes/Game_Candy.unity",
            "Assets/Scenes/Game_Dog.unity",
            "Assets/Scenes/Connect.unity",
            "Assets/Scenes/Ending.unity",
        };

        static FriendExeSetup()
        {
            EditorApplication.delayCall += EnsureProject;
        }

        static void EnsureProject()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += EnsureProject;   // try again when the editor is idle
                return;
            }

            // Build Settings
            var current = EditorBuildSettings.scenes.Select(s => s.path).ToArray();
            var wanted = ScenePaths.Where(File.Exists).ToArray();
            if (wanted.Length > 0 && !current.SequenceEqual(wanted))
            {
                EditorBuildSettings.scenes = wanted.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
                Debug.Log("[friend.exe] Build Settings updated with " + wanted.Length + " scenes.");
            }

            if (PlayerSettings.productName != "friend.exe")
            {
                PlayerSettings.productName = "friend.exe";
                PlayerSettings.companyName = "Segfault Studios";
                PlayerSettings.defaultScreenWidth = 1280;
                PlayerSettings.defaultScreenHeight = 720;
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            }

            // Auto-bake anything that hasn't been baked yet (never overwrites a baked scene).
            bool needPrefab = !File.Exists(PrefabPath);
            int stored = File.Exists(LayoutVersionFile) && int.TryParse(File.ReadAllText(LayoutVersionFile).Trim(), out var v) ? v : 1;
            var unbaked = wanted.Where(p => !IsBaked(p) || (stored < LayoutVersion && RebakeOnUpgrade.Contains(p))).ToArray();
            if (!needPrefab && unbaked.Length == 0 && stored != LayoutVersion)
                File.WriteAllText(LayoutVersionFile, LayoutVersion.ToString());
            if (needPrefab || unbaked.Length > 0)
            {
                ReimportUiSprites();
                if (needPrefab) BakePersistentPrefab();
                foreach (var p in unbaked) BakeScene(p);
                File.WriteAllText(LayoutVersionFile, LayoutVersion.ToString());   // only after every bake succeeded
                Debug.Log("[friend.exe] Baked layouts for: " + (unbaked.Length > 0 ? string.Join(", ", unbaked.Select(Path.GetFileNameWithoutExtension)) : "(none)") +
                          (needPrefab ? " + Persistent prefab" : ""));
            }

            // First time only: swap the template SampleScene for the title screen.
            var active = SceneManager.GetActiveScene();
            if (!active.isDirty && (active.path == "Assets/Scenes/SampleScene.unity" || string.IsNullOrEmpty(active.path)) &&
                File.Exists(ScenePaths[0]) && !SessionState.GetBool("friendexe_opened", false))
            {
                SessionState.SetBool("friendexe_opened", true);
                EditorSceneManager.OpenScene(ScenePaths[0]);
            }
        }

        /// <summary>A scene counts as baked once it contains a Canvas (YAML class id 223).</summary>
        static bool IsBaked(string path) => File.ReadAllText(path).Contains("--- !u!223 ");

        static void ReimportUiSprites()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Art/UI" }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
        }

        // ------------------------------------------------------------------ baking

        public static void BakeScene(string path)
        {
            var scene = SceneManager.GetSceneByPath(path);
            bool wasOpen = scene.IsValid() && scene.isLoaded;
            if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            var previous = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);   // new GameObjects go into the active scene

            // Collect the controllers first: RebuildLayout() deletes other root objects.
            var controllers = scene.GetRootGameObjects()
                .Select(r => r.GetComponent<SceneBase>())
                .Where(sb => sb != null)
                .ToList();
            foreach (var sb in controllers)
            {
                sb.gameObject.name = "Scene Controller (" + sb.GetType().Name + ")";
                sb.RebuildLayout();
                EditorUtility.SetDirty(sb);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (previous.IsValid() && previous.isLoaded && previous != scene) SceneManager.SetActiveScene(previous);
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }

        public static void BakePersistentPrefab()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            var go = new GameObject("[friend.exe] Persistent");
            go.AddComponent<AudioManager>().BuildSources();
            go.AddComponent<Overlay>().RebuildLayout();
            PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            Object.DestroyImmediate(go);
        }

        // ------------------------------------------------------------------ menu

        [MenuItem("friend.exe/Play From Title %#p", priority = 0)]
        static void PlayFromTitle()
        {
            if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePaths[0]);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("friend.exe/Build And Run (Linux)", priority = 10)]
        static void BuildAndRunLinux()
        {
            if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // A clone without git-lfs leaves tiny text "pointer" files instead of the real assets.
            var pointer = Directory.GetFiles("Assets/Resources", "*.*", SearchOption.AllDirectories)
                .Where(f => !f.EndsWith(".meta") && new FileInfo(f).Length < 300)
                .FirstOrDefault(f => File.ReadAllText(f).StartsWith("version https://git-lfs"));
            if (pointer != null)
            {
                EditorUtility.DisplayDialog("Assets not downloaded",
                    "'" + pointer + "' is a Git LFS placeholder, not the real file.\n\n" +
                    "Install git-lfs and run 'git lfs install' then 'git lfs pull' in the project folder, then try again.", "OK");
                return;
            }

            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = ScenePaths.Where(File.Exists).ToArray(),
                locationPathName = "Builds/Linux/friend.exe.x86_64",
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.AutoRunPlayer,
            });
            var s = result.summary;
            if (s.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
                Debug.Log("[friend.exe] Linux build OK (" + (s.totalSize / (1024 * 1024)) + " MB) -> " + Path.GetFullPath("Builds/Linux"));
            else
                Debug.LogError("[friend.exe] Linux build " + s.result + " with " + s.totalErrors + " error(s). See the Console above.");
        }

        [MenuItem("friend.exe/Rebuild Layout In Open Scene", priority = 20)]
        static void RebuildOpen()
        {
            var scene = SceneManager.GetActiveScene();
            if (!EditorUtility.DisplayDialog("Rebuild layout",
                    "Rebuild the UI of '" + scene.name + "' from code?\n\nAny manual changes to this scene's Canvas will be lost.", "Rebuild", "Cancel"))
                return;
            ReimportUiSprites();
            BakeScene(scene.path);
        }

        [MenuItem("friend.exe/Rebuild All Scene Layouts", priority = 21)]
        static void RebuildAll()
        {
            if (!EditorUtility.DisplayDialog("Rebuild all layouts",
                    "Rebuild the UI of every friend.exe scene from code?\n\nAny manual changes to those scenes will be lost.", "Rebuild all", "Cancel"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ReimportUiSprites();
            foreach (var p in ScenePaths.Where(File.Exists)) BakeScene(p);
            BakePersistentPrefab();
        }

        [MenuItem("friend.exe/Rebuild Persistent Prefab", priority = 22)]
        static void RebuildPrefab() => BakePersistentPrefab();

        [MenuItem("friend.exe/Reset Save Data", priority = 40)]
        static void ResetSave()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            Debug.Log("[friend.exe] Save data and settings cleared.");
        }
    }
}
