using Content.Shared.Atmos;
using Content.Shared.DoAfter;
using Robust.Shared.Audio;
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
    [DataField]
    public float ReopenPressure = 135f;
    [DataField]
    public SoundSpecifier? ValveCloseSound;
    [DataField]
    public SoundSpecifier? ValveOpenSound;
    [ViewVariables]
    public bool ValveClosed;
    public TimeSpan NextRelease;
}
[Serializable, NetSerializable]
public enum OxygenCandleVisuals : byte
{
    ValveClosed,
}
[Serializable, NetSerializable]
public enum OxygenCandleVisualLayers : byte
{
    Valve,
}
[Serializable, NetSerializable]
public sealed partial class OxygenCandleIgniteDoAfterEvent : SimpleDoAfterEvent;
