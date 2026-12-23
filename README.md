<img src="assets/Aster.png" width="82" alt="Aster">

# Aster 开始菜单整理器

[English](README_EN.md) · [更新日志](CHANGELOG.md) · [参与开发](CONTRIBUTING.md) · [MIT](LICENSE)

**v0.2.0-beta** · Windows x64 · .NET Framework 4.8 · 15 种界面语言 · 支持免安装

[下载已发布版本](https://github.com/ZHANZH4102/AsterStartMenuOrganizer/releases) · [查看备份与恢复方法](#备份和恢复)

## 为什么点了应用名称，却只展开了文件夹？

在 Windows 11 的“所有应用”列表里，有些软件会把主程序、帮助、设置和卸载入口放进同一个文件夹。比如，点击 **Aster Studio**，展开的是同名文件夹。要启动程序，还得在里面找到 **Aster Studio** 再点一次。

![Windows 11 开始菜单示意图。整理前先展开文件夹，再点击 Aster Studio。整理后只需点击一次。](docs/images/win11-zh.png)

用 Aster 选中要保留的主程序快捷方式，整理后就能在“所有应用”列表里**点一次直接启动**。整理只会改动开始菜单中的文件，不会卸载应用。

## 在 Aster 中选择要保留的快捷方式

![选择 Aster Studio 主程序，保留一个快捷方式](docs/images/organize.png)

上图使用模拟数据。只勾选 `Aster Studio.lnk` 后，Aster 会把它复制到同一用户范围的 `Programs` 根目录。校验通过后，Aster 会删除原文件夹里的快捷方式，包括帮助、设置和卸载入口。其他未选中的文件夹保持原样。

> **请先看清勾选的含义。** 在文件夹内勾选表示**保留**，在直属快捷方式列表勾选表示**删除**。从 v0.2.0-beta 起，整理时移除的快捷方式不进回收站。Aster 会先创建并校验 ZIP 备份，失败时停止整理。

## 第一次使用

1. 在 [Releases](https://github.com/ZHANZH4102/AsterStartMenuOrganizer/releases) 中找到对应版本，下载文件名以 `-win-x64.zip` 结尾的压缩包，解压后运行 `Aster.exe`。只整理当前用户的项目时，可选“继续使用普通权限”。更改“所有用户”通常需要管理员权限。
2. 选择左侧文件夹，勾选要保留的程序。可以跨文件夹选择。系统文件夹和直属快捷方式默认隐藏，关闭显示开关会清空对应选择。
3. 点击“运行”，逐项核对复制、替换和删除清单。确认无误后点击“确认运行”，查看操作结果。

| 选择 | 执行结果 |
| --- | --- |
| 勾选文件夹内的快捷方式 | 复制到外层。同名旧快捷方式会被替换。多个来源指向同一目标时，只能选一个。 |
| 勾选“删除整个文件夹，不保留快捷方式” | 删除其中所有快捷方式。若还有其他类型的文件，它们会随原文件夹移入回收站。 |
| 勾选“Programs 直属快捷方式”中的项目 | 直接删除所选快捷方式。取消显示可清空这部分选择。 |

处理文件夹时，空目录会被移除，非快捷方式文件随原文件夹移入回收站。请谨慎处理“启动”文件夹，它会影响登录时运行的程序。

<details>
<summary>查看直属快捷方式删除示例</summary>

![勾选删除模拟的 Aster Tools 快捷方式](docs/images/direct.png)

</details>

## 备份和恢复

![备份历史中按时间选择记录，右侧预览受影响的文件](docs/images/history.png)

1. 打开“备份历史”，按日期和时间选择一条记录。每条记录只包含那次操作涉及的文件。
2. 检查右侧清单，特别留意“覆盖”和“删除”。点击“一键恢复”会直接执行。若提示需要管理员权限，请提权后重新选择记录。
3. 恢复前，Aster 会自动备份即将改动的内容。选错记录时，可选择对应的“恢复前”记录撤销。

新版会清理当次整理新增且内容未变的外层副本。旧版 ZIP 没有这类记录，恢复后会保留外层副本。批量操作可能部分成功，重试前请核对文件和日志。

“删除备份”经确认后只把所选 ZIP 移入回收站，保留操作日志和开始菜单。日志与备份位于 `%LOCALAPPDATA%\Aster Start Menu Organizer\History`，可能包含个人路径或文件，请勿直接上传。

<details>
<summary>手动核对备份位置</summary>

在资源管理器地址栏输入对应命令即可查看目标文件夹。

| 备份目录 | 对应位置 |
| --- | --- |
| 当前用户/Programs | `shell:Programs` |
| 所有用户/Programs | `shell:Common Programs` |

</details>

## 安装与移除

直接运行即可免安装使用。若希望长期保留，点击“安装到本机”。程序会询问是否创建桌面快捷方式。选择“是”或“否”都会继续安装，选择“取消”才会退出安装。

安装会将 Aster 写入 `%ProgramFiles(x86)%\Aster Start Menu Organizer\Aster.exe`，直接替换已有版本，并为所有用户创建开始菜单快捷方式。**安装副本启动成功后，会删除本次运行的原 EXE。** 如果要保留便携副本，请留好下载的 ZIP。创建快捷方式依赖 Windows Script Host 的 `WScript.Shell` 组件。

卸载时退出程序，移除安装文件、开始菜单快捷方式和可选的桌面快捷方式。历史记录单独保留，确认无需恢复后可自行清理。

## 界面语言

Aster 启动时跟随 Windows 显示语言，暂未支持的语言回退到英语。内置简体中文、英语、日语、韩语、俄语、德语、法语、西班牙语、葡萄牙语、意大利语、印尼语、阿拉伯语、印地语、孟加拉语和乌尔都语。欢迎[参与翻译](CONTRIBUTING.md)。

## 从源码构建

在 64 位 Windows 上准备 .NET Framework 4.8 和 PowerShell。在仓库根目录运行以下命令。

```powershell
.\scripts\build.ps1 -Test
```

输出为 `out\Aster.exe`。省略 `-Test` 仅编译程序。测试使用模拟数据，详见[参与开发](CONTRIBUTING.md)。本项目使用 C# 和 WPF，开发过程中使用了 OpenAI Codex 辅助编程，应用图标由 AI 辅助生成。
