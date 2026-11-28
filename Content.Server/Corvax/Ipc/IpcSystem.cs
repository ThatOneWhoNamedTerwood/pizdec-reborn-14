using Content.Shared.Alert;
using Content.Shared.Body;
using Content.Shared.Corvax.Ipc;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Emp;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
using Content.Shared.Mobs;
using Content.Shared.Sound.Components;
using Robust.Shared.Audio;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server.Corvax.Ipc;

public sealed partial class IpcSystem : EntitySystem
{
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private SharedVisualBodySystem _visualBody = default!;
    [Dependency] private IPrototypeManager _prototype = default!;
    [Dependency] private AlertsSystem _alerts = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<IpcComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<IpcComponent, EmpPulseEvent>(OnEmpPulse);
        SubscribeLocalEvent<IpcComponent, MobStateChangedEvent>(OnMobStateChanged);
        SubscribeLocalEvent<IpcComponent, IpcOpenFaceAlertEvent>(OnOpenFaceAlert);
        Subs.BuiEvents<IpcComponent>(IpcFaceUiKey.Face, subs =>
        {
            subs.Event<IpcFaceSelectMessage>(OnFaceSelected);
        });
    }

    private void OnMapInit(EntityUid uid, IpcComponent component, MapInitEvent args)
    {
        _alerts.ShowAlert(uid, component.FaceAlert);

        if (!HasComp<VisualBodyComponent>(uid))
            return;
        if (_visualBody.TryGatherMarkingsData(uid, null, out _, out _, out var applied)
            && applied.TryGetValue("Head", out var headMarkings)
            && headMarkings.TryGetValue(HumanoidVisualLayers.Snout, out var snoutMarkings)
            && snoutMarkings.Count > 0)
        {
            component.SelectedFace = snoutMarkings[0].MarkingId;
            Dirty(uid, component);
        }
    }

    private void OnOpenFaceAlert(EntityUid uid, IpcComponent comp, ref IpcOpenFaceAlertEvent args)
    {
        args.Handled = true;

        if (!TryComp<ActorComponent>(uid, out var actor))
            return;

        _ui.SetUiState(uid, IpcFaceUiKey.Face, new IpcFaceBuiState(comp.FaceProfile, comp.SelectedFace));
        _ui.TryToggleUi(uid, IpcFaceUiKey.Face, actor.PlayerSession);
    }

    private void OnFaceSelected(Entity<IpcComponent> ent, ref IpcFaceSelectMessage msg)
    {
        if (!_prototype.TryIndex<IpcFaceProfilePrototype>(ent.Comp.FaceProfile, out var faceProfile)
            || !faceProfile.Faces.Contains(msg.State))
            return;
        if (_visualBody.TryGatherMarkingsData(ent.Owner, null, out _, out _, out var applied))
        {
            if (applied.TryGetValue("Head", out var headMarkings)
                && headMarkings.TryGetValue(HumanoidVisualLayers.Snout, out var snoutMarkings)
                && snoutMarkings.Count > 0)
            {
                _visualBody.ApplyMarkings(ent.Owner, new()
                {
                    ["Head"] = new()
                    {
                        [HumanoidVisualLayers.Snout] = new List<Marking> { new(msg.State, snoutMarkings[0].MarkingColors.Count) },
                    },
                });
            }
            else if (_prototype.TryIndex<MarkingPrototype>(msg.State, out var proto))
            {
                _visualBody.ApplyMarkings(ent.Owner, new()
                {
                    ["Head"] = new()
                    {
                        [HumanoidVisualLayers.Snout] = new List<Marking> { proto.AsMarking() },
                    },
                });
            }
        }

        ent.Comp.SelectedFace = msg.State;
        Dirty(ent);
        _ui.CloseUi(ent.Owner, IpcFaceUiKey.Face);
    }

    private void OnEmpPulse(EntityUid uid, IpcComponent component, ref EmpPulseEvent args)
    {
        args.Affected = true;

        var damage = new DamageSpecifier();
        damage.DamageDict.Add("Shock", 30);
        _damageable.TryChangeDamage(uid, damage);
    }

    private void OnMobStateChanged(EntityUid uid, IpcComponent component, ref MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Critical)
        {
            var sound = EnsureComp<SpamEmitSoundComponent>(uid);
            sound.Sound = new SoundPathSpecifier("/Audio/Machines/buzz-two.ogg");
            sound.MinInterval = TimeSpan.FromSeconds(15);
            sound.MaxInterval = TimeSpan.FromSeconds(30);
            sound.PopUp = Loc.GetString("sleep-ipc");
            Dirty(uid, sound);
        }
        else
        {
            RemComp<SpamEmitSoundComponent>(uid);
        }
    }
}
