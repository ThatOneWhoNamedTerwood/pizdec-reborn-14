using Content.Shared.Atmos;
using Content.Shared.Atmos.EntitySystems;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.Interaction.Events;
using Content.Shared.Light.Components;
using Content.Shared.Light.EntitySystems;
using Content.Shared.Popups;
using Robust.Shared.Network;
using Robust.Shared.Timing;
namespace Content.Shared.PizReb.Items;
public sealed partial class OxygenCandleSystem : EntitySystem
{
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private ExpendableLightSystem _expendableLight = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedAtmosphereSystem _atmosphere = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private IGameTiming _timing = default!;
    public override void Initialize()
    {
        base.Initialize();
        UpdatesAfter.Add(typeof(ExpendableLightSystem));
        SubscribeLocalEvent<OxygenCandleComponent, UseInHandEvent>(OnUseInHand, before: [typeof(ExpendableLightSystem)]);
        SubscribeLocalEvent<OxygenCandleComponent, OxygenCandleIgniteDoAfterEvent>(OnIgniteDoAfter);
        SubscribeLocalEvent<OxygenCandleComponent, ExaminedEvent>(OnExamined);
    }
    private void OnUseInHand(Entity<OxygenCandleComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled)
            return;
        if (!TryComp<ExpendableLightComponent>(ent, out var light) || light.CurrentState != ExpendableLightState.Unlit)
            return;
        args.Handled = true;
        var doAfterArgs = new DoAfterArgs(EntityManager, args.User, ent.Comp.IgnitionDelay, new OxygenCandleIgniteDoAfterEvent(), ent, used: ent)
        {
            BreakOnDamage = true,
            BreakOnMove = true,
            NeedHand = true,
        };
        _doAfter.TryStartDoAfter(doAfterArgs);
    }
    private void OnIgniteDoAfter(Entity<OxygenCandleComponent> ent, ref OxygenCandleIgniteDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;
        if (!TryComp<ExpendableLightComponent>(ent, out var light) || light.CurrentState != ExpendableLightState.Unlit)
            return;
        if (!_expendableLight.TryActivate((ent.Owner, light), args.User))
            return;
        args.Handled = true;
        _popup.PopupPredicted(Loc.GetString("oxygen-candle-lit-popup"), ent.Owner, args.User, PopupType.Medium);
    }
    private void OnExamined(Entity<OxygenCandleComponent> ent, ref ExaminedEvent args)
    {
        if (!TryComp<ExpendableLightComponent>(ent, out var light))
            return;
        using (args.PushGroup(nameof(OxygenCandleComponent)))
        {
            switch (light.CurrentState)
            {
                case ExpendableLightState.Unlit:
                    args.PushMarkup(Loc.GetString("oxygen-candle-examine-unlit", ("seconds", (int)Math.Ceiling(light.GlowDuration.TotalSeconds))));
                    break;
                case ExpendableLightState.Lit:
                    var remaining = light.StateExpiryTime - _timing.CurTime;
                    args.PushMarkup(Loc.GetString("oxygen-candle-examine-lit", ("seconds", Math.Max(0, (int)Math.Ceiling(remaining.TotalSeconds)))));
                    break;
                case ExpendableLightState.Fading:
                    args.PushMarkup(Loc.GetString("oxygen-candle-examine-fading"));
                    break;
                case ExpendableLightState.Dead:
                    args.PushMarkup(Loc.GetString("oxygen-candle-examine-dead"));
                    break;
            }
        }
    }
    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (!_net.IsServer)
            return;
        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<OxygenCandleComponent, ExpendableLightComponent>();
        while (query.MoveNext(out var uid, out var candle, out var light))
        {
            if (light.CurrentState != ExpendableLightState.Lit || now < candle.NextRelease)
                continue;
            candle.NextRelease = now + TimeSpan.FromSeconds(candle.ReleaseInterval);
            var mixture = new GasMixture(Atmospherics.CellVolume)
            {
                Temperature = candle.Temperature,
            };
            mixture.AdjustMoles(candle.Gas, candle.MolesPerSecond * candle.ReleaseInterval);
            _atmosphere.MergeContainingMixture(uid, mixture, ignoreExposed: true, excite: true);
        }
    }
}
