# 安全策略 / Security Policy

## 支持版本 / Supported Versions

目前仅维护最新发布版本。如在旧版本中遇到问题，请先升级到最新版本再复现。

Only the latest release is actively maintained.

## 如何报告安全漏洞 / Reporting a Vulnerability

**请不要在公开 Issue 中披露未修复的安全漏洞细节。**  
**Please do not disclose unpatched vulnerabilities in public Issues.**

推荐通过以下方式私下报告：
1. 使用本仓库的 **GitHub Security Advisories**（仓库页面 → `Security` → `Report a vulnerability`）提交私密报告；
2. 若该入口暂未开启，请先通过仓库主页 Discussions 或公开资料提示“有安全问题需私下联系”，待维护者回复私密渠道后再发送详情。

提交报告时，请尽量附带：
- 受影响的版本号或构建信息
- 复现步骤或最小复现样例
- 潜在影响范围（例如：越权读取文件、密钥泄露、绕过审批确认、非预期外发等）
- 是否希望在修复后的致谢名单中署名

## 安全边界说明 / Security Boundaries

- **本地优先**：配置、待办、聊天与收集箱数据默认保存在本机 `%LOCALAPPDATA%\CapyCursor`，默认零遥测、无云端同步。
- **密钥保护**：保存的大模型密钥与收集箱敏感内容受当前 Windows 账户保护（DPAPI），请勿把整个数据目录直接分享给他人。
- **用户主动外发**：对话内容、截图、文件、语音及网页抓取仅在用户主动触发或批准后发往用户自行配置的服务商。
- **第三方扩展责任**：用户自行接入的模型服务商、自定义工具或外部插件，其数据合规与安全性由相应提供方与用户自行评估负责。

## 不属于本仓库漏洞范围 / Out of Scope

- 需要本机已被完全控制（如已获得管理员权限或已感染恶意软件）才能利用的问题；
- 第三方模型服务商或第三方聊天平台自身的服务漏洞；
- 用户自行修改源码或主动关闭安全确认/保护选项后引发的风险。
