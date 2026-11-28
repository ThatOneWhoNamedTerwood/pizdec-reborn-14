using Content.Server.Atmos.EntitySystems;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Humanoid;
using Content.Shared.Movement.Systems;
using Content.Shared.PizReb.Species;
using Robust.Shared.Timing;

namespace Content.Server.PizReb.Species;

/// <summary>
/// Applies passive species traits: movement speed multipliers and vacuum cold damage.
/// </summary>
public sealed partial class SpeciesTraitSystem : EntitySystem
{
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private AtmosphereSystem _atmosphere = default!;

    private TimeSpan _nextVacuumTick;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<SpeciesTraitComponent, RefreshMovementSpeedModifiersEvent>(OnRefreshSpeed);
    }

    private void OnRefreshSpeed(Entity<SpeciesTraitComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        args.ModifySpeed(ent.Comp.WalkSpeedMultiplier, ent.Comp.SprintSpeedMultiplier);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_timing.CurTime < _nextVacuumTick)
            return;

        _nextVacuumTick = _timing.CurTime + TimeSpan.FromSeconds(1);

        var query = EntityQueryEnumerator<SpeciesTraitComponent, HumanoidProfileComponent>();
        while (query.MoveNext(out var uid, out var trait, out _))
        {
            if (trait.VacuumColdDamage <= 0f)
                continue;

            var mixture = _atmosphere.GetContainingMixture(uid);
            if (mixture != null && mixture.Pressure >= 10f)
                continue;

            var damage = new DamageSpecifier();
            damage.DamageDict["Cold"] = FixedPoint2.New(trait.VacuumColdDamage);
            _damageable.TryChangeDamage(uid, damage, ignoreResistances: true, interruptsDoAfters: false);
        }
    }
}
