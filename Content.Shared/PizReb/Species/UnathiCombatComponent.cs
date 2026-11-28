using Content.Shared.Actions;
using Content.Shared.Alert;
using Robust.Shared.GameStates;

namespace Content.Shared.PizReb.Species;

/// <summary>
/// Unathi unarmed combat state: damage type toggle, push and stamina damage.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class UnathiCombatComponent : Component
{
    [DataField, AutoNetworkedField]
    public bool Slashing = true;

    [DataField]
    public float PushStrength = 2f;

    [DataField]
    public float StaminaDamage = 8f;
}

/// <summary>
/// Clicked from the status alert to switch unathi between claws and fists.
/// </summary>
public sealed partial class UnathiToggleAlertEvent : BaseAlertEvent;

/// <summary>
/// Per-species modifiers and traits.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class SpeciesTraitComponent : Component
{
    /// <summary>Multiplies gun spread. 3 = three times worse.</summary>
    [DataField, AutoNetworkedField]
    public float SpreadMultiplier = 1f;

    /// <summary>Multiplies gun fire rate. 0.6 = 40% slower.</summary>
    [DataField, AutoNetworkedField]
    public float FireRateMultiplier = 1f;

    /// <summary>Multiplies walk speed.</summary>
    [DataField, AutoNetworkedField]
    public float WalkSpeedMultiplier = 1f;

    /// <summary>Multiplies sprint speed.</summary>
    [DataField, AutoNetworkedField]
    public float SprintSpeedMultiplier = 1f;

    /// <summary>Multiplies do-after durations.</summary>
    [DataField, AutoNetworkedField]
    public float DoAfterMultiplier = 1f;

    /// <summary>Delay in seconds for picking up items. 0 = no extra do-after.</summary>
    [DataField, AutoNetworkedField]
    public float PickupDelay;

    /// <summary>Cold damage per second in vacuum. 0 = not affected.</summary>
    [DataField]
    public float VacuumColdDamage;
}

[RegisterComponent, NetworkedComponent]
public sealed partial class IpcPickupBypassComponent : Component;
