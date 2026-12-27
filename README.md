<p align="center">
  <img src="docs/images/banner.jpg" alt="Zapret UI — спокойная работа Zapret на чистом C#" width="100%" />
</p>

<p align="center">
  <a href="https://github.com/Seiiertags/ZapretUI/actions/workflows/build.yml"><img src="https://github.com/Seiiertags/ZapretUI/actions/workflows/build.yml/badge.svg" alt="Build Status" /></a>
  <img src="https://img.shields.io/badge/C%23-Native%20.NET%204.8-3B82F6?style=flat-square" alt="Pure C#" />
  <img src="https://img.shields.io/badge/%D0%A0%D0%B0%D0%B7%D0%BC%D0%B5%D1%80-130%20%D0%9A%D0%91-10B981?style=flat-square" alt="130 KB" />
  <img src="https://img.shields.io/badge/%D0%A2%D0%B5%D0%BB%D0%B5%D0%BC%D0%B5%D1%82%D1%80%D0%B8%D1%8F-0%25-22C55E?style=flat-square" alt="Zero telemetry" />
  <img src="https://img.shields.io/badge/Zapret-2.0.0%20%26%201.x-F59E0B?style=flat-square" alt="Zapret 2.0 & 1.x" />
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-94A3B8?style=flat-square" alt="MIT License" /></a>
</p>

<p align="center">
  <b>Чик-чик-чирик — и Zapret просто работает.</b><br/>
  Ультралёгкая нативная оболочка на <b>чистом C#</b> для спокойной работы <a href="https://github.com/Flowseal/zapret-discord-youtube">Zapret</a>: сама находит рабочие профили, сама подключается, сама переключается при сбое — и при этом оставляет полный ручной контроль вам.
</p>

---

## Зачем оно нужно?

Устал каждую ночь тыкать `general (ALT7).bat` → `ALT11.bat` → `FAKE TLS AUTO` и смотреть в чёрную консоль?
**Zapret UI** убирает всю рутину:

- **Автовыбор и автоподключение** — сначала за секунду проверяет последний рабочий профиль; если он отвалился, перебирает стратегии, оценивает доступность и пинг и сам подключает лучший вариант.
- **Отказоустойчивость (`watchdog`)** — тихо следит за связью в фоне и при падении сам переключает вас на рабочий профиль (интервал настраивается).
- **Полный ручной контроль** — можно в один клик выбрать любой профиль, добавить стратегии в избранное, отфильтровать рабочие и посмотреть раскрытые флаги запуска `winws2.exe`.
- **Поддержка Zapret 2.0.0 и v1.x** — прямой разбор `.bat`-файлов на C# без окон `cmd.exe` и PowerShell-обёрток. Поддерживаются `Game Filter` (TCP/UDP диапазоны), `IPSet` (`none` / `loaded` / `any`) и `YouTube WS`.
- **Безопасный импорт из ZIP** — находит скачанный с GitHub архив `zapret-discord-youtube-*.zip` в «Загрузках» и аккуратно распаковывает его (с защитой от Zip-Slip и сохранением ваших списков `*-user.txt`).
- **Нативная проверка сети без `curl.exe`** — параллельные свежие `TcpClient` + `SslStream` (TLS 1.2 / 1.3) + `HEAD` + ICMP `Ping` по целям из `utils/targets.txt`.
- **Максимальная оптимизация** — один `.exe` на **130 КБ**, ~**38 МБ WS / 24 МБ Private** в простое, **0%** нагрузки на таймеры при скрытии в трей, кольцевой журнал (до 500 строк).

<p align="center">
  <img src="docs/images/meme-chill.png" alt="Приключение на 5 минут: вошли и настроили Zapret" width="90%" />
</p>

---

## Безопасность: проект не опасный, вот факты

Мы прекрасно понимаем, почему люди настороженно относятся к любым новым `.exe` для сети. Поэтому **ничего не скрываем**:

<p align="center">
  <img src="docs/images/meme-safe.jpg" alt="Антивирус видит новый exe vs открыл GitHub" width="88%" />
</p>

