using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Applies OutlineSettings to what ArtDirector built: outline style for layers and characters, then ghosts
    /// (shadows, repeated silhouettes, identity overlays, lagging outlines, reflections, scattered Day-5 copies) and the
    /// hidden details. Everything is deterministic (ids and seeds, no Random) and drawn with the same PaletteMap shader.
    /// Ghosts are small Images; they are rebuilt whenever the look changes, so there is no per-frame cost besides the
    /// quantised pulse. Plain class owned by ArtDirector; it never touches production scenes or game state.
    /// </summary>
    public class OutlineRig
    {
        const int EnvInkRole = 14, CharInkRole = 0;
        static readonly Color SilhouetteBackdrop = new Color32(0x2B, 0x22, 0x36, 255);
        static readonly Color OutlineShadow = new Color(0.075f, 0.055f, 0.105f, 0.92f);

        readonly ArtDirector d;
        readonly List<GameObject> spawned = new List<GameObject>();
        bool applied;

        public OutlineRig(ArtDirector director) { d = director; }

        /// <summary>The content was rebuilt: everything spawned went with it.</summary>
        public void Forget() => spawned.Clear();

        void Clear()
        {
            foreach (var g in spawned)
                if (g != null)
                {
                    g.SetActive(false);      // Play Mode destroys at the end of the frame: do not draw the old copies until then
                    UI.Kill(g);
                }
            spawned.Clear();
        }

        // ================================================================ entry point

        /// <summary>Does this scene use any Outline Horror feature at all? Production scenes do not, so for them Apply() is a no-op.</summary>
        bool SceneUsesFeatures()
        {
            var s = d.scene;
            if (s == null) return false;
            if (s.hidden != null && s.hidden.Count > 0) return true;
            foreach (var l in s.layers) if (l.style != LayerStyle.Auto) return true;
            foreach (var c in s.cast) if (c.style != StyleOverride.Auto || c.reflection) return true;
            return false;
        }

        public void Apply()
        {
            var o = d.look.outline ?? new OutlineSettings();
            bool inert = o.IsInert && !SceneUsesFeatures();
            if (inert && !applied) return;          // nothing opted in: leave the scene exactly as ArtDirector drew it
            applied = !inert;
            Clear();
            bool outline = o.IsOutline;
            bool envOut = outline && (o.scope == InfluenceScope.Everything || o.scope == InfluenceScope.EnvironmentOnly);
            float reduce = d.look.reduceEffects ? 0.5f : 1f;

            // ---- environment layers
            int li = 0;
            foreach (var (img, layer, geo) in d.env)
            {
                li++;
                if (img == null) continue;
                bool visible = layer.style == LayerStyle.Auto || (layer.style == LayerStyle.OutlineOnly) == envOut;
                img.Graphic.enabled = visible;
                img.SetOutline(envOut && visible ? EnvParams(layer, li, o, reduce) : OutlineParams.Off);
            }
            if (d.artCamera != null)
                d.artCamera.backgroundColor = envOut ? (o.silhouetteOnly ? SilhouetteBackdrop : OutlineSettings.Backdrop) : d.scene.backdrop;

            // ---- characters
            var owners = new Dictionary<string, (PixelCharacter pc, PreviewScene.Cast cast, CharacterMotion motion)>();
            foreach (var (pc, c) in d.chars)
            {
                if (pc == null || pc.design == null) continue;
                string id = pc.design.id;
                bool co = CharOutline(o, c, id);
                pc.SetOutline(co ? CharParams(id, o, reduce) : OutlineParams.Off, co ? o.faceKeep : 0f);
                var m = pc.GetComponent<CharacterMotion>();
                if (m == null && (o.motion || NeedsFollow(o)))
                {
                    m = pc.gameObject.AddComponent<CharacterMotion>();
                    m.Capture();
                }
                if (m != null) { ConfigureMotion(m, id, o); m.Apply(); }
                if (!owners.ContainsKey(id)) owners[id] = (pc, c, m);
            }

            BuildGhosts(o, outline, owners, reduce);
            BuildHidden(o, envOut);
        }

        // ================================================================ parameters

        static bool CharOutline(OutlineSettings o, PreviewScene.Cast c, string id)
        {
            if (c.style == StyleOverride.Outline) return true;
            if (c.style == StyleOverride.Expressive) return false;
            if (!o.IsOutline) return false;
            switch (o.scope)
            {
                case InfluenceScope.EnvironmentOnly: return false;
                case InfluenceScope.BahbOnly: return id == "bahb";
                case InfluenceScope.ParentsOnly: return id == "mom" || id == "dad";
            }
            return true;
        }

        static float SeedFor(string key)
        {
            unchecked { uint h = 2166136261u; foreach (char ch in key) { h ^= ch; h *= 16777619u; } return (h % 628u) / 100f; }
        }

        OutlineParams EnvParams(PreviewScene.Layer layer, int index, OutlineSettings o, float reduce)
        {
            var edge = o.EnvColor * (layer.front ? 0.85f : 0.65f);   // the room recedes; people lead
            edge.a = 1f;
            return new OutlineParams
            {
                mode = 1, edge = edge, edge2 = edge, fill = OutlineSettings.FillColor, thickness = o.thickness,
                keepRole = EnvInkRole, inner = 1f, solidMask = 0xFFFF,
                warp = o.Strength(Anomaly.Reconstruction) * 0.6f, warpSeed = index * 2.3f,
                frag = 0f, cover = 1f,                                   // corruption stays on the people; the room stays readable
            };
        }

        OutlineParams CharParams(string id, OutlineSettings o, float reduce)
        {
            float ident = o.Strength(Anomaly.Identity);
            var edge = o.ColorFor(id);
            var edge2 = edge;
            float migrate = 0f;
            if (o.perCharacterColors)
            {
                if (id == "bahb") { edge2 = OutlineSettings.PlayPalColor; migrate = ident * 0.55f; }
                else if (id == "mom") { edge2 = OutlineSettings.BahbColor; migrate = ident * 0.3f; }
                else if (id == "dad" && ident >= 0.9f) { edge2 = OutlineSettings.PlayPalColor; migrate = 0.22f; }
            }
            float frag = o.Strength(Anomaly.Fragmentation) * reduce;
            return new OutlineParams
            {
                mode = 1, edge = edge, edge2 = edge2, fill = OutlineSettings.FillColor, migrate = migrate, thickness = o.thickness,
                silhouetteOnly = o.silhouetteOnly, keepRole = CharInkRole, inner = o.innerDetail, solidMask = 0xFFFF,
                warp = o.Strength(Anomaly.Reconstruction), warpSeed = SeedFor(id),
                frag = frag * 0.7f, erase = frag, cover = 1f,
            };
        }

        /// <summary>Day 5 colour bleeding is per character: whose influence is leaking into whom.</summary>
        static Color BleedColor(string id) =>
            id == "bahb" || id == "dad" ? OutlineSettings.PlayPalColor : OutlineSettings.BahbColor;

        static bool NeedsFollow(OutlineSettings o) => o.Strength(Anomaly.Control) > 0f || o.shadows;

        void ConfigureMotion(CharacterMotion m, string id, OutlineSettings o)
        {
            float sync = o.Strength(Anomaly.Repetition), ctl = o.Strength(Anomaly.Control);
            bool parent = id == "mom" || id == "dad";
            m.active = o.motion;
            m.amplitude = (id == "biskit" ? Mathf.Min(1f, o.sway) : o.sway) * (d.look.reduceEffects ? 0.5f : 1f);
            float seed = SeedFor(id);
            m.period = 3.7f + (seed % 1.6f);
            m.phase = (seed * 0.37f) % 1f;
            if (parent && sync >= 0.2f) { m.period = 4.6f; m.phase = 0f; }          // suspiciously synchronised
            m.mechanical = (id == "bahb" && ctl >= 0.6f) || (parent && ctl >= 0.7f);  // unnaturally precise
        }

        // ================================================================ ghosts

        OutlineParams Ghostly(bool outline, Color edge, float cover, float warp, float frag = 0f, bool overlay = false)
        {
            if (outline)
                return new OutlineParams
                {
                    mode = 1, edge = edge, edge2 = edge, fill = overlay ? new Color(0f, 0f, 0f, 0f) : OutlineSettings.FillColor, thickness = d.look.outline.thickness,
                    keepRole = CharInkRole, inner = 0f, solidMask = 0xFFFF, warp = warp, warpSeed = 1.7f, frag = frag, cover = cover,
                };
            return new OutlineParams   // expressive scene: a faint dark echo
            {
                mode = 1, silhouetteOnly = true, fill = new Color(0f, 0f, 0f, 0.3f), thickness = 1, keepRole = -1,
                solidMask = 0xFFFF, warp = warp, warpSeed = 1.7f, frag = frag, cover = cover,
            };
        }

        GhostLayer Ghost(string name, CharacterDesign src, PreviewScene.Cast at, CharacterMotion owner, OutlineParams p, Vector2 offset, int sibling,
                         float lag = 0f, float hold = 0f, bool flipY = false)
        {
            if (src == null || src.body == null) return null;
            var img = UI.Img(d.content, src.body, null, name, false);
            img.RT().Place(at.position.x, at.position.y, src.size.x, src.size.y);
            var pal = img.gameObject.AddComponent<PaletteImage>();
            pal.shader = d.paletteShader;
            var tex = (src.palette != null ? src.palette : d.scene.palette).Texture;
            pal.Set(tex, tex, 0f, tex, 0f);
            pal.SetOutline(p);
            var g = img.gameObject.AddComponent<GhostLayer>();
            g.follow = owner;
            g.offset = offset; g.lag = lag; g.hold = hold; g.flipY = flipY;
            g.Setup(pal, ((RectTransform)img.transform).anchoredPosition);
            img.transform.SetSiblingIndex(Mathf.Clamp(sibling, 0, d.content.childCount - 1));
            ArtDirector.Hide(img.gameObject);
            spawned.Add(img.gameObject);
            return g;
        }

        void BuildGhosts(OutlineSettings o, bool outline, Dictionary<string, (PixelCharacter pc, PreviewScene.Cast cast, CharacterMotion motion)> who, float reduce)
        {
            float rep = o.Strength(Anomaly.Repetition), ident = o.Strength(Anomaly.Identity), ctl = o.Strength(Anomaly.Control);
            float shadow = o.Strength(Anomaly.Shadows), frag = o.Strength(Anomaly.Fragmentation);

            int first = int.MaxValue;
            foreach (var kv in who) first = Mathf.Min(first, kv.Value.pc.transform.GetSiblingIndex());
            if (first == int.MaxValue) return;

            float centre = d.scene.artSize.x * 0.5f;
            who.TryGetValue("mom", out var mom);
            who.TryGetValue("bahb", out var bahb);
            who.TryGetValue("dad", out var dad);
            who.TryGetValue("playpal", out var pp);

            foreach (var kv in who)
            {
                string id = kv.Key;
                var (pc, cast, motion) = kv.Value;
                bool co = CharOutline(o, cast, id);
                var edge = o.ColorFor(id);
                bool parent = id == "mom" || id == "dad";
                int at = pc.transform.GetSiblingIndex();

                // -- shadows on the wall behind: normal, or not quite their owner's
                if (o.shadows && id != "playpal" && id != "biskit")
                {
                    var src = pc.design;
                    if (parent && shadow >= 0.4f && mom.pc != null) src = mom.pc.design;      // both parents cast the same shadow
                    float cx = cast.position.x + pc.design.size.x * 0.5f;
                    // the lamp hangs over the middle of the table: shadows fall outward, far enough to show their shape
                    float dx = Mathf.Round((cx - centre) * 0.18f);
                    if (Mathf.Abs(cx - centre) < 12f) dx = 9f;
                    bool dark = outline || co;
                    var p = new OutlineParams
                    {
                        mode = 1, silhouetteOnly = !dark, edge = edge * (0.12f + 0.25f * shadow), edge2 = edge * (0.12f + 0.25f * shadow),   // a normal shadow barely has an edge
                        fill = dark ? OutlineShadow : new Color(0f, 0f, 0f, 0.5f), thickness = 1, keepRole = -1,
                        solidMask = 0xFFFF, warp = shadow * 0.9f, warpSeed = SeedFor(id + "s"), cover = 1f,
                    };
                    Ghost(id + " shadow", src, cast, motion, p, new Vector2(dx, -4f), first);
                    first++;
                    at = pc.transform.GetSiblingIndex();
                }

                // -- repetition: near-identical silhouettes
                if (parent && rep >= 0.4f)
                {
                    Ghost(id + " echo", pc.design, cast, motion, Ghostly(co, edge * 0.8f, 0.5f, 0f), new Vector2(5f, 0f), at);
                    at = pc.transform.GetSiblingIndex();
                    if (rep >= 0.8f)
                    {
                        Ghost(id + " echo 2", pc.design, cast, motion, Ghostly(co, edge * 0.6f, 0.35f, 0f), new Vector2(10f, 0f), at);
                        at = pc.transform.GetSiblingIndex();
                    }
                }

                // -- control: outlines that lag, hold a pose, or move before the character does
                if (id == "bahb" && ctl > 0.01f)
                {
                    Ghost("bahb lag", pc.design, cast, motion, Ghostly(co, edge, 0.6f, 0f), Vector2.zero, at, lag: 0.3f + 0.5f * ctl);
                    at = pc.transform.GetSiblingIndex();
                    if (ctl >= 0.5f) { Ghost("bahb held pose", pc.design, cast, motion, Ghostly(co, edge * 0.7f, 0.5f, 0f), Vector2.zero, at, hold: 1.6f); at = pc.transform.GetSiblingIndex(); }
                    // PlayPal moves first and Bahb follows: the outline ahead of him is purple
                    if (ctl >= 0.75f) { Ghost("bahb ahead (playpal)", pc.design, cast, motion, Ghostly(true, OutlineSettings.PlayPalColor, 0.6f, 0f, overlay: true), Vector2.zero, pc.transform.GetSiblingIndex() + 1, lag: -0.5f); at = pc.transform.GetSiblingIndex(); }
                }
                else if (parent && ctl >= 0.95f)
                    Ghost(id + " lag", pc.design, cast, motion, Ghostly(co, edge * 0.7f, 0.5f, 0f), Vector2.zero, at, lag: 0.4f);

                // -- reflection (a floor-line mirror): the same pose, or an earlier one
                if (cast.reflection)
                {
                    float h = pc.design.size.y;
                    var rp = Ghostly(true, edge * 0.55f, 0.75f, 0f);
                    Ghost(id + " reflection", pc.design, cast, motion, rp, new Vector2(0f, -(h + 4f)), at, lag: 2.4f * ctl, flipY: true);
                }

                // -- identity: Bahb's silhouette momentarily PlayPal's; Dad's momentarily Bahb's
                if (ident >= 0.5f && id == "bahb" && pp.pc != null)
                {
                    var g = Ghost("bahb as playpal", pp.pc.design, cast, motion, Ghostly(true, OutlineSettings.PlayPalColor, 0.5f, 0f, overlay: true), new Vector2(0f, 3f), pc.transform.GetSiblingIndex() + 1);
                    if (g != null) { g.pulsePeriod = 9f; g.pulseOn = 3.2f; g.coverMax = Mathf.Lerp(0.5f, 0.75f, (ident - 0.5f) * 2f); }
                }
                if (ident >= 0.7f && id == "dad" && bahb.pc != null)
                {
                    var g = Ghost("dad as bahb", bahb.pc.design, cast, motion, Ghostly(true, OutlineSettings.BahbColor, 0.5f, 0f, overlay: true), new Vector2(0f, -4f), pc.transform.GetSiblingIndex() + 1);
                    if (g != null) { g.pulsePeriod = 9f; g.pulseOn = 2.4f; g.pulseOffset = 4.5f; g.coverMax = 0.5f; }
                }

                // -- Day 5: localized corruption, per character (the room and the screen stay readable)
                if (frag > 0.05f && id != "playpal")
                {
                    // a displaced duplicate of their own outline that jumps between held positions
                    float s = SeedFor(id + "d");
                    var off = new Vector2(Mathf.Round(Mathf.Cos(s * 3.1f) * (4f + 4f * frag)), Mathf.Round(Mathf.Sin(s * 2.3f) * (2f + 2f * frag)));
                    Ghost(id + " displaced", pc.design, cast, motion, Ghostly(true, edge * 0.85f, 1f, 0f, 0f, true), off, pc.transform.GetSiblingIndex() + 1, hold: 0.8f);
                    // colour bleeding: someone else's colour seeping out of one side
                    var bleed = Ghostly(true, BleedColor(id), 0.5f, 0f, 0f, true);
                    Ghost(id + " bleed", pc.design, cast, motion, bleed, new Vector2(s > 3.1f ? 2f : -2f, 0f), pc.transform.GetSiblingIndex() + 1);
                }
            }
        }

        // ================================================================ hidden details

        void BuildHidden(OutlineSettings o, bool envOut)
        {
            var list = d.scene.hidden;
            if (list == null || list.Count == 0) return;
            int firstCast = int.MaxValue;
            foreach (var (pc, _) in d.chars) if (pc != null) firstCast = Mathf.Min(firstCast, pc.transform.GetSiblingIndex());
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                var hd = p.detail;
                if (hd == null || !hd.enabled || !p.enabled) continue;   // per-egg and per-placement switches
                var view = p.useViewOverride ? p.viewOverride : o.eggs;
                if (view == EggView.Off || !hd.ActiveOn(o.day)) continue;
                if (hd.condition == EggCondition.ZoomedIn && d.look.framingZoom < 2) continue;
                if (hd.condition == EggCondition.OutlineOnly && !envOut) continue;
                if (hd.condition == EggCondition.ExpressiveOnly && envOut) continue;
                var sprite = hd.SpriteForDay(o.day);
                if (sprite == null) continue;

                Color tint;
                if (hd.ordinary) tint = new Color(0.78f, 0.62f, 0.5f, 0.95f);
                else if (view == EggView.Visible || view == EggView.Locator)
                    tint = hd.lighten ? new Color(1f, 0.95f, 0.85f, 0.92f) : new Color(0f, 0f, 0f, 0.92f);
                else
                {
                    float v = p.strength >= 0f ? p.strength : (o.eggVisibility >= 0f ? o.eggVisibility : DayProfile.EggScale(o.day));
                    if (o.secondPlaythrough) v += 0.2f;
                    if (envOut) v *= 0.07f;         // a lightening tint reads far louder on near-black (linear colour space) than on a lit wall
                    tint = hd.lighten ? new Color(1f, 1f, 1f, hd.contrast * Mathf.Clamp01(v)) : new Color(0f, 0f, 0f, hd.contrast * Mathf.Clamp01(v));
                }

                var pos = p.Position(o.eggSeed, o.day);
                var img = UI.Img(d.content, sprite, tint, "egg " + hd.id, false);
                img.RT().Place(pos.x, pos.y, sprite.rect.width, sprite.rect.height);
                if (!p.front && firstCast != int.MaxValue) img.transform.SetSiblingIndex(Mathf.Min(firstCast, d.content.childCount - 1));
                ArtDirector.Hide(img.gameObject);
                spawned.Add(img.gameObject);

                if (view == EggView.Locator)
                {
                    float w = sprite.rect.width + 4, h = sprite.rect.height + 4, x = pos.x - 2, y = pos.y - 2;
                    var col = OutlineSettings.PlayPalColor;
                    foreach (var r in new[] { new Rect(x, y, w, 1), new Rect(x, y + h - 1, w, 1), new Rect(x, y, 1, h), new Rect(x + w - 1, y, 1, h) })
                    {
                        var line = UI.Panel(d.content, col, "locator");
                        line.RT().Place(r.x, r.y, r.width, r.height);
                        line.raycastTarget = false;
                        ArtDirector.Hide(line.gameObject);
                        spawned.Add(line.gameObject);
                    }
                }
            }
        }
    }
}
