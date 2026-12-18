using System.Linq;
using System.Numerics;
using Content.Server.Chat.Systems;
using Content.Server.Ensnaring;
using Content.Shared.Actions;
using Content.Shared.Chat;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Ensnaring.Components;
using Content.Shared.FixedPoint;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.PizReb.Hooman;
using Content.Shared.Projectiles;
using Content.Shared.Stunnable;
using Content.Shared.Stealth;
using Content.Shared.Stealth.Components;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Audio.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Random;
using Robust.Shared.Timing;
namespace Content.Server.PizReb.Hooman;
public sealed partial class HoomanSystem : EntitySystem
{
    [Dependency] private ActionContainerSystem _actionContainer = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private EnsnareableSystem _ensnare = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private MetaDataSystem _meta = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private MovementSpeedModifierSystem _speed = default!;
    [Dependency] private MovementModStatusSystem _movementEffects = default!;
    [Dependency] private IRobustRandom _random = default!;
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
        SubscribeLocalEvent<HoomanComponent, HoomanMockeryEvent>(OnMockery);
        SubscribeLocalEvent<HoomanComponent, HoomanImitationEvent>(OnImitation);
        SubscribeLocalEvent<HoomanComponent, HoomanJuvenileEvent>(OnJuvenile);
        SubscribeLocalEvent<HoomanComponent, HoomanTrapEvent>(OnTrap);
        SubscribeLocalEvent<HoomanComponent, HoomanViperEvent>(OnViper);
        SubscribeLocalEvent<HoomanComponent, HoomanBolaEvent>(OnBola);
        SubscribeLocalEvent<HoomanSlowOnHitComponent, ProjectileHitEvent>(OnProjectileHit);
    }
    private void OnMapInit(Entity<HoomanComponent> ent, ref MapInitEvent args)
    {
        var comp = ent.Comp;
        comp.State = HoomanState.Base;
        comp.Disguise = HoomanDisguise.Security;
        comp.ShroudEndTime = TimeSpan.Zero;
        comp.NextBreath = TimeSpan.Zero;
        comp.OriginalName = MetaData(ent.Owner).EntityName;
        comp.OriginalDescription = MetaData(ent.Owner).EntityDescription;
        EnsureComp<StealthComponent>(ent.Owner);
        _stealth.SetEnabled(ent.Owner, false);
        _actionContainer.EnsureAction(ent.Owner, ref comp.ShroudActionEntity, comp.ShroudAction);
        _actionContainer.EnsureAction(ent.Owner, ref comp.MockeryActionEntity, comp.MockeryAction);
        _actionContainer.EnsureAction(ent.Owner, ref comp.ImitationActionEntity, comp.ImitationAction);
        _actionContainer.EnsureAction(ent.Owner, ref comp.JuvenileActionEntity, comp.JuvenileAction);
        _actionContainer.EnsureAction(ent.Owner, ref comp.TrapActionEntity, comp.TrapAction);
        _actionContainer.EnsureAction(ent.Owner, ref comp.ViperActionEntity, comp.ViperAction);
        _actionContainer.EnsureAction(ent.Owner, ref comp.BolaActionEntity, comp.BolaAction);
        ApplyState(ent);
        SyncActions(ent);
    }
    private void OnShutdown(Entity<HoomanComponent> ent, ref ComponentShutdown args)
    {
        if (ent.Comp.State == HoomanState.Imitation)
            RestoreIdentity(ent);
        if (TryComp<StealthComponent>(ent.Owner, out _))
            _stealth.SetEnabled(ent.Owner, false);
        DetachActions(ent);
    }
    private void OnMobStateChanged(Entity<HoomanComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Dead)
            return;
        if (ent.Comp.State == HoomanState.Shroud)
            EndShroud(ent);
        else if (ent.Comp.State == HoomanState.Imitation)
            ExitImitation(ent);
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
        UpdateTraps();
    }
    private void UpdateTraps()
    {
        var query = EntityQueryEnumerator<HoomanTrapComponent>();
        while (query.MoveNext(out var uid, out var trap))
        {
            if (trap.Triggered || TerminatingOrDeleted(uid))
                continue;
            foreach (var other in _lookup.GetEntitiesInRange(Transform(uid).Coordinates, trap.TriggerRadius, LookupFlags.Dynamic))
            {
                if (other == trap.Owner || !HasComp<MobStateComponent>(other) || _mobState.IsDead(other))
                    continue;
                trap.Triggered = true;
                _damageable.TryChangeDamage(other, trap.Damage, origin: trap.Owner);
                _stun.TryAddStunDuration(other, trap.StunDuration, true);
                if (trap.TriggerSound != null)
                    _audio.PlayPvs(trap.TriggerSound, uid);
                QueueDel(uid);
                break;
            }
        }
    }
    private void OnShroud(Entity<HoomanComponent> ent, ref HoomanShroudEvent args)
    {
        if (args.Handled || ent.Comp.State != HoomanState.Base || !_mobState.IsAlive(ent.Owner))
            return;
        args.Handled = true;
        var comp = ent.Comp;
        foreach (var held in _hands.EnumerateHeld(ent.Owner).ToArray())
            _hands.TryDrop(ent.Owner, held, checkActionBlocker: false);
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
        Say(ent.Owner, comp.ShroudQuote);
    }
    private void EndShroud(Entity<HoomanComponent> ent)
    {
        if (ent.Comp.State != HoomanState.Shroud)
            return;
        ent.Comp.State = HoomanState.Base;
        Dirty(ent.Owner, ent.Comp);
        _stealth.SetEnabled(ent.Owner, false);
        ApplyState(ent);
        SyncActions(ent);
    }
    private void OnMockery(Entity<HoomanComponent> ent, ref HoomanMockeryEvent args)
    {
        if (args.Handled || !_mobState.IsAlive(ent.Owner))
            return;
        if (ent.Comp.State is not (HoomanState.Base or HoomanState.Imitation))
            return;
        args.Handled = true;
        var quotes = ent.Comp.State == HoomanState.Imitation ? ent.Comp.ImitationMockeryQuotes : ent.Comp.BaseMockeryQuotes;
        if (quotes.Count == 0)
            return;
        Say(ent.Owner, _random.Pick(quotes));
    }
    private void OnImitation(Entity<HoomanComponent> ent, ref HoomanImitationEvent args)
    {
        if (args.Handled || !_mobState.IsAlive(ent.Owner))
            return;
        if (ent.Comp.State == HoomanState.Base)
        {
            args.Handled = true;
            EnterImitation(ent);
        }
        else if (ent.Comp.State == HoomanState.Imitation)
        {
            args.Handled = true;
            ExitImitation(ent);
        }
    }
    private void EnterImitation(Entity<HoomanComponent> ent)
    {
        var comp = ent.Comp;
        comp.Disguise = _random.Pick(Enum.GetValues<HoomanDisguise>());
        comp.State = HoomanState.Imitation;
        Dirty(ent.Owner, comp);
        ApplyIdentity(ent);
        ApplyState(ent);
        SyncActions(ent);
        if (comp.ImitationSound != null)
            _audio.PlayPvs(comp.ImitationSound, ent.Owner);
        Say(ent.Owner, comp.ImitationQuote);
    }
    private void ExitImitation(Entity<HoomanComponent> ent)
    {
        if (ent.Comp.State != HoomanState.Imitation)
            return;
        ent.Comp.State = HoomanState.Base;
        Dirty(ent.Owner, ent.Comp);
        RestoreIdentity(ent);
        ApplyState(ent);
        SyncActions(ent);
    }
    private void ApplyIdentity(Entity<HoomanComponent> ent)
    {
        var meta = MetaData(ent.Owner);
        _meta.SetEntityName(ent.Owner, Loc.GetString("hooman-name-john"), meta);
        _meta.SetEntityDescription(ent.Owner, Loc.GetString("hooman-disguise-description"), meta);
    }
    private void RestoreIdentity(Entity<HoomanComponent> ent)
    {
        var meta = MetaData(ent.Owner);
        if (ent.Comp.OriginalName != null)
            _meta.SetEntityName(ent.Owner, ent.Comp.OriginalName, meta);
        if (ent.Comp.OriginalDescription != null)
            _meta.SetEntityDescription(ent.Owner, ent.Comp.OriginalDescription, meta);
    }
    private void ApplyState(Entity<HoomanComponent> ent)
    {
        var comp = ent.Comp;
        if (TryComp<MeleeWeaponComponent>(ent.Owner, out var melee))
        {
            melee.Damage = comp.State switch
            {
                HoomanState.Shroud => comp.ShroudAttackDamage,
                HoomanState.Imitation => comp.ImitationAttackDamage,
                _ => comp.BaseAttackDamage,
            };
            melee.AttackRate = comp.State switch
            {
                HoomanState.Shroud => comp.ShroudAttackRate,
                HoomanState.Imitation => comp.ImitationAttackRate,
                _ => comp.BaseAttackRate,
            };
            melee.Range = comp.MeleeRange;
            melee.Angle = Angle.FromDegrees(comp.MeleeAngle);
            Dirty(ent.Owner, melee);
        }
        var walk = comp.State switch
        {
            HoomanState.Shroud => comp.ShroudWalkSpeed,
            HoomanState.Imitation => comp.ImitationWalkSpeed,
            _ => comp.BaseWalkSpeed,
        };
        var sprint = comp.State switch
        {
            HoomanState.Shroud => comp.ShroudSprintSpeed,
            HoomanState.Imitation => comp.ImitationSprintSpeed,
            _ => comp.BaseSprintSpeed,
        };
        _speed.ChangeBaseSpeed(ent.Owner, walk, sprint, comp.MovementAcceleration);
        _speed.RefreshMovementSpeedModifiers(ent.Owner);
        _appearance.SetData(ent.Owner, HoomanVisuals.State, GetVisualState(comp));
    }
    private static HoomanVisualState GetVisualState(HoomanComponent comp)
    {
        if (comp.State == HoomanState.Shroud)
            return HoomanVisualState.Shroud;
        if (comp.State == HoomanState.Base)
            return HoomanVisualState.Base;
        return comp.Disguise switch
        {
            HoomanDisguise.Security => HoomanVisualState.Security,
            HoomanDisguise.Engineer => HoomanVisualState.Engineer,
            HoomanDisguise.Passenger => HoomanVisualState.Passenger,
            HoomanDisguise.Janitor => HoomanVisualState.Janitor,
            HoomanDisguise.Robber => HoomanVisualState.Robber,
            HoomanDisguise.Doctor => HoomanVisualState.Doctor,
            _ => HoomanVisualState.Security,
        };
    }
    private void SyncActions(Entity<HoomanComponent> ent)
    {
        var comp = ent.Comp;
        DetachActions(ent);
        if (comp.State == HoomanState.Shroud)
            return;
        if (comp.State == HoomanState.Base)
        {
            _actions.AddAction(ent.Owner, ref comp.ShroudActionEntity, comp.ShroudAction);
            _actions.AddAction(ent.Owner, ref comp.MockeryActionEntity, comp.MockeryAction);
            _actions.AddAction(ent.Owner, ref comp.ImitationActionEntity, comp.ImitationAction);
            _actions.AddAction(ent.Owner, ref comp.JuvenileActionEntity, comp.JuvenileAction);
            return;
        }
        _actions.AddAction(ent.Owner, ref comp.MockeryActionEntity, comp.MockeryAction);
        _actions.AddAction(ent.Owner, ref comp.ImitationActionEntity, comp.ImitationAction);
        _actions.AddAction(ent.Owner, ref comp.TrapActionEntity, comp.TrapAction);
        _actions.AddAction(ent.Owner, ref comp.ViperActionEntity, comp.ViperAction);
        _actions.AddAction(ent.Owner, ref comp.BolaActionEntity, comp.BolaAction);
    }
    private void DetachActions(Entity<HoomanComponent> ent)
    {
        var comp = ent.Comp;
        if (comp.ShroudActionEntity is { } shroud)
            _actions.RemoveAction(shroud);
        if (comp.MockeryActionEntity is { } mockery)
            _actions.RemoveAction(mockery);
        if (comp.ImitationActionEntity is { } imitation)
            _actions.RemoveAction(imitation);
        if (comp.JuvenileActionEntity is { } juvenile)
            _actions.RemoveAction(juvenile);
        if (comp.TrapActionEntity is { } trap)
            _actions.RemoveAction(trap);
        if (comp.ViperActionEntity is { } viper)
            _actions.RemoveAction(viper);
        if (comp.BolaActionEntity is { } bola)
            _actions.RemoveAction(bola);
    }
    private void Say(EntityUid uid, LocId quote)
    {
        _chat.TrySendInGameICMessage(uid, Loc.GetString(quote), InGameICChatType.Speak, false);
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
        Say(uid, comp.JuvenileQuote);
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
    private void OnTrap(Entity<HoomanComponent> ent, ref HoomanTrapEvent args)
    {
        if (args.Handled || ent.Comp.State != HoomanState.Imitation || !_mobState.IsAlive(ent.Owner))
            return;
        args.Handled = true;
        var comp = ent.Comp;
        var direction = _transform.GetWorldRotation(ent.Owner).ToVec();
        if (direction.LengthSquared() < 0.01f)
            return;
        var coords = Transform(ent.Owner).Coordinates.Offset(direction * comp.TrapDistance);
        var trap = Spawn(comp.TrapEntity, coords);
        if (TryComp<HoomanTrapComponent>(trap, out var trapComp))
            trapComp.Owner = ent.Owner;
        if (comp.TrapPlaceSound != null)
            _audio.PlayPvs(comp.TrapPlaceSound, ent.Owner);
    }
    private void OnViper(Entity<HoomanComponent> ent, ref HoomanViperEvent args)
    {
        if (args.Handled || ent.Comp.State != HoomanState.Imitation || !_mobState.IsAlive(ent.Owner))
            return;
        args.Handled = true;
        var viper = Spawn(ent.Comp.ViperEntity, Transform(ent.Owner).Coordinates);
        if (!_hands.TryPickupAnyHand(ent.Owner, viper))
            _transform.SetCoordinates(viper, Transform(ent.Owner).Coordinates);
        if (ent.Comp.ViperSound != null)
            _audio.PlayPvs(ent.Comp.ViperSound, ent.Owner);
    }
    private void OnBola(Entity<HoomanComponent> ent, ref HoomanBolaEvent args)
    {
        if (args.Handled || ent.Comp.State != HoomanState.Imitation || !_mobState.IsAlive(ent.Owner))
            return;
        if (args.Target == ent.Owner || !Exists(args.Target) || !HasComp<MobStateComponent>(args.Target))
            return;
        args.Handled = true;
        var comp = ent.Comp;
        var bola = Spawn(comp.BolaEntity, Transform(args.Target).Coordinates);
        if (!TryComp<EnsnaringComponent>(bola, out var ensnaring) || !_ensnare.TryEnsnare(args.Target, bola, ensnaring))
        {
            Del(bola);
            return;
        }
        if (comp.BolaSound != null)
            _audio.PlayPvs(comp.BolaSound, args.Target);
    }
    private void OnProjectileHit(Entity<HoomanSlowOnHitComponent> ent, ref ProjectileHitEvent args)
    {
        if (!HasComp<MobStateComponent>(args.Target) || _mobState.IsDead(args.Target))
            return;
        _movementEffects.TryAddMovementSpeedModDuration(args.Target, ent.Comp.Effect, ent.Comp.Duration, ent.Comp.Multiplier);
    }
}
