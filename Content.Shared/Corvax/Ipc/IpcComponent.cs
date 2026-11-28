using Content.Shared.Alert;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared.Corvax.Ipc;

/// <summary>
/// IPC face/screen selection. Battery and flashlight functionality removed.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class IpcComponent : Component
{
    [DataField]
    public ProtoId<AlertPrototype> FaceAlert = "IpcFace";

    [DataField, AutoNetworkedField]
    public string SelectedFace = string.Empty;

    [DataField, AutoNetworkedField]
    public ProtoId<IpcFaceProfilePrototype> FaceProfile = "DefaultIpcFaces";
}

public sealed partial class IpcOpenFaceAlertEvent : BaseAlertEvent;
