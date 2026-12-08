# TerminalHotkey

[![build](https://github.com/mrshadow7890/terminal-hotkey/actions/workflows/build.yml/badge.svg)](https://github.com/mrshadow7890/terminal-hotkey/actions/workflows/build.yml)

Press **Ctrl + Alt + [** anywhere in Windows and a PowerShell window opens.

A single 6 KB executable, no installer, no dependencies, no background services вЂ”
it just sits in the notification-free tray-less background and waits for one key chord.

```
    в”Њв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђ Ctrl + Alt + [ в”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”ђ
    в”‚                                                                        в”‚
    в”‚   any app        в”Ђв”Ђв–є  TerminalHotkey  в”Ђв”Ђв–є  new PowerShell window      в”‚
    в”‚                                                                        в”‚
    в””в”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”Ђв”
```

## Why this exists

Windows lets you assign a shortcut key to any `.lnk` file вЂ” but the "Shortcut key"
field only accepts **letters, digits and F-keys**. If you want `Ctrl + Alt + [`
(the natural "open bracket" position, next to Enter on many layouts), the shell
refuses it outright: the property setter throws *value does not fall within the
expected range*.

So this is the small missing piece: a helper that registers an arbitrary chord
with `RegisterHotKey` and launches whatever command you want. Total size 6 KB,
resident memory around 5 MB.

## Install

```powershell
git clone https://github.com/mrshadow7890/terminal-hotkey.git
cd terminal-hotkey
.\install.ps1
```

`install.ps1` builds the exe with the C# compiler bundled in .NET Framework
(`csc.exe`), copies it to `%LOCALAPPDATA%\TerminalHotkey`, checks that the key
combination is free, adds an autostart entry under
`HKCU\Software\Microsoft\Windows\CurrentVersion\Run` and starts it.

Prefer a different chord or another terminal?

```powershell
.\install.ps1 -Hotkey "CTRL+ALT+T"
.\install.ps1 -Hotkey "CTRL+ALT+[" -Target "wt.exe"      # Windows Terminal
.\install.ps1 -Hotkey "CTRL+ALT+[" -Target "cmd.exe"     # classic console
.\install.ps1 -NoAutostart                               # run once, no autostart
```

## Usage

```
TerminalHotkey.exe [options]

  --hotkey <chord>    default: CTRL+ALT+[
                      modifiers: ctrl, alt, shift, win
                      keys:      a-z, 0-9, f1-f24, [ ] ; ' , . / \ - = `
  --target <command>  default: powershell.exe  (wt.exe, cmd.exe, anything on PATH)
  --test              check whether the chord can be registered, then exit
  --help
```

Exit codes: `0` ok, `2` another instance is already running, `3` the chord is
taken by some other application.

Without `install.ps1` you can just run the built binary:

```powershell
.\build.bat
.\dist\TerminalHotkey.exe --hotkey "CTRL+ALT+[" --target "wt.exe"
```

## How it works

1. The app creates a `Form` that overrides `SetVisibleCore` so the window never
   appears, but still owns a real `HWND` and a message loop.
2. `RegisterHotKey(hwnd, id, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_OEM_4)`
   registers the chord system-wide. `MOD_NOREPEAT` keeps it from firing while
   the key is held down.
3. On `WM_HOTKEY` it does `Process.Start(target)` with the user profile as the
   working directory.
4. A named mutex keeps a second instance from stealing the same chord.
5. Every registration attempt and launch is appended to `hotkey.log` next to the
   executable, which is the fastest way to diagnose a conflict.

## Troubleshooting

| Symptom | What to do |
| --- | --- |
| Nothing happens on the chord | Open `hotkey.log`. `FAILED to register вЂ¦ (win32 error 1409)` means another app owns the combination вЂ” pick another one with `install.ps1 -Hotkey`. |
| Works, then stops after reboot | Check the `TerminalHotkey` value in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`; some "optimisers" clean that key. |
| Antivirus / SmartScreen complains | The binary is compiled locally from `src/TerminalHotkey.cs` (see `build.bat`), nothing is downloaded. You can also build and sign it yourself. |
| Two instances fighting | The mutex prevents it; make sure an old copy is not in autostart twice. |

## Uninstall

```powershell
.\uninstall.ps1
```

Removes the autostart entry, stops the process and deletes
`%LOCALAPPDATA%\TerminalHotkey`.

## Requirements

- Windows 10 or 11
- .NET Framework 4.x (present on every stock Windows) вЂ” only to compile, the
  resulting exe needs nothing beyond what Windows already ships

## What it is not

- not a hotkey manager вЂ” one chord, one command, one instance
- not an admin-level tool вЂ” everything is per-user (`HKCU`), no elevation
- not a service вЂ” it runs as your user and dies with your session

---

## РџРѕ-СЂСѓСЃСЃРєРё

РќР°Р¶Р°С‚РёРµ **Ctrl + Alt + [** РІ Р»СЋР±РѕРј РїСЂРёР»РѕР¶РµРЅРёРё РѕС‚РєСЂС‹РІР°РµС‚ РѕРєРЅРѕ PowerShell.

РћР±С‹С‡РЅС‹Рј СЏСЂР»С‹РєРѕРј С‚Р°РєРѕРµ РЅРµ СЃРґРµР»Р°С‚СЊ: Windows РІ РїРѕР»Рµ В«Р‘С‹СЃС‚СЂС‹Р№ РІС‹Р·РѕРІВ» РїСЂРёРЅРёРјР°РµС‚
С‚РѕР»СЊРєРѕ Р±СѓРєРІС‹, С†РёС„СЂС‹ Рё F-РєР»Р°РІРёС€Рё, Р° `[` РѕС‚РІРµСЂРіР°РµС‚. РџРѕСЌС‚РѕРјСѓ Р·РґРµСЃСЊ РјР°Р»РµРЅСЊРєРёР№
РїРѕРјРѕС‰РЅРёРє, РєРѕС‚РѕСЂС‹Р№ СЂРµРіРёСЃС‚СЂРёСЂСѓРµС‚ СЃРѕС‡РµС‚Р°РЅРёРµ С‡РµСЂРµР· `RegisterHotKey`.

РЈСЃС‚Р°РЅРѕРІРєР°:

```powershell
git clone https://github.com/mrshadow7890/terminal-hotkey.git
cd terminal-hotkey
.\install.ps1
```

РЎРІРѕСЏ РєР»Р°РІРёС€Р° Рё СЃРІРѕСЏ РїСЂРѕРіСЂР°РјРјР°: `.\install.ps1 -Hotkey "CTRL+ALT+T" -Target "wt.exe"`.

РЈРґР°Р»РµРЅРёРµ: `.\uninstall.ps1`. Р–СѓСЂРЅР°Р»: `%LOCALAPPDATA%\TerminalHotkey\hotkey.log`.

## License

MIT вЂ” see [LICENSE](LICENSE).

