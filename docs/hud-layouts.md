# HUD: устройство «Типа HUD» и как добавить свой

Собрано по коду клиента и движка. Термины: `экран` = класс-наследник `UIScreen`, `виджет` = наследник `UIWidget`, `контроллер` = наследник `UIController`.

## 1. Что сейчас называется «Тип HUD»

| Слой | Файл | Суть |
|---|---|---|
| CVar | `Content.Shared/CCVar/CCVars.Interface.cs:22` | `ui.layout`, строкой, `CLIENTONLY \| ARCHIVE`, дефолт `Default` |
| Enum | `Content.Client/UserInterface/Screens/ScreenType.cs:3` | `Default`, `Separated` |
| Загрузка | `Content.Client/Gameplay/GameplayState.cs:114` | `LoadMainScreen()`: парсит CVar, `switch`, `LoadScreen<T>()` |
| Перезагрузка | `Content.Client/Gameplay/GameplayState.cs:48` | подписка на `ui.layout`, `ReloadMainScreen()` |
| Опции | `Content.Client/Options/UI/Tabs/MiscTab.xaml.cs:33` | список строится из `Enum.GetValues(typeof(ScreenType))` |
| Локализация | `Resources/Locale/{ru-RU,en-US}/escape-menu/ui/options-menu.ftl:93` | `ui-options-hud-layout-default`, `-separated`; заголовок `ui-options-hud-layout` |

Движок: `RobustToolbox/Robust.Client/UserInterface/UserInterfaceManager.UIScreens.cs`. Все экраны создаются **один раз** при старте (рефлексия по наследникам `UIScreen`), `LoadScreen` только добавляет готовый инстанс в `ScreenRoot`. Значит состояние виджетов (чат, история, размеры) переживает переключение типа HUD.

Добавление третьего типа: enum + `case` в `LoadMainScreen` + класс/`xaml` экрана + `case` в двух местах чата + `case` в голосованиях + FTL-ключ.

## 2. Где стоят проверки типа экрана

| Место | Что делает | Нужно |
|---|---|---|
| `Content.Client/Gameplay/GameplayState.cs:122` | выбор экрана по enum | новый `case` |
| `Content.Client/UserInterface/Systems/Chat/ChatUIController.cs:304` | `switch`: берёт `ChatBox`, применяет сохранённый размер, вешает `StoreChatSize` | новый `case`, иначе чат уйдёт в `default` и размер перестанет сохраняться |
| `Content.Client/UserInterface/Systems/Chat/ChatUIController.cs:362` | `switch`: в какой CVar писать размер | новый `case` + свой CVar |
| `Content.Client/UserInterface/Systems/Vote/VoteUIController.cs:24` | `switch`: куда класть попап голосований | новый `case`, иначе голосование не покажется |
| `Content.Client/Options/UI/Tabs/MiscTab.xaml.cs:36` | FTL-имя пункта `ui-options-hud-layout-<enum в нижнем регистре>` | ключ в двух локалях |

## 3. Контракт экрана

База — `Content.Client/UserInterface/Screens/InGameScreen.cs`: `ChatBox`, `SetChatSize`, `OnChatResized`.

Виджеты, которые ищут контроллеры:

| Виджет | Кто ищет | Если нет |
|---|---|---|
| `MainViewport` | `GameplayState.Viewport`, `ViewportUIController` | нет игрового поля |
| `ChatBox` | `ChatUIController:318`, `:273` | `Exception("Cannot get chat box in screen!")` |
| `InventoryGui` | `HotbarUIController:61` | слоты не регистрируются |
| `HotbarGui` | `HotbarUIController:48` | хотбар и руки не перезагружаются |
| `AlertsUI` | `AlertsUIController:20` | алерты не привязываются |
| `ActionsBar` | `ActionUIController:59` | панель действий не заполняется |
| `GameTopMenuBar` | `GameTopMenuBarUIController:28` и 8 контроллеров кнопок | кнопки мертвы |
| `GhostGui` | `GhostUIController:19` | нет кнопок призрака |

Плюс контролы по имени: `ViewportContainer` (корень речевых пузырей, `ChatUIController:255`) и `VoteMenu` (`VoteUIController`).

`UIScreen` хранит виджеты по точному типу (`UIScreen.cs:157`), два виджета одного типа → `Exception("Tried to add duplicate widget to screen!")`. Один `ChatBox` на экран, один `HotbarGui` и т.д.

`ResizableChatBox : ChatBox`, но регистрируется под своим типом: `GetWidget<ChatBox>()` его не видит, поэтому экран обязан отдавать чат свойством (так делает `DefaultGameScreen:52`).

## 4. Элементы

| Элемент | Класс / xaml | Размер | Default | Separated |
|---|---|---|---|---|
| Меню | `Systems/MenuBar/Widgets/GameTopMenuBar.xaml` | 70×64 и 42×64 | `TopLeft`, 10 | правая панель |
| Действия | `Systems/Actions/Widgets/ActionsBar.xaml` | `MaxSize 64×9999`, `Rows=1` | под меню | `TopLeftContainer` |
| Голосования | `BoxContainer Name="VoteMenu"` | — | под действиями | под действиями |
| Инвентарь | `Systems/Inventory/Widgets/InventoryGui.xaml` | слот 64×64, `MaxColumns=3` | `BottomLeft`, 5 | `BottomLeft`, 5 |
| Хотбар | `Systems/Hotbar/Widgets/HotbarGui.xaml` | слоты 64, руки 6, панели 125×60 | `BottomWide`, 5 | `BottomWide`, 5 |
| Чат | `Systems/Chat/Widgets/ChatBox.xaml` | `MinSize 465×225` | `TopRight`, 10, ресайз | панель `MinWidth=300` |
| Алерты | `Systems/Alerts/Widgets/AlertsUI.xaml` | 64×64, иконка до 64 | `TopRight`, под чатом | `CenterRight`, 10 |
| Призрак | `Systems/Ghost/Widgets/GhostGui.xaml` | кнопки в ряд | `BottomWide`, 80 | `BottomWide`, 80 |

