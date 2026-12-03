# TraeTools

> 基于 [star620/TraeTools](https://github.com/star620/TraeTools) 的个人维护 fork：Trae 多账号每日签到 · 云端自动签到 · 账号快速切换 · 用量统计

本仓库在原项目停止维护后继续按需维护，当前对应 **Windows 版**，技术栈为 Avalonia 12 / .NET 10。一个工具覆盖 Trae 账号的「登录 → 签到 → 切换 → 用量查看 → 云端托管」全流程。

## 功能特性

- **多账号每日签到**：一页管理多个 Trae 账号，一键签到全部启用账号；可设定本地自动签到时间
- **顶栏当前账号**：任何页面都能看到当前账号并快速切换；尚未建档时回退显示当前签到账号并标注「未建档」
- **云端签到**：一键部署到你自己的 GitHub 仓库，由 GitHub Actions 每天 **北京时间 08:55** 运行，无需本机开机
- **账号切换**：为每个账号备份登录态（vault），一键冷切换客户端账号，失败自动回滚
- **用量统计**：按会话展示模型 / 输入输出 Token / 缓存命中率 / 积分消耗，本地持久化
- **账号资料**：昵称 / 脱敏手机号 / 头像 / 学生认证徽章
- **推送通知**：飞书、SMTP 邮箱、通用 Webhook、钉钉、企业微信、Telegram、系统通知（云端目前只同步飞书）
- **客户端更新屏蔽**：可写入客户端配置停止更新提示，支持还原

## 界面

| 导航 | 说明 |
|---|---|
| 仪表盘 | 剩余积分、今日签到状态、积分趋势图、账号概览 |
| 用量统计 | 逐会话用量 + 模型分布 + 汇聚统计，全部本地留档 |
| 每日签到 | 本月日历、连签天数、签到记录、一键/自动签到 |
| 账号切换 | 建档（备份登录态）、一键切换、校验 |
| 云端签到 | GitHub 授权、一键部署、部署状态与日志 |
| 运行日志 | 各模块运行日志查看 |
| 设置 | 自动签到、Token/设备号、推送通知、账号管理、日志与外观、客户端更新、关于 |

## 源码编译

需要 **.NET 10 SDK**（主程序目标 `net10.0-windows`；登录宿主 `TraeTools.LoginHost` 目标 `net9.0-windows`，可由 SDK 10 构建）。

```powershell
git clone https://github.com/finallyLover/TraeTools.git
cd TraeTools
dotnet build TraeTools.csproj -c Release
```

主程序产物：

```
bin\Release\net10.0-windows\win-x64\TraeTools.exe
```

登录宿主是独立进程（内含 WinForms + WebView2），需要单独发布并放到主程序同目录：

```powershell
dotnet publish TraeTools.LoginHost/TraeTools.LoginHost.csproj -c Release -r win-x64 `
  --self-contained true -p:PublishSingleFile=true -o publish
Copy-Item publish\TraeTools.LoginHost.exe bin\Release\net10.0-windows\win-x64\ -Force
```

缺少 `TraeTools.LoginHost.exe` 时，内嵌浏览器登录不可用，可改用「从本机客户端读取登录态」或手动粘贴 Token。

## 使用指南

### 1. 添加 / 登录账号

`设置 → 账号管理 → + 添加`：打开登录窗口，可用内嵌浏览器登录、从本机 TRAE 客户端读取登录态、导入账号备份或粘贴 Token。登录态约 14 天，失效后可用 `X-Cloudide-Session` 静默续期。

### 2. 每日签到

在「每日签到」页点「一键签到」，或开启「每日自动签到」；仪表盘也可「立即签到」。签到结果写入本地历史，日历与连签天数随之更新。

多账号按设置的「签到间隔」依次执行，避免请求过密触发 9074 风控。

### 3. 用量统计

进入「用量统计」自动同步近 7 天会话；数据按账号保存在本地，可追溯历史趋势。

### 4. 云端签到（GitHub Actions）

1. `云端签到` 页点击「授权 GitHub」（设备码授权，仅需 repo 权限）
2. 点击「一键部署到云端」：向 `你的用户名/TraeTools` 写入每个启用账号的 `TRAE_SESSION` / `TRAE_DEVICE_ID` Secret，启用 workflow 并触发一次验证运行
3. 验证成功后，GitHub Actions 每天 **北京时间 08:55（UTC 00:55）** 自动签到

部署要点：

- 一次部署覆盖所有启用账号；当前 workflow 最多支持 **4 个账号**
- 仓库已存在时会询问「删除并重建 / 保留现有」，有自定义改动时请选 **保留现有**
- 只同步启用账号；停用或删除账号后重新部署，会清理多余的 Secret
- 部署验证运行会真实执行一次签到，当天已签不会重复加分

云端时间修改：编辑 fork 仓库的 `.github/workflows/checkin.yml`：

```yaml
on:
  schedule:
    # 北京时间每天 08:55（UTC 00:55）
    - cron: "55 0 * * *"
```

> GitHub 的 cron 使用 UTC，且可能有几分钟到几十分钟的排队延迟，无法保证严格准点。

### 5. 账号切换

`账号切换` 页：为当前登录的客户端「建档」（备份登录态载体）→ 选择目标账号 → 「切换至此」冷切换；失败会自动回滚并重启客户端。切换需要本机安装 Trae CN 客户端。

顶栏「当前账号」下拉可直接选择并切换；未建档的账号会标注「未建档」，点击切换只会引导到建档页，不会直接执行冷切换。

## 数据与配置

统一存放在 `%APPDATA%\TraeTools`：

| 路径 | 内容 |
|---|---|
| `config.json` | 账号、自动签到、推送、主题等配置（Token / Session / 设备号等敏感字段用 Windows DPAPI 加密） |
| `data\checkin.db` | 签到历史数据库 |
| `logs\` | 各模块日志（checkin / account / cloud / switch / usage） |
| `vault\` | 账号切换的登录态备份 |
| `switch\settings.json` | 账号切换配置与载体指纹 |

WebView 缓存位于 `%LOCALAPPDATA%\TraeTools\WebView`。旧版 `TraeCheckin` / `TraeSwitch` 数据会在启动时自动迁移。

## 常见问题

| 现象 | 说明 / 处理 |
|---|---|
| 签到提示「当前参与用户太多」（9074） | Trae 风控。建议错开整点高峰、减少同网络账号数、给账号换独立设备号；连续重试会加重风控 |
| 顶栏「当前账号」为空或显示「未建档」 | 顶栏优先显示「账号切换」页的建档列表；未建档时回退显示当前签到账号。到账号切换页登录对应客户端账号后「建档」即可 |
| 云端部署 HTTP 401 | GitHub 授权失效或权限不足：重新授权；必要时删除并重建 fork |
| 云端提示「未找到 workflow」 | 旧 fork 早于 `checkin.yml`，按提示删除并重建 fork |
| 云端时间不是 8 点整 | GitHub cron 存在排队延迟；实际时间以 fork 的 `checkin.yml` 为准 |
| 本机与云端会冲突吗 | 不会重复加分；同一天后执行的一方会识别为已签到。建议两边错开时间，避免同时请求触发 9074 |
| 云端能不使用 GitHub 吗 | 当前云端模块只实现 GitHub Actions。Gitee Go 等平台需要另写流水线并手动维护凭据，软件暂不支持一键部署 |
| 云端凭证失效 | `TRAE_SESSION` 约 14 天有效；重新登录账号后重新部署即可 |

## 开发者

- 技术栈：Avalonia 12 / .NET 10 / CommunityToolkit.Mvvm / Microsoft.Data.Sqlite / Sodium.Core / WebView2（仅登录宿主）
- 目录：`ViewModels/` 页面逻辑、`Services/` 网络与领域服务、`Views/` 界面、`Models/` 数据模型、`TraeTools.LoginHost/` 独立登录宿主
- 云端签到：`.github/workflows/checkin.yml` + `checkin.py`
- 主程序默认启用编译绑定、裁剪与 NativeAOT 预留配置；登录宿主保持普通 JIT 编译
- 用量 / 积分 / 签到接口为逆向网页接口，字段可能随官方调整，代码已做容错解析

## 免责声明

- 本项目为个人开源工具，与 ByteDance / Trae 官方无任何关系
- 使用自动签到、账号切换等功能请遵守 Trae 服务条款，风险自负
- 请勿出售、外借或用于非法用途；账号凭证仅保存在你自己的电脑 / GitHub Secret 中

## 致谢

- [TRAE-Checkin](https://github.com/star620/TRAE-Checkin)：云端签到体系（checkin.py + GitHub Actions）源自该仓库
- [Trea-Switch](https://github.com/star620/Trea-Switch)：账号切换（vault 建档 / 冷切换 / 回滚）能力源自该仓库
- [star620/TraeTools](https://github.com/star620/TraeTools)：本项目的基础仓库

## 许可证

见 [LICENSE](LICENSE)。