| Вопрос | Честный ответ |
|---|---|
| **Отправляет ли данные куда-нибудь?** | **Нет.** Ноль телеметрии, ноль аналитики, ноль серверов разработчика. |
| **Качает ли скрытые `.exe` / `.dll` / `.sys`?** | **Нет.** Вы сами указываете папку Zapret или локальный ZIP-архив, скачанный с официального GitHub [`Flowseal/zapret-discord-youtube`](https://github.com/Flowseal/zapret-discord-youtube). |
| **Зачем тогда ходит в интернет?** | Только для проверки доступности сайтов из `utils/targets.txt` (Discord, YouTube, Google, Cloudflare, DNS `1.1.1.1` / `8.8.8.8`) обычным `HEAD`-запросом и `Ping` — без кук, паролей и токенов. |
| **Есть ли сторонние библиотеки / обфускация?** | **Нет.** 0 NuGet-пакетов, 0 Electron/WebView2, 0 упаковщиков. Только стандартный `.NET Framework 4.8`, встроенный в Windows. |
| **Зачем просит права администратора?** | Манифест программы — `asInvoker` (просмотр, настройки и импорт работают и без прав). Права нужны исключительно самому `winws2.exe` / драйверу `WinDivert64.sys` для запуска фильтрации пакетов. |
| **Можно ли проверить и собрать самому?** | **Да.** Весь код — **17 читаемых `.cs`-файлов**, а сборка через `build.cmd` занимает ~1 секунду встроенным `csc.exe`. Плюс релиз собирается публично в [GitHub Actions](.github/workflows/build.yml) с контрольной суммой `SHA-256`. |

Подробная политика безопасности и разбор ложных срабатываний антивирусов — в [SECURITY.md](SECURITY.md).

---

## Скриншоты

> На скриншотах показан демонстрационный путь `C:\Zapret` и примеры результатов проверки.

### Главная — одно нажатие, автовыбор и статус сервисов
<p align="center">
  <img src="docs/images/home.png" alt="Главная — Zapret UI" width="88%" />
</p>

### Профили и серверы — рейтинг, поиск, избранное и ручной выбор
<p align="center">
  <img src="docs/images/profiles.png" alt="Профили и серверы — Zapret UI" width="88%" />
</p>

<table>
  <tr>
    <td width="50%">
      <p align="center"><b>Настройки</b></p>
      <img src="docs/images/settings.png" alt="Настройки — Zapret UI" />
    </td>
    <td width="50%">
      <p align="center"><b>Диагностика системы</b></p>
      <img src="docs/images/diagnostics.png" alt="Диагностика — Zapret UI" />
    </td>
  </tr>
</table>

<details>
  <summary><b>Посмотреть вкладку «Журнал событий»</b></summary>
  <p align="center">
    <img src="docs/images/logs.png" alt="Журнал событий — Zapret UI" width="82%" />
  </p>
</details>

---

## Быстрый старт

1. Скачайте `ZapretUI.exe` из раздела **[Releases](https://github.com/Seiiertags/ZapretUI/releases/latest)** (там же есть `SHA256SUMS.txt`) — **или соберите сами** (см. ниже).
2. Скачайте официальный архив `zapret-discord-youtube-*.zip` из репозитория [`Flowseal/zapret-discord-youtube`](https://github.com/Flowseal/zapret-discord-youtube/releases/latest).
3. Запустите `ZapretUI.exe` → нажмите **«Импортировать Zapret»** на баннере (или выберите готовую папку в «Настройках»).
4. Нажмите большую кнопку питания или **«Автоподбор лучшего»** — и спокойно отдыхайте.

> **Важно:** для работы обхода YouTube/Discord в браузере или Windows 11 включите безопасный DNS (DoH — например, Google или Cloudflare). Вкладка «Диагностика» подскажет, если что-то мешает (прокси, конфликтующая служба `zapret`, `TCP Timestamps`, остатки `WinDivert`, кириллица/OneDrive в пути).

---

## Сборка из исходников (за 1 секунду)

Никакого Visual Studio и загрузок на гигабайты — нужен только стандартный Windows 10/11:

```cmd
build.cmd
```

Скрипт вызывает встроенный `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` и собирает `bin\ZapretUI.exe` (~130 КБ).
При желании проект также открывается через `ZapretUI.csproj`.

---

## Карта исходного кода (аудит за 5 минут)

Весь проект — **17 небольших `.cs`-файлов**, без единой внешней зависимости:

| Файл | Что делает |
|---|---|
| `Program.cs` | Точка входа, защита от второй копии (`Mutex`), CLI-флаги `--minimized` / `--auto-connect` |
| `Core/AppSettings.cs` | Локальные настройки `settings.cfg` и кэш оценок `profiles.cache` в `%LOCALAPPDATA%\ZapretUI` |
| `Core/StrategyParser.cs` | Парсер `.bat`-стратегий Zapret 2.0 (`winws2.exe`) и v1.x (`winws.exe`) |
| `Core/ZapretEngine.cs` | Запуск/остановка `winws2.exe`, `Game Filter`, `IPSet`, `YouTube WS`, безопасный импорт ZIP |
| `Core/NetworkProber.cs` | Нативные параллельные проверки `TcpClient` + `SslStream` (TLS 1.2/1.3) + `Ping` |
| `Core/AutoSelector.cs` | Автоподбор, ранжирование профилей и фоновый контроль связи (`watchdog`) |
| `Core/Diagnostics.cs` | Диагностика окружения Windows и безопасные фиксы (`TCP Timestamps`, очистка `WinDivert`) |
| `Core/RingLog.cs` | Ограниченный кольцевой буфер журнала (до 500 записей) |
| `Core/WindowsInterop.cs` | Минимальный P/Invoke: DPI, тёмная рамка/скроллбар Windows 11, проверка прав, автозапуск `HKCU` |
| `UI/Theme.cs` | Палитра, шрифты, векторные GDI+-иконки |
| `UI/Controls.cs` | Кастомные контролы (карточки, переключатели, кнопка питания, тёмный выпадающий список) |
| `UI/MainForm.cs` | Главное окно, боковая навигация, системный трей, экономичные таймеры |
| `UI/Views/HomeView.cs` | Главный экран с плитками сервисов и статистикой |
| `UI/Views/ProfilesView.cs` | Виртуализированный список профилей с поиском, фильтрами и превью аргументов |
| `UI/Views/SettingsView.cs` | Настройки каталога, автоматизации, параметров Zapret и автозапуска |
| `UI/Views/DiagnosticsView.cs` | Карточки диагностики с динамической высотой |
| `UI/Views/LogsView.cs` | Журнал событий с фильтрацией и копированием |

---

## Благодарности и лицензия

- Оригинальный проект: [`bol-van/zapret`](https://github.com/bol-van/zapret)
- Сборка и стратегии для Windows: [`Flowseal/zapret-discord-youtube`](https://github.com/Flowseal/zapret-discord-youtube)
- `Zapret UI` распространяется под лицензией **[MIT](LICENSE)**. В этот репозиторий **не входят** бинарники `winws2.exe` / `WinDivert64.sys` — только открытый исходный код самой оболочки.

<p align="center"><sub>Сделано на чистом C#, с душой и без лишней магии.</sub></p>
