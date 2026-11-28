using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.PizReb.Species;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;

namespace Content.Server.PizReb.Species;

/// <summary>
/// Unathi unarmed combat: damage type toggle, push and stamina damage.
/// Gun spread is handled by CyberwareGunSystem (single subscription owner for gun equip events).
/// </summary>
public sealed partial class UnathiCombatSystem : EntitySystem
{
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private SharedStaminaSystem _stamina = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<UnathiCombatComponent, UnathiToggleDamageEvent>(OnToggle);
        SubscribeLocalEvent<UnathiCombatComponent, MeleeHitEvent>(OnMeleeHit);
    }

    private void OnToggle(Entity<UnathiCombatComponent> ent, ref UnathiToggleDamageEvent args)
    {
        ent.Comp.Slashing = !ent.Comp.Slashing;
        if (TryComp<MeleeWeaponComponent>(ent.Owner, out var melee))
            SetDamage(ent.Owner, melee, ent.Comp.Slashing);
        Dirty(ent.Owner, ent.Comp);
        args.Handled = true;
    }

    private void SetDamage(EntityUid uid, MeleeWeaponComponent melee, bool slashing)
    {
        melee.Damage = new DamageSpecifier
        {
            DamageDict = new()
            {
                [slashing ? "Slash" : "Blunt"] = FixedPoint2.New(17),
            },
        };
        Dirty(uid, melee);
    }

    private void OnMeleeHit(Entity<UnathiCombatComponent> ent, ref MeleeHitEvent args)
    {
        if (args.HitEntities.Count == 0)
            return;

        var origin = _transform.GetWorldPosition(ent.Owner);
        foreach (var target in args.HitEntities)
        {
            if (target == ent.Owner)
                continue;

            _stamina.TakeStaminaDamage(target, ent.Comp.StaminaDamage);

            var direction = _transform.GetWorldPosition(target) - origin;
            if (direction.LengthSquared() < 0.001f)
                continue;

            _throwing.TryThrow(target, direction.Normalized(), ent.Comp.PushStrength, ent.Owner, pushbackRatio: 0f);
        }
    }
}

[RegisterComponent]
public sealed partial class UnathiGunSpreadComponent : Component
{
    public float Original = 1f;
}
