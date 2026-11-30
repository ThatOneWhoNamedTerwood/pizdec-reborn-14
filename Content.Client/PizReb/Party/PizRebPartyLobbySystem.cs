using Content.Client.GameTicking;
using Content.Client.Lobby;
using Content.Client.Stylesheets;
using Content.Shared.PizReb.Party;
using Robust.Client.Graphics;
using Robust.Client.State;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.GameObjects;
using Robust.Shared.Player;

namespace Content.Client.PizReb.Party;

public sealed partial class PizRebPartyLobbySystem : EntitySystem
{
    [Dependency] private ClientGameTicker _ticker = default!;
    [Dependency] private IEntityNetworkManager _net = default!;
    [Dependency] private IStateManager _state = default!;

    private PizRebPartyStateEvent? _party;
    private Button? _createButton;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeNetworkEvent<PizRebPartyStateEvent>(OnState);

        PizRebPartyLobbyInfo.SetReady = pressed =>
            _net.SendSystemNetworkMessage(new PizRebPartyReadyEvent { Ready = pressed });
    }

    private void OnState(PizRebPartyStateEvent ev, EntitySessionEventArgs args)
    {
        _party = ev;
        Sync();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_state.CurrentState is LobbyState lobby)
        {
            Sync();
            SyncLobbyButtons(lobby);
        }
    }

    private void SyncLobbyButtons(LobbyState lobby)
    {
        if (lobby.Lobby == null)
            return;

        var observe = lobby.Lobby.ObserveButton;
        var inParty = _party?.InParty ?? false;

        if (_createButton == null && observe.Parent is BoxContainer box)
        {
            _createButton = new Button { Text = "Создать команду" };
            _createButton.AddStyleClass(StyleClass.ButtonBig);
            _createButton.OnPressed += _ =>
                _net.SendSystemNetworkMessage(new PizRebPartyCreateEvent());
            box.AddChild(_createButton);
            _createButton.SetPositionInParent(observe.GetPositionInParent());
        }

        observe.Visible = false;

        if (_createButton != null)
        {
            _createButton.Visible = true;
            _createButton.Disabled = inParty;
        }
    }

    private void Sync()
    {
        var active = _party is { InParty: true, IsHost: false } && _ticker.IsGameStarted;

        if (PizRebPartyLobbyInfo.Active == active &&
            PizRebPartyLobbyInfo.SelfReady == (_party?.SelfReady ?? false))
        {
            return;
        }

        PizRebPartyLobbyInfo.Active = active;
        PizRebPartyLobbyInfo.SelfReady = _party?.SelfReady ?? false;

        if (_state.CurrentState is LobbyState lobby)
            lobby.RefreshLobbyUi();
    }
}
