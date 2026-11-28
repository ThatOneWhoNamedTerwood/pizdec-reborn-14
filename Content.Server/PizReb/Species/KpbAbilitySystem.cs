using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.PizReb.Species;
using Robust.Shared.GameObjects;

namespace Content.Server.PizReb.Species;

/// <summary>
/// KPB ability shop abilities: lightning strike and full revive.
/// </summary>
public sealed partial class KpbAbilitySystem : EntitySystem
{
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private MobThresholdSystem _mobThreshold = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<KpbLightningEvent>(OnLightning);
        SubscribeLocalEvent<KpbReviveEvent>(OnRevive);
    }

    private void OnLightning(KpbLightningEvent args)
    {
        args.Handled = true;

        Spawn("Lightning", args.Target);

        var damage = new DamageSpecifier
        {
            DamageDict = { ["Shock"] = FixedPoint2.New(25) },
        };

        foreach (var target in _lookup.GetEntitiesInRange(args.Target, 1.5f))
        {
            if (target == args.Performer)
                continue;

            if (HasComp<MobStateComponent>(target))
                _damageable.TryChangeDamage(target, damage, origin: args.Performer);
        }
    }

    private void OnRevive(KpbReviveEvent args)
    {
        args.Handled = true;

        if (!TryComp<DamageableComponent>(args.Target, out var damageable))
            return;

        if (!TryComp<MobStateComponent>(args.Target, out var mobState))
            return;

        if (mobState.CurrentState == MobState.Alive)
            return;

        _mobThreshold.SetAllowRevives(args.Target, true);
        _damageable.SetDamage((args.Target, damageable), new DamageSpecifier());
        _mobState.ChangeMobState(args.Target, MobState.Alive);
    }
}
