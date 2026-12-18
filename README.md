# MF Launch Bar

**MF Launch Bar is a customizable desktop toolbar and shortcut launcher for Windows 11 x64.** Pin apps and folders, organize shortcuts in nested menus, and show a clock and free disk space. Choose from skins or customize the bar with your own colors and images.

**English and Polish interfaces are available in version 2.5.** · [Przeczytaj po polsku](README.pl.md)

[![MF Launch Bar on a Windows 11 desktop](Galeria/2.3/Pulpit.png)](Galeria/2.3/Pulpit.png)

## Download for Windows x64

**New in 2.5** · Pinned desktop shortcuts survive removal of the original shortcut. Right-click keeps the selected item visible. Search inside groups, edit shortcut properties and check for broken links.

[Changes and fixes](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/tag/v2.5) · [MIT source ZIP](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.5/MF-Launch-Bar-2.5-source-MIT.zip)

| Package | Requirements |
| --- | --- |
| [MF Launch Bar 2.5](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.5/MF-Launch-Bar-2.5-win-x64.zip) | Includes the .NET runtime |
| [MF Launch Bar 2.5 Lite](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.5/MF-Launch-Bar-2.5-Lite-win-x64.zip) | Requires [.NET Desktop Runtime 10 x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) |
| [Version 2.5 release notes and source ZIP](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/tag/v2.5) | Includes SHA-256 checksums |

Extract the ZIP to a writable folder and run **MF Launch Bar.exe**. If an earlier version is running, close it first.

### Previous versions

| Version | Includes .NET | Requires .NET Desktop Runtime 10 x64 |
| --- | --- | --- |
| [2.4](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/tag/v2.4) | [MF Launch Bar 2.4](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.4/MF-Launch-Bar-2.4-win-x64.zip) | [Lite 2.4](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.4/MF-Launch-Bar-2.4-Lite-win-x64.zip) |
| [2.3](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/tag/v2.3) | [MF Launch Bar 2.3](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.3/MF-Launch-Bar-2.3-win-x64.zip) | [Lite 2.3](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.3/MF-Launch-Bar-2.3-Lite-win-x64.zip) |
| [2.0](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/tag/v2.3) | [MF Launch Bar 2.0](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.3/MF-Launch-Bar-2.0-win-x64.zip) | [Lite 2.0](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.3/MF-Launch-Bar-2.0-Lite-win-x64.zip) |

[All releases](https://github.com/mariuszekfeder/MF-Launch-Bar/releases) · [2.3 source code (MIT)](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.3/MF-Launch-Bar-2.3-source-MIT.zip) · [Screenshot gallery](https://github.com/mariuszekfeder/MF-Launch-Bar/releases/download/v2.3/MF-Launch-Bar-Galeria.zip)

### Change the interface language

Open the bar menu (☰), then choose **Settings → General → Language**, save, and restart the app. In Polish, the path is **Ustawienia → Ogólne → Język**. The system-language option uses Polish on Polish Windows and English elsewhere. Shortcut and group names retain the spelling stored in your profile.

To move settings from an earlier version, export your configuration as a ZIP from **Profiles and backups**, then import it in 2.5.

### Optional integrations

NetSpeedTray can display its graphs on the bar. The music widget can show the current track from AIMP. Both are separate applications with their own settings and language preferences.

## Build from source

On Windows x64 with .NET SDK 10 and PowerShell 7, run this from the source directory:

~~~powershell
.\Buduj.ps1 -Cel Wydanie
~~~

Run the built application from the Wydanie folder.

MF Launch Bar was created by **Mariusz MF and ChatGPT (Astra 6.3) · Codex**. The source code is available under the [MIT license](LICENSE).

