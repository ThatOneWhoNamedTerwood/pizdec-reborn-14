using System.Numerics;
using Content.Client.Resources;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.PizReb.Hooman;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Shared.Enums;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Maths;
namespace Content.Client.PizReb.Hooman;
public sealed partial class HoomanStateOverlay : Overlay
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IResourceCache _cache = default!;
    private readonly MobStateSystem _mobState;
    private readonly Font _titleFont;
    private readonly Font _tabFont;
    private readonly Font _smallFont;
    private static readonly Color Background = Color.FromHex("#0B0B0FE6");
    private static readonly Color Frame = Color.FromHex("#8C1D1D");
    private static readonly Color ActiveBackground = Color.FromHex("#3A0E0E");
    private static readonly Color ActiveText = Color.FromHex("#FFF4E6");
    private static readonly Color InactiveText = Color.FromHex("#8A8A8A");
    private static readonly Color TitleColor = Color.FromHex("#FF5A5F");
    private static readonly Color SubtitleColor = Color.FromHex("#FFD76A");
    public override OverlaySpace Space => OverlaySpace.ScreenSpace;
    public HoomanStateOverlay()
    {
        IoCManager.InjectDependencies(this);
        _mobState = _entMan.System<MobStateSystem>();
        _titleFont = _cache.GetFont("/Fonts/PizPixel/PizPixel-Bold.ttf", 16);
        _tabFont = _cache.GetFont("/Fonts/PizPixel/PizPixel-Bold.ttf", 12);
        _smallFont = _cache.GetFont("/Fonts/PizPixel/PizPixel-Bold.ttf", 10);
    }
    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        if (_players.LocalEntity is not { } local)
            return false;
        return _entMan.HasComponent<HoomanComponent>(local);
    }
    protected override void Draw(in OverlayDrawArgs args)
    {
        if (_players.LocalEntity is not { } local)
            return;
        if (!_entMan.TryGetComponent<HoomanComponent>(local, out var comp))
            return;
        if (_entMan.TryGetComponent<MobStateComponent>(local, out var mobState) && !_mobState.IsAlive(local, mobState))
            return;
        var uiScale = (args.ViewportControl as Control)?.UIScale ?? 1f;
        var viewportSize = args.Viewport.Size;
        var panelWidth = 396f * uiScale;
        var panelHeight = 84f * uiScale;
        var x = (viewportSize.X - panelWidth) / 2f;
        var y = 10f * uiScale;
        var panel = new UIBox2(x, y, x + panelWidth, y + panelHeight);
        args.ScreenHandle.DrawRect(panel, Background);
        args.ScreenHandle.DrawRect(panel, Frame, false);
        args.ScreenHandle.DrawString(_titleFont, new Vector2(x + 14f * uiScale, y + 6f * uiScale), Loc.GetString("hooman-hud-title"), uiScale, TitleColor, TextOutline.Default);
        DrawTabs(args, comp, x, y, uiScale);
        if (comp.State == HoomanState.Imitation)
        {
            var outfit = Loc.GetString(GetDisguiseLoc(comp.Disguise));
            var line = Loc.GetString("hooman-hud-imitation-line", ("outfit", outfit));
            args.ScreenHandle.DrawString(_smallFont, new Vector2(x + 16f * uiScale, y + 62f * uiScale), line, uiScale, SubtitleColor, TextOutline.Default);
        }
    }
    private void DrawTabs(in OverlayDrawArgs args, HoomanComponent comp, float x, float y, float uiScale)
    {
        var tabs = new[]
        {
            (HoomanState.Base, Loc.GetString("hooman-hud-base")),
            (HoomanState.Shroud, Loc.GetString("hooman-hud-shroud")),
            (HoomanState.Imitation, Loc.GetString("hooman-hud-imitation")),
        };
        var tabWidth = 120f * uiScale;
        var tabX = x + 14f * uiScale;
        var tabY = y + 34f * uiScale;
        foreach (var (state, label) in tabs)
        {
            var active = state == comp.State;
            var textSize = args.ScreenHandle.GetDimensions(_tabFont, label, uiScale);
            if (active)
            {
                var tabRect = new UIBox2(tabX, tabY - 3f * uiScale, tabX + tabWidth - 8f * uiScale, tabY + textSize.Y + 4f * uiScale);
                args.ScreenHandle.DrawRect(tabRect, ActiveBackground);
                args.ScreenHandle.DrawRect(tabRect, Frame, false);
            }
            var textPos = new Vector2(tabX + (tabWidth - 8f * uiScale - textSize.X) / 2f, tabY);
            args.ScreenHandle.DrawString(_tabFont, textPos, label, uiScale, active ? ActiveText : InactiveText, TextOutline.Default);
            tabX += tabWidth;
        }
    }
    private static LocId GetDisguiseLoc(HoomanDisguise disguise)
    {
        return disguise switch
        {
            HoomanDisguise.Security => "hooman-disguise-security",
            HoomanDisguise.Engineer => "hooman-disguise-engineer",
            HoomanDisguise.Passenger => "hooman-disguise-passenger",
            HoomanDisguise.Janitor => "hooman-disguise-janitor",
            HoomanDisguise.Robber => "hooman-disguise-robber",
            HoomanDisguise.Doctor => "hooman-disguise-doctor",
            _ => "hooman-disguise-security",
        };
    }
}