Вне экрана, в `PopupRoot`: FPS, версия (`GameplayState.cs:56`), киллфид PizReb (`PizRebDeathmatchClientSystem.cs:57`). Ещё выше — оверлеи (`BossBarOverlay`, `PizRebHealthOverlay`, `ShowHandItemOverlay`).

## 5. Раскладка

`LayoutContainer`: четыре якоря (0..1), четыре `margin` в пикселях (бывают отрицательными), два `Grow`. `SetAnchorPreset(..., LayoutPreset.Wide)`, `SetAnchorAndMarginPreset(..., margin)`, `LayoutPreset` — 16 вариантов (`LayoutContainer.cs:680`). `BoxContainer` — ряд/колонка с `SeparationOverride`, `SplitContainer` — деление с перетаскиваемой границей.

`AutoscaleMaxResolution` в конструкторе экрана пишет **глобальные** CVar `interface.resolutionAutoScaleUpperCutoffX/Y` (`UIScreen.cs:18`), а не поле экземпляра. Все экраны создаются при старте, поэтому свой масштаб отдельному экрану так не задать.

## 6. Стиль

1. `uiTheme` — `Resources/Prototypes/themes.yml` (текстуры слотов и цвета), список тем — `Resources/Prototypes/hud.yml`, CVar `interface.theme`. Тема задаёт вид слотов, не расположение.
2. Stylesheet — `Content.Client/Stylesheets/**`: панели, окна, кнопки, вкладки, шрифты; цвета из `Palettes` (`Stylesheets/Palette/Palettes.cs:14`): `Navy #8b3738`, `Slate #6c4d4c`, `Gold #c57777`, статусы `#3c854a / #c18e36 / #f2c94c`.
3. Спрайты сущностей — не трогаются (`docs/ui-audit.md`).

Фон чата — `SecondaryPalette.Background` с альфой 221/255 (`Sheetlets/Hud/ChatSheetlet.cs:18`), панель Separated — `#3a2827` в xaml (`SeparatedChatGameScreen.xaml:31`), прозрачность чата — CVar `ChatWindowOpacity` (`ChatUIController:271`). Скругления: `StyleBoxFlat` с радиусом или `StyleBoxTexture` с `SetPatchMargin`. Готовые классы — `Stylesheets/StyleClass.cs`.

## 7. Грабли

- `ResizableChatBox` рассчитан на верхний правый угол: считает `MarginLeft` от правого края (`ResizableChatBox.cs:229`), клампит `MinLeft = 500` и `MinDistanceFromBottom = 255`. В докованной панели он не годится, только `ChatBox` в контейнере.
- `ChatBox` минимум 465×225: в узкой панели распирает экран, для 300 px нужен `MinSize="0 0"` (как в Separated).
- `AlertsUI` в Default сдвигается вниз по низу чата (`DefaultGameScreen:49`) — привязка к чату зашита в код экрана.
- `ActionsBar` не ограничивает себя сам: `MaxGridHeight` и `MaxGridWidth` считает экран (`DefaultGameScreen:33`, `SeparatedChatGameScreen:37`).
- FPS-счётчик по умолчанию в левом верхнем углу (`PopupRoot`), там же окажутся алерты.
- Enum без FTL-ключа → в дропдауне сырое имя ключа.

## 8. Что сделано: `ScreenType.Dock`

Живой скриншот — `docs/hud-dock.png`, макет — `docs/ui-dock-v1.png`.

| Часть | Где | Решение |
|---|---|---|
| Тип HUD | `ScreenType.cs`, `GameplayState.cs` | третий пункт `Dock`, в опциях «Доковый» |
| Экран | `Screens/DockGameScreen.xaml(.cs)` | новый экран, `Default` не тронут |
| Меню + чат | `DockGameScreen.xaml.cs` | `MenuStrip` с `GameTopMenuBar` над `ResizableChatBox`, ширина полосы следует за чатом через `Chat.OnResized` |
| Алерты | там же | `AlertContainer.Orientation = Horizontal`, шаг 26, якорь `TopLeft` |
| Действия | `ActionsBar.xaml`, `ActionUIController.cs` | 16 слотов в ряд по 48 px, страницы `◀ 1/2 ▶`, размер иконки — параметр `ActionButton(..., size)` |
| Хотбар, инвентарь, призрак, вьюпорт | там же | прежние якоря |
| Боссбар | `BossBarOverlay.cs` | в режиме `Dock` уже и ниже строки алертов, по центру свободной части |
| FPS | `GameplayState.PlaceFpsCounter` | в режиме `Dock` под алертами, иначе прежние координаты |

Не проверено вживую: страницы при >16 действиях, позиция боссбара, ресайз чата мышью.

## 9. Порядок работ

1. `ScreenType.Dock`, `case` в `LoadMainScreen`.
2. `DockGameScreen.xaml` + `.xaml.cs`: обязательные виджеты, `ViewportContainer`, `VoteMenu`, якоря из макета.
3. `case` в чате (оба места) + CVar `ui.dock_chat_size`.
4. `case` в `VoteUIController`.
5. FTL: `ui-options-hud-layout-dock` в `ru-RU` и `en-US`.
6. Проверка: смена типа в опциях, чат/голосование/алерты/действия/хотбар, полный инвентарь, ресайз окна, 1280×720 и 1920×1080, скриншоты.
