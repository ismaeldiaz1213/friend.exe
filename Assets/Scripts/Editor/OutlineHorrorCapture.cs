using System;
using UnityEngine;

namespace FriendExe.EditorTools
{
    /// <summary>
    /// Review helper for the Outline Horror section: loads a preset in the open playground scene (Edit Mode or Play Mode),
    /// optionally tweaks its look, and writes a 1280x720 PNG (Temp/Captures/outline_horror/ by default).
    /// Used to produce the side-by-side comparison boards; changes nothing that is saved.
    /// </summary>
    public static class OutlineHorrorCapture
    {
        public static string Shot(string presetPrefix, string name, Action<LookSettings> tweak = null, float? atTime = null)
        {
            CharacterMotion.PreviewTime = atTime;
            var d = UnityEngine.Object.FindFirstObjectByType<ArtDirector>();
            if (d == null) return "no ArtDirector in the open scene";
            int i = d.presets.FindIndex(p => p != null && p.name.StartsWith(presetPrefix));
            if (i < 0) return "no preset " + presetPrefix;
            d.LoadPreset(i);
            tweak?.Invoke(d.look);
            d.MarkDirty();
            d.Refresh();
            Canvas.ForceUpdateCanvases();
            string path = "Temp/Captures/outline_horror/" + name + ".png";
            StageCapture.Capture(path);
            CharacterMotion.PreviewTime = null;
            return path;
        }

        public static void Panels(bool on)
        {
            var s = UnityEngine.Object.FindFirstObjectByType<ArtPlaygroundScene>();
            if (s != null) s.SetPanels(on);
        }
    }
}
