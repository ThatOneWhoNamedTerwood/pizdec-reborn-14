# Перекраска всего интерфейса: бриф для другой нейросети

Документ самодостаточный: его можно целиком скопировать в другой чат вместе с путём к репозиторию.

## Задача

Перекрасить **весь** интерфейс форка SS14 в новую палитру, не меняя вёрстку, не заменяя спрайтовые элементы (слоты, иконки предметов, действий, алертов) и не ломая динамические контейнеры.

Итог должен применяться ко всем окнам, кнопкам, полям ввода, вкладкам, скроллбарам, тултипам, чату, инвентарю, хотбару, лобби и меню персонажа.

## Где что лежит

### 1. Движковый слой темы (окна, кнопки, поля, вкладки, скроллбары)

- Определение темы: `RobustToolbox/Robust.Client/UserInterface/Themes/UiTheme.cs`, прототип `uiTheme`.
- Базовая тема движка: `RobustToolbox/Resources/EnginePrototypes/UserInterface/uiThemes.yml`, id `Default`.
  Ключи: `rootBackground`, `windowBackground`, `windowBorder`, `windowHeader`, `windowCloseButton*`, `scrollBar*`, `buttonBackground*`, `buttonBorder*`, `lineEdit*`, `tabContainer*`.
- Контентные темы (слоты, хранилища, осмотр): `Resources/Prototypes/themes.yml`, тип `uiTheme`, 8 тем (`SS14DefaultTheme`, `SS14PlasmafireTheme`, …).
  Ключи: `whiteText`, `slotSelectedGold`, `slotColor`, `slotOutline`, `slotText`, `nanoGold`, `goodGreenFore`, `concerningOrangeFore`, `dangerousRedFore`, `disabledFore`, `_itemstatus_*`.
- Список тем для выпадающего меню: `Resources/Prototypes/hud.yml`, тип `hudTheme` (`path` = папка текстур).
- Выбор темы: CVar `interface.theme` (`RobustToolbox/Robust.Shared/CVars.cs`, `CVar.CLIENTONLY | CVar.ARCHIVE`), применяется в `Content.Client/Entry/EntryPoint.cs` (`SetActiveTheme`).

Важно: `UITheme.ResolveColor` сначала ищет ключ в активной теме, потом в `Default`. Поэтому полноценная перекраска движковых контролов = добавить все ключи движка в свою контентную тему.

### 2. Стили контента (палитры и хардкод)

- `Content.Client/Stylesheets/Palette/Palettes.cs` — основные палитры: `Navy`, `Cyan`, `Slate`, `Neutral`, `Red`, `Amber`, `Green`, `Gold`, `Maroon`, `Status`, `AlphaModulate`.
- `Content.Client/Stylesheets/Stylesheets/NanotrasenStylesheet.Palettes.cs` — какая палитра за что отвечает:
  `PrimaryPalette = Navy`, `SecondaryPalette = Slate`, `PositivePalette = Green`, `NegativePalette = Red`, `HighlightPalette = Gold`.
- `Content.Client/Stylesheets/Stylesheets/SystemStylesheet.Palettes.cs` — то же для системного (силиконового) интерфейса.
- `Content.Client/Stylesheets/StyleNano.cs` — устаревший, но всё ещё используемый набор статических цветов: `PanelDark`, `NanoGold`, `GoodGreenFore`, `ConcerningOrangeFore`, `DangerousRedFore`, `DisabledFore`, `ButtonColor*`, `Point*`, `FancyTree*`, `ItemStatusNotHeldColor` и десятки других.
- `Content.Client/Stylesheets/CommonStylesheet.cs` — хардкод цветов и пути к текстурам: `DeepPanelBackgroundColor`, `DeepPanelBorderColor`, `WindowHeaderTexturePath`, `WindowBackgroundPath`, `TooltipBoxPath`, `LineEditPath`, `NanoHeadingPath`, `Slider*`, `Radial/*` и т.д.
- `Content.Client/Stylesheets/Sheetlets/*.cs` — 25 sheetlet'ов (Button, Window, Label, TabContainer, Scrollbar, Slider, ProgressBar, Lobby, MenuButton, ItemList, Text, …). Часть цветов берёт из палитр, часть задаёт литералами.
- `Content.Client/Stylesheets/StyleSpace.cs` — старая системная тема.
- Всего в `Content.Client/Stylesheets` около **115** вызовов `Color.FromHex(...)` — их надо пройти все.

