using Content.Shared.Damage;
using Robust.Shared.Audio;
using Robust.Shared.ViewVariables;
namespace Content.Shared.PizReb.Hooman;
[RegisterComponent]
public sealed partial class HoomanTrapComponent : Component
{
    [DataField]
    public DamageSpecifier Damage = new();
    [DataField]
    public TimeSpan StunDuration = TimeSpan.FromSeconds(7);
    [DataField]
    public float TriggerRadius = 0.4f;
    [DataField]
    public SoundSpecifier? TriggerSound;
    [ViewVariables]
    public EntityUid? Owner;
    [ViewVariables]
    public bool Triggered;
}
