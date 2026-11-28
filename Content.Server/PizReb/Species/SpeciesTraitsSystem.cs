using Content.Shared.Alert;
using Content.Shared.Actions;
using Content.Shared.Humanoid;
using Content.Shared.PizReb.Species;

namespace Content.Server.PizReb.Species;

/// <summary>
/// Grants species-specific alerts/actions on spawn.
/// Only one system may subscribe to HumanoidProfileComponent.ComponentStartup.
/// </summary>
public sealed partial class SpeciesTraitsSystem : EntitySystem
{
    [Dependency] private SharedActionsSystem _actions = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<HumanoidProfileComponent, ComponentStartup>(OnProfileStartup);
    }

    private void OnProfileStartup(Entity<HumanoidProfileComponent> ent, ref ComponentStartup args)
    {
        switch (ent.Comp.Species.Id)
        {
            case "SlimePerson":
                _actions.AddAction(ent.Owner, "ActionSlimeWall");
                break;
            case "Reptilian":
                EnsureComp<UnathiCombatComponent>(ent.Owner);
                break;
        }
    }
}
