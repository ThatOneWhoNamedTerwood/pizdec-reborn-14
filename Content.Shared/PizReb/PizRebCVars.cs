using Robust.Shared;
using Robust.Shared.Configuration;

namespace Content.Shared.PizReb;

/// <summary>
/// Client-side CVars for the fullscreen "ash" atmosphere shader.
/// Tune live from the console (~): pizreb.ash_exposure 1.05, etc.
/// </summary>
[CVarDefs]
public sealed partial class PizRebCVars : CVars
{
    public static readonly CVarDef<bool> TintEnabled =
        CVarDef.Create("pizreb.tint", true, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<float> AshExposure =
        CVarDef.Create("pizreb.ash_exposure", 0.97f, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<float> AshContrast =
        CVarDef.Create("pizreb.ash_contrast", 1.06f, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<float> AshSaturation =
        CVarDef.Create("pizreb.ash_saturation", 0.52f, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<float> AshLift =
        CVarDef.Create("pizreb.ash_lift", 0.04f, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<float> AshVignette =
        CVarDef.Create("pizreb.ash_vignette", 0.38f, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<float> AshBloom =
        CVarDef.Create("pizreb.ash_bloom", 0.32f, CVar.CLIENTONLY | CVar.ARCHIVE);
}
