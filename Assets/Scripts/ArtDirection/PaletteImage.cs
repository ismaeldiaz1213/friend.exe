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

        static readonly int OutlineId = Shader.PropertyToID("_Outline"), OutlineColor = Shader.PropertyToID("_OutlineColor"),
            OutlineColor2 = Shader.PropertyToID("_OutlineColor2"), FillColor = Shader.PropertyToID("_FillColor"),
            MigrateId = Shader.PropertyToID("_Migrate"), ThickId = Shader.PropertyToID("_Thick"), SilhouetteId = Shader.PropertyToID("_Silhouette"),
            KeepRoleId = Shader.PropertyToID("_KeepRole"), InnerId = Shader.PropertyToID("_Inner"), SolidMaskId = Shader.PropertyToID("_SolidMask"),
            WarpId = Shader.PropertyToID("_Warp"), WarpSeedId = Shader.PropertyToID("_WarpSeed"), FragId = Shader.PropertyToID("_Frag"),
            CoverId = Shader.PropertyToID("_Cover"), EraseId = Shader.PropertyToID("_Erase");

        public Shader shader;

        [System.NonSerialized] public Texture paletteA, paletteB, paletteC;
        [System.NonSerialized] public float transition, contamination, reveal = 1f;
        [System.NonSerialized] public bool mirrorHalf;
        [System.NonSerialized] public OutlineParams outline = OutlineParams.Off;

        Material mat;
        Graphic graphic;

        public Graphic Graphic => graphic != null ? graphic : (graphic = GetComponent<Graphic>());

        public void Set(Texture a, Texture b, float transitionAmount, Texture c, float contaminationAmount, float revealAmount = 1f, bool mirror = false)
        {
            paletteA = a; paletteB = b != null ? b : a; paletteC = c != null ? c : a;
            transition = transitionAmount; contamination = contaminationAmount; reveal = revealAmount; mirrorHalf = mirror;
            Graphic.SetMaterialDirty();
        }

        /// <summary>Outline style (or back to palette-mapped with OutlineParams.Off). Independent of the palette channels.</summary>
        public void SetOutline(OutlineParams p)
        {
            outline = p;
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
            var o = outline;
            mat.SetFloat(OutlineId, o.mode);
            if (o.mode > 0)
            {
                mat.SetColor(OutlineColor, o.edge);
                mat.SetColor(OutlineColor2, o.edge2);
                mat.SetColor(FillColor, o.fill);
                mat.SetFloat(MigrateId, o.migrate);
                mat.SetFloat(ThickId, o.thickness);
                mat.SetFloat(SilhouetteId, o.silhouetteOnly ? 1f : 0f);
                mat.SetFloat(KeepRoleId, o.keepRole);
                mat.SetFloat(InnerId, o.inner);
                mat.SetFloat(SolidMaskId, o.solidMask);
                mat.SetFloat(WarpId, o.warp);
                mat.SetFloat(WarpSeedId, o.warpSeed);
                mat.SetFloat(FragId, o.frag);
                mat.SetFloat(CoverId, o.cover);
                mat.SetFloat(EraseId, o.erase);
            }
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
