# MF Launch Bar

**MF Launch Bar is a customizable desktop toolbar and shortcut launcher for Windows 10 and 11.** Pin apps and folders, organize shortcuts in nested menus, and show a clock and free disk space. Choose from skins or customize the bar with your own colors and images.

**English and Polish interfaces are available in version 2.6.** · [Przeczytaj po polsku](README.pl.md)

[![MF Launch Bar on a Windows 11 desktop](Galeria/2.3/Pulpit.png)](Galeria/2.3/Pulpit.png)

## Download / Pobierz

| Windows | .NET included / Z .NET | Lite |
| --- | --- | --- |
| 10 / 11 (64-bit) | [x64](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.6/MF-Launch-Bar-2.6-win-x64.zip) | [Lite x64](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.6/MF-Launch-Bar-2.6-Lite-win-x64.zip) |
| 10 (32-bit) | [x86](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.6/MF-Launch-Bar-2.6-win-x86.zip) | [Lite x86](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.6/MF-Launch-Bar-2.6-Lite-win-x86.zip) |

[2.6 · SHA256SUMS](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/tag/v2.6) · [MIT ZIP](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.6/MF-Launch-Bar-2.6-source-MIT.zip) · [2.5](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/tag/v2.5) · [2.4](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/tag/v2.4)

## English

**MF Launch Bar 2.6 · build 2.6.5** for Windows 10 and 11. English and Polish interface.

- Open menus on hover, switch between drives and groups, and click a drive to open it directly.
- Import nested shortcut menus as independent copies or keep them linked to a folder. Drag shortcuts between groups and edit buttons on the bar.
- Customize icons, manage open windows and access Windows tools. Shortcut maintenance now scans nested menus.
- Fixed bar resizing after disabling tools and improved detection of running programs across architectures.

Choose **x64** for 64-bit Windows 10 or 11, **x86** for 32-bit Windows 10. Standard packages include .NET. Lite requires the matching [.NET Desktop Runtime 10](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Check [supported Windows editions](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md). Both architectures were tested on Windows 11 x64. Windows 10 was not tested directly.

Back up your profile, close the previous version, extract the entire ZIP into a writable folder and run **MF Launch Bar.exe**. Change language in **Settings → General → Language**, save and restart.

### Optional integrations

NetSpeedTray can display its graphs on the bar. The music widget can show the current track from AIMP. Both are separate applications with their own settings and language preferences.

## Build from source

On Windows x64 with .NET SDK 10 and PowerShell 7, run this from the source directory:

~~~powershell
.\Buduj.ps1 -Architektura x64
.\Buduj.ps1 -Architektura x86
~~~

Run the built application from the Wydanie (x64) or Wydanie-x86 (x86) folder.

MF Launch Bar was created by **Mariusz MF and ChatGPT (Astra 6.3) · Codex**. The source code is available under the [MIT license](LICENSE).


