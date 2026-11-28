using Content.Shared.Actions;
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

    [DataField]
    public float SpreadMultiplier = 1.8f;
}

public sealed partial class UnathiToggleDamageEvent : InstantActionEvent;
