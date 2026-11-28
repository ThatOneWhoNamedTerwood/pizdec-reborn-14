using Content.Shared.Movement.Systems;
using Content.Shared.PizReb.Species;

namespace Content.Server.PizReb.Species;

/// <summary>
/// Applies passive species traits: movement speed multipliers.
/// </summary>
public sealed partial class SpeciesTraitSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<SpeciesTraitComponent, RefreshMovementSpeedModifiersEvent>(OnRefreshSpeed);
    }

    private void OnRefreshSpeed(Entity<SpeciesTraitComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        args.ModifySpeed(ent.Comp.WalkSpeedMultiplier, ent.Comp.SprintSpeedMultiplier);
    }
}
