using Content.Shared.DoAfter;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Item;
using Content.Shared.PizReb.Species;

namespace Content.Server.PizReb.Species;

/// <summary>
/// IPC slow interaction: picking items up requires a do-after scaled by DoAfterSpeedModifierComponent.
/// </summary>
public sealed partial class IpcSlowPickupSystem : EntitySystem
{
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DoAfterSpeedModifierComponent, PickupAttemptEvent>(OnPickupAttempt);
        SubscribeLocalEvent<DoAfterSpeedModifierComponent, IpcPickupDoAfterEvent>(OnPickupFinished);
    }

    private void OnPickupAttempt(Entity<DoAfterSpeedModifierComponent> ent, ref PickupAttemptEvent args)
    {
        if (args.User != ent.Owner || HasComp<IpcPickupBypassComponent>(ent.Owner))
            return;

        args.Cancel();

        var delay = TimeSpan.FromSeconds(ent.Comp.Multiplier);
        var doAfter = new DoAfterArgs(EntityManager, ent.Owner, delay,
            new IpcPickupDoAfterEvent(GetNetEntity(args.Item)), ent.Owner);
        _doAfter.TryStartDoAfter(doAfter);
    }

    private void OnPickupFinished(Entity<DoAfterSpeedModifierComponent> ent, ref IpcPickupDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        if (!TryGetEntity(args.Item, out var item))
            return;

        args.Handled = true;
        var bypass = EnsureComp<IpcPickupBypassComponent>(ent.Owner);
        _hands.TryPickupAnyHand(ent.Owner, item.Value);
        RemComp<IpcPickupBypassComponent>(ent.Owner);
    }
}
