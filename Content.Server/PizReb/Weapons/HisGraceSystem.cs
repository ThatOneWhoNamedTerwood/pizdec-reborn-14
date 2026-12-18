using Content.Shared.Actions;
using Content.Shared.Actions.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.Gibbing;
using Content.Shared.Hands;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Humanoid;
using Content.Shared.IdentityManagement;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Components;
using Content.Shared.Interaction.Events;
using Content.Shared.Item;
using Content.Shared.Item.ItemToggle;
using Content.Shared.Item.ItemToggle.Components;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.PizReb.Weapons;
using Content.Shared.Popups;
using Content.Shared.Stunnable;
using Content.Shared.Tag;
using Content.Shared.Toggleable;
using Content.Shared.Verbs;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;
using Robust.Server.Player;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
namespace Content.Server.PizReb.Weapons;
public sealed partial class HisGraceSystem : EntitySystem
{
    private static readonly ProtoId<TagPrototype> StunImmuneTag = "StunImmune";
    private static readonly ProtoId<TagPrototype> SlowImmuneTag = "SlowImmune";
    private static readonly Color AwakeColor = Color.FromHex("#6BFF9E");
    private static readonly Color HungryColor = Color.FromHex("#FFB347");
    private static readonly Color StarvingColor = Color.FromHex("#FF4D4D");
    [Dependency] private ActionContainerSystem _actionContainer = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private GibbingSystem _gibbing = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedItemSystem _item = default!;
    [Dependency] private SharedPointLightSystem _light = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private TagSystem _tags = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private ItemToggleSystem _toggle = default!;
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<HisGraceComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<HisGraceComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<HisGraceComponent, UseInHandEvent>(OnUseInHand);
        SubscribeLocalEvent<HisGraceComponent, GetVerbsEvent<ActivationVerb>>(OnGetActivationVerb);
        SubscribeLocalEvent<HisGraceComponent, ItemToggledEvent>(OnToggled);
        SubscribeLocalEvent<HisGraceComponent, GotUnequippedHandEvent>(OnUnequippedHand);
        SubscribeLocalEvent<HisGraceComponent, GetItemActionsEvent>(OnGetItemActions);
        SubscribeLocalEvent<HisGraceComponent, ToggleActionEvent>(OnToggleMusicAction);
        SubscribeLocalEvent<HisGraceComponent, GetMeleeDamageEvent>(OnGetMeleeDamage);
        SubscribeLocalEvent<HisGraceComponent, MeleeHitEvent>(OnMeleeHit);
        SubscribeLocalEvent<HisGraceComponent, AfterInteractEvent>(OnAfterInteract);
        SubscribeLocalEvent<HisGraceComponent, HisGraceFeedDoAfterEvent>(OnFeedDoAfter);
        SubscribeLocalEvent<HisGraceComponent, ExaminedEvent>(OnExamined);
    }
    private void OnMapInit(Entity<HisGraceComponent> ent, ref MapInitEvent args)
    {
        EnsureMusicAction(ent);
        ApplyVisuals(ent);
    }
    private void OnShutdown(Entity<HisGraceComponent> ent, ref ComponentShutdown args)
    {
        StopMusic(ent);
        var owner = ent.Comp.BoundOwner;
        if (owner is { } ownerUid && Exists(ownerUid))
        {
            RemoveMusicAction(ent, ownerUid);
            ReleaseWard(ownerUid);
        }
    }
    private void OnUseInHand(Entity<HisGraceComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled)
            return;
        args.Handled = true;
        TryAwaken(ent, args.User);
    }
    private void OnGetActivationVerb(Entity<HisGraceComponent> ent, ref GetVerbsEvent<ActivationVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract || !args.CanComplexInteract || args.Hands == null || args.Using != ent.Owner)
            return;
        if (_toggle.IsActivated(ent.Owner))
            return;
        var user = args.User;
        args.Verbs.Add(new ActivationVerb
        {
            Text = Loc.GetString("his-grace-awaken-verb"),
            Act = () => TryAwaken(ent, user),
        });
    }
    private void TryAwaken(Entity<HisGraceComponent> ent, EntityUid user)
    {
        if (_toggle.IsActivated(ent.Owner))
        {
            _popup.PopupEntity(Loc.GetString("his-grace-already-awake"), ent.Owner, user, PopupType.MediumCaution);
            return;
        }
        if (!TryGetHolder(ent.Owner, out var holder) || holder != user)
        {
            _popup.PopupEntity(Loc.GetString("his-grace-not-held"), ent.Owner, user, PopupType.SmallCaution);
            return;
        }
        _toggle.TryActivate(ent.Owner, user, predicted: false);
    }
    private void OnToggled(Entity<HisGraceComponent> ent, ref ItemToggledEvent args)
    {
        if (!args.Activated)
        {
            Cleanup(ent);
            return;
        }
        if (!TryGetHolder(ent.Owner, out var holder))
        {
            _toggle.TryDeactivate(ent.Owner, args.User, predicted: false, showPopup: false);
            return;
        }
        ent.Comp.BoundOwner = holder;
        var unremoveable = EnsureComp<UnremoveableComponent>(ent.Owner);
        unremoveable.DeleteOnDrop = false;
        Dirty(ent.Owner, unremoveable);
        ApplyWard(holder);
        ent.Comp.NextMeal = _timing.CurTime + TimeSpan.FromSeconds(CurrentFeedInterval(ent.Comp));
        ent.Comp.NextHeal = _timing.CurTime;
        ent.Comp.Stage = HisGraceState.Awake;
        AnnounceAwake(ent, holder);
        ApplyVisuals(ent);
        if (ent.Comp.Consumed >= ent.Comp.MusicThreshold)
        {
            GrantMusicAction(ent, holder);
            if (ent.Comp.MusicEnabled)
                TryStartMusic(ent, holder);
        }
    }
    private void OnUnequippedHand(Entity<HisGraceComponent> ent, ref GotUnequippedHandEvent args)
    {
        if (_toggle.IsActivated(ent.Owner))
            _toggle.TryDeactivate(ent.Owner, predicted: false, showPopup: false);
    }
    private void Cleanup(Entity<HisGraceComponent> ent)
    {
        StopMusic(ent);
        var owner = ent.Comp.BoundOwner;
        if (owner is { } ownerUid && Exists(ownerUid))
        {
            RemoveMusicAction(ent, ownerUid);
            ReleaseWard(ownerUid);
        }
        RemComp<UnremoveableComponent>(ent.Owner);
        ent.Comp.BoundOwner = null;
        ent.Comp.Stage = HisGraceState.Dormant;
        ApplyVisuals(ent);
    }
    private void PutToSleep(Entity<HisGraceComponent> ent)
    {
        var owner = ent.Comp.BoundOwner;
        _toggle.TryDeactivate(ent.Owner, predicted: false, showPopup: false);
        if (owner is { } ownerUid && Exists(ownerUid) && TryComp<HandsComponent>(ownerUid, out var hands) && _hands.IsHolding((ownerUid, hands), ent.Owner))
            _hands.TryDrop(ownerUid, ent.Owner, checkActionBlocker: false);
    }
    private void DevourOwner(Entity<HisGraceComponent> ent, EntityUid owner)
    {
        var ownerName = Identity.Name(owner, EntityManager);
        _popup.PopupEntity(Loc.GetString("his-grace-devour-owner-self"), ent.Owner, owner, PopupType.LargeCaution);
        _popup.PopupEntity(Loc.GetString("his-grace-devour-owner-others", ("user", ownerName)), ent.Owner, Filter.PvsExcept(owner), true, PopupType.LargeCaution);
        if (ent.Comp.OwnerDevourSound != null)
            _audio.PlayPvs(ent.Comp.OwnerDevourSound, ent.Owner);
        PutToSleep(ent);
        if (Exists(owner))
            _damageable.TryChangeDamage(owner, ent.Comp.OwnerDevourDamage, ignoreResistances: true, origin: ent.Owner);
    }
    private void AnnounceAwake(Entity<HisGraceComponent> ent, EntityUid owner)
    {
        var ownerName = Identity.Name(owner, EntityManager);
        _popup.PopupEntity(Loc.GetString("his-grace-awake-self"), ent.Owner, owner, PopupType.LargeCaution);
        _popup.PopupEntity(Loc.GetString("his-grace-awake-others", ("user", ownerName)), ent.Owner, Filter.PvsExcept(owner), true, PopupType.MediumCaution);
    }
    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<HisGraceComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (!_toggle.IsActivated(uid))
                continue;
            var ent = new Entity<HisGraceComponent>(uid, comp);
            if (comp.BoundOwner is not { } owner || !Exists(owner) || !TryGetHolder(uid, out var holder) || holder != owner)
            {
                PutToSleep(ent);
                continue;
            }
            if (_mobState.IsDead(owner))
            {
                PutToSleep(ent);
                continue;
            }
            if (now >= comp.NextHeal)
            {
                comp.NextHeal = now + TimeSpan.FromSeconds(comp.HealInterval);
                _damageable.TryChangeDamage(owner, comp.Heal, ignoreResistances: true, interruptsDoAfters: false, origin: uid);
            }
            var remaining = comp.NextMeal - now;
            if (remaining <= TimeSpan.Zero)
            {
                DevourOwner(ent, owner);
                continue;
            }
            var interval = CurrentFeedInterval(comp);
            var ratio = interval > 0f ? (float)(remaining.TotalSeconds / interval) : 0f;
            var stage = ratio > comp.HungryThreshold ? HisGraceState.Awake : ratio > comp.StarvingThreshold ? HisGraceState.Hungry : HisGraceState.Starving;
            if (stage != comp.Stage)
                SetStage(ent, stage, owner);
            if (comp.MusicStream is { } stream && !Exists(stream))
                comp.MusicStream = null;
            if (comp.Consumed >= comp.MusicThreshold && comp.MusicEnabled && comp.MusicStream == null)
                TryStartMusic(ent, owner);
        }
    }
    private float CurrentFeedInterval(HisGraceComponent comp)
    {
        return MathF.Max(comp.MinFeedInterval, comp.FeedInterval - comp.FeedIntervalStep * comp.Consumed);
    }
    private void SetStage(Entity<HisGraceComponent> ent, HisGraceState stage, EntityUid owner)
    {
        if (ent.Comp.Stage == stage)
            return;
        ent.Comp.Stage = stage;
        ApplyVisuals(ent);
        if (stage == HisGraceState.Hungry)
        {
            _popup.PopupEntity(Loc.GetString("his-grace-hungry"), ent.Owner, owner, PopupType.MediumCaution);
            if (ent.Comp.HungerWarningSound != null)
                _audio.PlayPvs(ent.Comp.HungerWarningSound, ent.Owner);
        }
        else if (stage == HisGraceState.Starving)
        {
            _popup.PopupEntity(Loc.GetString("his-grace-starving"), ent.Owner, owner, PopupType.LargeCaution);
            if (ent.Comp.HungerWarningSound != null)
                _audio.PlayPvs(ent.Comp.HungerWarningSound, ent.Owner, ent.Comp.HungerWarningSound.Params.AddVolume(4f));
        }
    }
    private void ApplyVisuals(Entity<HisGraceComponent> ent)
    {
        var awake = _toggle.IsActivated(ent.Owner);
        var stage = awake ? ent.Comp.Stage : HisGraceState.Dormant;
        _appearance.SetData(ent.Owner, HisGraceVisuals.State, stage);
        var prefix = stage switch
        {
            HisGraceState.Dormant => null,
            HisGraceState.Starving => "starving",
            _ => "awake",
        };
        _item.SetHeldPrefix(ent.Owner, prefix);
        if (!_light.TryGetLight(ent.Owner, out var light))
            return;
        if (stage == HisGraceState.Dormant)
        {
            _light.SetEnabled(ent.Owner, false, light);
            return;
        }
        _light.SetEnabled(ent.Owner, true, light);
        _light.SetColor(ent.Owner, GetStageColor(stage), light);
    }
    private static Color GetStageColor(HisGraceState stage)
    {
        return stage switch
        {
            HisGraceState.Hungry => HungryColor,
            HisGraceState.Starving => StarvingColor,
            _ => AwakeColor,
        };
    }
    private static Color GetHungerColor(HisGraceComponent comp, float ratio)
    {
        if (ratio <= comp.StarvingThreshold)
            return StarvingColor;
        if (ratio <= comp.HungryThreshold)
        {
            var t = (ratio - comp.StarvingThreshold) / MathF.Max(0.001f, comp.HungryThreshold - comp.StarvingThreshold);
            return Color.InterpolateBetween(StarvingColor, HungryColor, Math.Clamp(t, 0f, 1f));
        }
        var high = (ratio - comp.HungryThreshold) / MathF.Max(0.001f, 1f - comp.HungryThreshold);
        return Color.InterpolateBetween(HungryColor, AwakeColor, Math.Clamp(high, 0f, 1f));
    }
    private bool TryGetHolder(EntityUid item, out EntityUid holder)
    {
        holder = default;
        var parent = Transform(item).ParentUid;
        if (!TryComp<HandsComponent>(parent, out var hands))
            return false;
        if (!_hands.IsHolding((parent, hands), item))
            return false;
        holder = parent;
        return true;
    }
    private void OnGetMeleeDamage(Entity<HisGraceComponent> ent, ref GetMeleeDamageEvent args)
    {
        if (!_toggle.IsActivated(ent.Owner) || ent.Comp.BonusDamage <= 0)
            return;
        args.Damage += ent.Comp.DamagePerBonusPoint * (float)ent.Comp.BonusDamage;
    }
    private static float GetBaseDamage(EntityUid uid, IEntityManager entMan)
    {
        return entMan.TryGetComponent<MeleeWeaponComponent>(uid, out var melee) ? melee.Damage.GetTotal().Float() : 0f;
    }
    private static float GetCurrentDamage(HisGraceComponent comp, EntityUid uid, IEntityManager entMan)
    {
        return MathF.Min(comp.MaxDamage, GetBaseDamage(uid, entMan) + comp.BonusDamage);
    }
    private static int GetFeedBonus(HisGraceComponent comp, bool humanoid, float currentDamage)
    {
        if (!humanoid)
            return comp.OtherFeedBonus;
        if (currentDamage > comp.VeryHighDamageThreshold)
            return comp.VeryHighHumanoidBonus;
        if (currentDamage > comp.HighDamageThreshold)
            return comp.HighDamageHumanoidBonus;
        return comp.HumanoidFeedBonus;
    }
    private void AddFeedBonus(Entity<HisGraceComponent> ent, bool humanoid)
    {
        var current = GetCurrentDamage(ent.Comp, ent.Owner, EntityManager);
        var bonus = GetFeedBonus(ent.Comp, humanoid, current);
        if (bonus <= 0)
            return;
        var baseDamage = GetBaseDamage(ent.Owner, EntityManager);
        var maxBonus = Math.Max(0, (int)MathF.Round(ent.Comp.MaxDamage - baseDamage));
        ent.Comp.BonusDamage = Math.Min(maxBonus, ent.Comp.BonusDamage + bonus);
    }
    private void OnMeleeHit(Entity<HisGraceComponent> ent, ref MeleeHitEvent args)
    {
        if (args.Handled || !args.IsHit || !_toggle.IsActivated(ent.Owner))
            return;
        if (!TryGetHolder(ent.Owner, out var holder) || holder != args.User)
            return;
        foreach (var target in args.HitEntities)
        {
            if (!CanFeed(target, args.User))
                continue;
            args.Handled = true;
            TryStartFeed(ent, args.User, target);
            return;
        }
    }
    private void OnAfterInteract(Entity<HisGraceComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled || !_toggle.IsActivated(ent.Owner) || args.Target is not { } target || target == args.User)
            return;
        if (!TryGetHolder(ent.Owner, out var holder) || holder != args.User)
            return;
        if (!HasComp<MobStateComponent>(target))
            return;
        args.Handled = true;
        if (CanFeed(target, args.User))
        {
            TryStartFeed(ent, args.User, target);
            return;
        }
        _popup.PopupEntity(Loc.GetString("his-grace-feed-need-helpless"), ent.Owner, args.User, PopupType.SmallCaution);
    }
    private bool CanFeed(EntityUid target, EntityUid user)
    {
        if (target == user || !HasComp<MobStateComponent>(target))
            return false;
        if (_mobState.IsIncapacitated(target))
            return true;
        return HasComp<StunnedComponent>(target) || HasComp<KnockedDownComponent>(target);
    }
    private void TryStartFeed(Entity<HisGraceComponent> ent, EntityUid user, EntityUid target)
    {
        var doAfterArgs = new DoAfterArgs(EntityManager, user, ent.Comp.FeedDuration, new HisGraceFeedDoAfterEvent(), ent.Owner, target: target, used: ent.Owner)
        {
            BreakOnDamage = true,
            BreakOnMove = true,
            NeedHand = true,
            RequireCanInteract = true,
            BlockDuplicate = true,
            CancelDuplicate = true,
            ExamineText = Loc.GetString("his-grace-feeding-examine"),
        };
        if (!_doAfter.TryStartDoAfter(doAfterArgs))
            return;
        if (ent.Comp.FeedStartSound != null)
            _audio.PlayPvs(ent.Comp.FeedStartSound, ent.Owner);
    }
    private void OnFeedDoAfter(Entity<HisGraceComponent> ent, ref HisGraceFeedDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;
        args.Handled = true;
        if (!_toggle.IsActivated(ent.Owner) || args.Target is not { } target || !TryGetHolder(ent.Owner, out var holder) || holder != args.User || !CanFeed(target, args.User))
        {
            if (Exists(args.User))
                _popup.PopupEntity(Loc.GetString("his-grace-feed-cancelled"), ent.Owner, args.User, PopupType.MediumCaution);
            return;
        }
        var targetName = Identity.Name(target, EntityManager);
        var userName = Identity.Name(args.User, EntityManager);
        var wasLocked = ent.Comp.Consumed < ent.Comp.MusicThreshold;
        var humanoid = HasComp<HumanoidProfileComponent>(target);
        _gibbing.Gib(target, dropGiblets: false, user: args.User);
        if (!TerminatingOrDeleted(target) && !EntityManager.IsQueuedForDeletion(target))
        {
            _popup.PopupEntity(Loc.GetString("his-grace-feed-cancelled"), ent.Owner, args.User, PopupType.MediumCaution);
            return;
        }
        ent.Comp.Consumed++;
        AddFeedBonus(ent, humanoid);
        ent.Comp.NextMeal = _timing.CurTime + TimeSpan.FromSeconds(CurrentFeedInterval(ent.Comp));
        SetStage(ent, HisGraceState.Awake, args.User);
        if (ent.Comp.FeedSound != null)
            _audio.PlayPvs(ent.Comp.FeedSound, ent.Owner);
        _popup.PopupEntity(Loc.GetString("his-grace-devour-self", ("target", targetName)), Loc.GetString("his-grace-devour-others", ("user", userName), ("target", targetName)), ent.Owner, args.User, PopupType.LargeCaution);
        if (ent.Comp.Consumed >= ent.Comp.MusicThreshold)
        {
            GrantMusicAction(ent, args.User);
            if (wasLocked)
                _popup.PopupEntity(Loc.GetString("his-grace-music-unlocked"), ent.Owner, args.User, PopupType.Large);
            if (ent.Comp.MusicEnabled)
                TryStartMusic(ent, args.User);
        }
        ApplyVisuals(ent);
    }
    private void EnsureMusicAction(Entity<HisGraceComponent> ent)
    {
        if (ent.Comp.MusicActionEntity is { } action && Exists(action) && TryComp<ActionComponent>(action, out _))
            return;
        _actionContainer.EnsureAction(ent.Owner, ref ent.Comp.MusicActionEntity, ent.Comp.MusicAction);
    }
    private void GrantMusicAction(Entity<HisGraceComponent> ent, EntityUid holder)
    {
        if (ent.Comp.Consumed < ent.Comp.MusicThreshold)
            return;
        EnsureMusicAction(ent);
        if (ent.Comp.MusicActionEntity is not { } action || !Exists(action))
            return;
        if (TryComp<ActionComponent>(action, out var actionComp) && actionComp.AttachedEntity == holder)
        {
            _actions.SetToggled(action, ent.Comp.MusicEnabled);
            return;
        }
        _actions.AddAction(holder, ref ent.Comp.MusicActionEntity, ent.Comp.MusicAction, container: ent.Owner);
        if (ent.Comp.MusicActionEntity is { } added)
            _actions.SetToggled(added, ent.Comp.MusicEnabled);
    }
    private void RemoveMusicAction(Entity<HisGraceComponent> ent, EntityUid owner)
    {
        if (ent.Comp.MusicActionEntity is not { } action || !Exists(action))
            return;
        if (!TryComp<ActionComponent>(action, out var actionComp) || actionComp.AttachedEntity != owner)
            return;
        _actions.RemoveAction(owner, action);
    }
    private void OnGetItemActions(Entity<HisGraceComponent> ent, ref GetItemActionsEvent args)
    {
        if (!_toggle.IsActivated(ent.Owner) || ent.Comp.Consumed < ent.Comp.MusicThreshold)
            return;
        EnsureMusicAction(ent);
        if (ent.Comp.MusicActionEntity is not { } action || !Exists(action))
            return;
        args.AddAction(action);
        _actions.SetToggled(action, ent.Comp.MusicEnabled);
    }
    private void OnToggleMusicAction(Entity<HisGraceComponent> ent, ref ToggleActionEvent args)
    {
        if (args.Handled || !_toggle.IsActivated(ent.Owner) || ent.Comp.Consumed < ent.Comp.MusicThreshold)
            return;
        if (!TryGetHolder(ent.Owner, out var holder) || holder != args.Performer)
            return;
        args.Handled = true;
        ent.Comp.MusicEnabled = !ent.Comp.MusicEnabled;
        if (ent.Comp.MusicEnabled)
        {
            TryStartMusic(ent, holder);
            _popup.PopupEntity(Loc.GetString("his-grace-music-unmuted"), ent.Owner, holder, PopupType.Medium);
        }
        else
        {
            StopMusic(ent);
            _popup.PopupEntity(Loc.GetString("his-grace-music-muted"), ent.Owner, holder, PopupType.Medium);
        }
        if (ent.Comp.MusicActionEntity is { } action && Exists(action))
            _actions.SetToggled(action, ent.Comp.MusicEnabled);
    }
    private void TryStartMusic(Entity<HisGraceComponent> ent, EntityUid owner)
    {
        if (ent.Comp.MusicStream is { } current && Exists(current))
            return;
        ent.Comp.MusicStream = null;
        if (ent.Comp.Music == null || !ent.Comp.MusicEnabled || ent.Comp.Consumed < ent.Comp.MusicThreshold || !_toggle.IsActivated(ent.Owner))
            return;
        if (!_players.TryGetSessionByEntity(owner, out var session))
            return;
        var played = _audio.PlayGlobal(ent.Comp.Music, session);
        if (played is { } stream)
            ent.Comp.MusicStream = stream.Entity;
    }
    private void StopMusic(Entity<HisGraceComponent> ent)
    {
        if (ent.Comp.MusicStream is { } stream && Exists(stream))
            _audio.Stop(stream);
        ent.Comp.MusicStream = null;
    }
    private void ApplyWard(EntityUid owner)
    {
        var ward = EnsureComp<HisGraceWardComponent>(owner);
        if (ward.Sources == 0)
        {
            if (!_tags.HasTag(owner, StunImmuneTag))
                ward.StunTagAdded = _tags.AddTag(owner, StunImmuneTag);
            if (!_tags.HasTag(owner, SlowImmuneTag))
                ward.SlowTagAdded = _tags.AddTag(owner, SlowImmuneTag);
        }
        ward.Sources++;
        Dirty(owner, ward);
    }
    private void ReleaseWard(EntityUid owner)
    {
        if (!TryComp<HisGraceWardComponent>(owner, out var ward))
            return;
        if (ward.Sources > 0)
            ward.Sources--;
        if (ward.Sources > 0)
        {
            Dirty(owner, ward);
            return;
        }
        if (ward.StunTagAdded)
            _tags.RemoveTag(owner, StunImmuneTag);
        if (ward.SlowTagAdded)
            _tags.RemoveTag(owner, SlowImmuneTag);
        RemComp<HisGraceWardComponent>(owner);
    }
    private void OnExamined(Entity<HisGraceComponent> ent, ref ExaminedEvent args)
    {
        using (args.PushGroup(nameof(HisGraceComponent)))
        {
            if (!_toggle.IsActivated(ent.Owner))
            {
                args.PushMarkup(Loc.GetString("his-grace-examine-dormant"));
                return;
            }
            args.PushMarkup(Loc.GetString(ent.Comp.Stage switch
            {
                HisGraceState.Hungry => "his-grace-examine-hungry",
                HisGraceState.Starving => "his-grace-examine-starving",
                _ => "his-grace-examine-awake",
            }));
            var remaining = ent.Comp.NextMeal - _timing.CurTime;
            if (remaining < TimeSpan.Zero)
                remaining = TimeSpan.Zero;
            var interval = CurrentFeedInterval(ent.Comp);
            var ratio = interval > 0f ? Math.Clamp((float)(remaining.TotalSeconds / interval), 0f, 1f) : 0f;
            var hungerText = Loc.GetString("his-grace-examine-hunger", ("minutes", (int)remaining.TotalMinutes), ("seconds", remaining.Seconds));
            args.PushMarkup($"[color={GetHungerColor(ent.Comp, ratio).ToHexNoAlpha()}]{hungerText}[/color]");
            var damage = (int)MathF.Round(GetCurrentDamage(ent.Comp, ent.Owner, EntityManager));
            args.PushMarkup(Loc.GetString("his-grace-examine-consumed", ("count", ent.Comp.Consumed), ("damage", damage)));
            if (ent.Comp.Consumed >= ent.Comp.MusicThreshold)
                args.PushMarkup(Loc.GetString(ent.Comp.MusicEnabled ? "his-grace-examine-music-on" : "his-grace-examine-music-off"));
        }
    }
}
