# 更新日志 · Changelog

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
