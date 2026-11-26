# Разведка под реворк рас (v2, по Resources)

Учёл замечания: кибервер трогаем только в части вместимости, тени и станы отложены, всё остальное искал в `Resources`.

## 1. Диета «только мясо» — уже есть

Механика желудка:

- `StomachComponent.SpecialDigestible` — белый список того, что желудок вообще переваривает.
- `StomachComponent.IsSpecialDigestibleExclusive` — если `true`, то можно есть **только** то, что проходит список.
- Проверка: `Content.Shared/Nutrition/EntitySystems/IngestionSystem.cs`, строки ~195–235.
- Поле у еды: `EdibleComponent.RequiresSpecialDigestion`.

Пример, который ты имел в виду — унатхи:

```
id: OrganReptilianStomach
- type: Stomach
  specialDigestible:
    tags:
    - Fruit
    - ReptilianFood
    - Meat
    - Pill
    - Crayon
    - Paper
```

Тег `Meat` объявлен в `Resources/Prototypes/tags.yml` и проставлен мясным прототипам (`Resources/Prototypes/Entities/Objects/Consumable/Food/meat.yml` и др.).

Флорану достаточно своего желудка с `specialDigestible: tags: [Meat]` и `IsSpecialDigestibleExclusive: true`. Новый код не нужен, только прототип органа/желудка.

## 2. Сгорание в пепел — уже есть

`Resources/Prototypes/Entities/Mobs/base.yml`, `BaseMobDestructible`:

```
- type: Destructible
  thresholds:
  - trigger: !type:DamageTypeTrigger
      damageType: Heat
      damage: 1500
    behaviors:
    - !type:SpawnEntitiesBehavior
      spawnInContainer: true
      spawn:
        Ash: { min: 1, max: 1 }
    - !type:BurnBodyBehavior
    - !type:PlaySoundBehavior
```

То есть система «умер от ожогов — стал пеплом» уже собрана из `Destructible` + поведений. Флорану надо переопределить порог на 500 (свой список thresholds в прототипе расы), код не требуется.

## 3. Система превращения — есть

- Прототипы: `Resources/Prototypes/Polymorphs/polymorph.yml` (и `admin.yml`).
- Код: `Content.Server/Polymorph/Systems/PolymorphSystem.cs`, `.Map.cs`.
- Поля конфигурации: `entity`, `forced`, `duration`, `inventory: Drop/None`, `revertOnCrit`, `revertOnDeath`, `transferName`, `transferDamage`, звуки входа/выхода.

Стена слаймолюда делается как `polymorph` в сущность-стену с `duration` и `revertOnDeath/OnCrit`. Отдельный код не нужен, если стена — обычная сущность.

## 4. Готовые Actions — есть

- Каталог: `Resources/Prototypes/Actions/*.yml` (двадцать с лишним файлов).
- Примеры под задачу: `ActionChangelingTransform` (полиморф), `ActionChangelingStore` (магазин), `ActionChangelingStasis`, способности дракона/ниндзя.
- Выдача: `SharedActionsSystem.AddAction` (примеры — `Content.Server/Corvax/Ipc/IpcSystem.cs`, `Content.Server/Dragon/DragonSystem.cs`).
- Магазин абилок КПБ: `Content.Shared/Store/Components/StoreComponent.cs`, `Content.Server/Store/Systems/*`, клиент `Content.Client/Store/StoreMenu.xaml`. То есть «выбрать 2–3 абилки» — это `Store` с листингами, а не новая система.

## 5. Разброс и скорострельность

- Разброс: `GunSpreadModifierComponent.Spread` + `GunSpreadModifierSystem`, событие `GunGetAmmoSpreadEvent`.
- Скорострельность: `GunComponent.FireRateModified` пересчитывается в `SharedGunSystem.RefreshModifiers`, событие `GunRefreshModifiersEvent` (файл `Content.Shared/Weapons/Ranged/Events/GunRefreshModifiersEvent.cs`).
- Образец того, как навешивать модификатор на оружие в руках: `Content.Server/PizReb/Cyberware/CyberwareGunSystem.cs` (берём только паттерн подписки на смену оружия, не саму киберверную логику).
- Готового `GunFireRateModifierComponent` нет — по аналогии со spread его надо добавить.

## 6. Коллизии и размер — прецеденты есть

Радиусы фикстур у мобов разные:

- курица/коза/свинья — `0.35`;
- корова — `0.40` (`Resources/Prototypes/Entities/Mobs/NPCs/Farm/cow.yml`);
- пчела — `0.1`, бабочка/таракан — `0.2`, хомяк — `0.2`.

То есть менять радиус человекоподобному — не изобретение. Для визуального размера в спрайтах уже используется `scale:` (пока в слоях, например `- scale: -1,1`); компонентный `Sprite.Scale` надо проверить отдельно.

## 7. Прочее, что подтвердилось

- Давление: `BarotraumaComponent.HasImmunity`, `HighPressureMultiplier`, `LowPressureMultiplier`.
- Обзор: `EyeComponent.PvsScale`.
- Температура: `TemperatureDamage` + `TemperatureSpeed` (примеры — рептилия, моль, вульпа).
- Сопротивления: `Resources/Prototypes/Damage/ModifierSets/species.yml`, набор `Slime` уже есть.
- Имплант-вместимость: `CyberwareComponent.Capacity`, `BrainLoad`; ролл `35..73` в `CyberwareSystem.OnMapInit`. Больше из кибервера ничего не берём.

## 8. Что осталось нерешённым

1. **DoAfter-множитель.** `DoAfter.Args.Delay` — обычное поле, и в `SharedDoAfterSystem.Update.cs` сравнение идёт по `time - StartTime >= Args.Delay`, то есть увеличить задержку на ходу можно. Событие `DoAfterAttemptEvent<TEvent>` даёт доступ к `DoAfter`, но оно типизировано под конкретный `TEvent`, поэтому подписка «на всё» неудобна. Варианты: один хук в `SharedDoAfterSystem.TryStartDoAfter` с множителем из расового компонента (аккуратно, но правка апстрима) либо скан `DoAfterComponent` раз в тик (костыль, зато без правок).
2. **Скорострельность от расы.** Нужен компонент-аналог spread, иначе придётся на каждое оружие вешать модификатор вручную.
3. **Размер.** Проверить, работает ли `scale:` на уровне `Sprite`-компонента, а не слоя; иначе масштабировать через слой/костюм.
4. **Тень, станы** — отложены по твоему решению.

## 9. Порядок, который теперь вырисовывается

1. Данные: сопротивления, HP, стамина, скорость, температуры, давление, обзор.
2. Диета флорану (желудок + тег `Meat`), пепел (порог 500 в `Destructible`).
3. Имплант-вместимость по расам (диапазоны в ролле).
4. Унатхи: переключение урона через actions, отталкивание и стан-урон с руки.
5. КПБ: магазин абилок на `Store`, разброс/скорострельность через модификаторы на оружии, DoAfter-множитель.
6. Слаймолюды: стена через `polymorph`.
