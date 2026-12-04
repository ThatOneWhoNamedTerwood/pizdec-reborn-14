using System.Linq;
using System.Numerics;
using Content.Server.DoAfter;
using Content.Server.NPC.Systems;
using Content.Shared.Damage;
using Content.Shared.DoAfter;
using Content.Shared.Body.Components;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.NPC;
using Content.Shared.PizReb.Boss;
using Content.Shared.Stunnable;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server.PizReb.Boss;

public sealed partial class TenHourBurstManSystem : EntitySystem
{
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private DoAfterSystem _doAfter = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private MovementSpeedModifierSystem _speed = default!;
    [Dependency] private NPCSystem _npc = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedGunSystem _gun = default!;
    [Dependency] private SharedMeleeWeaponSystem _melee = default!;
    [Dependency] private SharedPointLightSystem _light = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedStaminaSystem _stamina = default!;
    [Dependency] private ThrowingSystem _throwing = default!;

    private static readonly Color[] RgbCycle =
    {
        Color.Red,
        Color.Orange,
        Color.Yellow,
        Color.Lime,
        Color.Cyan,
        Color.Blue,
        Color.Purple,
    };

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<TenHourBurstManComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<TenHourBurstManComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<TenHourBurstManComponent, MobStateChangedEvent>(OnMobStateChanged);
        SubscribeLocalEvent<TenHourBurstManComponent, TwilightDoAfterEvent>(OnTwilightDoAfter);
        SubscribeLocalEvent<TenHourBurstManComponent, BossPhaseTransitionStartedEvent>(OnTransitionStarted);
        SubscribeLocalEvent<TenHourBurstManComponent, BossPhaseTransitionFinishedEvent>(OnTransitionFinished);
    }

    private void OnStartup(Entity<TenHourBurstManComponent> ent, ref ComponentStartup args)
    {
        ent.Comp.NextDecision = _timing.CurTime;
        RemComp<SlowOnDamageComponent>(ent.Owner);
        RemComp<BloodstreamComponent>(ent.Owner);
    }

    private void OnShutdown(Entity<TenHourBurstManComponent> ent, ref ComponentShutdown args)
    {
        RemoveStarPlatinumStand(ent.Comp);
    }

    private void OnTwilightDoAfter(Entity<TenHourBurstManComponent> ent, ref TwilightDoAfterEvent args)
    {
        var comp = ent.Comp;
        comp.TwilightDoAfter = null;
        if ((args.DoAfter != null && args.Cancelled) || comp.Ability != HbmAbility.Twilight)
            return;
        var now = _timing.CurTime;
        var coords = Transform(ent.Owner).Coordinates;
        Spawn(comp.TwilightEffect, coords);
        for (var i = 0; i < 3; i++)
        {
            var crack = Spawn("BossTwilightCracks", coords.Offset(_random.NextVector2(comp.TwilightRadius * 0.6f)));
            _transform.SetWorldRotation(crack, _random.NextAngle());
        }
        PlayBossSound(ent.Owner, comp.TwilightSound);
        var hits = 0;
        foreach (var other in _lookup.GetEntitiesInRange(Transform(ent.Owner).Coordinates, comp.TwilightRadius, LookupFlags.Dynamic))
        {
            if (!IsPlayerAlive(other))
                continue;
            hits++;
            ApplyDamage(other, "Blunt", comp.TwilightDamage, ent.Owner);
            _stun.TryKnockdown(other, comp.TwilightStun, true);
        }

        if (hits == 0)
        {
            // Missed the slam: stand still for a while, then finish in Update.
            comp.Step = 1;
            comp.StepTime = now + comp.TwilightMissStun;
            Freeze(ent.Owner, comp);
            return;
        }

        Finish(ent.Owner, comp, HbmAbility.Twilight, comp.TwilightCooldown, now);
    }

    private void OnMobStateChanged(Entity<TenHourBurstManComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Dead)
            return;
        CancelAbility(ent);
        if (ent.Comp.DeathSound != null)
            PlayBossSound(ent.Owner, ent.Comp.DeathSound);
    }

    private void OnTransitionStarted(Entity<TenHourBurstManComponent> ent, ref BossPhaseTransitionStartedEvent args)
    {
        CancelAbility(ent);
        _appearance.SetData(ent.Owner, TenHourBurstManVisuals.State, TenHourBurstManVisualState.Drink);
    }

    private void OnTransitionFinished(Entity<TenHourBurstManComponent> ent, ref BossPhaseTransitionFinishedEvent args)
    {
        _appearance.SetData(ent.Owner, TenHourBurstManVisuals.State, TenHourBurstManVisualState.Default);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<TenHourBurstManComponent, BossComponent>();
        while (query.MoveNext(out var uid, out var comp, out var boss))
        {
            if (TerminatingOrDeleted(uid))
                continue;
            if (!boss.Active || boss.Transitioning)
            {
                if (comp.Ability != HbmAbility.None)
                    CancelAbility((uid, comp));
                SleepNpc(uid);
                continue;
            }
            if (now < comp.StunnedUntil)
            {
                Freeze(uid, comp);
                continue;
            }
            if (comp.StunnedUntil != default)
            {
                comp.StunnedUntil = default;
                Unfreeze(uid, comp);
            }

            UpdateTarget(uid, comp, boss, now);
            if (comp.Target == null)
                continue;
            var target = comp.Target.Value;

            if (comp.Ability == HbmAbility.Holoparasite &&
                comp.StarPlatinumStand is { } stand &&
                !Deleted(stand))
            {
                var direction = _transform.GetWorldPosition(target) - _transform.GetWorldPosition(uid);
                if (direction.LengthSquared() < 0.001f)
                    direction = Vector2.Zero;
                else
                    direction = direction.Normalized();
                _transform.SetWorldPosition(stand, _transform.GetWorldPosition(uid) + direction * 0.8f);
            }

            if (comp.Ability == HbmAbility.None)
            {
                if (now >= comp.NextDecision)
                {
                    var distance = GetDistance(uid, target);
                    var ability = ChooseAbility(comp, boss, distance);
                    if (ability != HbmAbility.None)
                    {
                        StartAbility(uid, comp, ability, target, now);
                        continue;
                    }
                }
                continue;
            }
            UpdateAbility(uid, comp, target, now);
        }
    }

    private void UpdateTarget(EntityUid uid, TenHourBurstManComponent comp, BossComponent boss, TimeSpan now)
    {
        if (comp.Target != null)
        {
            var current = comp.Target.Value;
            if (!Exists(current) || !IsPlayerAlive(current) || GetDistance(uid, current) > comp.AggroRange)
                comp.Target = null;
        }
        if (comp.Target == null)
        {
            EntityUid? best = null;
            var bestDistance = float.MaxValue;
            foreach (var other in _lookup.GetEntitiesInRange(Transform(uid).Coordinates, comp.AggroRange, LookupFlags.Dynamic))
            {
                if (!IsPlayerAlive(other))
                    continue;
                var distance = GetDistance(uid, other);
                if (distance >= bestDistance)
                    continue;
                bestDistance = distance;
                best = other;
            }
            comp.Target = best;
        }
        if (comp.Target == null)
            return;
        var position = _transform.GetWorldPosition(comp.Target.Value);
        comp.History.Add((now, position));
        while (comp.History.Count > 0 && now - comp.History[0].Time > TimeSpan.FromSeconds(1))
            comp.History.RemoveAt(0);
    }

    private bool IsPlayerAlive(EntityUid uid)
    {
        if (!HasComp<ActorComponent>(uid))
            return false;
        if (!TryComp<MobStateComponent>(uid, out var mobState))
            return false;
        return _mobState.IsAlive(uid, mobState);
    }


    private float GetDistance(EntityUid a, EntityUid b)
    {
        var aPos = _transform.GetWorldPosition(a);
        var bPos = _transform.GetWorldPosition(b);
        return (aPos - bPos).Length();
    }

    private bool Ready(TenHourBurstManComponent comp, HbmAbility ability, TimeSpan now)
    {
        return !comp.Cooldowns.TryGetValue(ability, out var ready) || now >= ready;
    }

    private HbmAbility ChooseAbility(TenHourBurstManComponent comp, BossComponent boss, float distance)
    {
        var now = _timing.CurTime;
        var options = new List<HbmAbility>();
        if (distance <= comp.DarkheartRange && Ready(comp, HbmAbility.Darkheart, now))
            options.Add(HbmAbility.Darkheart);
        if (comp.VampirismEnabled && distance <= comp.VampirismRange && Ready(comp, HbmAbility.Vampirism, now))
            options.Add(HbmAbility.Vampirism);
        if (boss.Phase >= 1 && distance <= comp.StrongLeftRange && Ready(comp, HbmAbility.StrongLeft, now))
            options.Add(HbmAbility.StrongLeft);
        if (distance <= comp.TwilightRange && Ready(comp, HbmAbility.Twilight, now))
            options.Add(HbmAbility.Twilight);
        if (distance <= comp.HoloparasiteRange && Ready(comp, HbmAbility.Holoparasite, now))
            options.Add(HbmAbility.Holoparasite);
        if (distance >= comp.ShotgunMinRange && distance <= comp.ShotgunMaxRange && Ready(comp, HbmAbility.Shotgun, now))
            options.Add(HbmAbility.Shotgun);
        if (boss.Phase >= 1 && distance >= comp.GrandValleyMinRange && distance <= comp.GrandValleyMaxRange &&
            Ready(comp, HbmAbility.GrandValley, now))
            options.Add(HbmAbility.GrandValley);
        if (options.Count == 0)
            return HbmAbility.None;
        if (options.Count > 1)
            options.Remove(comp.LastAbility);
        if (options.Count == 0)
            return HbmAbility.None;
        return _random.Pick(options);
    }

    private void StartAbility(EntityUid uid, TenHourBurstManComponent comp, HbmAbility ability, EntityUid target, TimeSpan now)
    {
        comp.Ability = ability;
        comp.Target = target;
        comp.Step = 0;
        comp.DashesLeft = 0;
        comp.ShotsLeft = 0;
        comp.DashHit = false;
        comp.AbilityHit = false;
        if (ability is HbmAbility.Darkheart
            or HbmAbility.Twilight
            or HbmAbility.Vampirism
            or HbmAbility.Shotgun
            or HbmAbility.GrandValley)
            Freeze(uid, comp);
        switch (ability)
        {
            case HbmAbility.Darkheart:
                SetState(uid, TenHourBurstManVisualState.Darkheart);
                comp.DashesLeft = comp.DarkheartDashes;
                comp.StepTime = now;
                if (comp.DarkheartSound != null)
                    PlayBossSound(uid, comp.DarkheartSound);
                break;
            case HbmAbility.Twilight:
                SetState(uid, TenHourBurstManVisualState.PeaceForAll);
                comp.Step = 0;
                comp.StepTime = now + comp.TwilightDelay;
                if (_doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, uid, comp.TwilightDelay, new TwilightDoAfterEvent(), uid)
                {
                    BreakOnMove = false,
                    BreakOnDamage = false,
                    NeedHand = false,
                }, out var twilightId))
                    comp.TwilightDoAfter = twilightId;
                break;
            case HbmAbility.Holoparasite:
                SetState(uid, TenHourBurstManVisualState.Default);
                comp.HitsLeft = comp.StarPlatinumHits;
                comp.StepTime = now + comp.StarPlatinumGap;
                SpawnStarPlatinumStand(uid, comp, target);
                if (comp.HoloparasiteSound != null)
                    PlayBossSound(uid, comp.HoloparasiteSound);
                break;
            case HbmAbility.Vampirism:
                SetState(uid, TenHourBurstManVisualState.Default);
                SetGlow(uid, Color.Red, 0.6f);
                comp.LockedTarget = target;
                comp.DashesLeft = bossPhase(comp) ? comp.VampirismDashesPhase2 : comp.VampirismDashes;
                BeginVampirismAttempt(uid, comp, target, now);
                if (comp.VampirismSound != null)
                    PlayBossSound(uid, comp.VampirismSound);
                break;
            case HbmAbility.Shotgun:
                SetState(uid, TenHourBurstManVisualState.Shotgun);
                comp.ShotsLeft = comp.ShotgunShots;
                comp.StepTime = now;
                if (comp.ShotgunEquipSound != null)
                    PlayBossSound(uid, comp.ShotgunEquipSound);
                break;
            case HbmAbility.GrandValley:
                SetState(uid, TenHourBurstManVisualState.Default);
                SetGlow(uid, Color.Purple, 0.8f);
                comp.ShotsLeft = comp.GrandValleyShots;
                comp.StepTime = now;
                if (comp.GrandValleySound != null)
                    PlayBossSound(uid, comp.GrandValleySound);
                break;
            case HbmAbility.StrongLeft:
                SetState(uid, TenHourBurstManVisualState.Default);
                comp.StepTime = now + comp.StrongLeftChase;
                break;
        }
    }

    private void UpdateAbility(EntityUid uid, TenHourBurstManComponent comp, EntityUid target, TimeSpan now)
    {
        if (comp.Ability == HbmAbility.Vampirism && comp.LockedTarget != null &&
            Exists(comp.LockedTarget.Value) && IsPlayerAlive(comp.LockedTarget.Value))
            target = comp.LockedTarget.Value;

        var distance = GetDistance(uid, target);
        switch (comp.Ability)
        {
            case HbmAbility.Darkheart:
                if (!comp.DashHit && distance <= comp.DashHitRange)
                {
                    comp.DashHit = true;
                    ApplyDamage(target, "Slash", comp.DarkheartDamage, uid);
                    Heal(uid, "Slash", comp.DarkheartHeal);
                    if (comp.DarkheartSound != null)
                        PlayBossSound(uid, comp.DarkheartSound);
                }
                if (now < comp.StepTime)
                    break;
                if (comp.DashesLeft > 0)
                {
                    Dash(uid, comp, target, comp.DarkheartSpeed);
                    comp.DashesLeft--;
                    comp.DashHit = false;
                    comp.StepTime = now + comp.DarkheartGap;
                }
                else
                {
                    Finish(uid, comp, HbmAbility.Darkheart, comp.DarkheartCooldown, now);
                }
                break;
            case HbmAbility.Twilight:
                if (comp.Step == 1 && now >= comp.StepTime)
                    Finish(uid, comp, HbmAbility.Twilight, comp.TwilightCooldown, now);
                break;
            case HbmAbility.Holoparasite:
                if (now < comp.StepTime)
                    break;
                if (comp.HitsLeft > 0)
                {
                    if (comp.StarPlatinumStand is { } stand &&
                        !Deleted(stand) &&
                        TryComp<MeleeWeaponComponent>(stand, out var standMelee))
                    {
                        _melee.AttemptLightAttack(stand, stand, standMelee, target);
                    }
                    comp.HitsLeft--;
                    comp.StepTime = now + comp.StarPlatinumGap;
                    break;
                }
                Finish(uid, comp, HbmAbility.Holoparasite, comp.HoloparasiteCooldown, now);
                break;
            case HbmAbility.Vampirism:
                if (comp.VampirismStep == 0)
                {
                    // Freeze the marker during the last 0.1 s so the target can react.
                    if (comp.StepTime - now > TimeSpan.FromSeconds(0.1))
                    {
                        comp.LockedPoint = _transform.GetWorldPosition(target);
                        if (comp.VampirismMarkerEntity is { } marker && !Deleted(marker))
                            _transform.SetCoordinates(marker, Transform(target).Coordinates);
                    }

                    if (now < comp.StepTime)
                        break;

                    ClearVampirismMarker(comp);
                    comp.VampirismStep = 1;
                    comp.DashHit = false;
                    comp.StepTime = now + TimeSpan.FromSeconds(0.45);
                    DashToPoint(uid, comp.LockedPoint, comp.VampirismSpeed);
                    break;
                }

                if (comp.VampirismStep == 1)
                {
                    if (!comp.DashHit && distance <= comp.DashHitRange)
                    {
                        comp.DashHit = true;
                        comp.AbilityHit = true;
                        GrabIntoDarkness(uid, target);
                        Finish(uid, comp, HbmAbility.Vampirism, comp.VampirismCooldown, now);
                        break;
                    }

                    if (now < comp.StepTime)
                        break;

                    comp.DashesLeft--;
                    comp.VampirismStep = 0;
                    if (comp.DashesLeft > 0)
                    {
                        BeginVampirismAttempt(uid, comp, comp.LockedTarget ?? target, now);
                    }
                    else
                    {
                        comp.VampirismStep = 2;
                        comp.StepTime = now + comp.VampirismMissTime;
                        comp.StunnedUntil = comp.StepTime;
                        Freeze(uid, comp);
                    }
                    break;
                }

                if (now >= comp.StepTime)
                    Finish(uid, comp, HbmAbility.Vampirism, comp.VampirismCooldown, now);
                break;
            case HbmAbility.Shotgun:
                if (now < comp.StepTime)
                    break;
                if (comp.ShotsLeft > 0)
                {
                    Shoot(uid, target, comp.ShotgunProjectile, comp.ShotgunProjectileSpeed, comp.ShotgunPellets, comp.ShotgunSpread);
                    PlayBossSound(uid, comp.ShotgunSound);
                    comp.ShotsLeft--;
                    comp.StepTime = now + (bossPhase(comp) ? comp.ShotgunGapPhase2 : comp.ShotgunGap);
                }
                else
                {
                    Finish(uid, comp, HbmAbility.Shotgun, comp.ShotgunCooldown, now);
                }
                break;
            case HbmAbility.GrandValley:
                var color = RgbCycle[(int)((now.TotalSeconds * 12) % RgbCycle.Length)];
                SetGlow(uid, color, 0.9f);
                if (now < comp.StepTime)
                    break;
                if (comp.ShotsLeft > 0)
                {
                    ShootAt(uid, GetLaggedPosition(comp, target), comp.GrandValleyProjectile, comp.GrandValleyProjectileSpeed);
                    comp.ShotsLeft--;
                    comp.StepTime = now + comp.GrandValleyGap;
                }
                else
                {
                    Finish(uid, comp, HbmAbility.GrandValley, comp.GrandValleyCooldown, now);
                }
                break;
            case HbmAbility.StrongLeft:
                if (distance <= comp.StrongLeftRange)
                {
                    ApplyDamage(target, "Blunt", comp.StrongLeftDamage, uid);
                    _stun.TryKnockdown(target, comp.StrongLeftStun, true);
                    var direction = _transform.GetWorldPosition(target) - _transform.GetWorldPosition(uid);
                    if (direction.LengthSquared() > 0.001f)
                        _throwing.TryThrow(target, direction.Normalized(), comp.StrongLeftPush, uid, pushbackRatio: 0f);
                    if (comp.StrongLeftSound != null)
                        PlayBossSound(uid, comp.StrongLeftSound);
                    Finish(uid, comp, HbmAbility.StrongLeft, comp.StrongLeftCooldown, now);
                    break;
                }
                if (now >= comp.StepTime)
                {
                    Finish(uid, comp, HbmAbility.StrongLeft, comp.StrongLeftCooldown, now);
                    break;
                }
                break;
        }
    }

    private void Finish(EntityUid uid, TenHourBurstManComponent comp, HbmAbility ability, TimeSpan cooldown, TimeSpan now)
    {
        comp.Cooldowns[ability] = now + cooldown;
        comp.LastAbility = ability;
        ClearVampirismMarker(comp);
        comp.Ability = HbmAbility.None;
        comp.LockedTarget = null;
        comp.NextDecision = now + comp.AbilityGap;
        SetState(uid, TenHourBurstManVisualState.Default);
        SetGlow(uid, Color.White, 0f);
        Unfreeze(uid, comp);
        if (ability == HbmAbility.Holoparasite)
            RemoveStarPlatinumStand(comp);
        if (ability is HbmAbility.GrandValley or HbmAbility.StrongLeft)
        {
            comp.StunnedUntil = now + TimeSpan.FromSeconds(2);
            Freeze(uid, comp);
        }
    }

    private void CancelAbility(Entity<TenHourBurstManComponent> ent)
    {
        var comp = ent.Comp;
        RemoveStarPlatinumStand(comp);
        ClearVampirismMarker(comp);
        comp.LockedTarget = null;
        comp.VampirismStep = 0;
        comp.Ability = HbmAbility.None;
        comp.Step = 0;
        Unfreeze(ent.Owner, comp);
        if (comp.TwilightDoAfter != null)
        {
            _doAfter.Cancel(comp.TwilightDoAfter);
            comp.TwilightDoAfter = null;
        }
        WakeNpc(ent.Owner);
        SetState(ent.Owner, TenHourBurstManVisualState.Default);
        SetGlow(ent.Owner, Color.White, 0f);
        RestoreSpeed(ent.Owner, comp);
    }

    private void PlayBossSound(EntityUid uid, SoundSpecifier? sound)
    {
        if (sound == null)
            return;
        _audio.PlayGlobal(sound, Filter.Pvs(uid), recordReplay: false, new AudioParams().WithVolume(-3f));
    }
    private void Freeze(EntityUid uid, TenHourBurstManComponent comp)
    {
        if (comp.Frozen || !TryComp<MovementSpeedModifierComponent>(uid, out var movement))
            return;
        comp.StoredWalk = movement.BaseWalkSpeed;
        comp.StoredSprint = movement.BaseSprintSpeed;
        _speed.ChangeBaseSpeed(uid, 0f, 0f, movement.BaseAcceleration);
        comp.Frozen = true;
    }

    private void Unfreeze(EntityUid uid, TenHourBurstManComponent comp)
    {
        if (!comp.Frozen)
            return;
        if (TryComp<MovementSpeedModifierComponent>(uid, out var movement))
            _speed.ChangeBaseSpeed(uid, comp.StoredWalk, comp.StoredSprint, movement.BaseAcceleration);
        comp.Frozen = false;
        comp.StoredWalk = 0f;
        comp.StoredSprint = 0f;
    }

    private void SleepNpc(EntityUid uid)
    {
        if (TerminatingOrDeleted(uid))
            return;
        if (HasComp<ActiveNPCComponent>(uid))
            _npc.SleepNPC(uid);
    }

    private void WakeNpc(EntityUid uid)
    {
        if (TerminatingOrDeleted(uid))
            return;
        if (TryComp<MobStateComponent>(uid, out var mobState) && !_mobState.IsAlive(uid, mobState))
            return;
        if (!HasComp<ActiveNPCComponent>(uid))
            _npc.WakeNPC(uid);
    }
    private void SetState(EntityUid uid, TenHourBurstManVisualState state)
    {
        _appearance.SetData(uid, TenHourBurstManVisuals.State, state);
    }

    private void ApplySpeed(EntityUid uid, TenHourBurstManComponent comp, float factor, TimeSpan now)
    {
        if (!TryComp<MovementSpeedModifierComponent>(uid, out var movement))
            return;
        comp.StoredWalk = movement.BaseWalkSpeed;
        comp.StoredSprint = movement.BaseSprintSpeed;
        _speed.ChangeBaseSpeed(uid, comp.StoredWalk * factor, comp.StoredSprint * factor, movement.BaseAcceleration);
    }

    private void RestoreSpeed(EntityUid uid, TenHourBurstManComponent comp)
    {
        if (comp.StoredWalk <= 0f || !TryComp<MovementSpeedModifierComponent>(uid, out var movement))
            return;
        _speed.ChangeBaseSpeed(uid, comp.StoredWalk, comp.StoredSprint, movement.BaseAcceleration);
        comp.StoredWalk = 0f;
        comp.StoredSprint = 0f;
    }

    private void SetGlow(EntityUid uid, Color color, float energy)
    {
        var light = EnsureComp<PointLightComponent>(uid);
        _light.SetColor(uid, color, light);
        _light.SetEnergy(uid, energy, light);
        _light.SetEnabled(uid, energy > 0f, light);
    }

    private void Dash(EntityUid uid, TenHourBurstManComponent comp, EntityUid target, float speed)
    {
        var position = GetLaggedPosition(comp, target);
        var bossPosition = _transform.GetWorldPosition(uid);
        var direction = position - bossPosition;
        if (direction.LengthSquared() < 0.0001f)
            return;
        _throwing.TryThrow(uid, direction, speed, pushbackRatio: 0f, recoil: false, animated: false,
            playSound: false, doSpin: false);
    }

    private Vector2 GetLaggedPosition(TenHourBurstManComponent comp, EntityUid target)
    {
        var wanted = _timing.CurTime - comp.TargetLag;
        var result = _transform.GetWorldPosition(target);
        foreach (var (time, position) in comp.History)
        {
            if (time > wanted)
                break;
            result = position;
        }
        return result;
    }

    private void Shoot(EntityUid uid, EntityUid target, EntProtoId projectile, float speed, int pellets = 1, float spread = 0f)
    {
        var bossPosition = _transform.GetWorldPosition(uid);
        var targetPosition = _transform.GetWorldPosition(target);
        var direction = targetPosition - bossPosition;
        if (direction.LengthSquared() < 0.0001f)
            return;
        var coords = Transform(uid).Coordinates;
        var baseAngle = Angle.FromWorldVec(direction);
        var count = Math.Max(pellets, 1);
        for (var i = 0; i < count; i++)
        {
            var offset = spread <= 0f ? Angle.Zero : Angle.FromDegrees(_random.NextFloat(-spread, spread));
            var pelletDirection = (baseAngle + offset).ToWorldVec();
            var projectileUid = Spawn(projectile, coords);
            _gun.ShootProjectile(projectileUid, pelletDirection, Vector2.Zero, null, uid, speed);
        }
    }

    private void SpawnStarPlatinumStand(EntityUid uid, TenHourBurstManComponent comp, EntityUid target)
    {
        RemoveStarPlatinumStand(comp);
        var stand = Spawn(comp.StarPlatinumProto, Transform(uid).Coordinates);
        comp.StarPlatinumStand = stand;

        var direction = _transform.GetWorldPosition(target) - _transform.GetWorldPosition(uid);
        if (direction.LengthSquared() < 0.001f)
            direction = new Vector2(1f, 0f);
        direction = direction.Normalized();

        _transform.SetWorldPosition(stand, _transform.GetWorldPosition(uid) + direction * 0.8f);
    }

    private void RemoveStarPlatinumStand(TenHourBurstManComponent comp)
    {
        if (comp.StarPlatinumStand != null && !Deleted(comp.StarPlatinumStand.Value))
            Del(comp.StarPlatinumStand.Value);
        comp.StarPlatinumStand = null;
    }

    private bool bossPhase(TenHourBurstManComponent comp)
    {
        return TryComp<BossComponent>(comp.Owner, out var boss) && boss.Phase >= 1;
    }

    private void BeginVampirismAttempt(EntityUid uid, TenHourBurstManComponent comp, EntityUid target, TimeSpan now)
    {
        comp.VampirismStep = 0;
        comp.LockedPoint = _transform.GetWorldPosition(target);
        comp.StepTime = now + (bossPhase(comp) ? comp.VampirismWindupPhase2 : comp.VampirismWindup);
        ClearVampirismMarker(comp);
        comp.VampirismMarkerEntity = Spawn(comp.VampirismMarker, Transform(target).Coordinates);
    }

    private void ClearVampirismMarker(TenHourBurstManComponent comp)
    {
        if (comp.VampirismMarkerEntity is { } marker && !Deleted(marker))
            Del(marker);
        comp.VampirismMarkerEntity = null;
    }

    private void DashToPoint(EntityUid uid, Vector2 point, float speed)
    {
        var direction = point - _transform.GetWorldPosition(uid);
        if (direction.LengthSquared() < 0.0001f)
            return;
        _throwing.TryThrow(uid, direction, speed, pushbackRatio: 0f, recoil: false, animated: false,
            playSound: false, doSpin: false);
    }

    private void ShootAt(EntityUid uid, Vector2 targetPosition, EntProtoId projectile, float speed, int pellets = 1, float spread = 0f)
    {
        var bossPosition = _transform.GetWorldPosition(uid);
        var direction = targetPosition - bossPosition;
        if (direction.LengthSquared() < 0.0001f)
            return;
        var coords = Transform(uid).Coordinates;
        var baseAngle = Angle.FromWorldVec(direction);
        var count = Math.Max(pellets, 1);
        for (var i = 0; i < count; i++)
        {
            var offset = spread <= 0f ? Angle.Zero : Angle.FromDegrees(_random.NextFloat(-spread, spread));
            var pelletDirection = (baseAngle + offset).ToWorldVec();
            var projectileUid = Spawn(projectile, coords);
            _gun.ShootProjectile(projectileUid, pelletDirection, Vector2.Zero, null, uid, speed);
        }
    }

    private void GrabIntoDarkness(EntityUid boss, EntityUid victim)
    {
        var bossXform = Transform(boss);
        var query = EntityQueryEnumerator<BossDarknessComponent, TransformComponent>();
        while (query.MoveNext(out _, out _, out var xform))
        {
            if (xform.MapID != bossXform.MapID)
                continue;
            _transform.SetCoordinates(victim, xform.Coordinates);
            return;
        }

        // No darkness on the map: don't delete the player, just hurt them badly.
        ApplyDamage(victim, "Blunt", 80f, boss);
    }

    private void ApplyDamage(EntityUid target, string type, float amount, EntityUid? origin)
    {
        var damage = new DamageSpecifier();
        damage.DamageDict[type] = FixedPoint2.New(amount);
        _damageable.TryChangeDamage(target, damage, origin: origin);
    }

    private void Heal(EntityUid target, string type, float amount)
    {
        var damage = new DamageSpecifier();
        damage.DamageDict[type] = -FixedPoint2.New(amount);
        _damageable.TryChangeDamage(target, damage, ignoreResistances: true);
    }
}
















