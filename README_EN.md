<img src="assets/Aster.png" width="82" alt="Aster">

# Aster Start Menu Organizer

[简体中文](README.md) · [Changelog](CHANGELOG.md) · [Contributing](CONTRIBUTING.md) · [MIT](LICENSE)

**0.1.0 Beta** · Windows x64 · .NET Framework 4.8 · Chinese UI · Portable

## Why does clicking an app’s name open a folder?

Some installers group the launcher, Help, Settings and Uninstall shortcuts in one folder. In the Windows 11 All apps list, clicking **Aster Studio** opens that folder. To launch the app, you have to find **Aster Studio** again and click a second time.

![Windows 11 Start menu illustration. Before organizing, expand the folder and click Aster Studio. Afterwards, launch it with one click.](docs/images/win11-en.png)

Select the launcher you want to keep in Aster. After organizing, you can **launch it with one click** from All apps. The original folder and its contents go to the Recycle Bin. The application stays installed.

## Choose which shortcuts to keep

![Keeping the Aster Studio launcher](docs/images/organize.png)

The screenshots use sample data. In this example, Aster copies the selected launcher to the matching Programs directory, checks the copy and sends the original folder, including its help, settings and uninstall shortcuts, to the Recycle Bin.

## Quick start

1. Run a compiled `Aster.exe` or build it below. Choose 否 (No) at the elevation prompt to work as a standard user. All-users changes usually require administrator rights.
2. Select a folder and check the launchers to keep. Selections persist across folders. Common system folders are hidden by default. Turning off a visibility switch clears the affected selections.
3. Click 运行 (Run) to preview the changes. Review every replacement and removal. Leave the ZIP backup enabled, then click 确认运行 (Confirm) to proceed.

| Selection | Result |
| --- | --- |
| Inside a folder | **Keep** checked shortcuts at the top level. The entire original folder is recycled. Untouched folders stay in place. |
| Red checkbox at the bottom | Recycle the whole folder, including nested directories and other files, without keeping any shortcuts. |
| Programs 直属快捷方式 (direct shortcuts) | **Recycle** checked shortcuts. Enable the top-right switch to see them. |

> An existing shortcut with the same name is recycled before replacement. If two selected sources share a destination, choose just one. Operations can partially succeed. Review the log and actual directories before retrying. Changes to Startup can affect programs launched at sign-in.

<details>
<summary>Example of recycling a direct shortcut</summary>

![Aster Tools selected for recycling](docs/images/direct.png)

</details>

## Backup and recovery

Logs and optional ZIP backups are stored under `%LOCALAPPDATA%\Aster Start Menu Organizer\History`. Backups include affected original files. They are not system snapshots. If a requested backup fails, Aster stops before organizing files.

Check the Recycle Bin first, or extract the ZIP to a temporary folder. Copy the files you need back to the matching scope. Enter these commands in the File Explorer address bar.

| ZIP folder | Destination |
| --- | --- |
| 当前用户/Programs | `shell:Programs` |
| 所有用户/Programs | `shell:Common Programs` |

Check the log for newly created top-level shortcuts after restoring a folder. Verify versions before overwriting anything. Logs and backups can contain personal paths and files. Do not attach them to public issues without review.

## Optional installation

Click 安装到本机 to copy Aster to `%ProgramFiles(x86)%\Aster Start Menu Organizer\Aster.exe` and create an all-users shortcut. The button disappears once both are detected. Shortcut creation uses Windows Script Host's WScript.Shell component.

To uninstall, exit Aster and remove its installed executable and Start Menu shortcut. For portable use, remove the downloaded executable. Keep the separate history folder until you no longer need the backups.

## Build

On 64-bit Windows with .NET Framework 4.8 and PowerShell, run from the repository root:

```powershell
.\scripts\build.ps1 -Test
```

The executable is written to `out\Aster.exe`. Omit `-Test` to build only. See [Contributing](CONTRIBUTING.md) for the isolated test setup. Aster is written in C# and WPF with coding assistance from OpenAI Codex. The app icon was generated with AI assistance.
