using Robust.Shared.GameStates;

namespace Content.Shared.PizReb.Species;

/// <summary>
/// Multiplies do-after time for this entity. 1 = normal, 1.5 = 50% slower.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class DoAfterSpeedModifierComponent : Component
{
    [DataField]
    public float Multiplier = 1f;
}
