namespace FriendExe
{
    /// <summary>
    /// The old production sprite names (Resources/Art: bahb_grin, playpal_d4, mom_d4, dog_hurt ...) -> a rig
    /// exploration state + expression, so scene code keeps speaking in the names it always used.
    /// Unknown names fall through as expression names (state 0).
    /// </summary>
    public static class ProductionFaces
    {
        public static void Map(string id, string name, out int state, out string expression)
        {
            state = 0;
            expression = null;
            if (string.IsNullOrEmpty(name)) return;
            if (name.StartsWith(id + "_")) name = name.Substring(id.Length + 1);
            switch (id)
            {
                case "bahb":
                    switch (name)
                    {
                        case "grin": expression = "too_wide"; return;
                        case "happy": case "neutral": case "unsure": case "sad": case "scared":
                        case "cry": case "tired": case "still": expression = name; return;
                    }
                    expression = "neutral";
                    return;
                case "playpal":
                    // playpal -> smile; Day 3's is a little too wide; Day 4+ tiles; "wait" is the idle screen
                    expression = name == "playpal" || name == "smile" ? "smile" : name == "d3" ? "smile_wide" : name == "d4" ? "smile_tiled" : name;
                    return;
                case "mom":
                case "dad":
                    // Days 1-3 warm attention; Day 4+ (old *_d4: tired, flat) the same flat face on both
                    if (name == id || name == "") { expression = "listening"; return; }
                    if (name == "d4") { expression = "flat"; return; }   // (exploration states stay a designer decision)
                    expression = name;
                    return;
                case "biskit":
                    switch (name)
                    {
                        case "idle": expression = "happy"; return;
                        case "wag": case "pet": expression = "joy"; return;
                        case "flinch": expression = "flinch"; return;
                        case "hurt": expression = "hurt_happy"; return;
                        case "hurt_flinch": expression = "flinch"; return;
                        case "sad": expression = "sad"; return;
                        case "dead": expression = "still"; return;
                    }
                    expression = name;
                    return;
            }
            expression = name;
        }
    }
}
