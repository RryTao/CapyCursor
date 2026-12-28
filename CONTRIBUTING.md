# 参与贡献 / Contributing

感谢你对 **CapyCursor（豚豚）** 的关注与支持！欢迎提交问题反馈（Issue）、文档润色、翻译改进和功能代码（Pull Request）。

Thank you for your interest in contributing to **CapyCursor**! Issues, docs improvements, translations, and Pull Requests are all welcome.

---

## 开发环境要求 / Prerequisites

- **操作系统**：Windows 10 / 11（64 位）
- **C# 编译器**：Windows 自带 `.NET Framework 4.x`（`csc.exe`，无需额外安装大型 IDE）
- **Node.js**：64 位 **Node.js 22 或更高版本**（用于运行内置引擎）

## 本地构建与自检 / Build & Test

在项目根目录使用 Windows PowerShell 运行：

```powershell
# 仅编译主程序（输出到 bin\CapyCursor.exe）
.\build.ps1

# 编译并运行全部自动化自检（使用独立隔离目录，不影响个人数据）
.\build.ps1 -Test

# 构建免安装发行版（输出到 dist\CapyCursor-Portable\）
.\build.ps1 -Portable
```

## 编码与提交约定 / Guidelines

1. **一次提交只做一件事**：较大改动建议先提 Issue 讨论方向再动手。
2. **文件编码**：所有源码与文档统一使用 **UTF-8** 编码；PowerShell 脚本（`.ps1`）保持 CRLF 行尾，其余源码与文档保持 LF（已由 `.gitattributes` 规范）。
3. **中英双语同步**：修改或新增用户可见的界面文案、按钮或功能时，请同步补齐中英文文案及 `README.md` / `README.en.md` 说明。
4. **保持测试通过**：提交 PR 前请确保 `.\build.ps1 -Test` 全部通过；涉及界面或动效的修改建议附上截图或短演示。
5. **严禁提交无关或敏感文件**：请勿提交个人 API Key、本机数据目录、编译产物（`bin/`、`dist/`）、大体积宣传素材或 `engine/node.exe`。
6. **新增第三方依赖**：新增第三方开源组件必须与 **Apache License 2.0** 兼容，并同步更新 `THIRD-PARTY-NOTICES.md`。

## 许可证约定 / License Agreement

本项目采用 **Apache License 2.0 (Apache-2.0)**。依据 Apache License 2.0 第 5 条，提交 Pull Request 即表示你同意以本仓库 [`LICENSE`](LICENSE)（Apache License 2.0）授权你的贡献，并遵守 [`NOTICE`](NOTICE) 中的版权与归属说明。
