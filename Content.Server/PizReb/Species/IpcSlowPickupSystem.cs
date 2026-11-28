using Content.Shared.DoAfter;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Item;
using Content.Shared.PizReb.Species;

namespace Content.Server.PizReb.Species;

/// <summary>
/// Species slow pickup: picking items up requires a do-after configured by SpeciesTraitComponent.
/// </summary>
public sealed partial class IpcSlowPickupSystem : EntitySystem
{
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<SpeciesTraitComponent, PickupAttemptEvent>(OnPickupAttempt);
        SubscribeLocalEvent<SpeciesTraitComponent, IpcPickupDoAfterEvent>(OnPickupFinished);
    }

    private void OnPickupAttempt(Entity<SpeciesTraitComponent> ent, ref PickupAttemptEvent args)
    {
        if (args.User != ent.Owner || HasComp<IpcPickupBypassComponent>(ent.Owner))
            return;

        if (ent.Comp.PickupDelay <= 0f)
            return;

        args.Cancel();

        var doAfter = new DoAfterArgs(EntityManager, ent.Owner, TimeSpan.FromSeconds(ent.Comp.PickupDelay),
            new IpcPickupDoAfterEvent(GetNetEntity(args.Item)), ent.Owner);
        _doAfter.TryStartDoAfter(doAfter);
    }

    private void OnPickupFinished(Entity<SpeciesTraitComponent> ent, ref IpcPickupDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        if (!TryGetEntity(args.Item, out var item))
            return;

        args.Handled = true;
        EnsureComp<IpcPickupBypassComponent>(ent.Owner);
        _hands.TryPickupAnyHand(ent.Owner, item.Value);
        RemComp<IpcPickupBypassComponent>(ent.Owner);
    }
}
