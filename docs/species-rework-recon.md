# Разведка под реворк рас

Цель: зафиксировать, где в коде уже есть механики под каждую задумку, а где придётся писать новое. Ничего в игре не менялось.

## 1. Где живут расы

| Что | Путь |
|---|---|
| Прототипы рас (мобы + органы) | `Resources/Prototypes/Body/Species/*.yml` |
| Базовые компоненты рас | `Resources/Prototypes/Body/species_base.yml` |
| Шаблоны инвентаря | `Resources/Prototypes/InventoryTemplates/*.yml` |
| Наборы модификаторов урона | `Resources/Prototypes/Damage/ModifierSets/species.yml` |
| Речевые звуки | `Resources/Prototypes/Voice/speech_sounds.yml` |
| Кибервер (форк) | `Content.Server/PizReb/Cyberware/*`, `Content.Shared/PizReb/Cyberware/*`, `Resources/Prototypes/PizReb/Cyberware/*` |

Базовая цепочка: `BaseSpeciesMob` → `BaseSpeciesMobNoCrawl` → `BaseSpeciesMobOrganicNoCrawl` → конкретная раса.
В `BaseSpeciesMobNoCrawl` уже лежат: `MeleeWeapon` (Blunt 5), `Fixtures` (radius 0.35, density 185), `SlowOnDamage`, `DamageVisuals`, `Speech`, `Vocal`, `BodyEmotes`.
В `BaseSpeciesMobOrganicNoCrawl`: `Barotrauma`, `PassiveDamage` (регенерация), `Temperature`, `TemperatureDamage`, `Satiation`.

## 2. Готовые рычаги по фичам

| Фича | Якорь | Статус |
|---|---|---|
| HP / крит | `Destructible.thresholds` в `Resources/Prototypes/Entities/Mobs/base.yml`, `MobState`/`MobThresholds` | готово, правится в YAML |
| Стамина | `StaminaComponent.BaseCritThreshold` (по умолчанию 100), `Decay`, `Cooldown` | готово, YAML `Stamina: baseCritThreshold` |
| Скорость | `MovementSpeedModifierComponent` (`BaseWalkSpeed`, `BaseSprintSpeed`, `BaseWeightless*`) | готово, пример — моль |
| Холод/жара | `TemperatureDamage` (`heatDamageThreshold`, `coldDamageThreshold`, `coldDamage`, `heatDamage`), `TemperatureSpeed` | готово, примеры — рептилия, моль, вульпа |
| Давление | `BarotraumaComponent` (`HasImmunity`, `HighPressureMultiplier`, `LowPressureMultiplier`) | готово флагом `HasImmunity` |
| Урон/сопротивления | `Damageable.damageModifierSet` → `species.yml` (`coefficients`) | готово; набор `Slime` уже есть |
| Ближний бой | `MeleeWeaponComponent.damage.types` на мобе (Blunt 5 / Slash 5 у рептилии) | готово, типы урона настраиваются |
| Отталкивание и стан-урон с руки | `CyberwareSystem` (`PushOnHit`, `PushStrength`, `StaminaDamage` через `SharedStaminaSystem`/`ThrowingSystem`) | механика есть в киберверe, выносится в расовый компонент |
| Разброс оружия | `GunSpreadModifierComponent.Spread` + `GunSpreadModifierSystem` (`GunGetAmmoSpreadEvent`) | готово; пример применения — `CyberwareGunSystem` |
| Иммунитет к давлению/кислороду | `Barotrauma.HasImmunity`, `Respirator.damage` | готово |
| Имплант-лимит | `CyberwareComponent.Capacity` (35), `BrainLoad`; ролл 35..73 в `CyberwareSystem.OnMapInit` | готово, диапазон надо сделать расовым |
| Киберпсихоз | `CyberpsychosisSystem`, `CyberpsychosisComponent`, порог `BrainLoad > Capacity` | готово, нужен флаг «не подвержен» |
| Урон от имплантов | `CyberwareComponent.Heat`, тик в `CyberwareSystem` | готово, настраивается |
| Действия/абилки | `SharedActionsSystem.AddAction`, примеры: `IpcSystem`, `DragonSystem`; магазин — `Content.Server/Store/Systems/*` | готово, магазин абилок реализуем через `StoreSystem` |
| DoAfter | `DoAfterArgs.Delay` (public), `DoAfterAttemptEvent<T>` | нет общего множителя, нужен один хук в `DoAfterSystem.TryStartDoAfter` |
| Скорострельность | `GunComponent.FireRate`, `FireRateModified` | готово, но общего модификатора на стрелка нет — нужен аналог spread-модификатора |
| Дальность обзора | `EyeComponent.PvsScale`, `Zoom` (Robust) | готово |
| Размер | `SpriteComponent.Scale` + `Fixtures` radius | готово технически, прецедента в расах нет |
| Речь и эмоции | `Speech.speechSounds`, `Vocal.emoteSounds` + `speech_sounds.yml` | готово |
| Голод/жажда | `Satiation` с прототипами (`NormalSatiationHunger` и т.д.) | готово, но диеты «только мясо» нет |
| Невидимость | `StealthComponent` (`ExamineThreshold`, `Visibility`) + `SharedCardboardBoxSystem` | частично: привязки к свету нет |

