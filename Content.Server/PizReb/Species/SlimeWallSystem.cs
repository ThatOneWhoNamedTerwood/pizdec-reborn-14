using Content.Shared.Actions;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Server.PizReb.Species;

public sealed partial class SlimeWallSystem : EntitySystem
{
    private static readonly ProtoId<SpeciesPrototype> SlimeSpecies = "SlimePerson";
    private static readonly string WallAction = "ActionSlimeWall";

    [Dependency] private SharedActionsSystem _actions = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<HumanoidProfileComponent, ComponentStartup>(OnProfileStartup);
    }

    private void OnProfileStartup(Entity<HumanoidProfileComponent> ent, ref ComponentStartup args)
    {
        if (ent.Comp.Species != SlimeSpecies)
            return;

        _actions.AddAction(ent.Owner, WallAction);
    }
}
