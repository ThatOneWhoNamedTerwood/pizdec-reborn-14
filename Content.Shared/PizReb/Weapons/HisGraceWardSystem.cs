using Content.Shared.Damage.Events;
using Content.Shared.Stunnable;
namespace Content.Shared.PizReb.Weapons;
public sealed partial class HisGraceWardSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<HisGraceWardComponent, BeforeStaminaDamageEvent>(OnBeforeStaminaDamage);
        SubscribeLocalEvent<HisGraceWardComponent, KnockDownAttemptEvent>(OnKnockDownAttempt);
    }
    private void OnBeforeStaminaDamage(Entity<HisGraceWardComponent> ent, ref BeforeStaminaDamageEvent args)
    {
        args.Cancelled = true;
    }
    private void OnKnockDownAttempt(Entity<HisGraceWardComponent> ent, ref KnockDownAttemptEvent args)
    {
        args.Cancelled = true;
    }
}
