using Robust.Client.Graphics;

namespace Content.Client.PizReb.Overlays;

/// <summary>
/// Keeps the fullscreen tint overlay active for the whole game session.
/// </summary>
public sealed partial class PizRebTintOverlaySystem : EntitySystem
{
    [Dependency] private IOverlayManager _overlayManager = default!;

    private PizRebTintOverlay _overlay = default!;

    public override void Initialize()
    {
        base.Initialize();
        _overlay = new PizRebTintOverlay();
        _overlayManager.AddOverlay(_overlay);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlayManager.RemoveOverlay(_overlay);
    }
}
