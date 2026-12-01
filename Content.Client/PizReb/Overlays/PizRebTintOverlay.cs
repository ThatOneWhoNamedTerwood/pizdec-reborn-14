using System.Numerics;
using Content.Shared.PizReb;
using Robust.Client.Graphics;
using Robust.Shared.Configuration;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;

namespace Content.Client.PizReb.Overlays;

/// <summary>
/// Fullscreen post-process atmosphere: grade, split-tone, lifted shadows, bloom and vignette.
/// Presets: 0 = deep space, 1 = night shift, 2 = ash.
/// </summary>
public sealed partial class PizRebTintOverlay : Overlay
{
    private static readonly ProtoId<ShaderPrototype> Shader = "PizRebTint";

    private readonly record struct Preset(
        float Exposure,
        float Contrast,
        float Saturation,
        float Gamma,
        float Vignette,
        float Bloom,
        float BloomThreshold,
        Vector3 ShadowTint,
        float ShadowAmount,
        Vector3 HighTint,
        float HighAmount,
        Vector3 Lift,
        float LiftAmount);

    private static readonly Preset[] Presets =
    [
        // Deep space
        new(0.92f, 1.10f, 0.50f, 1.08f, 0.48f, 0.50f, 0.64f,
            new Vector3(0.012f, 0.026f, 0.055f), 0.85f,
            new Vector3(0.16f, 0.23f, 0.34f), 0.32f,
            new Vector3(0.022f, 0.03f, 0.048f), 1f),
        // Night shift
        new(0.90f, 1.14f, 0.55f, 1.02f, 0.36f, 0.58f, 0.62f,
            new Vector3(0.02f, 0.04f, 0.085f), 0.8f,
            new Vector3(0.40f, 0.19f, 0.04f), 0.45f,
            new Vector3(0.016f, 0.022f, 0.034f), 1f),
        // Ash
        new(0.85f, 1.12f, 0.34f, 1.05f, 0.44f, 0.32f, 0.66f,
            new Vector3(0.03f, 0.026f, 0.022f), 0.85f,
            new Vector3(0.28f, 0.25f, 0.22f), 0.32f,
            new Vector3(0.024f, 0.022f, 0.02f), 1f),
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
        _shader.SetParameter("exposure", p.Exposure);
        _shader.SetParameter("contrast", p.Contrast);
        _shader.SetParameter("saturation", p.Saturation);
        _shader.SetParameter("gamma", p.Gamma);
        _shader.SetParameter("vignette", p.Vignette);
        _shader.SetParameter("bloom", p.Bloom);
        _shader.SetParameter("bloomThreshold", p.BloomThreshold);
        _shader.SetParameter("shadowTint", p.ShadowTint);
        _shader.SetParameter("shadowAmount", p.ShadowAmount);
        _shader.SetParameter("highTint", p.HighTint);
        _shader.SetParameter("highAmount", p.HighAmount);
        _shader.SetParameter("lift", p.Lift);
        _shader.SetParameter("liftAmount", p.LiftAmount);

        var handle = args.WorldHandle;
        handle.UseShader(_shader);
        handle.DrawRect(args.WorldBounds, Color.White);
    }
}
