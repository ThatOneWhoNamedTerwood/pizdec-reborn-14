using System.Numerics;
using Content.Client.Resources;
using Content.Shared.PizReb.Boss;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Client.PizReb.Boss;

public sealed partial class BossBarWidget : Control
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IResourceCache _cache = default!;

    private SharedTransformSystem? _transform;
    private SpriteSystem? _sprite;
    private Font? _font;
    private Texture? _icon;

    private Color _background = Color.Black;
    private Color _border = Color.White;
    private Color _fill = Color.Red;
    public float BarTop = 90f;
    public float MaxBarWidth = 560f;

    private bool _active;
    private float _fraction;
    private string _text = "";

    private SharedTransformSystem Transform => _transform ??= _entMan.System<SharedTransformSystem>();
    private SpriteSystem Sprite => _sprite ??= _entMan.System<SpriteSystem>();
    private Font BarFont => _font ??= _cache.GetFont("/Fonts/PizPixel/PizPixel-Bold.ttf", 16);

    public BossBarWidget()
    {
        IoCManager.InjectDependencies(this);

        MinSize = new Vector2(0, 0);
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        UpdateBoss();
    }

    private void UpdateBoss()
    {
        _active = false;

        if (_players.LocalEntity is not { } local)
            return;
        if (!_entMan.TryGetComponent<TransformComponent>(local, out var localXform))
            return;

        var localPosition = Transform.GetWorldPosition(localXform);
        var localMap = localXform.MapID;

        BossComponent? bestComponent = null;
        BossPrototype? bestPrototype = null;
        var bestDistance = float.MaxValue;

        var query = _entMan.AllEntityQueryEnumerator<BossComponent, TransformComponent>();
        while (query.MoveNext(out _, out var boss, out var xform))
        {
            if (!boss.Active || xform.MapID != localMap)
                continue;
            if (!_proto.TryIndex(boss.Boss, out var prototype))
                continue;

            var distance = (Transform.GetWorldPosition(xform) - localPosition).Length();
            if (distance > prototype.DisplayRange || distance >= bestDistance)
                continue;

            bestDistance = distance;
            bestComponent = boss;
            bestPrototype = prototype;
        }

        if (bestComponent == null || bestPrototype == null)
            return;

        _background = bestPrototype.HealthBarBackgroundColor;
        _border = bestPrototype.HealthBarBorderColor;
        _fill = bestPrototype.HealthBarColor;
        _fraction = bestComponent.MaxHealth <= 0f
            ? 0f
            : Math.Clamp(bestComponent.Health / bestComponent.MaxHealth, 0f, 1f);
        _icon = Sprite.Frame0(bestPrototype.Icon);
        _text = MathF.Round(bestComponent.Health).ToString("0");
        _active = true;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        if (!_active)
            return;

        var width = MathF.Min(MaxBarWidth, Size.X - 32f);
        if (width <= 0f)
            return;

        var left = (Size.X - width) / 2f;
        var box = new UIBox2(left, BarTop, left + width, BarTop + 44f);

        handle.DrawRect(box, _background);

        if (_fraction > 0f)
            handle.DrawRect(new UIBox2(left, BarTop, left + width * _fraction, BarTop + 44f), _fill);

        handle.DrawRect(box, _border, false);

        if (_icon != null)
        {
            var iconLeft = left - 52f;
            handle.DrawTextureRect(_icon, new UIBox2(iconLeft, BarTop, iconLeft + 44f, BarTop + 44f));
        }

        var size = handle.GetDimensions(BarFont, _text, 1f);
        var pos = new Vector2(left + (width - size.X) / 2f, BarTop + (44f - size.Y) / 2f);
        handle.DrawString(BarFont, pos, _text, 1f, Color.White, TextOutline.Default);

    }
}
