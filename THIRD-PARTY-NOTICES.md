# 第三方组件与许可证 / Third-Party Notices

CapyCursor（豚豚）使用或随发行版包含以下第三方开源组件。各组件版权归其各自作者所有，并遵守对应的开源许可证；下列许可证均与本项目的 **Apache License 2.0** 协议兼容。

本文件按 **Apache License 2.0 第 4(d) 条** 提供第三方组件归属说明。

CapyCursor uses or bundles the following third-party open-source components. Each component remains the copyright of its respective authors under its own Apache-2.0-compatible license.

---

## 1. Windows 桌面端（`src/`）

- 桌面主程序使用原生 C# 编写，仅调用 Windows 系统自带的 **.NET Framework 4.x** 系统库（`System`、`System.Core`、`System.Drawing`、`System.Security`、`System.Speech`、`System.Windows.Forms`），未引入第三方外部闭源或开源程序包。

## 2. 内置本机引擎（`engine/`）

内置引擎源自作者 Rry 开发的 HiveNex 项目（经作者 Rry 授权随 CapyCursor 按 Apache License 2.0 分发），其运行与高级管理页面包含以下第三方开源组件：

### 2.1 随目录附带的运行时依赖（`engine/node_modules/`）

| 组件 | 许可证 | 用途 | 许可文本位置 |
| --- | --- | --- | --- |
| playwright-core | Apache-2.0 | 浏览器自动化（受控网页操作） | `engine/node_modules/playwright-core/LICENSE`、`NOTICE`、`ThirdPartyNotices.txt` |

### 2.2 打包入引擎与管理页的开源组件（`engine/pet-engine.cjs`、`engine/document-worker.cjs`、`engine/renderer/`）

| 组件 | 许可证 | 用途 |
| --- | --- | --- |
| React / React DOM | MIT | 高级管理页界面 |
| react-markdown | MIT | Markdown 渲染 |
| remark-gfm / remark-math | MIT | Markdown 表格与公式扩展 |
| rehype-katex / KaTeX | MIT | 数学公式渲染 |
| Mermaid | MIT | 流程图与图表渲染 |
| mammoth | BSD-2-Clause | Word 文档解析 |
| pdf2json | Apache-2.0 | PDF 文本解析 |
| SheetJS (xlsx) | Apache-2.0 | 电子表格解析与生成 |
| zod | MIT | 参数结构校验 |
| zustand | MIT | 界面状态管理 |
| qrcode | MIT | 协作/配对二维码生成 |
| @babel/parser | MIT | 自定义工具静态解析 |

上述组件包含若干传递依赖（如 `pako`、`jszip`、`dompurify` 等），均为 MIT / Apache-2.0 / BSD / ISC 等宽松开源许可证。

## 3. 免安装发行版附带的运行环境（仅打包产物包含，不在源码仓库内）

使用 `.\build.ps1 -Portable` 生成 Windows 免安装版时，会将用户本机的 **Node.js (64-bit, >= 22)** 可执行文件（`node.exe`）打包进 `engine\` 目录：

| 组件 | 许可证 | 说明 |
| --- | --- | --- |
| Node.js | MIT（含 V8、libuv、OpenSSL 等宽松许可组件） | JavaScript 运行时，随免安装发行版分发，源码仓库不包含二进制文件 |

## 4. 商标与免责声明

- Windows、.NET Framework、Segoe UI 为 Microsoft Corporation 的商标。
- Node.js 为 OpenJS Foundation 的商标。
- DeepSeek、OpenAI、企业微信、钉钉、飞书等名称与商标归其各自权利人所有，仅在说明兼容性或连接服务时作指示性使用，不代表存在隶属、赞助或官方合作关系。
- 本仓库不包含任何第三方商业软件的专有源码、付费字体或受版权限制的第三方素材。所有 3D 桌宠形象、动作渲染、界面控件与图标均由本项目原创实现。
