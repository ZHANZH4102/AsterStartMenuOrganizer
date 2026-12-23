<img src="assets/Aster.png" width="82" alt="Aster">

# Aster 开始菜单整理器

[English](README_EN.md) · [更新日志](CHANGELOG.md) · [参与开发](CONTRIBUTING.md) · [MIT](LICENSE)

**0.1.0 Beta** · Windows x64 · .NET Framework 4.8 · 中文界面 · 可免安装使用

## 为什么点了应用名称，却只展开了文件夹？

在 Windows 11 的“所有应用”列表里，有些软件会把主程序、帮助、设置和卸载入口放进同一个文件夹。比如，点击 **Aster Studio**，展开的是同名文件夹。要启动程序，还得在里面找到 **Aster Studio** 再点一次。

![Windows 11 开始菜单示意图。整理前先展开文件夹，再点击 Aster Studio。整理后只需点击一次。](docs/images/win11-zh.png)

用 Aster 选中要保留的主程序快捷方式，整理后就能在“所有应用”列表里**点一次直接启动**。原文件夹会连同其中的其他内容一起移入回收站，应用本身仍然保留。

## 在 Aster 中选择要保留的快捷方式

![选择 Aster Studio 主程序，保留一个快捷方式](docs/images/organize.png)

上图使用模拟数据。只勾选 `Aster Studio.lnk` 后，Aster 会将它复制到同一用户范围的 `Programs` 根目录，校验后将原文件夹连同帮助、设置和卸载入口一起移入回收站。

## 第一次使用

1. 拿到已编译的 `Aster.exe` 后直接运行，或按下方步骤从源码构建。只整理当前用户的项目时，启动提示可选“否”。更改“所有用户”通常需要管理员权限。
2. 选中左侧文件夹，勾选要保留的程序。可跨多个文件夹选择。默认隐藏常见系统目录，关闭显示开关会清空对应的选择。
3. 点击“运行”，检查预览中的复制、替换和回收清单，建议保持“备份原文件为 ZIP”勾选。确认后查看操作结果。

| 位置 | 勾选后的效果 |
| --- | --- |
| 普通文件夹内 | **保留**勾选项，并把整个原文件夹移入回收站。未操作的文件夹保持原样。 |
| “不保留任何快捷方式，回收整个文件夹” | 原文件夹整体回收，包括其他类型文件和子目录。 |
| “Programs 直属快捷方式” | **回收**勾选项。默认不显示，需手动开启。 |

> 同名目标会先回收旧版，再写入新版。若多个新快捷方式要写入同一目标，请只选一个。操作可能部分成功，遇到错误请先检查日志和实际目录。请谨慎处理“启动”文件夹，它会影响登录时运行的程序。

<details>
<summary>查看直属快捷方式回收示例</summary>

![勾选回收模拟的 Aster Tools 快捷方式](docs/images/direct.png)

</details>

## 备份和恢复

运行日志与可选 ZIP 存在 `%LOCALAPPDATA%\Aster Start Menu Organizer\History`。备份包含受影响的原文件，不包含完整的系统设置。启用备份后，备份失败会停止本次整理。

先检查回收站，或将 ZIP 解压到临时目录，按下表将需要的文件复制回对应位置。可在资源管理器地址栏输入以下命令。

| 备份目录 | 对应位置 |
| --- | --- |
| 当前用户/Programs | `shell:Programs` |
| 所有用户/Programs | `shell:Common Programs` |

恢复原文件夹后，按日志核对新增的外层快捷方式。覆盖现有文件前先确认版本。日志和备份可能包含个人路径及文件，提交问题时请勿直接上传。

## 安装与移除

“安装到本机”会将程序复制到 `%ProgramFiles(x86)%\Aster Start Menu Organizer\Aster.exe`，并为所有用户创建快捷方式。安装完成后按钮自动隐藏。安装与快捷方式创建使用 Windows Script Host 的 WScript.Shell 组件。

退出后可手动移除安装文件和同名开始菜单快捷方式。便携使用时移除下载的 EXE 即可。历史记录单独保留，请确认无需恢复后自行清理。

## 从源码构建

在 64 位 Windows 上准备 .NET Framework 4.8 和 PowerShell。在仓库根目录运行：

```powershell
.\scripts\build.ps1 -Test
```

输出为 `out\Aster.exe`。省略 `-Test` 仅编译程序。测试使用模拟数据，详见[参与开发](CONTRIBUTING.md)。本项目使用 C# 和 WPF，开发过程中使用了 OpenAI Codex 辅助编程，应用图标由 AI 辅助生成。
