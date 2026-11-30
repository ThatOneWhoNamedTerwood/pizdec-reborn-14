using Content.Shared.GameTicking;
using Robust.Client;
using Robust.Client.Player;
using Robust.Client.Utility;
using Robust.Shared;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Client.Corvax.Discord;

public sealed class DiscordPresenceSystem : EntitySystem
{
    [Dependency] private IDiscordRichPresence _discord = default!;
    [Dependency] private IBaseClient _baseClient = default!;
    [Dependency] private IPlayerManager _playerManager = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private GameTicker _ticker = default!;

    private TimeSpan _nextUpdate;
    private string? _lastSignature;

    public override void Initialize()
    {
        base.Initialize();

        _baseClient.RunLevelChanged += OnRunLevelChanged;
    }

    public override void Shutdown()
    {
        base.Shutdown();

        _baseClient.RunLevelChanged -= OnRunLevelChanged;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_timing.CurTime < _nextUpdate)
            return;

        _nextUpdate = _timing.CurTime + TimeSpan.FromSeconds(1);
        UpdatePresence();
    }

    private void OnRunLevelChanged(object? sender, RunLevelChangedEventArgs args)
    {
        UpdatePresence();
    }

    private void UpdatePresence()
    {
        if (_playerManager.LocalSession is not { } session)
        {
            _lastSignature = null;
            return;
        }

        var roundTime = TimeSpan.Zero;
        if (_baseClient.RunLevel >= ClientRunLevel.InGame &&
            _timing.ServerTime > _ticker.RoundStartTimeSpan)
        {
            roundTime = _timing.ServerTime - _ticker.RoundStartTimeSpan;
        }

        var players = _playerManager.PlayerCount.ToString();
        var maxPlayers = _config.GetCVar(CVars.NetMaxConnections).ToString();
        var signature = $"{session.Name}/{players}/{maxPlayers}/{(int) roundTime.TotalMinutes}";

        if (signature == _lastSignature)
            return;

        _lastSignature = signature;
        _discord.Update(session.Name, maxPlayers, players, roundTime);
    }
}
