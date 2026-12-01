using Robust.Shared;
using Robust.Shared.Configuration;

namespace Content.Shared.PizReb;

/// <summary>
/// Client-side CVars for the fullscreen atmosphere shader.
/// Presets: 0 = deep space, 1 = night shift, 2 = ash.
/// </summary>
[CVarDefs]
public sealed partial class PizRebCVars : CVars
{
    public static readonly CVarDef<bool> TintEnabled =
        CVarDef.Create("pizreb.tint", true, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<int> TintPreset =
        CVarDef.Create("pizreb.tint_preset", 0, CVar.CLIENTONLY | CVar.ARCHIVE);
}
