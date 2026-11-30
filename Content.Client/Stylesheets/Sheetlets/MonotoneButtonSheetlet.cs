using System.Numerics;
using Content.Client.Stylesheets.Stylesheets;
using Content.Client.Stylesheets.SheetletConfigs;
using Content.Client.UserInterface.Controls;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Content.Client.Stylesheets.StylesheetHelpers;

namespace Content.Client.Stylesheets.Sheetlets;

[CommonSheetlet]
public sealed class MonotoneButtonSheetlet<T> : Sheetlet<T> where T : PalettedStylesheet, IButtonConfig
{
    public override StyleRule[] GetRules(T sheet, object config)
    {
        var monotoneButton = StyleBoxHelpers.RoundedStyleBox(sheet);
        var monotonePressed = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#5E2622"),
            BorderColor = Color.FromHex("#B23A3A"),
            BorderThickness = new Thickness(1),
            ContentMarginTopOverride = 2,
            ContentMarginBottomOverride = 2,
            ContentMarginLeftOverride = 14,
            ContentMarginRightOverride = 14,
        };

        return
        [
            // Unfilled
            E<MonotoneButton>()
                .Box(monotoneButton),
            E<MonotoneButton>()
                .Class(StyleClass.ButtonOpenLeft)
                .Box(monotoneButton),
            E<MonotoneButton>()
                .Class(StyleClass.ButtonOpenRight)
                .Box(monotoneButton),
            E<MonotoneButton>()
                .Class(StyleClass.ButtonOpenBoth)
                .Box(monotoneButton),

            // Filled
            E<MonotoneButton>()
                .PseudoPressed()
                .Box(monotonePressed)
                .Prop(Button.StylePropertyModulateSelf, Color.White),
            E<MonotoneButton>()
                .Class(StyleClass.ButtonOpenLeft)
                .PseudoPressed()
                .Box(monotonePressed)
                .Prop(Button.StylePropertyModulateSelf, Color.White),
            E<MonotoneButton>()
                .Class(StyleClass.ButtonOpenRight)
                .PseudoPressed()
                .Box(monotonePressed)
                .Prop(Button.StylePropertyModulateSelf, Color.White),
            E<MonotoneButton>()
                .Class(StyleClass.ButtonOpenBoth)
                .PseudoPressed()
                .Box(monotonePressed)
                .Prop(Button.StylePropertyModulateSelf, Color.White),
        ];
    }
}
