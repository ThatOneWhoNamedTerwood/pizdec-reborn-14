using Robust.Shared.GameStates;
namespace Content.Shared.PizReb.Weapons;
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class HisGraceWardComponent : Component
{
    [DataField, AutoNetworkedField]
    public int Sources;
    [DataField]
    public bool StunTagAdded;
    [DataField]
    public bool SlowTagAdded;
}
