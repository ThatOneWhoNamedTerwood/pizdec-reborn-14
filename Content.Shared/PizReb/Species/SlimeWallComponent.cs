using Robust.Shared.GameStates;

namespace Content.Shared.PizReb.Species;

/// <summary>
/// Marker for the slime wall polymorph form. Anchors the entity to the grid on spawn.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class SlimeWallComponent : Component;
