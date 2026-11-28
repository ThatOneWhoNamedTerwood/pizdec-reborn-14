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
/// Per-species modifiers applied to any gun this entity holds.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class SpeciesGunTraitComponent : Component
{
    /// <summary>Multiplies spread. 3 = three times worse.</summary>
    [DataField, AutoNetworkedField]
    public float SpreadMultiplier = 1f;

    /// <summary>Multiplies fire rate. 0.6 = 40% slower.</summary>
    [DataField, AutoNetworkedField]
    public float FireRateMultiplier = 1f;
}

[RegisterComponent, NetworkedComponent]
public sealed partial class IpcPickupBypassComponent : Component;
