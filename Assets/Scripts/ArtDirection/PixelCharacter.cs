using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// A layered pixel character inside an art canvas (1 canvas unit = 1 art pixel).
    /// Body + face layers are separate PaletteImages, so expression, abstraction, symmetry, borrowed
    /// PlayPal features, blinking and colour contamination are all independent of each other.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public class PixelCharacter : MonoBehaviour
    {
        public CharacterDesign design;
        public FaceParams face;
        public Shader shader;

        // shared beat for BlinkMode.Metronome - everyone on it blinks at the same instant
        const float MetronomePeriod = 3.2f, BlinkLength = 0.13f;

        readonly List<PaletteImage> layers = new List<PaletteImage>();
        PaletteImage body;
        Texture palA, palB, palC;
        float transition, contamination;
        bool closed;
        float nextBlink = -1f, blinkEnd;
        List<string> current = new List<string>();
        OutlineParams outlineP = OutlineParams.Off;
        float faceKeep;

        public string Id => design != null ? design.id : "";

        public void Build(CharacterDesign d, Shader s)
        {
            design = d;
            shader = s;
            var rt = (RectTransform)transform;
            rt.sizeDelta = new Vector2(d.size.x, d.size.y);
            UI.Clear(transform);
            layers.Clear();
            body = MakeLayer("Body");
            body.GetComponent<Image>().sprite = d.body;
            for (int i = 0; i < 6; i++) layers.Add(MakeLayer("Face " + i));
        }

        PaletteImage MakeLayer(string n)
        {
            var img = UI.Img(transform, null, null, n, false);
            img.RT().Fill();
            var p = img.gameObject.AddComponent<PaletteImage>();
            p.shader = shader;
            return p;
        }

        /// <summary>Colour channel: palettes come from the director; contamination = max(face, scene influence).</summary>
        public void SetColour(Texture a, Texture b, float transitionAmount, Texture c, float contaminationAmount)
        {
            palA = a; palB = b; palC = c; transition = transitionAmount; contamination = contaminationAmount;
            Apply();
        }

        /// <summary>
        /// Outline style: a dark silhouette with a thin coloured edge. Faces vanish unless `keep` allows them
        /// (0.34 = eyes as edge-coloured marks, 0.67 = mouth too). Pass OutlineParams.Off to return to the expressive character.
        /// </summary>
        public void SetOutline(OutlineParams p, float keep)
        {
            outlineP = p;
            faceKeep = keep;
            Apply();
        }

        public bool IsOutline => outlineP.mode > 0;

        public void SetFace(FaceParams f)
        {
            face = f;
            nextBlink = -1f;
            Apply();
        }

        /// <summary>Re-find the layers after a scene load (a baked character keeps its children, not these lists).</summary>
        void Bind()
        {
            layers.Clear();
            var b = transform.Find("Body");
            body = b != null ? b.GetComponent<PaletteImage>() : null;
            for (int i = 0; i < 6; i++)
            {
                var f = transform.Find("Face " + i);
                var p = f != null ? f.GetComponent<PaletteImage>() : null;
                if (p != null) layers.Add(p);
            }
        }

        void Apply()
        {
            if (design != null && body == null) Bind();
            if (design == null || body == null) return;
            current = design.Resolve(face, closed);
            body.Set(palA, palB, transition, palC, contamination);
            body.SetOutline(outlineP);
            for (int i = 0; i < layers.Count; i++)
            {
                var img = (Image)layers[i].Graphic;
                bool on = i < current.Count;
                if (on && outlineP.mode > 0)
                {
                    string n = current[i];
                    on = (n.StartsWith("eyes_") && faceKeep >= 0.34f) || (n.StartsWith("mouth_") && faceKeep >= 0.67f);
                }
                img.enabled = on;
                if (!on) continue;
                img.sprite = design.Get(current[i]);
                var fp = outlineP;
                if (fp.mode > 0) fp.mode = 2;
                layers[i].SetOutline(fp);
                bool mirror = face.symmetry && !current[i].StartsWith("extra_");
                layers[i].Set(palA, palB, transition, palC, contamination, 1f, mirror);
            }
        }

        void Update()
        {
            if (!Application.isPlaying || design == null) return;
            float t = Time.time;
            bool want = false;
            switch (face.blink)
            {
                case BlinkMode.Natural:
                    if (nextBlink < 0) nextBlink = t + Random.Range(1.5f, 5f);
                    if (t >= nextBlink)
                    {
                        blinkEnd = t + BlinkLength;
                        nextBlink = t + Random.Range(2.2f, 6.5f);
                        if (Random.value < 0.15f) nextBlink = t + 0.35f;   // the occasional double blink
                    }
                    want = t < blinkEnd;
                    break;
                case BlinkMode.Metronome:
                    want = Mathf.Repeat(t, MetronomePeriod) < BlinkLength;
                    break;
            }
            if (want != closed)
            {
                closed = want;
                Apply();
            }
        }
    }
}
