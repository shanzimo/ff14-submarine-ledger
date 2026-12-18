# ff14-submarine-ledger

《最终幻想14》**山末的潜水艇收益计算器** — Advanced Combat Tracker（ACT）插件。

通过 FFXIV_ACT_Plugin 的 `NetworkReceived` 网络事件识别收艇结果，保存物品明细，并结合本地商店价、Universalis 市场均价和用户手动单价估算收益。

- 当前版本：**v1.3.1**（程序集版本 1.3.1.0）
- 运行平台：.NET Framework 4.8，C# 5，AnyCPU / MSIL
- 项目边界：不读取游戏内存、不注入或修改游戏、不主动上传账本；仅在刷新估价时按物品 ID 和大区向 Universalis 公共接口查询价格

## 仓库内容

| 路径 | 说明 |
|---|---|
| `ACT.SubmarineLedger.sln` | 主工程解决方案（仅包含主工程） |
| `ACT.SubmarineLedger/` | 插件源码（采集解析、控制器、存储、服务、界面） |
| `ACT.SubmarineLedger/Resources/item-catalog.json` | 随包物品名称与商店价目录（51,228 条） |
| `tests/` | 离线测试工程（21 项，使用独立临时目录，不读真实账本） |
| `docs/山末的潜水艇收益计算器_插件交接说明.html` | 插件交接与维护说明 |
| `docs/ACT.SubmarineLedger.UI.v1.3.1-preview.png` | 175% DPI 界面预览图（仅供看排版，不等于真实 ACT 验收） |
| `release/ACT.SubmarineLedger.Plugin.v1.3.1.zip` | 可安装的运行时包，仅含 `ACT.SubmarineLedger.dll` 与 `item-catalog.json` |

## 构建与测试

主工程引用 ACT 与 FFXIV_ACT_Plugin（均不随仓库分发，需自备，且不进入运行时包）：

- Advanced Combat Tracker 3.8.4.287
- FFXIV_ACT_Plugin 3.0.0.3
- FFXIV_ACT_Plugin.Common 3.0.0.0

将它们放到 `lib/`（主工程 `HintPath` 为 `..\lib\*.dll`）。.NET Framework 4.8 引用程序集可从官方 `Microsoft.NETFramework.ReferenceAssemblies.net48` 包获取。构建测试工程（会连带构建主工程）：

```powershell
$msbuild = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe'
$refs = '<net48 引用程序集目录>'
& $msbuild 'tests\ACT.SubmarineLedger.Tests.csproj' /t:Rebuild /p:Configuration=Release /p:Platform=AnyCPU /p:FrameworkPathOverride="$refs"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& 'tests\bin\Release\ACT.SubmarineLedger.Tests.exe'
```

预期最后一行：`测试结果：通过 21，失败 0。`

## 本地数据位置

默认数据目录为 `%LOCALAPPDATA%\ACT.SubmarineLedger`，包含账本 `voyages.json`、价格 `prices.json`、设置 `settings.json`、可选 `item-names.json`、诊断 `diagnostics.jsonl` 与 `initialization-error.log`。这些属于用户本机数据，**不应提交到仓库**（已由 `.gitignore` 排除常见数据/构建产物）。

## 已知限制

- v1.3.1 已完成构建、175% 预览、离线测试，但尚未在真实 ACT 宿主中完成端到端加载与实机收艇验收。
- 默认 Opcode（探索结果 `02C3`、状态列表 `0150`）、包长度与字段偏移与游戏/解析插件版本耦合，游戏更新后需先诊断核对再修改。
- 收艇结果包本身不含潜艇身份；仅在状态列表 30 分钟窗口内、返航时间 15 分钟窗口内且唯一候选时才自动关联艇名，否则保留“未确认”。

## 许可与第三方

源码为本插件作者所有。ACT、FFXIV_ACT_Plugin 等第三方程序集不在本仓库中，其权利归各自作者所有。
