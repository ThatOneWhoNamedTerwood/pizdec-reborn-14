using Content.Shared.Actions;
using Content.Shared.Coordinates.Helpers;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.PizReb.Species;
using Robust.Shared.Prototypes;

namespace Content.Server.PizReb.Species;

public sealed partial class SlimeWallSystem : EntitySystem
{
    private static readonly ProtoId<SpeciesPrototype> SlimeSpecies = "SlimePerson";
    private static readonly string WallAction = "ActionSlimeWall";

    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<HumanoidProfileComponent, ComponentStartup>(OnProfileStartup);
        SubscribeLocalEvent<SlimeWallComponent, MapInitEvent>(OnWallInit);
    }

    private void OnProfileStartup(Entity<HumanoidProfileComponent> ent, ref ComponentStartup args)
    {
        if (ent.Comp.Species != SlimeSpecies)
            return;

        _actions.AddAction(ent.Owner, WallAction);
    }

    private void OnWallInit(Entity<SlimeWallComponent> ent, ref MapInitEvent args)
    {
        if (!TryComp<TransformComponent>(ent.Owner, out var xform))
            return;

        _transform.SetCoordinates(ent.Owner, xform, xform.Coordinates.SnapToGrid(EntityManager));
    }
}
