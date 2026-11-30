# Патчи движка внутри игрового форка

Отдельный форк `RobustToolbox` не нужен: изменения движка хранятся в этом репозитории как патчи и применяются к сабмодулю автоматически.

## Что где

- `docs/patches/0001-robusttoolbox-discord-rpc.patch` — DRP и прочее:
  `discordRPC.ftl`, `BaseClient.cs`, `DiscordRichPresence.cs`, `IDiscordRichPresence.cs`,
  `CVars.cs`, `NetManager.cs`.
- `BuildChecker/git_helper.py` — после `git submodule update` вызывает `apply_engine_patches()`,
  которая прогоняет все `docs/patches/*.patch` через `git -C RobustToolbox apply --3way`.
  Уже применённый патч определяется через `apply --reverse --check` и пропускается.

## Как это работает

1. Чистый клон: `RUN_THIS.py` → `git_helper.py` → `submodule update` → применяются патчи.
2. Рабочая копия: если патч уже наложен, повторно не применяется.
3. Обновление движка: обновить указатель сабмодуля, затем `git apply --3way` патчей; при конфликтах — править вручную и пересоздавать патч.

## Как обновить патч

```powershell
# после правок в RobustToolbox
cd RobustToolbox
git diff > ..\docs\patches\0001-robusttoolbox-discord-rpc.patch   # или git format-patch
```

Лучше хранить один патч на одну логическую фичу, чтобы конфликты при обновлении движка были локальными.

## Почему не коммит в сабмодуле

Коммит внутри `RobustToolbox` существует только локально; если записать его в указатель сабмодуля и запушить, чистые клоны получат
`fatal: remote error: upload-pack: not our ref ...`. Поэтому канонический источник изменений — патчи в этом репозитории.
