using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.Interaction.Events;
using Content.Shared.Light.Components;
using Content.Shared.Light.EntitySystems;
using Content.Shared.Popups;
using Robust.Shared.Timing;
namespace Content.Shared.PizReb.Items;
public sealed partial class OxygenCandleSystem : EntitySystem
{
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private ExpendableLightSystem _expendableLight = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private IGameTiming _timing = default!;
    public override void Initialize()
    {
        base.Initialize();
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
                    var valveClosed = _appearance.TryGetData<bool>(ent.Owner, OxygenCandleVisuals.ValveClosed, out var closed) && closed;
                    args.PushMarkup(Loc.GetString(valveClosed ? "oxygen-candle-examine-valve-closed" : "oxygen-candle-examine-valve-open"));
                    break;
                case ExpendableLightState.Fading:
                    args.PushMarkup(Loc.GetString("oxygen-candle-examine-fading"));
                    break;
                case ExpendableLightState.Dead:
                    args.PushMarkup(Loc.GetString("oxygen-candle-examine-dead"));
                    break;
            }
            if (ent.Comp.MaxPressure > 0f && light.CurrentState is ExpendableLightState.Unlit or ExpendableLightState.Lit)
                args.PushMarkup(Loc.GetString("oxygen-candle-examine-pressure", ("pressure", (int)MathF.Round(ent.Comp.MaxPressure)), ("reopen", (int)MathF.Round(ent.Comp.ReopenPressure))));
        }
    }
}
