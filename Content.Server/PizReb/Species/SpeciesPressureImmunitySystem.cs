using Content.Shared.Atmos;
using Content.Shared.Humanoid;
using Content.Shared.PizReb.Species;
using Content.Server.Atmos.Components;

namespace Content.Server.PizReb.Species;

/// <summary>
/// Keeps pressure immunity for species that ignore pressure (IPC).
/// BarotraumaSystem refreshes HasImmunity from an event, which overwrites the yaml flag.
/// </summary>
public sealed partial class SpeciesPressureImmunitySystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<BarotraumaComponent, RefreshPressureImmunityEvent>(OnRefresh);
    }

    private void OnRefresh(Entity<BarotraumaComponent> ent, ref RefreshPressureImmunityEvent args)
    {
        if (!TryComp<HumanoidProfileComponent>(ent.Owner, out var profile))
            return;

        if (profile.Species.Id == "Ipc")
            args.IsImmune = true;
    }
}
