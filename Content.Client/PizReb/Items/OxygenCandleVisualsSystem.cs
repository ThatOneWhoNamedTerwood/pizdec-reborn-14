using Content.Shared.PizReb.Items;
using Robust.Client.GameObjects;
namespace Content.Client.PizReb.Items;
public sealed partial class OxygenCandleVisualsSystem : VisualizerSystem<OxygenCandleComponent>
{
    protected override void OnAppearanceChange(EntityUid uid, OxygenCandleComponent comp, ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null)
            return;
        if (!args.TryGetData<bool>(OxygenCandleVisuals.ValveClosed, out var closed))
            return;
        var sprite = (uid, args.Sprite);
        if (!SpriteSystem.LayerMapTryGet(sprite, OxygenCandleVisualLayers.Valve, out var layer, false))
            return;
        SpriteSystem.LayerSetVisible(sprite, layer, closed);
    }
}
