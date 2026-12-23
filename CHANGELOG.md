# 更新日志 · Changelog

## 0.2.0-beta · 备份历史与多语言 / Backup history and localization

### 使用前请注意 · Changes to review

- 整理前自动创建并校验 ZIP 备份。删除的快捷方式和被替换的旧快捷方式不再进入回收站。文件夹中其他类型的文件仍随文件夹移入回收站。
- 安装会覆盖目标位置的旧版本，可选创建桌面快捷方式。安装副本启动成功后，程序会删除原来启动的便携 EXE。
- Aster now creates and verifies a ZIP before organizing. Deleted and replaced shortcuts bypass the Recycle Bin. Other files go to the Recycle Bin with their original folder.
- Installation replaces an existing version and offers a desktop shortcut. Once the installed copy starts, Aster deletes the original portable EXE.

### 新增功能 · Features

- 按时间浏览备份、预览文件变化、一键恢复和撤销恢复。删除单条备份需要确认，ZIP 移入回收站，操作日志保留。
- 启动时跟随 Windows 显示语言，内置 15 种语言，支持阿拉伯语和乌尔都语从右向左布局。未匹配时使用英语。
- Browse dated backups, preview file changes, restore a record or undo a restore. Deleting a backup requires confirmation and recycles only its ZIP.
- Aster follows the Windows display language at startup. It includes 15 languages, right-to-left layouts for Arabic and Urdu, and English fallback.

### 兼容性 · Compatibility

旧版 ZIP 仍可用于恢复原文件。由于旧版未记录新建的直属快捷方式，恢复后这些副本会保留。批量操作可能部分成功，请核对结果。

Legacy ZIPs can restore the original files. They lack records of newly created top-level copies, so those copies remain. Review the results if a batch succeeds only in part.

## 0.1.0-beta · 首个测试版 / Initial beta

- 同时读取当前用户与所有用户的开始菜单，按需显示系统目录和直属快捷方式。
- 将选中的快捷方式复制到外层，支持预览同名替换、回收原文件夹和检查冲突。
- 添加图标、权限提示、可选安装、本地日志及 ZIP 备份。
- 提供中英文使用说明、模拟演示截图和 Windows 自动化测试。

Aster scans both Start Menu scopes, supports folder and direct shortcut filters, previews replacements, and recycles original folders. This beta includes shortcut icons, optional installation, elevation prompts, local logs, ZIP backups, bilingual documentation and isolated Windows tests.

### 已知限制 · Limitations

- 界面仅提供简体中文，英文说明提供关键按钮对照。The interface is currently in Simplified Chinese.
- 批量操作可能部分成功。恢复 ZIP 备份需要手动复制文件。Batch operations can partially succeed. ZIP recovery is manual.
- 安装不会覆盖不同版本的程序文件。The installer refuses to overwrite a different executable.
