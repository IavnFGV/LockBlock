# Повторить сбой по отчёту

Журнал лежит в `%LOCALAPPDATA%\LockBlock\events.jsonl`, 500 последних строк, и уходит только вместе с отзывом. Правила общие: [journal.md Делового сада](https://github.com/IavnFGV/busy-garden/blob/main/style/journal.md). Пишет его `src/LockBlock/Diary.cs`, место – `Place.cs`.

## Что в нём есть
У каждой строки программы есть `run` – номер запуска и `mode` – как запущена: `usual`, `updated` (после обновления), `rescue` (окно после сбоя), `demo`, `stand`. Строки, которые пишет сам Деловой сад (`update_download`, `update_verify`, `update_install`, `update_window`, `crash` при падении), номера не имеют: они стоят между `start` и `exit` своего запуска.

| Строка | Когда | Поля |
| --- | --- | --- |
| `start` | Сразу, до настроек | `by`: `person`, `windows`, `update`, `failure`. Windows об этом не говорит: `windows` – значит запуск вместе с ней включён, а оболочка стартовала не раньше чем за три минуты. С ошибкой `NotResponding` – вторая копия не дождалась первой |
| `state` | При запуске и после каждого изменения | Что выбрано, см. ниже |
| `place` | Раз за запуск | Windows, языки, `screens` – размер и масштаб, тема, место на диске, удалённый стол, питание, `other_lockblock` – версии других запущенных LockBlock |
| `protection_on`, `protection_off` | Защита сменилась | `way`: `power_request` или запасной `thread_state`; `code` – ошибка Windows, `ms` – сколько Windows думала. `Refused` – отказ |
| `ready` | Значок у часов на месте | `ms` от начала |
| `update_check`, `update_request`, `feedback_send` | Ответ GitHub или сервера отзывов | `code`, `ms`; ошибка – её вид. Одинаковые ответы подряд не повторяются |
| `update_answer` | Стало известно, есть ли новая версия | `state`, `version` |
| `autostart`, `settings_save` | Запуск вместе с Windows изменён; настройки не записались | `on`, `ms` |
| `session`, `sleep`, `screens` | Блокировка и вход, сон, другой набор экранов | `what`, `screens` |
| `crash` | Ошибка: вид и места в коде. `goes_on` – программа продолжила работать | |
| `exit` | Выход | `why`: `person`, `update`, `windows`, `installer`; `minutes` – сколько работала |

Есть `start`, а `exit` нет – программа упала, зависла или её остановили.

В отчёт из `--demo` идёт журнал обычного запуска, а за ним строки примера, у каждой `mode: demo`.

## Стенд
```powershell
dotnet run --project src/LockBlock -- --stand D:\stand
```
Работает рядом с установленной программой: замок «уже запущена» считается по папке. Настоящую защиту экрана, запуск вместе с Windows и сеть не трогает: Windows и GitHub играет сама программа. Отзыв оттуда можно только сохранить.

1. Поставить сборку из отчёта: номер и коммит в `envelope.json`.
2. Перенести `state` в `settings.json` в папке стенда:

| Поле `state` | В `settings.json` |
| --- | --- |
| `protect_at_start` | `ProtectAtStart` |
| `show_hint` | `ShowHint` |
| `check_updates` | `CheckUpdates` |
| `theme`, `language` | `Theme`, `Language` |
| `pair` | `Pair` |
| `animation` | `Animation` |
| `with_windows` | Не в файле: галочка в окне |
| `settings` | Откуда взялись: `first`, `kept`, `reset`; `broken`, `newer` – файл испорчен или от новой версии, повторить таким же файлом; `unreadable` – не прочитался |

3. Ответы и задержки из `ms` – в `stand.json` рядом. Без файла Windows соглашается сразу, новых версий нет.

```json
{ "power_agrees": false, "power_ms": 1500, "updates": "new", "updates_ms": 8000 }
```
`updates`: `none`, `new` – есть новая версия, скачать её нельзя, `fails` – сеть не отвечает. `window: true` открывает окно за краем экрана, `toggle_s: 60` раз в минуту переключает защиту: так меряют траты, [cost.md](cost.md). Сборка без номера сама обновлений не ищет, только на странице «Обновление».

4. Запустить и повторить шаги по порядку строк. Повторилось – сначала проверка, которая падает, потом исправление.
