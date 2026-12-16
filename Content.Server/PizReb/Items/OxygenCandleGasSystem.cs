using Content.Server.Atmos.EntitySystems;
using Content.Shared.Atmos;
using Content.Shared.Light.Components;
using Content.Shared.Light.EntitySystems;
using Content.Shared.PizReb.Items;
using Robust.Shared.Timing;
namespace Content.Server.PizReb.Items;
public sealed partial class OxygenCandleGasSystem : EntitySystem
{
    [Dependency] private AtmosphereSystem _atmosphere = default!;
    [Dependency] private IGameTiming _timing = default!;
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
            if (light.CurrentState != ExpendableLightState.Lit || now < candle.NextRelease)
                continue;
            candle.NextRelease = now + TimeSpan.FromSeconds(candle.ReleaseInterval);
            var environment = _atmosphere.GetContainingMixture((uid, xform), true, true);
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
}
