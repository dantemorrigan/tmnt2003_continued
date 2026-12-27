# TMNT Practice Lab

**Experimental companion tool for the [supported Windows game build](../README.md#which-game-build-do-i-need).** The game is not included. In-game transfers, the last heart and F5 still need playtesting.

Run the following in PowerShell from the repository root on 64-bit Windows with .NET Framework 4.8.

~~~powershell
.\PracticeLab\build.ps1
~~~

Copy **dist/TMNTLab.exe** next to the original **TMNT.exe** and launch it there. Use a writable folder on a drive with hard link support, such as NTFS. The normal launcher builds separately and does not contain the practice menu.

1. Choose a destination. For the final fights, pick 6-7 Shredder or 6-8 Oroku Saki. Press Start test. In Story mode choose a turtle and the first stage. The first map entry points to your destination for this run. Exit the game to change it.
2. For a quick death test, enable one heart, 1 HP and unlimited continues. Take a hit. Wait longer than ten seconds and press Enter. Check the same area and heart count in PracticeLab/Run/TMNTLauncher.log. Disable unlimited continues for a stock comparison.
3. Save normally, then use slot 1 for a backup. F5 attempts an experimental progression snapshot in slot 5. This cannot capture position, combat or unsaved area completion. Exit before restoring and use Load in the game.

Run contains independent settings, saves and test executables. Its four TMNT*.DAT archives and three .afs files are hard links to installed assets. Never edit those archives. No change to the running game's memory. The area names and ordering were checked against the local map table and the [campaign guide](https://strategywiki.org/wiki/Teenage_Mutant_Ninja_Turtles_%282003%29/Table_of_Contents). --check validates the test build table and menu without starting the game.

## Русский

**Экспериментальное меню для [поддерживаемой версии игры](../README.ru.md#какая-версия-игры-нужна).** Переходы, последнее сердце и F5 ещё нужно проверить в игре.

Из корня репозитория выполните в PowerShell команду <code>.\PracticeLab\build.ps1</code>. Скопируйте <code>dist\TMNTLab.exe</code> рядом с исходным <code>TMNT.exe</code>. Нужна папка с правом записи и поддержкой жёстких ссылок, например на NTFS.

Откройте TMNTLab.exe из папки игры. «Шреддер» выбирает 6-7, «Ороку Саки» — 6-8. Нажмите «Запустить тест», выберите сюжет, персонажа и **первый этап**. Он ведёт в выбранную зону. Для смены зоны выйдите из игры.

Для проверки смерти включите 1 HP, одно сердце и продолжения без лимита. Получите удар, подождите 12 секунд, нажмите Enter и сверьте уровень и число сердец. Журнал лежит в PracticeLab/Run/TMNTLauncher.log.

Слот 1 копирует штатное сохранение тестовой игры. F5 в бою пробует сохранить прогресс кампании в слот 5. Позиция, враги и незавершённые события не переносятся. Для восстановления закройте игру и загрузите слот, затем выберите «Загр.» в игре.

Папка Run хранит отдельные настройки и сохранения. Файлы архивов TMNT*.DAT и .afs в ней — жёсткие ссылки на ресурсы установленной игры. Их нельзя редактировать.
