using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FriendExe.EditorTools
{
    /// <summary>
    /// The "Outline Horror / Hidden Details" section of the art-direction playground (presets 30-43, key O).
    /// Creates (only when missing - designer edits are never overwritten) the Easter-egg assets, three board scenes, the
    /// outline layers of the security-camera dinner, and the presets. "Reset Outline Horror Examples" rebuilds just these.
    /// Called from ArtDirectionSetup.ImportArt. Touches no production scene, dialogue, ending or gameplay code.
    /// </summary>
    public static class OutlineHorrorSetup
    {
        const string Root = "Assets/ArtDirection";
        const string HiddenDir = Root + "/Hidden";
        const string SceneDefDir = Root + "/PreviewScenes";
        const string LookDir = Root + "/Looks";
        const string Cam = "Dinner_SecurityCam";

        [MenuItem("friend.exe/Art Direction/Reset Outline Horror Examples", priority = 54)]
        static void ResetMenu()
        {
            if (!EditorUtility.DisplayDialog("Reset Outline Horror examples",
                    "Recreate the Easter eggs, the Outline_* / Hidden_Compare scenes, presets 30-43 and the outline layers of the security-camera dinner?\n\nYour edits to those assets are lost; everything else is kept.", "Reset", "Cancel")) return;
            Create(true);
        }

        static Sprite Env(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Sprites/Environments/" + n + ".png");
        static Sprite Hid(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Sprites/Hidden/" + n + ".png");
        static CharacterDesign Char(string id) => AssetDatabase.LoadAssetAtPath<CharacterDesign>(Root + "/Characters/" + id + ".asset");
        static PaletteProfile Pal(string k) => AssetDatabase.LoadAssetAtPath<PaletteProfile>(Root + "/Palettes/" + k + ".asset");
        static PreviewScene Scene(string n) => AssetDatabase.LoadAssetAtPath<PreviewScene>(SceneDefDir + "/" + n + ".asset");

        public static void Create(bool force = false)
        {
            Directory.CreateDirectory(HiddenDir);
            AssetDatabase.Refresh();
            if (Hid("egg_digits") == null) { Debug.LogWarning("[friend.exe] Outline Horror art is missing - run Tools/graphics/gen_outline.py, then Import Art."); return; }

            var eggs = MakeEggs(force);
            UpgradeCam(eggs, force);
            MakeCompare(force);
            MakeStudy(force);
            MakeHiddenCompare(eggs, force);
            MakeHighCam(eggs, force);
            ProductionDinner(eggs, force);
            MakeLooks(force);
            AssetDatabase.SaveAssets();
            Debug.Log("[friend.exe] Outline Horror / Hidden Details examples ready (presets 30-43).");
        }

        // ================================================================ eggs

        static HiddenDetail Egg(string id, string sprite, string meaning, bool lighten, float contrast, EggCondition cond = EggCondition.Always,
                                bool ordinary = false, string[] dayArt = null, bool force = false)
        {
            string path = HiddenDir + "/" + id + ".asset";
            var h = AssetDatabase.LoadAssetAtPath<HiddenDetail>(path);
            bool fresh = h == null;
            if (!fresh && !force) return h;
            if (fresh) h = ScriptableObject.CreateInstance<HiddenDetail>();
            h.id = id; h.meaning = meaning; h.sprite = Hid(sprite); h.lighten = lighten; h.contrast = contrast; h.condition = cond; h.ordinary = ordinary;
            h.dayArt = new Sprite[5];
            if (dayArt != null) for (int i = 0; i < 5; i++) h.dayArt[i] = Hid(dayArt[i]);
            if (fresh) AssetDatabase.CreateAsset(h, path); else EditorUtility.SetDirty(h);
            return h;
        }

        static System.Collections.Generic.Dictionary<string, HiddenDetail> MakeEggs(bool f)
        {
            var d = new System.Collections.Generic.Dictionary<string, HiddenDetail>();
            d["digits"] = Egg("digits", "egg_digits", "The number 78920819, set in the same tiny type as the rest of the world. Sits where a tidy habit would put a label: a sideboard, a tablecloth hem.", true, 0.13f, force: f);
            d["portrait"] = Egg("portrait", "egg_portrait", "The family photo has a fourth person (Bahb's shoulder line repeated, a head behind Mom), a shade darker than the picture. Proposal: reads differently once the ending recontextualises who was always 'in the picture'.", false, 0.22f, force: f);
            d["smile"] = Egg("smile", "egg_smile_arc", "The smile motif, hidden in the wallpaper's own stripes - more than once. 'Smile at dinner'. Expressive only: the outline room has no wallpaper to hide in.", true, 0.17f, EggCondition.ExpressiveOnly, force: f);
            d["napkin"] = Egg("napkin", "egg_notes", "A napkin with three lines of writing: the shape of notes.txt without any readable words.", false, 0.15f, force: f);
            d["calendar"] = Egg("calendar", "egg_calendar", "A wall calendar headed FAMILY D: with five days marked identically - a nod to the end-of-day reports.", true, 0.1f, force: f);
            d["drawing"] = Egg("drawing", "egg_drawing_d1", "Bahb's drawing of the family. Its proportions get more artificial: wobbly (Days 1-2), tidy (3-4), ruled and identical (5).", true, 0.1f,
                dayArt: new[] { "egg_drawing_d1", "egg_drawing_d1", "egg_drawing_d3", "egg_drawing_d3", "egg_drawing_d5" }, force: f);
            d["glass"] = Egg("glass", "egg_glass", "A fourth glass on a table laid for three.", true, 0.16f, force: f);
            d["window"] = Egg("window", "egg_window_figure", "Only found when the framing is zoomed in: a figure standing outside in the dark, a little lighter than the glass.", true, 0.05f, EggCondition.ZoomedIn, force: f);
            d["reflection"] = Egg("reflection", "egg_window_reflection", "The night window reflects the family, mirrored as it should be - but a small monitor sits where Bahb's head should be. Identity contamination in a reflection.", true, 0.1f, force: f);
            d["vase"] = Egg("vase", "egg_vase", "An ordinary vase. Its position is the detail: it sits a little further along the sideboard each day.", true, 0.1f, ordinary: true, force: f);
            return d;
        }

        static HiddenPlacement P(HiddenDetail d, params Vector2Int[] anchors) => new HiddenPlacement { detail = d, anchors = anchors };
        static Vector2Int V(int x, int y) => new Vector2Int(x, y);

        // ================================================================ the security-camera dinner: outline layers + eggs

        static readonly Vector2Int PanelA = new Vector2Int(90, 4), PanelB = new Vector2Int(80, 90);

        static void UpgradeCam(System.Collections.Generic.Dictionary<string, HiddenDetail> e, bool force)
        {
            var s = Scene(Cam);
            if (s == null) return;
            bool has = s.layers.Any(l => l.name == "outline_dinner_cam_bg");
            if (has && !force) return;
            s.layers.RemoveAll(l => l.style == LayerStyle.OutlineOnly);
            foreach (var l in s.layers) l.style = LayerStyle.ExpressiveOnly;                 // the existing art is the Expressive one
            s.layers.Add(new PreviewScene.Layer { name = "outline_dinner_cam_bg", sprite = Env("outline_dinner_cam_bg"), style = LayerStyle.OutlineOnly });
            s.layers.Add(new PreviewScene.Layer { name = "outline_dinner_cam_fg", sprite = Env("outline_dinner_cam_fg"), style = LayerStyle.OutlineOnly, front = true });
            s.hidden = CamEggs(e);
            s.notes += "\nOutline Horror: the same room as silhouettes (OutlineOnly layers) and a set of hidden details (Hidden page).";
            EditorUtility.SetDirty(s);
        }

        static System.Collections.Generic.List<HiddenPlacement> CamEggs(System.Collections.Generic.Dictionary<string, HiddenDetail> e)
        {
            return new System.Collections.Generic.List<HiddenPlacement>
            {
                // only details that mean something; the rest of the room stays ordinary so these stand out
                // (calendar, drawing, vase and the window figure remain in Hidden/ as alternates)
                P(e["portrait"], V(99, 23)),                                      // a fourth person in the family photo
                P(e["smile"], V(190, 48), V(298, 30)),                            // smile motif, twice
                P(e["smile"], V(72, 40), V(118, 4)),
                P(e["reflection"], V(240, 20)),                                   // the night window's reflection
                P(e["napkin"], V(196, 132), V(110, 132), V(236, 134)),            // notes.txt
                P(e["glass"], V(136, 104)),                                       // a fourth place
                P(e["digits"], V(118, 153), V(281, 88)),                          // tablecloth hem / sideboard
            };
        }

        // ================================================================ refinement: higher, wider security camera

        static void MakeHighCam(System.Collections.Generic.Dictionary<string, HiddenDetail> e, bool force)
        {
            var s = NewScene("Dinner_SecurityCam_High", force, "Dinner - security camera, higher and wider", Perspective.Surveillance, new Vector2Int(427, 240), Color.black,
                "Refinement experiment for non-connected dinners: the camera sits higher in the corner (427x240 at 3x): more table and floor, less wall, everyone still at full rig size so faces stay readable. Same room and props as Dinner_SecurityCam.");
            if (s == null) return;
            s.palette = Pal("env_physical");
            s.layers.Add(new PreviewScene.Layer { name = "dinner_high_bg", sprite = Env("dinner_high_bg"), style = LayerStyle.ExpressiveOnly });
            s.layers.Add(new PreviewScene.Layer { name = "dinner_high_fg", sprite = Env("dinner_high_fg"), style = LayerStyle.ExpressiveOnly, front = true });
            s.layers.Add(new PreviewScene.Layer { name = "outline_dinner_high_bg", sprite = Env("outline_dinner_high_bg"), style = LayerStyle.OutlineOnly });
            s.layers.Add(new PreviewScene.Layer { name = "outline_dinner_high_fg", sprite = Env("outline_dinner_high_fg"), style = LayerStyle.OutlineOnly, front = true });
            s.cast.Add(C("dad", 86, 36));
            s.cast.Add(C("mom", 276, 36));
            s.cast.Add(C("bahb", 181, 46));   // hair tips clear of the dialogue box
            var bis = C("biskit", 346, 168);
            bis.front = true;
            s.cast.Add(bis);
            s.hidden = new System.Collections.Generic.List<HiddenPlacement>
            {
                P(e["portrait"], V(128, 15)),
                P(e["smile"], V(250, 38), V(380, 30)),
                P(e["smile"], V(72, 32), V(160, 44)),
                P(e["reflection"], V(310, 14)),
                P(e["napkin"], V(252, 146), V(120, 150)),
                P(e["glass"], V(174, 104)),
                P(e["digits"], V(150, 179), V(386, 82)),
            };
            EditorUtility.SetDirty(s);
        }

        // ================================================================ production Dinner (approved 2026-11-17)
        //
        // DinnerScene picks its camera from GameState.PalInsideBahb:
        //   PlayPal outside (not connected)  security camera, outline style  - looks 48-52 (Dinner_SecurityCam_High)
        //   PlayPal inside Bahb (connected)  across the table, expressive      - looks 44-47 (Dinner_Front*, copies of 24-27)
        // 24-27 stay untouched, so the integration can be reverted by pointing DinnerScene back at them.

        static void ProductionDinner(System.Collections.Generic.Dictionary<string, HiddenDetail> e, bool force)
        {
            // dinner eggs across the table (160x90): only what fits the theme; Bahb's back covers the middle of the table
            foreach (var n in new[] { "Dinner_Front", "Dinner_Front_D3", "Dinner_Front_D4", "Dinner_Front_D5" })
            {
                var sc = Scene(n);
                if (sc == null || (sc.hidden.Count > 0 && !force)) continue;
                sc.hidden = new System.Collections.Generic.List<HiddenPlacement>
                {
                    P(e["smile"], V(73, 30), V(82, 34)),          // the lit wall under the lamp
                    P(e["glass"], V(104, 67)),                    // a fourth glass
                    P(e["napkin"], V(5, 70)),                     // notes.txt, by Mom's fork
                    P(e["digits"], V(110, 81), V(8, 81)),         // 78920819 on the tablecloth hem
                };
                EditorUtility.SetDirty(sc);
            }

            // connected: Bahb's eyes, expressive. Start from the production looks so designer tweaks carry over.
            void Pov(string file, string from, int day, float influence)
            {
                string path = LookDir + "/" + file + ".asset";
                if (AssetDatabase.LoadAssetAtPath<VisualProfile>(path) != null && !force) return;
                var src = AssetDatabase.LoadAssetAtPath<VisualProfile>(LookDir + "/" + from + ".asset");
                if (src == null) return;
                Look(file, src.label + " (connected: Bahb's eyes)", src.scene != null ? src.scene.name : "Dinner_Front", l =>
                {
                    var keep = src.look.Clone();
                    JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(keep), l);
                    l.outline = new OutlineSettings();
                    var o = l.outline;
                    DayProfile.Defaults(o, day);
                    o.shadows = true;
                    o.eggs = EggView.Subtle;
                    o.screenGlitch = day >= 5;
                    // very restrained PlayPal colour: a few pixels around the lamp turn purple
                    l.influence = influence; l.signature = Signature.PlayPal; l.influenceScope = InfluenceScope.EnvironmentOnly;
                }, src.notes + "\nConnected dinner (Outline Horror integration): shadows, day anomalies, dinner Easter eggs.", true,
                   src.cast.Select(c => (c.id, c.state, c.expression)).ToArray());
            }
            Pov("44_Dinner_POV_D1", "24_Dinner_D1", 1, 0f);
            Pov("45_Dinner_POV_D3", "25_Dinner_D3", 3, 0f);
            Pov("46_Dinner_POV_D4", "26_Dinner_D4", 4, 0.05f);
            Pov("47_Dinner_POV_D5", "27_Dinner_D5", 5, 0.1f);

            // not connected: the security camera, outline style. Atmospheric on its own; anomalies only from the day profile.
            for (int day = 1; day <= 5; day++)
            {
                int dd = day;
                Look((47 + day) + "_Dinner_Cam_D" + day, "Dinner - security camera, Night " + day + " (PlayPal outside)", "Dinner_SecurityCam_High", l =>
                {
                    l.noise = 0.03f; l.colorFidelity = 1f; l.chromaBleed = 0.06f; l.distortion = 0.22f; l.vignette = 0.3f; l.glow = 0.1f;
                    l.scanlines = 0f;                                   // the game's overlay already draws scanlines
                    var o = l.outline;
                    DayProfile.Defaults(o, dd);
                    o.style = RenderStyle.Outline; o.crt = 0f; o.shadows = true; o.motion = true; o.sway = dd <= 2 ? 1f : 2f;
                    o.eggs = EggView.Subtle;
                }, "Used by the production Dinner when PlayPal is not inside Bahb (GameState.PalInsideBahb). The HUD is DinnerScene's own.", force,
                   ("dad", 0, dd >= 4 ? "flat" : "listening"), ("mom", 0, dd >= 4 ? "flat" : "listening"), ("bahb", 0, dd >= 4 ? "tired" : "neutral"), ("biskit", 0, null));
            }
        }

        // ================================================================ board scenes

        static PreviewScene NewScene(string file, bool force, string label, Perspective persp, Vector2Int size, Color backdrop, string notes)
        {
            string path = SceneDefDir + "/" + file + ".asset";
            var s = AssetDatabase.LoadAssetAtPath<PreviewScene>(path);
            if (s != null && !force) return null;
            bool fresh = s == null;
            if (fresh) s = ScriptableObject.CreateInstance<PreviewScene>();
            s.label = label; s.perspective = persp; s.artSize = size; s.palette = Pal("env_physical"); s.backdrop = backdrop; s.notes = notes;
            s.layers.Clear(); s.cast.Clear(); s.labels.Clear(); s.hidden.Clear();
            if (fresh) AssetDatabase.CreateAsset(s, path); else EditorUtility.SetDirty(s);
            return s;
        }

        static PreviewScene.Cast C(string id, int x, int y, StyleOverride style = StyleOverride.Auto, bool reflection = false) =>
            new PreviewScene.Cast { character = Char(id), position = new Vector2Int(x, y), style = style, reflection = reflection };

        static PreviewScene.Caption Cap(string t, int x, int y, int w) => new PreviewScene.Caption { text = t, position = new Vector2Int(x, y), width = w };

        static readonly string[] Ids = { "bahb", "playpal", "mom", "dad", "biskit" };
        static readonly Color Dark = new Color32(0x0C, 0x08, 0x12, 255);

        static void MakeCompare(bool force)
        {
            var s = NewScene("Outline_Compare", force, "Outline: expressive beside outline", Perspective.Board, new Vector2Int(320, 180), Dark,
                "The same five characters twice. Top: expressive (faces, warmth). Bottom: outline-only (black silhouette, thin coloured edge, no face, a few interior lines). Same silhouettes, so they stay recognisable.");
            if (s == null) return;
            for (int i = 0; i < 5; i++)
            {
                s.cast.Add(C(Ids[i], i * 64, 14, StyleOverride.Expressive));
                s.cast.Add(C(Ids[i], i * 64, 100, StyleOverride.Outline));
            }
            s.labels.Add(Cap("EXPRESSIVE", 0, 3, 320));
            s.labels.Add(Cap("OUTLINE", 0, 89, 320));
            s.captions = false;
            EditorUtility.SetDirty(s);
        }

        static void MakeStudy(bool force)
        {
            var s = NewScene("Outline_Study", force, "Outline: the motifs", Perspective.Board, new Vector2Int(320, 180), Dark,
                "A floor line, a reflection, a wall shadow for each figure. Use the Anomaly page: imperfect copies, repetition, identity bleed, lag / held pose / lead, wrong shadows, Day 5 fragments.");
            if (s == null) return;
            s.layers.Add(new PreviewScene.Layer { name = "outline_board_floor", sprite = Env("outline_board_floor"), style = LayerStyle.OutlineOnly });
            // y = 12 -> feet at 76; the floor line is at y 78; the reflection hangs below it
            s.cast.Add(C("mom", 4, 12, reflection: true));
            s.cast.Add(C("dad", 68, 12, reflection: true));
            s.cast.Add(C("bahb", 132, 12, reflection: true));
            s.cast.Add(C("playpal", 196, 12, reflection: true));
            s.cast.Add(C("biskit", 260, 12, reflection: true));
            EditorUtility.SetDirty(s);
        }

        static void MakeHiddenCompare(System.Collections.Generic.Dictionary<string, HiddenDetail> e, bool force)
        {
            var s = NewScene("Hidden_Compare", force, "Hidden details: visible beside nearly invisible", Perspective.Board, new Vector2Int(320, 180), Dark,
                "Left: design view, every egg at full contrast so you can find it. Right: as shipped (a few percent, scaled by the day). Same room, same places. Top: the wall. Bottom: the table.");
            if (s == null) return;
            var origin = new[] { V(0, 0), V(160, 0), V(0, 90), V(160, 90) };
            var panels = new[] { "hidden_panel_a", "hidden_panel_a", "hidden_panel_b", "hidden_panel_b" };
            for (int i = 0; i < 4; i++)
                s.layers.Add(new PreviewScene.Layer { name = panels[i] + (i % 2 == 0 ? " (visible)" : " (shipped)"), sprite = Env(panels[i]), position = origin[i] });

            void Add(HiddenDetail d, Vector2Int cam, Vector2Int panel, Vector2Int at, bool visible, int day = 1)
            {
                var pos = cam - panel + at;
                s.hidden.Add(new HiddenPlacement
                {
                    detail = d, anchors = new[] { pos }, useViewOverride = true, viewOverride = visible ? EggView.Visible : EggView.Subtle,
                });
            }
            foreach (bool visible in new[] { true, false })
            {
                var oa = visible ? origin[0] : origin[1];
                var ob = visible ? origin[2] : origin[3];
                Add(e["portrait"], V(99, 23), PanelA, oa, visible);
                Add(e["smile"], V(190, 48), PanelA, oa, visible);
                Add(e["smile"], V(118, 4), PanelA, oa, visible);
                Add(e["glass"], V(136, 104), PanelB, ob, visible);
                Add(e["digits"], V(118, 153), PanelB, ob, visible);
                Add(e["napkin"], V(196, 132), PanelB, ob, visible);
            }
            s.labels.Add(Cap("DESIGN VIEW: FULL CONTRAST", 2, 2, 150));
            s.labels.Add(Cap("AS SHIPPED", 162, 2, 150));
            s.captions = false;
            EditorUtility.SetDirty(s);
        }

        // ================================================================ looks

        static void Look(string file, string label, string scene, System.Action<LookSettings> set, string notes, bool force, params (string id, int state, string expr)[] cast)
        {
            string path = LookDir + "/" + file + ".asset";
            var p = AssetDatabase.LoadAssetAtPath<VisualProfile>(path);
            bool fresh = p == null;
            if (!fresh && !force) return;
            if (fresh) p = ScriptableObject.CreateInstance<VisualProfile>();
            p.label = label;
            p.scene = Scene(scene);
            p.look = new LookSettings();
            set(p.look);
            p.notes = notes;
            p.cast = cast.Select(c => new VisualProfile.CastState { id = c.id, state = c.state, expression = c.expr }).ToList();
            if (fresh) AssetDatabase.CreateAsset(p, path); else EditorUtility.SetDirty(p);
        }

        /// <summary>The cheap security camera. In outline scenes the picture is mostly black, and (linear colour space) a lifted black or
        /// a little grain reads as loud grey - so those keep full fidelity and a whisper of noise.</summary>
        static void Surveillance(LookSettings l, float scan = 0.4f, bool dark = false)
        {
            l.surveillanceHud = true; l.camLabel = "CAM 2   DINING RM";
            l.noise = dark ? 0.03f : 0.3f; l.colorFidelity = dark ? 1f : 0.6f; l.chromaBleed = dark ? 0.06f : 0.25f;
            l.distortion = 0.3f; l.scanlines = scan; l.vignette = 0.3f;
        }

        static (string, int, string)[] Family => new[] { ("dad", 0, "listening"), ("mom", 0, "listening"), ("bahb", 0, "happy"), ("biskit", 0, "happy") };

        static void MakeLooks(bool force)
        {
            Look("30_OH_Expressive_vs_Outline", "Outline horror - expressive beside outline", "Outline_Compare",
                l => { l.scanlines = 0.1f; l.glow = 0.1f; l.outline.crt = 0.3f; },
                "A normal expressive character beside an outline-only version. Same silhouette, no face: mysterious and distant, not monstrous. Outline page: thickness, silhouette only, interior lines, one colour vs own colour, keep face.", force);

            Look("31_OH_Dinner_Normal", "Outline horror - the dinner, as it is (Day 1)", "Dinner_SecurityCam",
                l => { Surveillance(l); var o = l.outline; DayProfile.Defaults(o, 1); o.shadows = true; o.eggs = EggView.Subtle; },
                "The established camera view. Normal shadows (each person's own). The only irregularities are the hidden details, at their Day 1 strength: a few percent. Compare with 32.", force, Family);

            Look("32_OH_Dinner_Subtly_Wrong", "Outline horror - the dinner, subtly wrong (Day 3)", "Dinner_SecurityCam",
                l => { Surveillance(l); var o = l.outline; DayProfile.Defaults(o, 3); o.shadows = true; o.motion = true; o.eggs = EggView.Subtle; },
                "Same scene, expressive faces untouched. The parents' shadows are the same shape, they sway in step, a faint echo of each sits just behind them. Bahb has a trace of a lag. Nothing glitches.", force, Family);

            Look("33_OH_Outline_Dinner_D2", "Outline horror - outline dinner, Day 2", "Dinner_SecurityCam",
                l => { Surveillance(l, 0.3f, true); var o = l.outline; DayProfile.Defaults(o, 2); o.style = RenderStyle.Outline; o.shadows = true; o.motion = true; o.eggs = EggView.Subtle; },
                "The room as silhouettes: structure, no faces. Day 2 allows only slight repetition and tiny inconsistencies; outlines are a pixel off in places.", force, Family);

            Look("34_OH_Outline_Dinner_D4", "Outline horror - outline dinner, Day 4", "Dinner_SecurityCam",
                l => { Surveillance(l, 0.3f, true); var o = l.outline; DayProfile.Defaults(o, 4); o.style = RenderStyle.Outline; o.shadows = true; o.motion = true; o.eggs = EggView.Subtle; },
                "Identity and control: a purple outline moves before Bahb does and he follows; his own outline lags and holds a pose; PlayPal's purple creeps down from his hair; his silhouette becomes the monitor for a moment; Dad briefly has Bahb's outline. No screen glitch.", force, Family);

            Look("35_OH_Outline_Dinner_D5", "Outline horror - corrupted outlines, Day 5", "Dinner_SecurityCam",
                l => { Surveillance(l, 0.3f, true); l.noise = 0.04f; var o = l.outline; DayProfile.Defaults(o, 5); o.style = RenderStyle.Outline; o.shadows = true; o.motion = true; o.eggs = EggView.Subtle; },
                "Day 5, localized: each person's outline slips, loses a slice, leaves a displaced copy, bleeds someone else's colour; Bahb is the monitor for longer; the parents move as one. The room stays readable; the screen glitch is a thin accent (Day 5 only).", force, Family);

            Look("36_OH_Outline_Motifs", "Outline horror - the motifs, one by one", "Outline_Study",
                l => { l.scanlines = 0.2f; l.vignette = 0.3f; var o = l.outline; DayProfile.Defaults(o, 4); o.style = RenderStyle.Outline; o.shadows = true; o.motion = true; o.followDay = false; o.intensity = 0.6f; o.screenGlitch = false; },
                "A study board: floor line, reflections (an earlier pose when Loss of control is on), wall shadows. Each Anomaly toggle on its own; Scale by day is off so each is at the Intensity you set.", force,
                ("mom", 0, "listening"), ("dad", 0, "listening"), ("bahb", 0, "neutral"));

            const string high = "Refinement: the higher, wider camera (427x240 at 3x). ";
            Look("39_OH_High_Dinner_D1", "Outline horror - higher camera, Day 1", "Dinner_SecurityCam_High",
                l => { Surveillance(l); l.distortion = 0.22f; var o = l.outline; DayProfile.Defaults(o, 1); o.shadows = true; o.eggs = EggView.Subtle; },
                high + "Expressive, innocent: faces readable, each shadow its owner's, hidden details at their Day 1 strength.", force, Family);
            Look("40_OH_High_Dinner_D3", "Outline horror - higher camera, Day 3", "Dinner_SecurityCam_High",
                l => { Surveillance(l); l.distortion = 0.22f; var o = l.outline; DayProfile.Defaults(o, 3); o.shadows = true; o.motion = true; o.eggs = EggView.Subtle; },
                high + "Both parents cast Mom's shadow (long hair behind Dad). Faint echoes, the parents sway in step.", force, Family);
            Look("41_OH_High_Outline_D1", "Outline horror - higher camera, outline Day 1", "Dinner_SecurityCam_High",
                l => { Surveillance(l, 0.25f, true); l.distortion = 0.22f; var o = l.outline; DayProfile.Defaults(o, 1); o.style = RenderStyle.Outline; o.shadows = true; o.motion = true; o.eggs = EggView.Subtle; },
                high + "The clean outline baseline: intentional, illustrated, dark negative space.", force, Family);
            Look("42_OH_High_Outline_D4", "Outline horror - higher camera, outline Day 4", "Dinner_SecurityCam_High",
                l => { Surveillance(l, 0.25f, true); l.distortion = 0.22f; var o = l.outline; DayProfile.Defaults(o, 4); o.style = RenderStyle.Outline; o.shadows = true; o.motion = true; o.eggs = EggView.Subtle; },
                high + "Identity and control, in-world.", force, Family);
            Look("43_OH_High_Outline_D5", "Outline horror - higher camera, outline Day 5", "Dinner_SecurityCam_High",
                l => { Surveillance(l, 0.25f, true); l.distortion = 0.22f; l.noise = 0.04f; var o = l.outline; DayProfile.Defaults(o, 5); o.style = RenderStyle.Outline; o.shadows = true; o.motion = true; o.eggs = EggView.Subtle; },
                high + "Localized corruption on the people; the room stays readable.", force, Family);

            Look("37_OH_Hidden_Visible_vs_Shipped", "Hidden details - visible beside nearly invisible", "Hidden_Compare",
                l => { l.glow = 0.05f; var o = l.outline; o.day = 1; },
                "Left: design view. Right: as shipped (Day 1). The meaningful set: a fourth person in the family photo, smiles in the wallpaper (twice), the window reflection with a monitor for a head, a fourth glass, a napkin shaped like notes.txt, 78920819 on the hem.", force);

            Look("38_OH_Hidden_Locator", "Hidden details - where they are", "Dinner_SecurityCam",
                l => { Surveillance(l, 0.2f); var o = l.outline; o.eggs = EggView.Locator; o.day = 1; },
                "The camera dinner with every hidden detail boxed (design view only; never in the game). Cycle Day to see the drawing change and the vase move; zoom in (Space page) for the figure at the window; change the Seed to move the eggs to other anchors.", force, Family);
        }
    }
}