### 3. Текстуры

- `/Textures/Interface/Nano/` — 110 файлов: фон окна, заголовок, кнопки, поля, вкладки, тултипы, слайдеры, скроллбары, иконки.
- `/Textures/Interface/Default/` — 74 файла: слоты, стрелки, `SlotBackground.png`, `template_small.png`, `item_status_*`.
- Остальные темы: `/Textures/Interface/Plasmafire/`, `Slimecore/`, `Clockwork/`, `Retro/`, `Minimalist/`, `Ashen/`, `TrasenKnox/`.
- Силуэты слотов: `/Textures/Interface/<Theme>/Slots/*.png`, 32×32, движок растягивает до 64×64.
- Многие текстуры — растеризованные SVG (`*.svg.96dpi.png`, `*.svg.192dpi.png`) с `.yml`-метаданными. Если правится SVG, PNG надо перегенерировать; если правится PNG, не забыть про масштаб 2×.

### 4. XAML и код вне стилей

- В `Content.Client/**/*.xaml` могут быть захардкожены `Foreground=`, `Background=`, `Modulate=`, `StyleClasses=`.
- Поиск: `grep -rn "FromHex\\|Foreground=\\|Background=\\|Modulate=" Content.Client --include=*.xaml --include=*.cs`.
- Цвета в игровых оверлеях/виджетах: `Content.Client/Overlays`, `Content.Client/UserInterface`, `Content.Client/PizReb` — тоже проверить.

### 5. Шрифты

- `Content.Client/Stylesheets/Fonts/NotoFontFamilyStack.cs` — путь-шаблон `/Fonts/NotoSans{variant}/NotoSans{variant}-{0}.ttf`, `FontKind` = Regular/Bold/Italic/BoldItalic.
- Размеры: `NanotrasenStylesheet` (`PrimaryFontSize = 12`, шаг 2) и `BaseStylesheet.Fonts.cs`.
- Если меняется шрифт — класть файлы в `Resources/Fonts/...` и менять шаблон/класс; пиксельные шрифты должны использоваться в целых размерах, иначе мыло.

## Порядок работ

1. **Зафиксировать палитру.** Одна таблица: фон, панель, панель-2, граница, акцент, опасность, успех, текст, тусклый текст. Все цвета дальше берутся только из неё.
2. **Палитры контента.** Переписать `Palettes.cs` (все `FromHexBase`) и при необходимости роли в `NanotrasenStylesheet.Palettes.cs` / `SystemStylesheet.Palettes.cs`.
3. **Легаси-цвета.** Пройти `StyleNano.cs`, `CommonStylesheet.cs`, `StyleSpace.cs`, `Sheetlets/*.cs`, заменить литералы на палитру. Искать `FromHex`, `Color.`, `new Color(`.
4. **Тема движка.** Скопировать блок `SS14DefaultTheme` из `Resources/Prototypes/themes.yml` в новую `PizdecTheme`, добавить **все** ключи движка из `uiThemes.yml` (`windowBackground`, `buttonBackground`, `lineEditBackground`, `tabContainer*` и остальные), плюс контентные ключи слотов. `path` — новая папка `/Textures/Interface/Pizdec/`.
5. **Текстуры.** Скопировать `Interface/Default` → `Interface/Pizdec`, перекрасить под палитру. Отдельно — `Slots/*.png` и `SlotBackground.png`, `template_small.png`, `item_status_*`.
6. **Подключить тему.** Добавить `hudTheme` в `Resources/Prototypes/hud.yml`; в `EntryPoint.cs` при пустом `interface.theme` ставить `PizdecTheme` (не менять дефолт CVar в движке, если не хочешь трогать RobustToolbox).
7. **Шрифты.** При необходимости заменить `NotoFontFamilyStack` на свой класс/шрифт.
8. **Сборка и проверка.** `dotnet build Content.Client -c Debug`, запуск клиента, обход всех окон.

## Как проверять