## 3. Чего в коде нет и что писать

1. **Расовый профиль одним компонентом.** Предлагаю `SpeciesTraitsComponent` с полями под всё: типы и величина урона с руки, отталкивание, стан-урон, множитель разброса, множитель скорострельности, множитель DoAfter, бонус PVS, диапазон имплант-капацити, флаг «без киберпсихоза», диета, порог пепла, множитель размера. Иначе по каждой фиче придётся править десяток мест.
2. **Диета «только мясо».** В коде нет `FoodType`. Вариант: тег `Meat` на мясных прототипах + `DietComponent` с белым списком и хук в `IngestionSystem` до поедания.
3. **Пепел при >500 ожогов.** Новый систем: слушает изменение урона, при превышении порога спавнит `Ash` (прототип уже есть, используется крематорием) и удаляет тело.
4. **Невидимость в тени.** Нужен серверный расчёт освещённости. Точного API «свет в точке» на сервере нет; рабочая аппроксимация — искать активные `PointLight` в радиусе и считать тайл тёмным. Дальше — `StealthComponent` и запрет клика.
5. **Глобальный множитель DoAfter.** Один хук в `DoAfterSystem.TryStartDoAfter` + компонент. Пример изменения времени уже есть в `ImpairedMobilitySystem` (там `GetStandUpTimeEvent`).
6. **Множитель скорости стрельбы от расы.** По аналогии с `GunSpreadModifierComponent`: компонент на оружии или модификатор `FireRateModified` через событие пересчёта.
7. **Смена типа урона с руки (унатх).** `MeleeWeaponComponent.Damage` меняется в рантайме; переключение — экшеном (`ActionPrototype`) или отдельным компонентом с двумя профилями.
8. **Стена слаймолюда.** Ближайший якорь — `PolymorphSystem` (`Content.Server/Polymorph/Systems`); либо отдельная сущность-стена и подмена тела. Полиморф проще.
9. **Дольше лежать в стане (КПБ).** `KnockDownAttemptEvent` только отменяет, длительность не множит. Нужен либо компонент, который при получении стана добавляет сверху `Knockdown`, либо маленькая правка `SharedStunSystem`.

## 4. Матрица по расам

### Хуманы
- Имплант-капацити 90–135: сейчас ролл 35..73 в `CyberwareSystem.OnMapInit`. Нужен расовый диапазон.
- Всё остальное — дефолт.

### Унатхи
- Урон с руки 15–20, переключение режущий/тупой: `MeleeWeapon.damage.types` + экшен.
- Отталкивание + 8 стан-урона: `MeleeHitEvent` + `ThrowingSystem` + `SharedStaminaSystem` (готовые примеры в `CyberwareSystem`).
- Скорость/HP/стамина выше среднего: `MovementSpeedModifier`, `Destructible.thresholds`, `Stamina.BaseCritThreshold`.
- Огромный разброс: `GunSpreadModifierComponent` на всё оружие в руках (как в `CyberwareGunSystem`).
- Быстро мёрзнут: `TemperatureDamage.coldDamageThreshold`/`coldDamage` + `TemperatureSpeed`.
- Большие: `Sprite.Scale` + радиус фикстуры.

