using Content.Shared.Damage;
using Content.Shared.DoAfter;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.ViewVariables;
namespace Content.Shared.PizReb.Weapons;
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class HisGraceComponent : Component
{
    [DataField, AutoNetworkedField]
    public int Consumed;
    [DataField, AutoNetworkedField]
    public HisGraceState Stage = HisGraceState.Dormant;
    [DataField, AutoNetworkedField]
    public bool MusicEnabled = true;
    [DataField]
    public float FeedInterval = 420f;
    [DataField]
    public float FeedIntervalStep = 40f;
    [DataField]
    public float MinFeedInterval = 100f;
    [DataField]
    public float FeedDuration = 1.2f;
    [DataField]
    public float HungryThreshold = 0.5f;
    [DataField]
    public float StarvingThreshold = 0.2f;
    [DataField]
    public float HealInterval = 1f;
    [DataField]
    public int MusicThreshold = 5;
    [DataField]
    public int HumanoidFeedBonus = 5;
    [DataField]
    public int OtherFeedBonus = 1;
    [DataField]
    public int HighDamageThreshold = 50;
    [DataField]
    public int HighDamageHumanoidBonus = 3;
    [DataField]
    public int VeryHighDamageThreshold = 75;
    [DataField]
    public int VeryHighHumanoidBonus = 1;
    [DataField]
    public int MaxDamage = 100;
    [DataField, AutoNetworkedField]
    public int BonusDamage;
    [DataField]
    public DamageSpecifier Heal = new();
    [DataField]
    public DamageSpecifier DamagePerBonusPoint = new();
    [DataField]
    public DamageSpecifier OwnerDevourDamage = new();
    [DataField]
    public SoundSpecifier? FeedStartSound;
    [DataField]
    public SoundSpecifier? FeedSound;
    [DataField]
    public SoundSpecifier? HungerWarningSound;
    [DataField]
    public SoundSpecifier? OwnerDevourSound;
    [DataField]
    public SoundSpecifier? Music;
    [DataField]
    public EntProtoId MusicAction = "PizRebActionHisGraceChoir";
    [ViewVariables]
    public TimeSpan NextMeal;
    [ViewVariables]
    public TimeSpan NextHeal;
    [ViewVariables]
    public EntityUid? BoundOwner;
    [ViewVariables]
    public EntityUid? MusicActionEntity;
    [ViewVariables]
    public EntityUid? MusicStream;
}
[Serializable, NetSerializable]
public enum HisGraceState : byte
{
    Dormant,
    Awake,
    Hungry,
    Starving,
}
[Serializable, NetSerializable]
public enum HisGraceVisuals : byte
{
    State,
}
[Serializable, NetSerializable]
public sealed partial class HisGraceFeedDoAfterEvent : SimpleDoAfterEvent;
