using Content.Shared.Actions;
using Content.Shared.Damage;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.ViewVariables;
namespace Content.Shared.PizReb.Hooman;
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class HoomanComponent : Component
{
    [DataField, AutoNetworkedField]
    public HoomanState State = HoomanState.Base;
    [DataField, AutoNetworkedField]
    public HoomanDisguise Disguise = HoomanDisguise.Security;
    [DataField]
    public TimeSpan ShroudDuration = TimeSpan.FromSeconds(35);
    [DataField]
    public float BaseWalkSpeed = 2f;
    [DataField]
    public float BaseSprintSpeed = 3.6f;
    [DataField]
    public float ShroudWalkSpeed = 3f;
    [DataField]
    public float ShroudSprintSpeed = 5.4f;
    [DataField]
    public float ImitationWalkSpeed = 2.5f;
    [DataField]
    public float ImitationSprintSpeed = 4.5f;
    [DataField]
    public float ShroudBreathInterval = 2f;
    [DataField]
    public DamageSpecifier BaseAttackDamage = new();
    [DataField]
    public DamageSpecifier ShroudAttackDamage = new();
    [DataField]
    public DamageSpecifier ImitationAttackDamage = new();
    [DataField]
    public float BaseAttackRate = 1f;
    [DataField]
    public float ShroudAttackRate = 0.1f;
    [DataField]
    public float ImitationAttackRate = 0.6667f;
    [DataField]
    public float MeleeRange = 2.2f;
    [DataField]
    public float MeleeAngle = 40f;
    [DataField]
    public float M1SlowMultiplier = 0.9f;
    [DataField]
    public TimeSpan M1SlowDuration = TimeSpan.FromSeconds(3);
    [DataField]
    public EntProtoId M1SlowEffect = "PizRebHoomanM1Slow";
    [DataField]
    public TimeSpan ShroudStunDuration = TimeSpan.FromSeconds(5);
    [DataField]
    public float DashDistance = 6f;
    [DataField]
    public float DashSpeed = 14f;
    [DataField]
    public float DashRadius = 0.8f;
    [DataField]
    public float DashDamage = 30f;
    [DataField]
    public float DashStaminaDamage = 1000f;
    [DataField]
    public int DashSteps = 12;
    [DataField]
    public TimeSpan DashStunDuration = TimeSpan.FromSeconds(5);
    [DataField]
    public float MovementAcceleration = 20f;
    [DataField]
    public float TrapDistance = 1.5f;
    [ViewVariables]
    public EntityUid? ShroudActionEntity;
    [ViewVariables]
    public EntityUid? MockeryActionEntity;
    [ViewVariables]
    public EntityUid? ImitationActionEntity;
    [ViewVariables]
    public EntityUid? JuvenileActionEntity;
    [ViewVariables]
    public EntityUid? TrapActionEntity;
    [ViewVariables]
    public EntityUid? ViperActionEntity;
    [ViewVariables]
    public EntityUid? BolaActionEntity;
    [DataField]
    public EntProtoId ShroudAction = "PizRebActionHoomanShroud";
    [DataField]
    public EntProtoId MockeryAction = "PizRebActionHoomanMockery";
    [DataField]
    public EntProtoId ImitationAction = "PizRebActionHoomanImitation";
    [DataField]
    public EntProtoId JuvenileAction = "PizRebActionHoomanJuvenile";
    [DataField]
    public EntProtoId TrapAction = "PizRebActionHoomanTrap";
    [DataField]
    public EntProtoId ViperAction = "PizRebActionHoomanViper";
    [DataField]
    public EntProtoId BolaAction = "PizRebActionHoomanBola";
    [DataField]
    public EntProtoId TrapEntity = "PizRebHoomanTrap";
    [DataField]
    public EntProtoId BolaEntity = "PizRebHoomanBola";
    [DataField]
    public EntProtoId ViperEntity = "PizRebHoomanViper";
    [DataField]
    public SoundSpecifier? ShroudLaughSound;
    [DataField]
    public SoundSpecifier? ShroudBreathSound;
    [DataField]
    public SoundSpecifier? ImitationSound;
    [DataField]
    public SoundSpecifier? DashSound;
    [DataField]
    public SoundSpecifier? TrapPlaceSound;
    [DataField]
    public SoundSpecifier? ViperSound;
    [DataField]
    public SoundSpecifier? BolaSound;
    [DataField]
    public LocId ShroudQuote = "hooman-quote-ha-ha";
    [DataField]
    public LocId ImitationQuote = "hooman-quote-prepare-to-die";
    [DataField]
    public LocId JuvenileQuote = "hooman-quote-you-are-nothing";
    [DataField]
    public List<LocId> BaseMockeryQuotes = new()
    {
        "hooman-quote-weak",
        "hooman-quote-best",
        "hooman-quote-nothing",
        "hooman-quote-rule",
        "hooman-quote-laugh",
    };
    [DataField]
    public List<LocId> ImitationMockeryQuotes = new()
    {
        "hooman-quote-weak",
        "hooman-quote-best",
        "hooman-quote-nothing",
        "hooman-quote-rule",
    };
    [ViewVariables]
    public TimeSpan ShroudEndTime;
    [ViewVariables]
    public TimeSpan NextBreath;
    [ViewVariables]
    public string? OriginalName;
    [ViewVariables]
    public string? OriginalDescription;
}
[Serializable, NetSerializable]
public enum HoomanState : byte
{
    Base,
    Shroud,
    Imitation,
}
[Serializable, NetSerializable]
public enum HoomanDisguise : byte
{
    Security,
    Engineer,
    Passenger,
    Janitor,
    Robber,
    Doctor,
}
[Serializable, NetSerializable]
public enum HoomanVisuals : byte
{
    State,
}
[Serializable, NetSerializable]
public enum HoomanVisualState : byte
{
    Base,
    Shroud,
    Security,
    Engineer,
    Passenger,
    Janitor,
    Robber,
    Doctor,
}
public sealed partial class HoomanShroudEvent : InstantActionEvent;
public sealed partial class HoomanMockeryEvent : InstantActionEvent;
public sealed partial class HoomanImitationEvent : InstantActionEvent;
public sealed partial class HoomanJuvenileEvent : InstantActionEvent;
public sealed partial class HoomanTrapEvent : InstantActionEvent;
public sealed partial class HoomanViperEvent : InstantActionEvent;
public sealed partial class HoomanBolaEvent : EntityTargetActionEvent;
