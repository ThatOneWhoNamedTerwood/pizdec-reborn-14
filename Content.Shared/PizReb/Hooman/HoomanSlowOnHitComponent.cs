using Robust.Shared.Prototypes;
namespace Content.Shared.PizReb.Hooman;
[RegisterComponent]
public sealed partial class HoomanSlowOnHitComponent : Component
{
    [DataField]
    public EntProtoId Effect = "PizRebHoomanViperSlow";
    [DataField]
    public float Multiplier = 0.95f;
    [DataField]
    public TimeSpan Duration = TimeSpan.FromSeconds(4);
}
