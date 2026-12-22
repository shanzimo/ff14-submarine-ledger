# ff14-submarine-ledger

《最终幻想14》山末的潜水艇收益计算器 — Advanced Combat Tracker（ACT）插件。

通过 FFXIV_ACT_Plugin 的 `NetworkReceived` 事件识别收艇结果，记录物品明细，并按本地商店回收价统计收益；同时保留 Universalis 市场均价与手动单价供明细表参考。

- 当前版本：**v1.8.0**（DLL 版本 1.8.0.0）
- 运行环境：.NET Framework 4.8，AnyCPU，Windows
- 界面：粉白邮局风「绒球邮局手记」（莫古力邮差、邮票邮戳与灯塔元素），内嵌站酷快乐体（SIL OFL 1.1）
- 项目边界：不读取游戏内存、不注入或修改游戏、不上传账本；仅在刷新市场估价时按物品 ID 与大区查询 Universalis 公共接口

## 功能

- **自动采集**：识别收艇探索结果包，写入本地账本；10 分钟内重复包自动跳过；自动识别艇名（返航待报告状态 / 返航时间唯一匹配，含收艇后状态刷新补全）
- **本地物品目录**：随包附带物品名称与商店回收价（`item-catalog.json`）
- **收艇明细**：按时间范围（全部/今天/本周/本月/近 7 天/近 30 天/指定日期）、关键词筛选；可设置手动市场单价
- **收益看板**：只统计商店回收价——物品回收排行 Top 5（仅统计有商店回收价的物品，只有商店回收价的物品同样显示）与累计商店回收趋势
- **导出**：明细视图导出逐条明细 CSV；看板视图导出含总览、排行、趋势与明细的收益报表 CSV
- **插件内更新**：状态栏右下角显示当前版本号与「检查更新」，从本仓库读取 `update/latest.json` 下载并校验更新包

## 安装

1. 从 [Releases](https://github.com/shanzimo/ff14-submarine-ledger/releases) 下载最新 `ACT.SubmarineLedger.Plugin.vX.Y.Z.zip`
2. 关闭 ACT，将压缩包内的 `ACT.SubmarineLedger.dll` 与 `item-catalog.json` 复制到 ACT 插件目录（覆盖旧文件）
3. 重启 ACT

本地数据目录为 `%LOCALAPPDATA%\ACT.SubmarineLedger`（账本、价格与设置均在此目录，不随插件升级丢失，也不会提交到仓库）。

## 开发与发布

主工程引用 ACT 与 FFXIV_ACT_Plugin 程序集（不随仓库分发），需放到 `lib/`；.NET Framework 4.8 引用程序集可从 `Microsoft.NETFramework.ReferenceAssemblies.net48` 获取。

```powershell
dotnet build tests/ACT.SubmarineLedger.Tests.csproj -c Release -p:Platform=AnyCPU `
  -p:FrameworkPathOverride="<net48 引用程序集目录>" -p:DebugType=None -p:DebugSymbols=false
.\tests\bin\Release\ACT.SubmarineLedger.Tests.exe
```

预期结果：`测试结果：通过 29，失败 0。`

发布新版本：更新 `Properties/AssemblyInfo.cs` 版本号并构建测试 → 生成仅含 `ACT.SubmarineLedger.dll` 与 `item-catalog.json` 的 `release/ACT.SubmarineLedger.Plugin.vX.Y.Z.zip` → 更新 `update/latest.json`（`version`、`package`、`sha256`、`notes`、`publishedAt`）→ 同一提交推送 `main` 后推送 `vX.Y.Z` 标签，GitHub Actions 会自动校验并创建 Release。

更新源按顺序尝试 `raw.githubusercontent.com` 及多个 jsDelivr / GitHub 代理镜像，不自动跟随跳转，逐源校验 SHA-256；仅读取仓库公开文件。

## 许可与第三方

源码归插件作者所有。ACT、FFXIV_ACT_Plugin 等第三方程序集不在本仓库中，权利归各自作者所有。

界面内嵌的 ZCOOL KuaiLe（站酷快乐体）由 The ZCOOL KuaiLe Project Authors 提供，依据 SIL Open Font License 1.1 授权，许可全文见 `ACT.SubmarineLedger/Resources/ZCOOLKuaiLe-OFL.txt`。
