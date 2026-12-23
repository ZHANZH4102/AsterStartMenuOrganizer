<img src="assets/Aster.png" width="82" alt="Aster">

# Aster Start Menu Organizer

[简体中文](README.md) · [Changelog](CHANGELOG.md) · [Contributing](CONTRIBUTING.md) · [MIT](LICENSE)

**v0.2.0-beta** · Windows x64 · .NET Framework 4.8 · 15 languages · Portable

[Download a published build](https://github.com/ZHANZH4102/AsterStartMenuOrganizer/releases) · [Backup and recovery](#backup-and-recovery)

## Why does clicking an app’s name open a folder?

Some installers group the launcher, Help, Settings and Uninstall shortcuts in one folder. In the Windows 11 All apps list, clicking **Aster Studio** opens that folder. To launch the app, you have to find **Aster Studio** again and click a second time.

![Windows 11 Start menu illustration. Before organizing, expand the folder and click Aster Studio. Afterwards, launch it with one click.](docs/images/win11-en.png)

Select the launcher you want to keep in Aster. After organizing, you can **launch it with one click** from All apps. The application stays installed.

## Choose which shortcuts to keep

![Keeping the Aster Studio launcher](docs/images/organize-en.png)

The screenshots use sample data. In this example, Aster copies `Aster Studio.lnk` to the top level of the same user's `Programs` directory. After verifying the copy, it removes the original shortcuts, including Help, Settings and Uninstall. Other folders stay in place.

> **Check the list before you select anything.** Inside a folder, check shortcuts to **keep**. At the top level, check shortcuts to **delete**. Starting with v0.2.0-beta, removed shortcuts bypass the Recycle Bin. Aster creates and verifies a ZIP backup first. If this fails, it stops before changing the menu.

## Quick start

1. Open [Releases](https://github.com/ZHANZH4102/AsterStartMenuOrganizer/releases), choose a version and download the archive ending in `-win-x64.zip`. Extract it and run `Aster.exe`. Choose **Continue without admin** to work on your own shortcuts. Changes for all users usually require administrator rights.
2. Select a folder and check the launchers you want to keep. Selections persist across folders. System folders and top-level shortcuts are hidden by default. Hiding either list clears its selections.
3. Click **Run** to preview copies, replacements and deletions. Review the list before clicking **Confirm**, then check the results.

| Selection | Result |
| --- | --- |
| Shortcuts inside a folder | Aster copies them to the top level and replaces matching names. If two shortcuts share a destination, choose one. |
| Remove folder and keep no shortcuts | Aster deletes every shortcut in the folder. Other files go to the Recycle Bin with the folder. |
| Top-level shortcuts | Aster permanently deletes the checked items. Turn on **Show top-level shortcuts** to see this list. |

When processing a folder, Aster removes empty directories and sends any remaining non-shortcut files to the Recycle Bin with the original folder. Changes to Startup affect what runs at sign-in.

<details>
<summary>See an example of deleting a top-level shortcut</summary>

![Aster Tools selected for deletion](docs/images/direct-en.png)

</details>

## Backup and recovery

![Selecting a backup and reviewing the files affected by a restore](docs/images/history-en.png)

1. Open **Backups** and select a record by date and time. Each record covers only the files involved in that operation.
2. Review the list, especially **Overwrite** and **Delete**. **Restore** applies the changes immediately. If prompted, reopen as administrator and select the record again.
3. Aster automatically backs up files affected by a restore. To undo it, select the corresponding **Before restore** record.

New backups track newly created top-level copies. Restore removes those copies only if they are unchanged. Legacy backups lack this information, so top-level copies remain. Batch operations can partially succeed. Check the log and files before retrying.

**Delete backup** asks for confirmation and moves only the selected ZIP to the Recycle Bin. It leaves the log and Start menu intact. Logs and backups in `%LOCALAPPDATA%\Aster Start Menu Organizer\History` can contain personal paths and files. Keep them private.

<details>
<summary>Check the backup locations manually</summary>

Enter the matching command in the File Explorer address bar.

| ZIP folder | Destination |
| --- | --- |
| 当前用户/Programs | `shell:Programs` |
| 所有用户/Programs | `shell:Common Programs` |

</details>

## Optional installation

Aster runs as a portable app. Choose **Install** to keep a local copy. At the desktop shortcut prompt, both **Yes** and **No** proceed with installation. Choose **Cancel** to stop.

Aster writes to `%ProgramFiles(x86)%\Aster Start Menu Organizer\Aster.exe`, replaces an existing version and creates an all-users Start menu shortcut. **Once the installed copy starts, Aster deletes the EXE you launched.** Keep the ZIP if you need another portable copy. Shortcut creation uses Windows Script Host's `WScript.Shell` component.

To uninstall, exit Aster and remove the installed executable and its Start menu and desktop shortcuts. Keep the separate history folder until you no longer need the backups.

## Languages

Aster follows the Windows display language at startup and falls back to English. It includes Simplified Chinese, English, Japanese, Korean, Russian, German, French, Spanish, Portuguese, Italian, Indonesian, Arabic, Hindi, Bengali and Urdu. [Help improve translations](CONTRIBUTING.md).

## Build

On 64-bit Windows with .NET Framework 4.8 and PowerShell, run the following command from the repository root.

```powershell
.\scripts\build.ps1 -Test
```

The executable is written to `out\Aster.exe`. Omit `-Test` to build only. See [Contributing](CONTRIBUTING.md) for the isolated test setup. Aster is written in C# and WPF with coding assistance from OpenAI Codex. The app icon was generated with AI assistance.