### Моли
- Мало HP: `Destructible.thresholds`.
- 300 стамины: `Stamina.BaseCritThreshold`.
- Скорость и космос: `MovementSpeedModifier` (`BaseWeightless*` — уже используется молью).

### Слаймолюды
- Регенерация: `PassiveDamage` (базовая регенерация уже есть, усилить).
- Стена: `PolymorphSystem`.
- Сопротивления: набор `Slime` в `species.yml` уже даёт Blunt 0.6 / Slash 1.2 / Piercing 1.2 / Cold 1.5 / Poison 0.8 — под ТЗ правится коэффициентами.
- Давление «похуй»: `Barotrauma.HighPressureMultiplier`/`LowPressureMultiplier` или `HasImmunity`.

### Таяраны / Вульпканины
- Пока только звуки: `Speech.speechSounds`, `Vocal.emoteSounds`, `BodyEmotes`.
- У вульп есть готовые коэффициенты Heat 1.3 / Cold 0.65 в `species.yml`.

### КПБ
- Давление: `Barotrauma.HasImmunity`.
- Замерзание/перегрев: узкий диапазон `TemperatureDamage` + `TemperatureSpeed`.
- Без киберпсихоза и лимита: флаг в новом компоненте, проверка в `CyberpsychosisSystem.OnCyberwareChanged`, капацити не ограничивать.
- Урон от имплантов: `CyberwareComponent.Heat` + тик `CyberwareSystem`.
- Магазин абилок: `StoreSystem` (есть UI и листинги) либо `SharedActionsSystem`.
- Медленный: `MovementSpeedModifier`; DoAfter ×0.75 — новый хук; медленная стрельба — модификатор `FireRate`.
- 60 стамины: `Stamina.BaseCritThreshold`; дольше в стане — отдельный хук.

### Флоране
- Имплант-лимит 20–50: расовый диапазон капацити.
- Иммунитет к токсинам: коэффициент `Poison: 0` в своём наборе.
- Скорость: `MovementSpeedModifier`.
- Обзор +2–3 тайла: `EyeComponent.PvsScale`.
- Невидимость в тени: новый систем (см. п. 3.4).
- Огонь 300% и пепел при >500: коэффициент `Heat: 3.0` + систем пепла.
- Только мясо: `DietComponent` + теги.
- Чуть выше: `Sprite.Scale` и радиус фикстуры.

## 5. Риски

- **Апстрим.** Чем больше правок в `species_base.yml` и общих системах (`DoAfterSystem`, `SharedStunSystem`, `CyberwareSystem`), тем дороже мержи. Предпочтение — новые компоненты и подписки на события.
- **Инвентарь.** Шаблоны уже расовые (`InventoryTemplates/*.yml`), четырёхрукие возможны, но UI-сетка `uiWindowPos` в шаблоне должна совпадать с реальным числом слотов.
- **Размер.** `Sprite.Scale` меняет вид, но не коллизию; при увеличении унатхов нужно править `Fixtures`, иначе они будут «проходить» сквозь углы.
- **Кибервер.** Капацити роллится на `MapInit`; если расовый диапазон задавать компонентом, его надо ставить до `MapInit` (в прототипе расы), иначе ролл будет дефолтным.
- **Стан и DoAfter** — самые инвазивные места: один хук в каждом, но они общие для всей игры.

## 6. Предлагаемый порядок

1. Данные без кода: сопротивления, HP, стамина, скорость, температура, давление, разброс (модификатор на оружии), звуки. Это уже даёт 70% различий.
2. `SpeciesTraitsComponent` + расовый капацити и флаг киберпсихоза.
3. DoAfter-множитель и множитель скорострельности (два маленьких хука).
4. Унатхи: переключение урона, отталкивание, стан-урон с руки.
5. Флоране: диета, пепел, невидимость в тени.
6. КПБ: магазин абилок.
7. Слаймолюды: стена через полиморф.
