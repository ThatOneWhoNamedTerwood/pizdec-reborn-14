using Content.Client.Stylesheets.SheetletConfigs;
using Robust.Client.Graphics;
using Content.Client.Stylesheets.Stylesheets;
using Content.Client.UserInterface.Controls;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Content.Client.Stylesheets.StylesheetHelpers;

namespace Content.Client.Stylesheets.Sheetlets;

[CommonSheetlet]
public sealed class SwitchButtonSheetlet<T> : Sheetlet<T> where T : PalettedStylesheet, ISwitchButtonConfig
{
    public override StyleRule[] GetRules(T sheet, object config)
    {
        ISwitchButtonConfig switchButtonCfg = sheet;

        var trackFill = new StyleBoxFlat { BackgroundColor = Color.FromHex("#2A1E16") };
        var trackOutline = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#120D0D"),
            BorderColor = Color.FromHex("#6E4C45"),
            BorderThickness = new Thickness(1),
        };
        var thumbFill = new StyleBoxFlat { BackgroundColor = Color.FromHex("#B23A3A") };
        var thumbOutline = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#B23A3A"),
            BorderColor = Color.FromHex("#DED0C8"),
            BorderThickness = new Thickness(1),
        };
        var symbolOff = new StyleBoxFlat { BackgroundColor = Color.FromHex("#6E4C45") };
        var symbolOn = new StyleBoxFlat { BackgroundColor = Color.FromHex("#DED0C8") };

        return
        [
            // SwitchButton
            E<SwitchButton>().Prop(SwitchButton.StylePropertySeparation, 10),

            E<SwitchButton>()
                .ParentOf(E<PanelContainer>().Class(SwitchButton.StyleClassTrackFill))
                .Panel(trackFill),

            E<SwitchButton>()
                .ParentOf(E<PanelContainer>().Class(SwitchButton.StyleClassTrackOutline))
                .Panel(trackOutline),

            E<SwitchButton>()
                .ParentOf(E<PanelContainer>().Class(SwitchButton.StyleClassThumbFill))
                .Panel(thumbFill)
                .HorizontalAlignment(Control.HAlignment.Left),

            E<SwitchButton>()
                .ParentOf(E<PanelContainer>().Class(SwitchButton.StyleClassThumbOutline))
                .Panel(thumbOutline)
                .HorizontalAlignment(Control.HAlignment.Left),

            E<SwitchButton>()
                .ParentOf(E<PanelContainer>().Class(SwitchButton.StyleClassSymbol))
                .Panel(symbolOff),

            // Pressed styles
            E<SwitchButton>()
                .PseudoPressed()
                .ParentOf(E<PanelContainer>().Class(SwitchButton.StyleClassTrackFill))
                .Modulate(sheet.PositivePalette.Text),

            E<SwitchButton>()
                .PseudoPressed()
                .ParentOf(E<PanelContainer>().Class(SwitchButton.StyleClassSymbol))
                .Panel(symbolOn),

            E<SwitchButton>()
                .PseudoPressed()
                .ParentOf(E<PanelContainer>().Class(SwitchButton.StyleClassThumbFill))
                .HorizontalAlignment(Control.HAlignment.Right),

            E<SwitchButton>()
                .PseudoPressed()
                .ParentOf(E<PanelContainer>().Class(SwitchButton.StyleClassThumbOutline))
                .HorizontalAlignment(Control.HAlignment.Right),

            // Disabled styles
            E<SwitchButton>()
                .PseudoDisabled()
                .ParentOf(E<PanelContainer>().Class(SwitchButton.StyleClassTrackFill))
                .Modulate(sheet.SecondaryPalette.DisabledElement),

            E<SwitchButton>()
                .PseudoDisabled()
                .ParentOf(E<PanelContainer>().Class(SwitchButton.StyleClassTrackOutline))
                .Modulate(sheet.SecondaryPalette.DisabledElement),

            E<SwitchButton>()
                .PseudoDisabled()
                .ParentOf(E<PanelContainer>().Class(SwitchButton.StyleClassThumbFill))
                .Modulate(sheet.PrimaryPalette.DisabledElement),

            E<SwitchButton>()
                .PseudoDisabled()
                .ParentOf(E<PanelContainer>().Class(SwitchButton.StyleClassThumbOutline))
                .Modulate(sheet.PrimaryPalette.TextDark),

            E<SwitchButton>()
                .PseudoDisabled()
                .ParentOf(E<PanelContainer>().Class(SwitchButton.StyleClassSymbol))
                .Modulate(sheet.SecondaryPalette.TextDark),

            E<SwitchButton>()
                .PseudoDisabled()
                .ParentOf(E<Label>())
                .Modulate(sheet.PrimaryPalette.TextDark),

            // Both pressed & disabled styles
            // Note that some of the pressed-only and disabled-only styles do not conflict
            // and will also be used
            E<SwitchButton>()
                .PseudoPressed()
                .PseudoDisabled()
                .ParentOf(E<PanelContainer>().Class(SwitchButton.StyleClassTrackFill))
                .Modulate(sheet.PositivePalette.DisabledElement),

            E<SwitchButton>()
                .PseudoPressed()
                .PseudoDisabled()
                .ParentOf(E<PanelContainer>().Class(SwitchButton.StyleClassSymbol))
                .Modulate(sheet.PositivePalette.Text),
        ];
    }
}
