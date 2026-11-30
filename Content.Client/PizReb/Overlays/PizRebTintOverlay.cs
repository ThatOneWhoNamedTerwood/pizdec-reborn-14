using System.Numerics;
using Content.Shared.PizReb;
using Robust.Client.Graphics;
using Robust.Shared.Configuration;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;

namespace Content.Client.PizReb.Overlays;

/// <summary>
/// Fullscreen post-process tint + darkening + vignette.
/// Tune live via CVars: pizreb.tint_color, pizreb.tint_strength, pizreb.tint_darkness,
/// pizreb.tint_saturation, pizreb.tint_vignette, pizreb.tint.
/// </summary>
public sealed partial class PizRebTintOverlay : Overlay
{
    private static readonly ProtoId<ShaderPrototype> Shader = "PizRebTint";
    private static readonly Color FallbackColor = Color.FromHex("#B23A3A");

    [Dependency] private IPrototypeManager _prototypeManager = default!;
    [Dependency] private IConfigurationManager _cfg = default!;

    public override OverlaySpace Space => OverlaySpace.WorldSpace;
    public override bool RequestScreenTexture => true;

    private readonly ShaderInstance _shader;

    public PizRebTintOverlay()
    {
        IoCManager.InjectDependencies(this);
        _shader = _prototypeManager.Index(Shader).InstanceUnique();
        ZIndex = 50;
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (!_cfg.GetCVar(PizRebCVars.TintEnabled) || ScreenTexture == null)
            return;

        var color = FallbackColor;
        try
        {
            color = Color.FromHex(_cfg.GetCVar(PizRebCVars.TintColor));
        }
        catch
        {
            // Keep fallback if the cvar is not a valid hex color.
        }

        _shader.SetParameter("SCREEN_TEXTURE", ScreenTexture);
        _shader.SetParameter("tintColor", new Vector3(color.R, color.G, color.B));
        _shader.SetParameter("tintStrength", Math.Clamp(_cfg.GetCVar(PizRebCVars.TintStrength), 0f, 1f));
        _shader.SetParameter("darkness", Math.Clamp(_cfg.GetCVar(PizRebCVars.TintDarkness), 0f, 1f));
        _shader.SetParameter("saturation", Math.Clamp(_cfg.GetCVar(PizRebCVars.TintSaturation), 0f, 1f));
        _shader.SetParameter("vignette", Math.Clamp(_cfg.GetCVar(PizRebCVars.TintVignette), 0f, 1f));

        var handle = args.WorldHandle;
        handle.UseShader(_shader);
        handle.DrawRect(args.WorldBounds, Color.White);
    }
}
