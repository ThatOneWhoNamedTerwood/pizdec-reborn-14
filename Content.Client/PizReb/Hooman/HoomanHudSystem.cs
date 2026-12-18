using Robust.Client.Graphics;
namespace Content.Client.PizReb.Hooman;
public sealed partial class HoomanHudSystem : EntitySystem
{
    [Dependency] private IOverlayManager _overlays = default!;
    public override void Initialize()
    {
        base.Initialize();
        _overlays.AddOverlay(new HoomanStateOverlay());
    }
    public override void Shutdown()
    {
        base.Shutdown();
        _overlays.RemoveOverlay<HoomanStateOverlay>();
    }
}
