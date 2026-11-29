using Content.Shared.Alert;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.PizReb.Species;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Audio;

namespace Content.Server.PizReb.Species;

/// <summary>
/// Unathi unarmed combat: claws/fists toggle via status alert, push and stamina damage.
/// </summary>
public sealed partial class UnathiCombatSystem : EntitySystem
{
    [Dependency] private AlertsSystem _alerts = default!;
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private SharedStaminaSystem _stamina = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<UnathiCombatComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<UnathiCombatComponent, UnathiToggleAlertEvent>(OnToggle);
        SubscribeLocalEvent<UnathiCombatComponent, MeleeHitEvent>(OnMeleeHit);
    }

    private void OnStartup(Entity<UnathiCombatComponent> ent, ref ComponentStartup args)
    {
        if (TryComp<MeleeWeaponComponent>(ent.Owner, out var melee))
            SetStance(ent.Owner, melee, true);

        _alerts.ShowAlert(ent.Owner, "UnathiStance", 2);
    }

    private void OnToggle(Entity<UnathiCombatComponent> ent, ref UnathiToggleAlertEvent args)
    {
        ent.Comp.Slashing = !ent.Comp.Slashing;
        if (TryComp<MeleeWeaponComponent>(ent.Owner, out var melee))
            SetStance(ent.Owner, melee, ent.Comp.Slashing);

        Dirty(ent.Owner, ent.Comp);
        _alerts.ShowAlert(ent.Owner, "UnathiStance", (short) (ent.Comp.Slashing ? 2 : 1));
        args.Handled = true;
    }

    private void SetStance(EntityUid uid, MeleeWeaponComponent melee, bool slashing)
    {
        melee.Damage = new DamageSpecifier
        {
            DamageDict = new()
            {
                [slashing ? "Slash" : "Blunt"] = FixedPoint2.New(slashing ? 17 : 10),
            },
        };
        melee.Animation = slashing ? "WeaponArcClaw" : "WeaponArcFist";
        melee.HitSound = slashing
            ? new SoundCollectionSpecifier("AlienClaw")
            : new SoundCollectionSpecifier("Punch");
        Dirty(uid, melee);
    }

    private void OnMeleeHit(Entity<UnathiCombatComponent> ent, ref MeleeHitEvent args)
    {
        if (args.HitEntities.Count == 0)
            return;

        // Claws only cut: no push and no stamina damage.
        if (ent.Comp.Slashing)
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
