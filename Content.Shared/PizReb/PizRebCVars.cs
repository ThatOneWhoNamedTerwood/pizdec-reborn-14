using Robust.Shared;
using Robust.Shared.Configuration;

namespace Content.Shared.PizReb;

/// <summary>
/// Client-side CVars for the fullscreen tint shader.
/// Tune live with the console: pizreb.tint_strength 0.7, etc.
/// </summary>
[CVarDefs]
public sealed partial class PizRebCVars : CVars
{
    public static readonly CVarDef<bool> TintEnabled =
        CVarDef.Create("pizreb.tint", true, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<string> TintColor =
        CVarDef.Create("pizreb.tint_color", "#B23A3A", CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<float> TintStrength =
        CVarDef.Create("pizreb.tint_strength", 0.55f, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<float> TintDarkness =
        CVarDef.Create("pizreb.tint_darkness", 0.35f, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<float> TintSaturation =
        CVarDef.Create("pizreb.tint_saturation", 0.6f, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<float> TintVignette =
        CVarDef.Create("pizreb.tint_vignette", 0.4f, CVar.CLIENTONLY | CVar.ARCHIVE);
}
