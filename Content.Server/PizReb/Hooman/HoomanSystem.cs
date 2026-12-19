using System.Numerics;
using Content.Server.Polymorph.Systems;
using Content.Shared.Actions;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Interaction;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.PizReb.Hooman;
using Content.Shared.Stunnable;
using Content.Shared.Stealth;
using Content.Shared.Stealth.Components;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Audio.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Timing;
namespace Content.Server.PizReb.Hooman;
public sealed partial class HoomanSystem : EntitySystem
{
    [Dependency] private ActionContainerSystem _actionContainer = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private MovementSpeedModifierSystem _speed = default!;
    [Dependency] private MovementModStatusSystem _movementEffects = default!;
    [Dependency] private PolymorphSystem _polymorph = default!;
    [Dependency] private SharedStaminaSystem _stamina = default!;
    [Dependency] private SharedStealthSystem _stealth = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<HoomanComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<HoomanComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<HoomanComponent, MobStateChangedEvent>(OnMobStateChanged);
        SubscribeLocalEvent<HoomanComponent, MeleeHitEvent>(OnMeleeHit);
        SubscribeLocalEvent<HoomanComponent, HoomanShroudEvent>(OnShroud);
        SubscribeLocalEvent<HoomanComponent, HoomanShroudExitEvent>(OnShroudExit);
        SubscribeLocalEvent<HoomanComponent, HoomanMockeryEvent>(OnMockery);
        SubscribeLocalEvent<HoomanComponent, HoomanImitationEvent>(OnImitation);
        SubscribeLocalEvent<HoomanComponent, HoomanJuvenileEvent>(OnJuvenile);
    }
    private void OnMapInit(Entity<HoomanComponent> ent, ref MapInitEvent args)
    {
        var comp = ent.Comp;
        comp.State = HoomanState.Base;
        comp.ShroudEndTime = TimeSpan.Zero;
        comp.NextBreath = TimeSpan.Zero;
        EnsureComp<StealthComponent>(ent.Owner);
        _stealth.SetEnabled(ent.Owner, false);
        _actionContainer.EnsureAction(ent.Owner, ref comp.ShroudActionEntity, comp.ShroudAction);
        _actionContainer.EnsureAction(ent.Owner, ref comp.ShroudExitActionEntity, comp.ShroudExitAction);
        _actionContainer.EnsureAction(ent.Owner, ref comp.MockeryActionEntity, comp.MockeryAction);
        _actionContainer.EnsureAction(ent.Owner, ref comp.ImitationActionEntity, comp.ImitationAction);
        _actionContainer.EnsureAction(ent.Owner, ref comp.JuvenileActionEntity, comp.JuvenileAction);
        ApplyState(ent);
        SyncActions(ent);
    }
    private void OnShutdown(Entity<HoomanComponent> ent, ref ComponentShutdown args)
    {
        if (TryComp<StealthComponent>(ent.Owner, out _))
            _stealth.SetEnabled(ent.Owner, false);
        DetachActions(ent);
    }
    private void OnMobStateChanged(Entity<HoomanComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Dead && ent.Comp.State == HoomanState.Shroud)
            EndShroud(ent);
    }
    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<HoomanComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (comp.State != HoomanState.Shroud)
                continue;
            if (!_mobState.IsAlive(uid) || now >= comp.ShroudEndTime)
            {
                EndShroud((uid, comp));
                continue;
            }
            if (now < comp.NextBreath)
                continue;
            comp.NextBreath = now + TimeSpan.FromSeconds(comp.ShroudBreathInterval);
            if (comp.ShroudBreathSound != null)
                _audio.PlayPvs(comp.ShroudBreathSound, uid);
        }
    }
    private void OnShroud(Entity<HoomanComponent> ent, ref HoomanShroudEvent args)
    {
        if (args.Handled || ent.Comp.State != HoomanState.Base || !_mobState.IsAlive(ent.Owner))
            return;
        args.Handled = true;
        var comp = ent.Comp;
        SpawnShiftEffect(ent.Owner, comp);
        comp.State = HoomanState.Shroud;
        comp.ShroudEndTime = _timing.CurTime + comp.ShroudDuration;
        comp.NextBreath = _timing.CurTime + TimeSpan.FromSeconds(comp.ShroudBreathInterval);
        Dirty(ent.Owner, comp);
        _stealth.SetVisibility(ent.Owner, -1f);
        _stealth.SetEnabled(ent.Owner, true);
        ApplyState(ent);
        SyncActions(ent);
        if (comp.ShroudLaughSound != null)
            _audio.PlayPvs(comp.ShroudLaughSound, ent.Owner);
    }
    private void OnShroudExit(Entity<HoomanComponent> ent, ref HoomanShroudExitEvent args)
    {
        if (args.Handled || ent.Comp.State != HoomanState.Shroud || !_mobState.IsAlive(ent.Owner))
            return;
        args.Handled = true;
        EndShroud(ent);
    }
    private void EndShroud(Entity<HoomanComponent> ent)
    {
        if (ent.Comp.State != HoomanState.Shroud)
            return;
        ent.Comp.State = HoomanState.Base;
        Dirty(ent.Owner, ent.Comp);
        _stealth.SetEnabled(ent.Owner, false);
        SpawnShiftEffect(ent.Owner, ent.Comp);
        ApplyState(ent);
        SyncActions(ent);
    }
    private void OnMockery(Entity<HoomanComponent> ent, ref HoomanMockeryEvent args)
    {
        if (args.Handled || ent.Comp.State != HoomanState.Base || !_mobState.IsAlive(ent.Owner))
            return;
        args.Handled = true;
    }
    private void OnImitation(Entity<HoomanComponent> ent, ref HoomanImitationEvent args)
    {
        if (args.Handled || ent.Comp.State != HoomanState.Base || !_mobState.IsAlive(ent.Owner))
            return;
        args.Handled = true;
        _polymorph.PolymorphEntity(ent.Owner, ent.Comp.ImitationPolymorph);
    }
    private void SpawnShiftEffect(EntityUid uid, HoomanComponent comp)
    {
        Spawn(comp.ShiftEffect, Transform(uid).Coordinates);
    }
    private void ApplyState(Entity<HoomanComponent> ent)
    {
        var comp = ent.Comp;
        if (TryComp<MeleeWeaponComponent>(ent.Owner, out var melee))
        {
            melee.Damage = comp.State == HoomanState.Shroud ? comp.ShroudAttackDamage : comp.BaseAttackDamage;
            melee.AttackRate = comp.State == HoomanState.Shroud ? comp.ShroudAttackRate : comp.BaseAttackRate;
            melee.Range = comp.MeleeRange;
            melee.Angle = Angle.FromDegrees(comp.MeleeAngle);
            Dirty(ent.Owner, melee);
        }
        var walk = comp.State == HoomanState.Shroud ? comp.ShroudWalkSpeed : comp.BaseWalkSpeed;
        var sprint = comp.State == HoomanState.Shroud ? comp.ShroudSprintSpeed : comp.BaseSprintSpeed;
        _speed.ChangeBaseSpeed(ent.Owner, walk, sprint, comp.MovementAcceleration);
        _speed.RefreshMovementSpeedModifiers(ent.Owner);
        _appearance.SetData(ent.Owner, HoomanVisuals.State, comp.State == HoomanState.Shroud ? HoomanVisualState.Shroud : HoomanVisualState.Base);
    }
    private void SyncActions(Entity<HoomanComponent> ent)
    {
        var comp = ent.Comp;
        DetachActions(ent);
        if (comp.State == HoomanState.Shroud)
        {
            _actions.AddAction(ent.Owner, ref comp.ShroudExitActionEntity, comp.ShroudExitAction);
            return;
        }
        _actions.AddAction(ent.Owner, ref comp.ShroudActionEntity, comp.ShroudAction);
        _actions.AddAction(ent.Owner, ref comp.MockeryActionEntity, comp.MockeryAction);
        _actions.AddAction(ent.Owner, ref comp.ImitationActionEntity, comp.ImitationAction);
        _actions.AddAction(ent.Owner, ref comp.JuvenileActionEntity, comp.JuvenileAction);
    }
    private void DetachActions(Entity<HoomanComponent> ent)
    {
        var comp = ent.Comp;
        if (comp.ShroudActionEntity is { } shroud)
            _actions.RemoveAction(shroud);
        if (comp.ShroudExitActionEntity is { } exit)
            _actions.RemoveAction(exit);
        if (comp.MockeryActionEntity is { } mockery)
            _actions.RemoveAction(mockery);
        if (comp.ImitationActionEntity is { } imitation)
            _actions.RemoveAction(imitation);
        if (comp.JuvenileActionEntity is { } juvenile)
            _actions.RemoveAction(juvenile);
    }
    private void OnMeleeHit(Entity<HoomanComponent> ent, ref MeleeHitEvent args)
    {
        if (args.Handled || !args.IsHit || args.User != ent.Owner)
            return;
        foreach (var target in args.HitEntities)
        {
            if (target == ent.Owner || !HasComp<MobStateComponent>(target) || _mobState.IsDead(target))
                continue;
            if (ent.Comp.State == HoomanState.Base)
                _movementEffects.TryAddMovementSpeedModDuration(target, ent.Comp.M1SlowEffect, ent.Comp.M1SlowDuration, ent.Comp.M1SlowMultiplier);
            else if (ent.Comp.State == HoomanState.Shroud)
                _stun.TryAddStunDuration(target, ent.Comp.ShroudStunDuration, true);
        }
    }
    private void OnJuvenile(Entity<HoomanComponent> ent, ref HoomanJuvenileEvent args)
    {
        if (args.Handled || ent.Comp.State != HoomanState.Base || !_mobState.IsAlive(ent.Owner))
            return;
        args.Handled = true;
        var comp = ent.Comp;
        var uid = ent.Owner;
        var direction = GetDashDirection(uid);
        if (direction.LengthSquared() < 0.01f)
            return;
        var targets = new HashSet<EntityUid>();
        for (var step = 1; step <= comp.DashSteps; step++)
        {
            var point = Transform(uid).Coordinates.Offset(direction * (comp.DashDistance * step / comp.DashSteps));
            foreach (var other in _lookup.GetEntitiesInRange(point, comp.DashRadius, LookupFlags.Dynamic))
            {
                if (other == uid || !HasComp<MobStateComponent>(other) || _mobState.IsDead(other))
                    continue;
                if (!_interaction.InRangeUnobstructed(new Entity<TransformComponent?>(uid, null), new Entity<TransformComponent?>(other, null), comp.DashDistance))
                    continue;
                targets.Add(other);
            }
        }
        if (comp.DashSound != null)
            _audio.PlayPvs(comp.DashSound, uid);
        foreach (var target in targets)
        {
            _damageable.TryChangeDamage(target, new DamageSpecifier { DamageDict = { ["Blunt"] = FixedPoint2.New(comp.DashDamage) } }, origin: uid);
            _stamina.TakeStaminaDamage(target, comp.DashStaminaDamage, source: uid, ignoreResist: true);
            if (!_stun.TryUpdateParalyzeDuration(target, comp.DashStunDuration, true))
                _stun.TryAddStunDuration(target, comp.DashStunDuration, true);
            _stun.TryKnockdown(target, comp.DashStunDuration, force: true);
        }
        _throwing.TryThrow(uid, direction * comp.DashDistance, comp.DashSpeed, uid, pushbackRatio: 0f);
    }
    private Vector2 GetDashDirection(EntityUid uid)
    {
        if (TryComp<InputMoverComponent>(uid, out var mover))
        {
            var dir = mover.CurTickSprintMovement + mover.CurTickWalkMovement;
            if (dir.LengthSquared() > 0.01f)
                return dir.Normalized();
        }
        return _transform.GetWorldRotation(uid).ToVec();
    }
}
