using System.Numerics;
using Content.Shared.PizReb;
using Robust.Client.Graphics;
using Robust.Shared.Configuration;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;

namespace Content.Client.PizReb.Overlays;

/// <summary>
/// Fullscreen "ash" atmosphere: sRGB-authored grade, split-tone, lifted shadows, soft bloom, vignette.
/// </summary>
public sealed partial class PizRebTintOverlay : Overlay
{
    private static readonly ProtoId<ShaderPrototype> Shader = "PizRebTint";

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

        _shader.SetParameter("SCREEN_TEXTURE", ScreenTexture);
        _shader.SetParameter("exposure", _cfg.GetCVar(PizRebCVars.AshExposure));
        _shader.SetParameter("contrast", _cfg.GetCVar(PizRebCVars.AshContrast));
        _shader.SetParameter("saturation", _cfg.GetCVar(PizRebCVars.AshSaturation));
        _shader.SetParameter("gamma", 1.05f);
        _shader.SetParameter("vignette", _cfg.GetCVar(PizRebCVars.AshVignette));
        _shader.SetParameter("bloom", _cfg.GetCVar(PizRebCVars.AshBloom));
        _shader.SetParameter("bloomThreshold", 0.66f);
        _shader.SetParameter("grain", 0.005f);
        _shader.SetParameter("shadowTint", new Vector3(0.03f, 0.026f, 0.022f));
        _shader.SetParameter("shadowAmount", 0.55f);
        _shader.SetParameter("highTint", new Vector3(0.28f, 0.25f, 0.22f));
        _shader.SetParameter("highAmount", 0.20f);
        var lift = _cfg.GetCVar(PizRebCVars.AshLift);
        _shader.SetParameter("lift", new Vector3(lift, lift * 0.92f, lift * 0.84f));
        _shader.SetParameter("liftAmount", 1f);

        var handle = args.WorldHandle;
        handle.UseShader(_shader);
        handle.DrawRect(args.WorldBounds, Color.White);
    }
}