- Ошибки `Failed to resolve texture` в логе клиента — битые пути после переименования папки.
- Ошибки `UITheme: <id> not found in resources!` — нет папки текстур.
- Пропавшие слоты/иконки — не переименовывать `Slots/*.png`, сохранять имена.
- Тултипы и 9-slice: у `StyleBoxTexture` менять `Texture`/`Modulate`, а не `PatchMargin`, иначе поедут углы.
- Проверить: лобби, меню персонажа, чат, инвентарь, хотбар, действия, алерты, КПБ-магазин, ПДА, консоли, вендоматы, тултипы, скроллбары, вкладки.
- `dotnet test Content.Tests` — прототипы должны грузиться.

## Чего НЕ делать

- Не заменять `SlotControl`, `SpriteView`, иконки предметов/действий/алертов плоскими квадратами.
- Не менять `uiWindowPos` в шаблонах инвентаря и не ломать динамические группы слотов.
- Не хардкодить цвета в XAML — только через `StyleClasses`/палитры.
- Не менять `PatchMargin` у 9-slice текстур.
- Не трогать `RobustToolbox`, если можно обойтись контентом.

## Готовый промпт для другого чата

> Ты работаешь с форком Space Station 14. Репозиторий: `<ПУТЬ>`.
>
> Задача: перекрасить **весь** интерфейс в палитру `<палитра>`, не меняя вёрстку и не заменяя спрайтовые элементы (слоты, иконки предметов, действий, алертов).
>
> Архитектура интерфейса:
> - движковый слой тем: `RobustToolbox/Robust.Client/UserInterface/Themes/UiTheme.cs`, базовая тема `RobustToolbox/Resources/EnginePrototypes/UserInterface/uiThemes.yml` (id `Default`), контентные темы `Resources/Prototypes/themes.yml` (тип `uiTheme`), список тем `Resources/Prototypes/hud.yml`, выбор через CVar `interface.theme` в `Content.Client/Entry/EntryPoint.cs`;
> - палитры контента: `Content.Client/Stylesheets/Palette/Palettes.cs`, роли в `Content.Client/Stylesheets/Stylesheets/NanotrasenStylesheet.Palettes.cs` и `SystemStylesheet.Palettes.cs`;
> - легаси-цвета: `Content.Client/Stylesheets/StyleNano.cs`, `CommonStylesheet.cs`, `StyleSpace.cs`, `Sheetlets/*.cs` (около 115 `Color.FromHex`);
> - текстуры: `Resources/Textures/Interface/Nano` (110 файлов), `Resources/Textures/Interface/Default` (74), силуэты слотов `Resources/Textures/Interface/<Theme>/Slots/*.png` 32×32;
> - шрифты: `Content.Client/Stylesheets/Fonts/NotoFontFamilyStack.cs`.
>
> Порядок:
> 1. Переписать палитры в `Palettes.cs` и роли в `NanotrasenStylesheet.Palettes.cs` / `SystemStylesheet.Palettes.cs`.
> 2. Заменить все хардкод-цвета в `StyleNano.cs`, `CommonStylesheet.cs`, `StyleSpace.cs`, `Sheetlets/*.cs`.
> 3. Создать `uiTheme` `PizdecTheme` в `themes.yml`: все ключи движка из `uiThemes.yml` + контентные ключи слотов; `path: /Textures/Interface/Pizdec/`.
> 4. Скопировать `Interface/Default` → `Interface/Pizdec`, перекрасить текстуры (окно, кнопки, поля, вкладки, тултипы, слоты).
> 5. Добавить `hudTheme` в `hud.yml`, при пустом `interface.theme` ставить `PizdecTheme` в `EntryPoint.cs`.
> 6. `dotnet build Content.Client -c Debug`, запустить клиент, обойти лобби, меню персонажа, чат, инвентарь, хотбар, действия, алерты, ПДА, консоли, тултипы.
>
> Ограничения: не менять вёрстку; не заменять `SlotControl`/`SpriteView`/иконки; не менять `PatchMargin`; не хардкодить цвета в XAML; не трогать `RobustToolbox`, если можно обойтись контентом.
>
> Отчёт: список изменённых файлов, что осталось неперекрашенным, скриншоты/описание проверки.
