using Content.Shared.Atmos;
using Content.Shared.DoAfter;
using Robust.Shared.GameStates;
using Robust.Shared.Serialization;
namespace Content.Shared.PizReb.Items;
[RegisterComponent, NetworkedComponent]
public sealed partial class OxygenCandleComponent : Component
{
    [DataField]
    public float IgnitionDelay = 1.2f;
    [DataField]
    public Gas Gas = Gas.Oxygen;
    [DataField]
    public float MolesPerSecond = 8f;
    [DataField]
    public float ReleaseInterval = 1f;
    [DataField]
    public float Temperature = 315f;
    [DataField]
    public float MaxPressure = 150f;
    public TimeSpan NextRelease;
}
[Serializable, NetSerializable]
public sealed partial class OxygenCandleIgniteDoAfterEvent : SimpleDoAfterEvent;
