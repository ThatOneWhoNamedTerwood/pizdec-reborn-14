using Content.Shared.Coordinates.Helpers;
using Content.Shared.PizReb.Species;

namespace Content.Server.PizReb.Species;

/// <summary>
/// Snaps the slime wall polymorph to the tile grid on spawn.
/// </summary>
public sealed partial class SlimeWallSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<SlimeWallComponent, MapInitEvent>(OnWallInit);
    }

    private void OnWallInit(Entity<SlimeWallComponent> ent, ref MapInitEvent args)
    {
        if (!TryComp<TransformComponent>(ent.Owner, out var xform))
            return;

        _transform.SetCoordinates(ent.Owner, xform, xform.Coordinates.SnapToGrid(EntityManager));
    }
}
