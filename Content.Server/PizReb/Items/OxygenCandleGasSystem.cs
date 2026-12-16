using Content.Server.Atmos.EntitySystems;
using Content.Shared.Atmos;
using Content.Shared.Item;
using Content.Shared.Light.Components;
using Content.Shared.Light.EntitySystems;
using Content.Shared.PizReb.Items;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Timing;
namespace Content.Server.PizReb.Items;
public sealed partial class OxygenCandleGasSystem : EntitySystem
{
    [Dependency] private AtmosphereSystem _atmosphere = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedItemSystem _item = default!;
    public override void Initialize()
    {
        base.Initialize();
        UpdatesAfter.Add(typeof(ExpendableLightSystem));
    }
    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<OxygenCandleComponent, ExpendableLightComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var candle, out var light, out var xform))
        {
            if (light.CurrentState != ExpendableLightState.Lit)
            {
                if (candle.ValveClosed)
                    ResetValve(uid, candle, light);
                continue;
            }
            var environment = _atmosphere.GetContainingMixture((uid, xform), true);
            var pressure = environment?.Pressure ?? 0f;
            if (candle.ValveClosed)
            {
                if (pressure > candle.ReopenPressure)
                    continue;
                SetValve(uid, candle, false);
            }
            else if (pressure >= candle.MaxPressure)
            {
                SetValve(uid, candle, true);
                continue;
            }
            if (now < candle.NextRelease)
                continue;
            candle.NextRelease = now + TimeSpan.FromSeconds(candle.ReleaseInterval);
            if (environment == null || pressure >= candle.MaxPressure)
                continue;
            environment = _atmosphere.GetContainingMixture((uid, xform), true, true);
            if (environment == null || environment.Pressure >= candle.MaxPressure)
                continue;
            var mixture = new GasMixture(Atmospherics.CellVolume)
            {
                Temperature = candle.Temperature,
            };
            mixture.AdjustMoles(candle.Gas, candle.MolesPerSecond * candle.ReleaseInterval);
            _atmosphere.Merge(environment, mixture);
        }
    }
    private void SetValve(EntityUid uid, OxygenCandleComponent candle, bool closed)
    {
        candle.ValveClosed = closed;
        _appearance.SetData(uid, OxygenCandleVisuals.ValveClosed, closed);
        _item.SetHeldPrefix(uid, closed ? "lit-paused" : "lit");
        _audio.PlayPvs(closed ? candle.ValveCloseSound : candle.ValveOpenSound, uid);
    }
    private void ResetValve(EntityUid uid, OxygenCandleComponent candle, ExpendableLightComponent light)
    {
        candle.ValveClosed = false;
        _appearance.SetData(uid, OxygenCandleVisuals.ValveClosed, false);
        if (light.CurrentState == ExpendableLightState.Fading)
            _item.SetHeldPrefix(uid, "lit");
    }
}
