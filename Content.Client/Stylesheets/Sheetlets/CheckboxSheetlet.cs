using Content.Client.Stylesheets.SheetletConfigs;
using Content.Client.Stylesheets.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Content.Client.Stylesheets.StylesheetHelpers;

namespace Content.Client.Stylesheets.Sheetlets;

[CommonSheetlet]
public sealed class CheckboxSheetlet<T> : Sheetlet<T> where T : PalettedStylesheet, ICheckboxConfig
{
    public override StyleRule[] GetRules(T sheet, object config)
    {
        ICheckboxConfig checkboxCfg = sheet;

        var uncheckedBox = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#120D0D"),
            BorderColor = Color.FromHex("#6E4C45"),
            BorderThickness = new Thickness(1),
        };

        var checkedBox = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#B23A3A"),
            BorderColor = Color.FromHex("#DED0C8"),
            BorderThickness = new Thickness(1),
        };
        return
        [
            E<PanelContainer>()
                .Class(CheckBox.StyleClassCheckBox)
                .Panel(uncheckedBox),
            E<PanelContainer>()
                .Class(CheckBox.StyleClassCheckBox)
                .Class(CheckBox.StyleClassCheckBoxChecked)
                .Panel(checkedBox),
            E<BoxContainer>()
                .Class(CheckBox.StyleClassCheckBox)
                .Prop(BoxContainer.StylePropertySeparation, 10),
        ];
    }
}
