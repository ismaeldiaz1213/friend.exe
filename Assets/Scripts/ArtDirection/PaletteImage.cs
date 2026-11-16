using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Renders a role-indexed sprite through FriendExe/PaletteMap with its own palettes, so any object can be
    /// recoloured, transitioned or contaminated independently (selective object-level recolouring).
    /// Uses IMaterialModifier: the per-object material is never serialized into the scene.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Graphic))]
    public class PaletteImage : MonoBehaviour, IMaterialModifier
    {
        static readonly int PalA = Shader.PropertyToID("_PalA"), PalB = Shader.PropertyToID("_PalB"), PalC = Shader.PropertyToID("_PalC");
        static readonly int Transition = Shader.PropertyToID("_Transition"), Contam = Shader.PropertyToID("_Contamination");
        static readonly int Reveal = Shader.PropertyToID("_Reveal"), Mirror = Shader.PropertyToID("_MirrorHalf");

        public Shader shader;

        [System.NonSerialized] public Texture paletteA, paletteB, paletteC;
        [System.NonSerialized] public float transition, contamination, reveal = 1f;
        [System.NonSerialized] public bool mirrorHalf;

        Material mat;
        Graphic graphic;

        public Graphic Graphic => graphic != null ? graphic : (graphic = GetComponent<Graphic>());

        public void Set(Texture a, Texture b, float transitionAmount, Texture c, float contaminationAmount, float revealAmount = 1f, bool mirror = false)
        {
            paletteA = a; paletteB = b != null ? b : a; paletteC = c != null ? c : a;
            transition = transitionAmount; contamination = contaminationAmount; reveal = revealAmount; mirrorHalf = mirror;
            Graphic.SetMaterialDirty();
        }

        public Material GetModifiedMaterial(Material baseMaterial)
        {
            if (shader == null) shader = Shader.Find("FriendExe/PaletteMap");
            if (shader == null || paletteA == null) return baseMaterial;
            if (mat == null) mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, name = "PaletteMap (" + name + ")" };
            mat.SetTexture(PalA, paletteA);
            mat.SetTexture(PalB, paletteB);
            mat.SetTexture(PalC, paletteC);
            mat.SetFloat(Transition, transition);
            mat.SetFloat(Contam, contamination);
            mat.SetFloat(Reveal, reveal);
            mat.SetFloat(Mirror, mirrorHalf ? 1f : 0f);
            return mat;
        }

        void OnEnable() => Graphic.SetMaterialDirty();

        void OnDisable() => Graphic.SetMaterialDirty();

        void OnDestroy()
        {
            if (mat != null) UI.Kill(mat);
        }
    }
}
