using Content.Shared.DoAfter;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared.PizReb.Species;

[Serializable, NetSerializable]
public sealed partial class IpcPickupDoAfterEvent : SimpleDoAfterEvent
{
    [DataField]
    public NetEntity Item;

    public IpcPickupDoAfterEvent(NetEntity item)
    {
        Item = item;
    }

    public IpcPickupDoAfterEvent()
    {
    }
}
