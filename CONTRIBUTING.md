# 参与开发 · Contributing

欢迎使用中文或英文提交问题和改进建议。Please include the Windows version, Aster version, elevation state, expected behavior and minimal reproduction steps. Remove personal paths, real shortcut targets and user names from screenshots. Do not publish private logs or ZIP backups.

## 本地验证 · Local checks

在 Windows x64 上使用 .NET Framework 4.8、PowerShell 和可用的 WScript.Shell COM 组件。无需另装 .NET SDK 或还原 NuGet 包。

```powershell
.\scripts\build.ps1
.\scripts\build.ps1 -Test
.\scripts\build.ps1 -Screenshots
```

- The build calls the 64-bit .NET Framework C# compiler. Use C# 5-compatible syntax. The app bundles its XAML and icon.
- `-Test` compiles the app and a separate STA runner. Tests create disposable fixtures under `out/test-*`, simulate recycling and verify selection, installation, replacement, backup, rollback and conflict handling. The tests never invoke the real Recycle Bin or install to Program Files.
- `-Screenshots` also refreshes the two PNGs in `docs/images` with synthetic data. Use a Windows desktop with Chinese fonts and inspect both images before committing.
- The optional `scripts/icon.ps1` regenerates the ICO from the PNG in `assets`. There is no need to rerun it for normal builds.

## 代码导航 · Source map

| File | Responsibility |
| --- | --- |
| src/MenuApp.cs, src/Main.xaml | Window, selection state, preview and commands |
| src/Group.cs, src/Job.cs | Scan, snapshot checks, planning and file operations |
| src/RecycleBin.cs | Shell COM interfaces and permanent-delete guard |
| src/Setup.cs, src/History.cs | Optional installation, ZIP backups and history location |
| src/ShellIcons.cs | Background icon loading and cache |
| tests/Tests.cs, tests/ViewTests.cs | File operations and WPF fixtures |

## 提交改动 · Pull requests

每次聚焦一个问题，说明复现方法和测试结果。涉及文件操作时，请覆盖失败场景。界面改动请附模拟数据截图。

Keep changes focused. Run `-Test` and describe the result. For changes to the shell integration, separately verify elevation, real recycling and recovery in a disposable Windows profile before release. Automated tests do not cover these interactions.

GitHub Actions runs the test build on push, pull request and manual dispatch. The workflow stores the EXE and license as a temporary artifact. It does not publish a release.
