# 参与开发 · Contributing

欢迎使用中文或英文提交问题和改进建议。Please include the Windows version, Aster version, elevation state, expected behavior and minimal reproduction steps. Remove personal paths, real shortcut targets and user names from screenshots. Do not publish private logs or ZIP backups.

## 本地验证 · Local checks

在 Windows x64 上使用 .NET Framework 4.8、PowerShell 和可用的 WScript.Shell COM 组件。无需另装 .NET SDK 或还原 NuGet 包。

```powershell
.\scripts\build.ps1
.\scripts\build.ps1 -Test
.\scripts\build.ps1 -Screenshots
```

- The build calls the 64-bit .NET Framework C# compiler. Use C# 5-compatible syntax. The app embeds its XAML, icon and translation files.
- `-Test` compiles the app and a separate STA runner. Tests create disposable fixtures under `out/test-*`, simulate recycling and verify selection, installation, replacement, backup, rollback and conflict handling. The tests never invoke the real Recycle Bin or install to Program Files.
- `-Screenshots` also refreshes six Chinese and English PNGs in `docs/images` with synthetic data. Use a Windows desktop with Chinese fonts and inspect all six images before committing. The four win11-*.png illustrations are maintained separately.
- The optional `scripts/icon.ps1` regenerates the ICO from the PNG in `assets`. There is no need to rerun it for normal builds.

## 参与翻译 · Translations

1. 以 [en.txt](src/i18n/en.txt) 为模板，在 `src/i18n/` 添加以两位小写语言代码命名的 UTF-8 文本文件。也可以直接修改已有翻译。每行只翻译第一个等号后面的文字。
2. 保留键名、`{0}` 等占位符、换行标记 `\n` 和首尾空格标记 `\s`。注意区分文件夹内的“保留”、直属快捷方式的“删除”和 ZIP 备份的“移入回收站”。
3. 新增语言时，在 `tests/ViewTests.cs` 补充地区示例并更新语言数量。若新增从右向左书写的语言，请同步调整 `Lang.Rtl` 和布局测试。运行 `-Test`，并用对应 Windows 显示语言核对按钮、警告和恢复预览。

Start with [en.txt](src/i18n/en.txt) and save a UTF-8 file named after the lowercase two-letter language code. Translate values only. Keep keys, placeholders, `\n` line breaks and `\s` spaces intact. Check that the wording distinguishes keeping a launcher, permanently deleting a shortcut and recycling a backup.

The build automatically embeds each language file. Add a regional test case in `tests/ViewTests.cs`, update the language count and check `Lang.Rtl` for right-to-left scripts. Run `-Test` and review the UI under the corresponding Windows display language. Use synthetic data for screenshots.

## 代码导航 · Source map

| File | Responsibility |
| --- | --- |
| src/MenuApp.cs, src/Main.xaml | Window, selection state, preview and commands |
| src/Group.cs, src/Job.cs | Scan, snapshot checks, planning and file operations |
| src/History.cs, src/HistoryWindow.cs | ZIP verification, history, restore plans and undo |
| src/Setup.cs, src/Restart.cs | Installation, shortcuts, restart and portable EXE cleanup |
| src/Language.cs, src/i18n/ | Display language detection, fallback and translations |
| src/RecycleBin.cs | Shell recycling for backups and other files |
| src/ShellIcons.cs | Background icon loading and cache |
| tests/ | Isolated file, restart, language, history and WPF tests |

## 提交改动 · Pull requests

每次聚焦一个问题，说明复现方法和测试结果。涉及文件操作时，请覆盖失败场景。界面改动请附模拟数据截图。

Keep changes focused. Run `-Test` and describe the result. For changes to the shell integration, separately verify elevation, real recycling and recovery in a disposable Windows profile before release. Automated tests do not cover these interactions.

GitHub Actions runs the test build on push, pull request and manual dispatch. The workflow stores the EXE and license as a temporary artifact. It does not publish a release.
