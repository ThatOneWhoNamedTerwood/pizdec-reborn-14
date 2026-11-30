using Content.Client.Stylesheets.SheetletConfigs;
using Content.Client.Stylesheets.Stylesheets;
using Content.Client.UserInterface.Systems.Chat.Controls;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Content.Client.Stylesheets.StylesheetHelpers;

namespace Content.Client.Stylesheets.Sheetlets.Hud;

[CommonSheetlet]
public sealed class ChatSheetlet<T> : Sheetlet<T> where T: PalettedStylesheet, IButtonConfig
{
    public override StyleRule[] GetRules(T sheet, object config)
    {
        IButtonConfig btnCfg = sheet;

        var chatBg = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#0C0909E6"),
            BorderColor = Color.FromHex("#DED0C84D"),
            BorderThickness = new Thickness(1),
        };

        var chatChannelButton = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#171111F2"),
            BorderColor = Color.FromHex("#6E4C45"),
            BorderThickness = new Thickness(1),
        };
        chatChannelButton.SetContentMarginOverride(StyleBox.Margin.Horizontal, 6);
        chatChannelButton.SetContentMarginOverride(StyleBox.Margin.Vertical, 1);

        var chatFilterButton = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#171111F2"),
            BorderColor = Color.FromHex("#6E4C45"),
            BorderThickness = new Thickness(1),
        };
        chatFilterButton.SetContentMarginOverride(StyleBox.Margin.Horizontal, 4);
        chatFilterButton.SetContentMarginOverride(StyleBox.Margin.Vertical, 1);
        return
        [
            E<PanelContainer>()
                .Class(ChatInputBox.StyleClassChatPanel)
                .Panel(chatBg),
            E<LineEdit>()
                .Class(ChatInputBox.StyleClassChatLineEdit)
                .Prop(LineEdit.StylePropertyStyleBox, new StyleBoxEmpty()),
            E<Button>().Class(ChatInputBox.StyleClassChatFilterOptionButton).Box(chatChannelButton),
            E<ContainerButton>().Class(ChatInputBox.StyleClassChatFilterOptionButton).Box(chatFilterButton),
        ];
    }
}
