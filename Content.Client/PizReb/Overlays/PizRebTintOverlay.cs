using System.Numerics;
using Content.Shared.PizReb;
using Robust.Client.Graphics;
using Robust.Shared.Configuration;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;

namespace Content.Client.PizReb.Overlays;

/// <summary>
/// Fullscreen post-process atmosphere: multiplicative tint, split-tone and vignette.
/// Presets: 0 = deep space, 1 = night shift, 2 = ash.
/// </summary>
public sealed partial class PizRebTintOverlay : Overlay
{
    private static readonly ProtoId<ShaderPrototype> Shader = "PizRebTint";

    private readonly record struct Preset(
        Vector3 TintColor,
        float TintStrength,
        float Darkness,
        float Saturation,
        float Vignette,
        Vector3 ShadowTint,
        float ShadowAmount,
        Vector3 HighTint,
        float HighAmount);

    private static readonly Preset[] Presets =
    [
        // Deep space
        new(new Vector3(0.43f, 0.53f, 0.66f), 0.35f, 0.22f, 0.55f, 0.45f,
            new Vector3(0.20f, 0.30f, 0.50f), 0.30f,
            new Vector3(0.30f, 0.40f, 0.55f), 0.25f),
        // Night shift
        new(new Vector3(0.50f, 0.55f, 0.65f), 0.30f, 0.22f, 0.60f, 0.35f,
            new Vector3(0.20f, 0.30f, 0.60f), 0.35f,
            new Vector3(0.75f, 0.40f, 0.15f), 0.35f),
        // Ash
        new(new Vector3(0.62f, 0.57f, 0.53f), 0.30f, 0.24f, 0.30f, 0.40f,
            new Vector3(0.25f, 0.22f, 0.20f), 0.30f,
            new Vector3(0.45f, 0.40f, 0.34f), 0.30f),
    ];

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

        var index = Math.Clamp(_cfg.GetCVar(PizRebCVars.TintPreset), 0, Presets.Length - 1);
        var p = Presets[index];

        _shader.SetParameter("SCREEN_TEXTURE", ScreenTexture);
        _shader.SetParameter("tintColor", p.TintColor);
        _shader.SetParameter("tintStrength", p.TintStrength);
        _shader.SetParameter("darkness", p.Darkness);
        _shader.SetParameter("saturation", p.Saturation);
        _shader.SetParameter("vignette", p.Vignette);
        _shader.SetParameter("shadowTint", p.ShadowTint);
        _shader.SetParameter("shadowAmount", p.ShadowAmount);
        _shader.SetParameter("highTint", p.HighTint);
        _shader.SetParameter("highAmount", p.HighAmount);

        var handle = args.WorldHandle;
        handle.UseShader(_shader);
        handle.DrawRect(args.WorldBounds, Color.White);
    }
}
