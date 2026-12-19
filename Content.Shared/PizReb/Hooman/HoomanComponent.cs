using Content.Shared.Actions;
using Content.Shared.Damage;
using Content.Shared.Polymorph;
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
    public float ShroudBreathInterval = 2f;
    [DataField]
    public DamageSpecifier BaseAttackDamage = new();
    [DataField]
    public DamageSpecifier ShroudAttackDamage = new();
    [DataField]
    public float BaseAttackRate = 1f;
    [DataField]
    public float ShroudAttackRate = 0.1f;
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
    public ProtoId<PolymorphPrototype> ImitationPolymorph = "PizRebHoomanImitation";
    [DataField]
    public EntProtoId ShiftEffect = "PizRebHoomanShiftEffect";
    [ViewVariables]
    public EntityUid? ShroudActionEntity;
    [ViewVariables]
    public EntityUid? MockeryActionEntity;
    [ViewVariables]
    public EntityUid? ImitationActionEntity;
    [ViewVariables]
    public EntityUid? JuvenileActionEntity;
    [ViewVariables]
    public EntityUid? ShroudExitActionEntity;
    [DataField]
    public EntProtoId ShroudAction = "PizRebActionHoomanShroud";
    [DataField]
    public EntProtoId ShroudExitAction = "PizRebActionHoomanShroudExit";
    [DataField]
    public EntProtoId MockeryAction = "PizRebActionHoomanMockery";
    [DataField]
    public EntProtoId ImitationAction = "PizRebActionHoomanImitation";
    [DataField]
    public EntProtoId JuvenileAction = "PizRebActionHoomanJuvenile";
    [DataField]
    public SoundSpecifier? ShroudLaughSound;
    [DataField]
    public SoundSpecifier? ShroudBreathSound;
    [DataField]
    public SoundSpecifier? DashSound;
    [ViewVariables]
    public TimeSpan ShroudEndTime;
    [ViewVariables]
    public TimeSpan NextBreath;
}
[Serializable, NetSerializable]
public enum HoomanState : byte
{
    Base,
    Shroud,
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
}
public sealed partial class HoomanShroudEvent : InstantActionEvent;
public sealed partial class HoomanShroudExitEvent : InstantActionEvent;
public sealed partial class HoomanMockeryEvent : InstantActionEvent;
public sealed partial class HoomanImitationEvent : InstantActionEvent;
public sealed partial class HoomanJuvenileEvent : InstantActionEvent;
