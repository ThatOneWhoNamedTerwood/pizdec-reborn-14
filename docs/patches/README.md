# Патч RobustToolbox (DRP и прочее)

В сабмодуле `RobustToolbox` сделан локальный коммит:

- `7dfc4aa1a` — «дурим гоев и заставляем их раздавать листовки на халяву»
- изменения: `Resources/Locale/en-US/discordRPC.ftl`, `Robust.Client/BaseClient.cs`,
  `Robust.Client/Utility/DiscordRichPresence.cs`, `Robust.Client/Utility/IDiscordRichPresence.cs`,
  `Robust.Shared/CVars.cs`, `Robust.Shared/Network/NetManager.cs`.

Патч на этот коммит лежит рядом: `docs/patches/0001-robusttoolbox-discord-rpc.patch`.

## Почему указатель в родителе не обновлён

Коммит `7dfc4aa1a` существует только локально. Если записать его в указатель
сабмодуля и запушить родительский репозиторий, любой свежий клон получит
`fatal: remote error: upload-pack: not our ref 7dfc4aa...` — ровно та же
ошибка, что была с `2245985f`.

## Как сделать правильно

1. Создать форк `space-wizards/RobustToolbox` на своём аккаунте.
2. Запушить туда локальный коммит:
   ```powershell
   cd RobustToolbox
   git remote add fork https://github.com/<аккаунт>/RobustToolbox.git
   git push fork 7dfc4aa1a:refs/heads/pizreb-patches
   ```
3. Переключить `.gitmodules` на форк:
   ```ini
   [submodule "RobustToolbox"]
       path = RobustToolbox
       url = https://github.com/<аккаунт>/RobustToolbox.git
   ```
4. Обновить указатель и закоммитить:
   ```powershell
   git add RobustToolbox .gitmodules
   git commit -m "RobustToolbox: DRP-патчи"
   ```
5. После этого `git submodule update --init --recursive` будет работать в чистых клонах.

Пока форка нет, изменения живут в рабочей копии сабмодуля и в этом патче.
