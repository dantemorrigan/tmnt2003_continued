# TMNT Practice Lab

**Experimental companion tool for the [supported Windows game build](../README.md#which-game-build-do-i-need).** The game is not included.

[Download TMNTLab.exe](https://github.com/dantemorrigan/tmnt2003_continued/releases/latest/download/TMNTLab.exe) and place it next to the original **TMNT.exe**. Start the game once, save your settings and quit before opening the Lab. Use a writable folder on a drive with hard link support, such as NTFS. The regular launcher is optional.

To build from source instead, run the following in PowerShell from the repository root on 64-bit Windows with .NET Framework 4.8. The output is **dist/TMNTLab.exe**.

~~~powershell
.\PracticeLab\build.ps1
~~~

### Using Practice Lab

1. Choose a destination. For the final fights, pick 6-7 Shredder or 6-8 Oroku Saki. Press Start test. In Story mode choose a turtle and the first stage. The first map entry points to your destination for this run. Exit the game to change it.
2. For a quick death test, enable one heart, 1 HP and unlimited continues. Take a hit. Wait longer than ten seconds and press Enter. Check the same area and heart count in PracticeLab/Run/TMNTLauncher.log. Disable unlimited continues for a stock comparison.
3. Save normally, then use slot 1 for a backup. Press **F5 during active Story combat** to capture campaign progress in slot 5. F5 skips the continue screen, menus and post-fight screens. It cannot capture position, combat or unsaved area completion. Exit before restoring and use Load in the game.

### Windows 11 playtest

Starting the first stage loaded Shredder's helipad (6-7, `area=37`). With 1 HP and unlimited continues, the log recorded 11 returns to the fight with the same single heart. After victory, the game wrote a 4,456-byte save. Its checksum passed and the automatic backup matched it byte for byte.

The longest recorded continue prompt lasted about five seconds. Waiting past ten seconds and loading an F5 snapshot remain unverified. Windows reported `0xC0000005` when closing the test game after saving. The cause is unknown.

Run contains independent settings, saves and test executables. Its four TMNT*.DAT archives and three .afs files are hard links to installed assets. Never edit those archives. No change to the running game's memory. The area names and ordering were checked against the local map table and the [campaign guide](https://strategywiki.org/wiki/Teenage_Mutant_Ninja_Turtles_%282003%29/Table_of_Contents). --check validates the test build table and menu without starting the game.

## Русский

**Экспериментальное меню для [поддерживаемой версии игры](../README.ru.md#какая-версия-игры-нужна).**

[Скачайте TMNTLab.exe](https://github.com/dantemorrigan/tmnt2003_continued/releases/latest/download/TMNTLab.exe) и положите рядом с исходным `TMNT.exe`. Перед первым запуском утилиты откройте игру, сохраните настройки и выйдите. Нужна папка с правом записи и поддержкой жёстких ссылок, например на NTFS. Устанавливать обычный лаунчер необязательно.

Для самостоятельной сборки выполните в PowerShell из корня репозитория команду <code>.\PracticeLab\build.ps1</code>. Готовый файл появится в <code>dist\TMNTLab.exe</code>.

Откройте TMNTLab.exe из папки игры. «Шреддер» выбирает 6-7, «Ороку Саки» — 6-8. Нажмите «Запустить тест», выберите сюжет, персонажа и **первый этап**. Он ведёт в выбранную зону. Для смены зоны выйдите из игры.

Для проверки смерти включите 1 HP, одно сердце и продолжения без лимита. Получите удар, подождите 12 секунд, нажмите Enter и сверьте уровень и число сердец. Журнал лежит в PracticeLab/Run/TMNTLauncher.log.

Слот 1 копирует штатное сохранение тестовой игры. Нажмите **F5 во время активного сюжетного боя**, чтобы записать прогресс кампании в слот 5. На экране продолжения, в меню и после боя F5 не записывает файл. Позиция, враги и незавершённые события не переносятся. Для восстановления закройте игру и загрузите слот, затем выберите «Загр.» в игре.

### Результат на Windows 11

Через первый этап карты удалось попасть на вертолётную площадку Шреддера (6-7, `area=37`). При 1 HP и продолжениях без лимита журнал зафиксировал 11 возвратов в тот же бой. Каждый раз оставалось одно сердце. После победы игра записала сохранение размером 4456 байт. Контрольная сумма верна, автокопия совпала с файлом побайтно.

Самое долгое ожидание на экране продолжения заняло около пяти секунд. Ожидание дольше десяти секунд и загрузку снимка F5 пока не проверили. При закрытии тестовой игры после сохранения Windows зарегистрировала ошибку `0xC0000005`. Причина пока неизвестна.

Папка Run хранит отдельные настройки и сохранения. Файлы архивов TMNT*.DAT и .afs в ней — жёсткие ссылки на ресурсы установленной игры. Их нельзя редактировать.
