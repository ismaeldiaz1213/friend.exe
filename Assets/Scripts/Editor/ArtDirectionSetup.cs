using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FriendExe.EditorTools
{
    /// <summary>
    /// Art-direction playground setup. Menu "friend.exe > Art Direction":
    ///   Open Playground                  creates (first time) and opens Assets/ArtDirection/ArtPlayground.unity
    ///   Import Art                       re-reads generated sprites + rig.json into CharacterDesign assets and
    ///                                    creates any missing palettes / preview scenes / looks (never overwrites them)
    ///   Reset Palettes From JSON         overwrites palette assets from Tools/graphics/palettes.json
    ///   Rebuild Playground Layout        re-bakes the playground (it is generated - no hand edits expected)
    /// Regenerate the pixel art first with Tools/graphics/gen_characters.py and gen_environments.py.
    /// Production: Desktop_* / 15-18 are baked into Desktop.unity (DesktopRoom), Room_Empty* / 19-22 into the minigames (PixelStage);
    /// this setup never touches production scenes, Build Settings or LayoutVersion itself.
    /// </summary>
    public static class ArtDirectionSetup
    {
        const string Root = "Assets/ArtDirection";
        const string SpriteDir = Root + "/Sprites";
        const string PaletteDir = Root + "/Palettes";
        const string CharDir = Root + "/Characters";
        const string SceneDefDir = Root + "/PreviewScenes";
        const string LookDir = Root + "/Looks";
        public const string ScenePath = Root + "/ArtPlayground.unity";
        const string PaletteJson = "Tools/graphics/palettes.json";

        static readonly string[] EnvPalettes = { "physical", "physical_night", "digital", "subconscious", "connection" };
        static readonly string[] CharIds = { "bahb", "playpal", "mom", "dad", "biskit" };

        // ================================================================ menu

        [MenuItem("friend.exe/Art Direction/Open Playground", priority = 50)]
        public static void OpenPlayground()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            ImportArt(false);
            if (!File.Exists(ScenePath)) CreateScene();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            AssignPresets();
        }

        [MenuItem("friend.exe/Art Direction/Import Art", priority = 51)]
        static void ImportMenu() => ImportArt(false);

        [MenuItem("friend.exe/Art Direction/Reset Palettes From JSON", priority = 52)]
        static void ResetPalettes()
        {
            if (!EditorUtility.DisplayDialog("Reset palettes", "Overwrite every palette asset in " + PaletteDir + " with the colours in " + PaletteJson + "?", "Overwrite", "Cancel")) return;
            ImportArt(true);
        }

        [MenuItem("friend.exe/Art Direction/Rebuild Playground Layout", priority = 53)]
        static void RebuildMenu()
        {
            if (!EditorUtility.DisplayDialog("Rebuild playground", "Re-bake the art direction playground's UI from code?\n\nManual edits to ArtPlayground.unity's layout will be lost (presets and looks are kept).", "Rebuild", "Cancel")) return;
            ImportArt(false);
            if (!File.Exists(ScenePath)) CreateScene();
            else FriendExeSetup.BakeScene(ScenePath);
            AssignPresets();
        }

        // ================================================================ import

        public static void ImportArt(bool overwritePalettes)
        {
            foreach (var d in new[] { PaletteDir, CharDir, SceneDefDir, LookDir }) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();

            var json = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(PaletteJson));
            foreach (var group in new[] { "environment", "character" })
            {
                var dict = (Dictionary<string, object>)json[group];
                foreach (var kv in dict)
                {
                    var entry = (Dictionary<string, object>)kv.Value;
                    string path = PaletteDir + "/" + (group == "environment" ? "env_" : "chr_") + kv.Key + ".asset";
                    var p = AssetDatabase.LoadAssetAtPath<PaletteProfile>(path);
                    bool fresh = p == null;
                    if (fresh) p = ScriptableObject.CreateInstance<PaletteProfile>();
                    if (fresh || overwritePalettes)
                    {
                        p.label = (string)entry["label"];
                        p.roleSet = group == "environment" ? PaletteRoleSet.Environment : PaletteRoleSet.Character;
                        var cols = (List<object>)entry["colors"];
                        p.colors = cols.Select(c => ColorUtility.TryParseHtmlString((string)c, out var col) ? col : Color.magenta).ToArray();
                        p.notes = "Candidate palette (CLAUDE.md section 3) - not locked production colours.";
                        if (fresh) AssetDatabase.CreateAsset(p, path);
                        else EditorUtility.SetDirty(p);
                    }
                }
            }

            foreach (var id in CharIds) ImportCharacter(id);
            CreateSceneDefs();
            CreateLooks();
            AssetDatabase.SaveAssets();
            OutlineHorrorSetup.Create();     // Outline Horror / Hidden Details section (presets 30-38); create-if-missing
            Debug.Log("[friend.exe] Art direction assets imported.");
        }

        static PaletteProfile Pal(string key) => AssetDatabase.LoadAssetAtPath<PaletteProfile>(PaletteDir + "/" + key + ".asset");
        static CharacterDesign Char(string id) => AssetDatabase.LoadAssetAtPath<CharacterDesign>(CharDir + "/" + id + ".asset");
        static Sprite Env(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "/Environments/" + n + ".png");

        static void ImportCharacter(string id)
        {
            string dir = SpriteDir + "/Characters/" + id;
            string rigPath = dir + "/rig.json";
            if (!File.Exists(rigPath)) { Debug.LogWarning("[friend.exe] missing " + rigPath + " - run Tools/graphics/gen_characters.py"); return; }
            var rig = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(rigPath));
            string path = CharDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<CharacterDesign>(path);
            bool fresh = d == null;
            if (fresh) d = ScriptableObject.CreateInstance<CharacterDesign>();

            d.id = id;
            d.label = (string)rig["label"];
            d.rules = (string)rig["rules"];
            if (d.palette == null) d.palette = Pal("chr_" + (string)rig["palette"]);
            d.body = AssetDatabase.LoadAssetAtPath<Sprite>(dir + "/body.png");
            d.maxAbstraction = rig.TryGetValue("max_abstraction", out var ma) ? (float)(double)ma : 1f;
            d.persistentExtras = rig.TryGetValue("persistent_extras", out var pe) ? ((List<object>)pe).Cast<string>().ToArray() : new string[0];
            d.layers = ((List<object>)rig["layers"]).Cast<string>()
                .Select(n => new CharacterDesign.Layer { name = n, sprite = AssetDatabase.LoadAssetAtPath<Sprite>(dir + "/" + n + ".png") }).ToList();
            d.expressions = ((Dictionary<string, object>)rig["expressions"]).Select(kv =>
            {
                var e = (Dictionary<string, object>)kv.Value;
                return new CharacterDesign.Expression
                {
                    name = kv.Key, eyes = (string)e["eyes"], brows = (string)e["brows"], mouth = (string)e["mouth"],
                    extras = ((List<object>)e["extras"]).Cast<string>().ToArray(),
                };
            }).ToList();
            d.states = ((List<object>)rig["states"]).Cast<Dictionary<string, object>>().Select(s => new CharacterDesign.State
            {
                name = (string)s["name"],
                face = new FaceParams
                {
                    expression = (string)s["expression"],
                    abstraction = F(s, "abstraction"),
                    symmetry = s.TryGetValue("symmetry", out var sy) && (bool)sy,
                    borrow = F(s, "borrow"),
                    contamination = F(s, "contamination"),
                    blink = s.TryGetValue("blink", out var b) ? Blink((string)b) : BlinkMode.Natural,
                    signature = s.TryGetValue("signature", out var sg) && (string)sg == "human" ? Signature.Human : Signature.PlayPal,
                    extrasAdd = s.TryGetValue("extras_add", out var ea) ? ((List<object>)ea).Cast<string>().ToArray() : new string[0],
                },
            }).ToList();
            if (fresh) AssetDatabase.CreateAsset(d, path);
            else EditorUtility.SetDirty(d);
        }

        static float F(Dictionary<string, object> d, string k) => d.TryGetValue(k, out var v) ? (float)(double)v : 0f;

        static BlinkMode Blink(string s) => s == "never" ? BlinkMode.Never : s == "metronome" ? BlinkMode.Metronome : BlinkMode.Natural;

        // ================================================================ preview scenes

        static PreviewScene.Layer L(string sprite, bool geo = false, bool front = false, int x = 0, int y = 0, PaletteProfile pal = null) =>
            new PreviewScene.Layer { name = sprite, sprite = Env(sprite), geometry = geo ? Env(sprite + "_geo") : null, front = front, position = new Vector2Int(x, y), paletteOverride = pal };

        static PreviewScene.Cast C(string id, int x, int y, int state = 0, bool front = false, string caption = null) =>
            new PreviewScene.Cast { character = Char(id), position = new Vector2Int(x, y), state = state, front = front, caption = caption };

        static PreviewScene.Caption Cap(string text, int x, int y, int w = 64) =>
            new PreviewScene.Caption { text = text, position = new Vector2Int(x, y), width = w };

        static void SceneDef(string file, string label, Perspective persp, Vector2Int size, PaletteProfile pal, Color backdrop,
                             string notes, PreviewScene.Layer[] layers, PreviewScene.Cast[] cast, PreviewScene.Caption[] labels = null, bool lockFaces = false)
        {
            string path = SceneDefDir + "/" + file + ".asset";
            var s = AssetDatabase.LoadAssetAtPath<PreviewScene>(path);
            bool fresh = s == null;
            if (!fresh) return;   // never overwrite designer edits
            s = ScriptableObject.CreateInstance<PreviewScene>();
            s.label = label; s.perspective = persp; s.artSize = size; s.palette = pal; s.backdrop = backdrop; s.notes = notes;
            s.layers = layers.ToList(); s.cast = cast.ToList(); s.labels = (labels ?? new PreviewScene.Caption[0]).ToList();
            s.captions = labels != null; s.lockFaces = lockFaces;
            AssetDatabase.CreateAsset(s, path);
        }

        static void CreateSceneDefs()
        {
            var v320 = new Vector2Int(320, 180);
            var v640 = new Vector2Int(640, 360);
            var dark = new Color32(0x1A, 0x14, 0x20, 255);
            SceneDef("Bedroom_Physical", "Bahb's bedroom - physical world", Perspective.Computer, v320, Pal("env_physical"), Color.black,
                "The basement: low ceiling, one high window at grass level, a bare bulb, stairs up to the house. Seen from the computer on the desk. Organic, slightly crooked shapes; warm paneling and lamplight.",
                new[] { L("bedroom_physical", true), L("bedroom_physical_fg", false, true) }, new[] { C("bahb", 128, 106), C("biskit", 30, 112) });
            SceneDef("Bedroom_Digital", "Bahb's bedroom - digital world", Perspective.Computer, v320, Pal("env_digital"), Color.black,
                "The room as the computer models it: one-point perspective, mirrored, bevelled, labelled. The bed is 'selected'.",
                new[] { L("bedroom_digital", true), L("bedroom_digital_fg", false, true) }, new[] { C("bahb", 128, 106), C("biskit", 228, 112) });
            SceneDef("Bedroom_Subconscious", "Bahb's bedroom - subconscious", Perspective.Computer, v320, Pal("env_subconscious"), Color.black,
                "Night. The bed floats; the moon is too big for its window; the drawing drifts; everything is mirrored in still water. Bahb is asleep under the quilt.",
                new[] { L("bedroom_subconscious", true) }, new PreviewScene.Cast[0]);
            SceneDef("Bedroom_Connection", "Bahb's bedroom - the Connection", Perspective.Computer, v320, Pal("env_connection"), Color.black,
                "The room and its digital twin meet at a scanline seam. Light from the screen blooms on the floor; cables grow like roots and flower.",
                new[] { L("bedroom_connection", true), L("bedroom_connection_fg", false, true) }, new[] { C("bahb", 128, 106) });

            SceneDef("Dinner_SecurityCam", "Dinner - home security camera", Perspective.Surveillance, v320, Pal("env_physical"), Color.black,
                "PlayPal outside the family: a fixed, elevated wide-angle camera. Everyone visible, nobody close.",
                new[] { L("dinner_cam_bg"), new PreviewScene.Layer { name = "table", sprite = Env("dinner_cam_fg"), geometry = Env("dinner_cam_fg_geo"), front = true } },
                new[] { C("dad", 44, 38), C("mom", 212, 38), C("bahb", 128, 50), C("biskit", 234, 114, 0, true) });
            SceneDef("Dinner_BahbPOV", "Dinner - through Bahb's eyes", Perspective.FirstPerson, new Vector2Int(160, 90), Pal("env_physical"), Color.black,
                "PlayPal inside: Bahb's seat, his plate, his hands. Half the resolution - everything is closer and chunkier.",
                new[] { L("dinner_pov_bg"), L("dinner_pov_fg", false, true) }, new[] { C("mom", 8, 8), C("dad", 88, 8) });
            SceneDef("Dinner_Shared", "Dinner - shared consciousness", Perspective.Shared, v320, Pal("env_connection"), Color.black,
                "Neither outside nor inside: the table never ends, the parents repeat, and the security-camera view glows at the vanishing point.",
                new[] { L("dinner_shared_bg", true), L("dinner_shared_fg", false, true) }, new[] { C("mom", 10, 116), C("dad", 246, 116) });

            SceneDef("Characters_Lineup", "Characters - lineup", Perspective.Board, v320, Pal("env_physical"), dark,
                "Everyone side by side at full size. Use the Faces page to try expressions, symmetry, borrowing and abstraction.",
                new PreviewScene.Layer[0],
                new[] { C("bahb", 0, 52), C("playpal", 64, 52), C("mom", 128, 52), C("dad", 192, 52), C("biskit", 256, 52) },
                new[] { Cap("Bahb", 0, 120), Cap("PlayPal", 64, 120), Cap("Mom", 128, 120), Cap("Dad", 192, 120), Cap("Biskit", 256, 120) });

            var cast = new List<PreviewScene.Cast>();
            var caps = new List<PreviewScene.Caption>();
            string[] stateNames = { "1  Innocent", "2  Subtly unnatural", "3  Repetitive / inconsistent", "4  Increasingly artificial", "5  Abstracted / faceless" };
            for (int col = 0; col < 5; col++) caps.Add(Cap(stateNames[col], 96 + col * 108 - 18, 1, 100));
            string[] names = { "Bahb", "PlayPal", "Mom", "Dad", "Biskit" };
            for (int row = 0; row < 5; row++)
            {
                caps.Add(Cap(names[row], 2, 18 + row * 68 + 26, 80));
                for (int col = 0; col < 5; col++) cast.Add(C(CharIds[row], 96 + col * 108, 18 + row * 68, col));
            }
            SceneDef("Characters_Gallery", "Characters - five exploration states", Perspective.Board, v640, Pal("env_physical"), dark,
                "Rows: characters. Columns: experimental states (not day or story assignments). Read across to judge how much personality survives.",
                new PreviewScene.Layer[0], cast.ToArray(), caps.ToArray(), true);

            SceneDef("Bedrooms_Compare", "Bedroom - four interpretations", Perspective.Board, v640, Pal("env_physical"), Color.black,
                "Physical / Digital / Subconscious / Connection, each in its own palette.",
                new[] { L("bedroom_physical", false, false, 0, 0, Pal("env_physical")), L("bedroom_digital", false, false, 320, 0, Pal("env_digital")),
                        L("bedroom_subconscious", false, false, 0, 180, Pal("env_subconscious")), L("bedroom_connection", false, false, 320, 180, Pal("env_connection")) },
                new[] { C("bahb", 128, 106), C("bahb", 448, 106), C("bahb", 448, 286) },
                new[] { Cap("Physical", 4, 2, 80), Cap("Digital", 324, 2, 80), Cap("Subconscious", 4, 182, 110), Cap("Connection", 324, 182, 100) });

            // Production Desktop (Desktop.unity via DesktopRoom): the basement room composed around the Win95 desktop
            // (icons on the left, chat window over the right third, taskbar along the bottom).
            // No Biskit: on the real desktop his story state (hurt, gone) would be contradicted.
            SceneDef("Desktop_Bedroom", "Desktop wallpaper - basement bedroom", Perspective.Computer, v320, Pal("env_physical"), Color.black,
                "The production desktop's wallpaper (Days 1-2). Bahb sits where the old Bahb sat; the desk is the taskbar.",
                new[] { L("bedroom_physical", true) }, new[] { C("bahb", 114, 108) });
            // Day variants ported from the old desktop art (Tools/gen_art_days.py), same story beats.
            SceneDef("Desktop_Bedroom_D3", "Desktop wallpaper - Day 3", Perspective.Computer, v320, Pal("env_physical"), Color.black,
                "Overcast, toys left on the floor, the BISKIT drawing peeling.",
                new[] { L("bedroom_physical_d3") }, new[] { C("bahb", 114, 108) });
            SceneDef("Desktop_Bedroom_D4", "Desktop wallpaper - Day 4", Perspective.Computer, v320, Pal("env_physical"), Color.black,
                "Window covered, the BISKIT drawing taken down and PlayPal drawings taped up, SMILE, the dog bed pushed away.",
                new[] { L("bedroom_physical_d4") }, new[] { C("bahb", 114, 108) });
            SceneDef("Desktop_Bedroom_D5", "Desktop wallpaper - Day 5", Perspective.Computer, v320, Pal("env_physical"), Color.black,
                "Darker; the writing is all over the walls now.",
                new[] { L("bedroom_physical_d5") }, new[] { C("bahb", 114, 108) });

            // Production minigame frame (MinigameScene): the same basement behind the "PlayPal Games" window, empty -
            // Bahb is the face in the footer. Same day variants as the desktop.
            var none = new PreviewScene.Cast[0];
            SceneDef("Room_Empty", "Room behind the games window - Days 1-2", Perspective.Computer, v320, Pal("env_physical"), Color.black,
                "Minigame backdrop: the basement without Bahb (he talks from the footer).", new[] { L("bedroom_physical") }, none);
            SceneDef("Room_Empty_D3", "Room behind the games window - Day 3", Perspective.Computer, v320, Pal("env_physical"), Color.black,
                "Overcast, toys on the floor, drawing peeling.", new[] { L("bedroom_physical_d3") }, none);
            SceneDef("Room_Empty_D4", "Room behind the games window - Day 4", Perspective.Computer, v320, Pal("env_physical"), Color.black,
                "Window covered, PlayPal drawings, SMILE.", new[] { L("bedroom_physical_d4") }, none);
            SceneDef("Room_Empty_D5", "Room behind the games window - Day 5", Perspective.Computer, v320, Pal("env_physical"), Color.black,
                "Darker, writing on the walls.", new[] { L("bedroom_physical_d5") }, none);

            // Production title screen (TitleScene): the basement at night, lights off - only the screen is awake.
            SceneDef("Title_Night", "Title - the basement at night", Perspective.Computer, v320, Pal("env_physical_night"), Color.black,
                "Title backdrop: the empty basement with the bulb off (env_physical_night). PlayPal sits in front of it.", new[] { L("bedroom_physical") }, none);

            // Production dinner (DinnerScene): across the table from Bahb's seat - Mom left, Dad right, his back in front.
            // 160x90 (8x on screen) so the parents' 64-px rigs fill the frame like the old art (Sarah, 2026-11-16).
            var v160 = new Vector2Int(160, 90);
            // Day variants port the old bg_dining_d3/_d4/_d5 + fg_dining_table_d4 (grime; the photo's identical smiles; full plates).
            foreach (var (suffix, label, table, notes) in new[]
            {
                ("", "Nights 1-2", "dining_table", "Warm lamp light, the family photo, parents' plates full (they never eat)."),
                ("_D3", "Night 3", "dining_table", "Grimy."),
                ("_D4", "Night 4", "dining_table_d4", "Grimier; the photo's faces all wear the same line smile; every plate is full."),
                ("_D5", "Night 5", "dining_table_d4", "The lamp barely reaches the walls."),
            })
                SceneDef("Dinner_Front" + suffix, "Dinner - " + label, Perspective.FirstPerson, v160, Pal("env_physical"), Color.black, notes,
                    new[] { L("dining_front" + suffix.ToLowerInvariant()), L(table, false, true), L("dining_bahb_back", false, true, 56, 46, Pal("chr_bahb")) },
                    new[] { C("mom", 4, 8), C("dad", 92, 8) });
            // Production Ending (EndingScene): the Day 5 basement at night; the parents are light and shadows on the back
            // wall (the stair door is off-screen right). The two overlays start invisible and are faded in by the game.
            SceneDef("Ending_Night", "Ending - the basement at night", Perspective.Computer, v320, Pal("env_physical_night"), Color.black,
                "Night, Day 5 walls. ending_shadows = the door opens: light + the parents' shadows; ending_shadows_smile = they smile.",
                new[] { L("bedroom_physical_d5"), L("ending_shadows"), L("ending_shadows_smile") }, new[] { C("bahb", 114, 108) });
            SceneDef("Dinner_Hallway", "Dinner - Night 1, the hall upstairs", Perspective.FirstPerson, v160, Pal("env_physical"), Color.black,
                "PlayPal can't come to dinner yet: the dark hall, light and voices from the end.", new[] { L("dining_hallway") }, none);
        }

        // ================================================================ looks (presets)

        static void Look(string file, string label, string scene, System.Action<LookSettings> set, string notes, params (string id, int state, string expr)[] cast)
        {
            string path = LookDir + "/" + file + ".asset";
            if (AssetDatabase.LoadAssetAtPath<VisualProfile>(path) != null) return;
            var p = ScriptableObject.CreateInstance<VisualProfile>();
            p.label = label;
            p.scene = AssetDatabase.LoadAssetAtPath<PreviewScene>(SceneDefDir + "/" + scene + ".asset");
            p.look = new LookSettings();
            set(p.look);
            p.notes = notes;
            p.cast = cast.Select(c => new VisualProfile.CastState { id = c.id, state = c.state, expression = c.expr }).ToList();
            AssetDatabase.CreateAsset(p, path);
        }

        static void CreateLooks()
        {
            Look("01_Bedroom_Physical", "Bedroom - physical world", "Bedroom_Physical",
                l => { l.scanlines = 0.25f; l.glow = 0.15f; l.vignette = 0.2f; },
                "Familiar, warm and human. The baseline the player should fall in love with.",
                ("bahb", 0, null), ("biskit", 0, null));
            Look("02_Bedroom_Digital", "Bedroom - digital world", "Bedroom_Digital",
                l => { l.scanlines = 0.35f; l.glow = 0.3f; l.distortion = 0.15f; l.vignette = 0.2f; },
                "Structured, artificial, nostalgic: the room as data. Symmetry, bevels, labels, a selection marquee.",
                ("bahb", 0, null), ("biskit", 0, null));
            Look("03_Bedroom_Subconscious", "Bedroom - subconscious", "Bedroom_Subconscious",
                l => { l.scanlines = 0.2f; l.glow = 0.45f; l.vignette = 0.5f; l.flicker = 0.3f; },
                "Intimate and dreamlike. Wrong scales, a moon too large for its window, mirrored water, one warm nightlight.");
            Look("04_Bedroom_Connection", "Bedroom - the Connection", "Bedroom_Connection",
                l => { l.scanlines = 0.25f; l.glow = 0.5f; l.vignette = 0.35f; l.connection = 0.35f; l.influence = 0.2f; },
                "Beautiful first: the screen's light blooms, roots flower. Then you notice the room has a twin.",
                ("bahb", 0, null));
            Look("05_Dinner_CamOrdinary", "Dinner - security camera, ordinary evening", "Dinner_SecurityCam",
                l => { l.surveillanceHud = true; l.camLabel = "CAM 2   DINING RM"; l.noise = 0.35f; l.colorFidelity = 0.55f; l.chromaBleed = 0.3f; l.distortion = 0.35f; l.scanlines = 0.4f; l.vignette = 0.3f; },
                "Outside looking in. An ordinary dinner: they look at each other, Bahb laughs, Biskit begs. Not horror - just distance.",
                ("dad", 0, "listening"), ("mom", 0, "listening"), ("bahb", 0, "happy"), ("biskit", 0, "happy"));
            Look("06_Dinner_CamOff", "Dinner - security camera, something is off", "Dinner_SecurityCam",
                l => { l.surveillanceHud = true; l.camLabel = "CAM 2   DINING RM"; l.noise = 0.38f; l.colorFidelity = 0.5f; l.chromaBleed = 0.35f; l.distortion = 0.35f; l.scanlines = 0.4f; l.vignette = 0.35f;
                       l.geometry = 0.5f; },
                "Same camera, same palette. The parents wear the same smile, blink on the same beat and look into the lens. Their plates are full again.",
                ("dad", 2, "lens"), ("mom", 2, "lens"), ("bahb", 0, "unsure"), ("biskit", 1, null));
            Look("07_Dinner_BahbPOV", "Dinner - through Bahb's eyes", "Dinner_BahbPOV",
                l => { l.influence = 0.3f; l.influenceScope = InfluenceScope.EnvironmentOnly; l.distortion = 0.25f; l.vignette = 0.55f; l.glow = 0.35f; l.scanlines = 0.15f; l.connection = 0.25f; l.framingFocus = new Vector2(0.5f, 0.5f); },
                "Inside now. No interface, no timestamp: just his plate, his hands, and his parents looking straight at him. Purple seeps in from where he sits.",
                ("mom", 1, null), ("dad", 1, null));
            Look("08_Dinner_Shared", "Dinner - shared consciousness", "Dinner_Shared",
                l => { l.glow = 0.5f; l.connection = 0.3f; l.vignette = 0.4f; l.scanlines = 0.3f; l.geometry = 0.3f; },
                "Who is watching whom? The table repeats forever and the camera feed is the vanishing point.",
                ("mom", 3, null), ("dad", 3, null));
            Look("09_Characters_Lineup", "Characters - lineup", "Characters_Lineup",
                l => { l.scanlines = 0.15f; l.glow = 0.1f; },
                "Innocent state, full size. Faces page: Character + State / Expression / Abstraction / Symmetry / Borrow / Blinking.");
            Look("10_Characters_Gallery", "Characters - exploration states", "Characters_Gallery",
                l => { l.scanlines = 0.1f; },
                "Each row keeps its own expressive rules: Bahb stays vulnerable, PlayPal stays reassuring (and drifts human), the parents drift identical, Biskit is never faceless.");
            Look("11_Bedrooms_Compare", "Bedroom - four interpretations side by side", "Bedrooms_Compare",
                l => { l.scanlines = 0.15f; },
                "Composition, shapes and motifs differ - not just the palette.");
            Look("12_Example_CheerfulUneasy", "Example - cheerful colour, uneasy faces", "Bedroom_Physical",
                l => { l.scanlines = 0.25f; l.glow = 0.15f; l.vignette = 0.2f; },
                "Colour says 'safe'. Faces disagree: Bahb smiles through tears; Biskit stares, unblinking, perfectly symmetrical.",
                ("bahb", 2, null), ("biskit", 1, null));
            Look("13_Example_NaturalFacesArtificialRoom", "Example - natural faces, artificial room", "Bedroom_Physical",
                l => { l.scanlines = 0.25f; l.glow = 0.15f; l.vignette = 0.2f; l.geometry = 0.85f; },
                "Everyone is still themselves; the room is being relabelled around them.",
                ("bahb", 0, null), ("biskit", 0, null));
            Look("14_Example_AllChannels", "Example - colour, faces and geometry together", "Bedroom_Physical",
                l => { l.scanlines = 0.3f; l.glow = 0.3f; l.vignette = 0.35f; l.influence = 0.45f; l.geometry = 0.5f; l.transitionPalette = Pal("env_connection"); l.transition = 0.25f; },
                "PlayPal's purple spreads out from the screen, the room straightens, and Bahb wears PlayPal's face.",
                ("bahb", 3, null), ("biskit", 3, null));
            const string desk = "Used by the production Desktop (DesktopRoom). Bahb's face, visibility and the Day 5 night flash are driven by the game. No scanlines here: the game's own overlay already draws them.";
            Look("15_Desktop_D1", "Desktop - Days 1-2", "Desktop_Bedroom", l => { l.glow = 0.12f; l.vignette = 0.15f; }, desk, ("bahb", 0, "neutral"));
            Look("16_Desktop_D3", "Desktop - Day 3", "Desktop_Bedroom_D3", l => { l.glow = 0.12f; l.vignette = 0.15f; }, desk, ("bahb", 0, "neutral"));
            Look("17_Desktop_D4", "Desktop - Day 4", "Desktop_Bedroom_D4", l => { l.glow = 0.12f; l.vignette = 0.15f; }, desk, ("bahb", 0, "tired"));
            Look("18_Desktop_D5", "Desktop - Day 5", "Desktop_Bedroom_D5", l => { l.glow = 0.12f; l.vignette = 0.15f; }, desk, ("bahb", 0, "sad"));
            const string games = "Used by the production minigame frame (MinigameScene) behind the dimmed games window. No scanlines (the overlay draws them).";
            Look("19_Room_D1", "Games backdrop - Days 1-2", "Room_Empty", l => { l.glow = 0.12f; l.vignette = 0.15f; }, games);
            Look("20_Room_D3", "Games backdrop - Day 3", "Room_Empty_D3", l => { l.glow = 0.12f; l.vignette = 0.15f; }, games);
            Look("21_Room_D4", "Games backdrop - Day 4", "Room_Empty_D4", l => { l.glow = 0.12f; l.vignette = 0.15f; }, games);
            Look("22_Room_D5", "Games backdrop - Day 5", "Room_Empty_D5", l => { l.glow = 0.12f; l.vignette = 0.15f; }, games);
            Look("23_Title_Night", "Title - basement at night", "Title_Night", l => { l.glow = 0.3f; l.vignette = 0.4f; },
                "Used by the production title screen (TitleScene). Lights off; the night palette keeps PlayPal's purple as the only colour.");
            const string dinner = "Used by the production Dinner (DinnerScene). Parents' faces come from the game (Days 4-5: the same flat face). No scanlines (the overlay draws them).";
            Look("24_Dinner_D1", "Dinner - Nights 1-2", "Dinner_Front", l => { l.glow = 0.15f; l.vignette = 0.3f; }, dinner, ("mom", 0, "listening"), ("dad", 0, "listening"));
            Look("25_Dinner_D3", "Dinner - Night 3", "Dinner_Front_D3", l => { l.glow = 0.15f; l.vignette = 0.3f; }, dinner, ("mom", 0, "listening"), ("dad", 0, "listening"));
            Look("26_Dinner_D4", "Dinner - Night 4", "Dinner_Front_D4", l => { l.glow = 0.12f; l.vignette = 0.38f; }, dinner, ("mom", 0, "flat"), ("dad", 0, "flat"));
            Look("27_Dinner_D5", "Dinner - Night 5", "Dinner_Front_D5", l => { l.glow = 0.1f; l.vignette = 0.45f; }, dinner, ("mom", 0, "flat"), ("dad", 0, "flat"));
            Look("29_Ending_Night", "Ending - basement at night", "Ending_Night", l => { l.glow = 0.2f; l.vignette = 0.35f; },
                "Used by the production Ending (EndingScene). Bahb's face, the shadows and the light are driven by the game.", ("bahb", 0, "cry"));
            Look("28_Dinner_Hallway", "Dinner - Night 1 hallway", "Dinner_Hallway", l => { l.glow = 0.2f; l.vignette = 0.4f; }, dinner);
        }

        // ================================================================ scene

        static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Scene Controller (ArtPlaygroundScene)");
            go.AddComponent<ArtDirector>();
            var sb = go.AddComponent<ArtPlaygroundScene>();
            sb.RebuildLayout();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        static void AssignPresets()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) return;
            foreach (var root in scene.GetRootGameObjects())
            {
                var d = root.GetComponent<ArtDirector>();
                if (d == null) continue;
                d.presets = AssetDatabase.FindAssets("t:VisualProfile", new[] { LookDir })
                    .Select(g => AssetDatabase.LoadAssetAtPath<VisualProfile>(AssetDatabase.GUIDToAssetPath(g)))
                    .OrderBy(p => p.name).ToList();
                d.environmentPalettes = EnvPalettes.Select(k => Pal("env_" + k)).Where(p => p != null).ToList();
                d.paletteShader = Shader.Find("FriendExe/PaletteMap");
                if (d.screen != null) d.screen.shader = Shader.Find("FriendExe/ScreenFX");
                if (d.scene == null) d.LoadPreset(0);
                EditorUtility.SetDirty(d);
                d.MarkDirty();
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // ================================================================ tiny JSON reader (editor only)

        static class MiniJson
        {
            public static object Parse(string s)
            {
                int i = 0;
                return Value(s, ref i);
            }

            static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

            static object Value(string s, ref int i)
            {
                Ws(s, ref i);
                char c = s[i];
                if (c == '{')
                {
                    var d = new Dictionary<string, object>();
                    i++;
                    Ws(s, ref i);
                    if (s[i] == '}') { i++; return d; }
                    while (true)
                    {
                        Ws(s, ref i);
                        var k = Str(s, ref i);
                        Ws(s, ref i); i++; // :
                        d[k] = Value(s, ref i);
                        Ws(s, ref i);
                        if (s[i++] == '}') return d;
                    }
                }
                if (c == '[')
                {
                    var l = new List<object>();
                    i++;
                    Ws(s, ref i);
                    if (s[i] == ']') { i++; return l; }
                    while (true)
                    {
                        l.Add(Value(s, ref i));
                        Ws(s, ref i);
                        if (s[i++] == ']') return l;
                    }
                }
                if (c == '"') return Str(s, ref i);
                if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
                if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
                if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
                int st = i;
                while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
                return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
            }

            static string Str(string s, ref int i)
            {
                var sb = new StringBuilder();
                i++; // opening quote
                while (s[i] != '"')
                {
                    if (s[i] == '\\')
                    {
                        i++;
                        char e = s[i];
                        if (e == 'n') sb.Append('\n');
                        else if (e == 't') sb.Append('\t');
                        else if (e == 'u') { sb.Append((char)System.Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; }
                        else sb.Append(e);
                    }
                    else sb.Append(s[i]);
                    i++;
                }
                i++;
                return sb.ToString();
            }
        }
    }
}
