using Content.Shared.Actions;
using Content.Shared.Damage;
using Content.Shared.FixedPoint;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.PizReb.Species;
using Content.Shared.Weapons.Melee;

namespace Content.Server.PizReb.Species;

/// <summary>
/// Grants species-specific actions and applies their initial state on spawn.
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
                ApplyUnathiDamage(ent.Owner, true);
                _actions.AddAction(ent.Owner, "ActionUnathiToggleDamage");
                break;
        }
    }

    private void ApplyUnathiDamage(EntityUid uid, bool slashing)
    {
        if (!TryComp<MeleeWeaponComponent>(uid, out var melee))
            return;

        melee.Damage = new DamageSpecifier
        {
            DamageDict = new()
            {
                [slashing ? "Slash" : "Blunt"] = FixedPoint2.New(17),
            },
        };
        Dirty(uid, melee);
    }
}
