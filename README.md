# PhoneLink

> Оболочка для scrcpy: экран телефона на ПК — USB и Wi-Fi, подключение в один клик.

Список устройств, подключение в один клик, авто-переключение канала при обрыве, история устройств, трей, автозапуск. Окно без рамки, кнопка закрытия прячет в трей.

## 📸 Screenshot

![PhoneLink](screenshots/phonelink.png)

## Возможности

- **USB и Wi-Fi** — список устройств, подключение в один клик.
- **Авто-переключение канала** — при обрыве USB пробует Wi-Fi и наоборот.
- **История устройств** — последние подключения сохраняются.
- **Трей и автозапуск** — `PhoneLink = "<exe>" --tray` в `HKCU\...\Run`.
- **Один экземпляр** — второй запуск находит уже работающее окно через событие `PhoneLink_Show_7A3F`.
- **scrcpy 5.0.1 внутри** — лежит в `bin\` рядом с exe, ничего отдельно качать не надо.

## Скачать

**[PhoneLink 1.0 →](https://github.com/Zimberkik/PhoneLink/releases/latest)**

Архив `PhoneLink-1.0.zip` (~26 МБ) — там `bin\` со scrcpy и `PhoneLink.exe`.

## Требования

- Windows 10 / 11 x64
- .NET Framework 4.x (встроен в Windows)
- Android 5.0+ с включённой **отладкой по USB**

## Как запускать

1. Распаковать архив.
2. Запустить `bin\PhoneLink.exe`.
3. На телефоне: Настройки → Для разработчиков → **Отладка по USB**.
4. Первое подключение — подтвердить «Разрешить отладку по USB».
5. Wi-Fi отладка поднимается сама (`adb tcpip 5555`) после первого USB-подключения.

Рядом с exe должны лежать `adb.exe` и `scrcpy.exe` — приложение ищет их в своей папке (`AppDomain.CurrentDomain.BaseDirectory`).

## Файлы настроек (рядом с exe)

| Файл | Что внутри |
|---|---|
| `phone-settings.txt` | `auto=`, `startup=` |
| `phonelink-history.txt` | `Model\|UsbSerial\|WifiIp\|LastType\|ticks` |
| `phone-ip.txt` | IP телефона для Wi-Fi |

## Сборка

```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /codepage:65001 `
  /win32icon:bin\phone.ico /out:bin\PhoneLink.exe `
  /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll `
  src\PhoneLink.cs
```

`/codepage:65001` обязателен — в исходнике русские строки в UTF-8.

Иконку пересобрать: `powershell -File src\make-ico.ps1`.

## Структура

| Путь | Что это |
|---|---|
| `src\PhoneLink.cs` | весь код приложения (~3000 строк) |
| `src\IconGen.cs` | генератор иконок |
| `src\make-ico.ps1` | сборка `phone.ico` из PNG |
| `src\phone.ps1`, `phone-wifi.ps1` | старый запуск зеркала на PowerShell (usb / wifi / auto) |
| `src\*.vbs` | обёртки для запуска без окна cmd |
| `bin\` | готовая программа + scrcpy 5.0.1 |

## Лицензия

Код PhoneLink — MIT, см. [LICENSE](LICENSE). scrcpy — Apache License 2.0, текст в `bin\LICENSE.txt`.

---

Часть коллекции **ZimSoft** → [все проекты](https://github.com/Zimberkik)
