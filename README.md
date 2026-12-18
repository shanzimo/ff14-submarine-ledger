# ff14-submarine-ledger

《最终幻想14》**山末的潜水艇收益计算器** — Advanced Combat Tracker（ACT）插件。

通过 FFXIV_ACT_Plugin 的 `NetworkReceived` 网络事件识别收艇结果，保存物品明细，并结合本地商店价、Universalis 市场均价和用户手动单价估算收益。

- 当前版本：**v1.5.0**（程序集版本 1.5.0.0）；`release/ACT.SubmarineLedger.Plugin.v1.5.0.zip` 为当前发布包（内嵌站酷快乐体 OFL 字库，无调试信息，不含本机路径）
- 运行平台：.NET Framework 4.8，C# 5，AnyCPU / MSIL
- 项目边界：不读取游戏内存、不注入或修改游戏、不主动上传账本；仅在刷新估价时按物品 ID 和大区向 Universalis 公共接口查询价格

## 仓库内容

| 路径 | 说明 |
|---|---|
| `ACT.SubmarineLedger.sln` | 主工程解决方案（仅包含主工程） |
| `ACT.SubmarineLedger/` | 插件源码（采集解析、控制器、存储、服务、界面；`UI/LedgerSkin.cs` 为「深海小潜号」皮肤层） |
| `ACT.SubmarineLedger/Resources/ZCOOLKuaiLe-Regular.ttf`、`ZCOOLKuaiLe-OFL.txt` | 内嵌的站酷快乐体字库（仅用于标题/按钮/票根数字）与 SIL OFL 1.1 许可文本 |
| `ACT.SubmarineLedger/Resources/item-catalog.json` | 随包物品名称与商店价目录（51,228 条） |
| `tests/` | 离线测试工程（23 项，使用独立临时目录，不读真实账本） |
| `docs/山末的潜水艇收益计算器_插件交接说明.html` | 插件交接与维护说明 |
| `docs/ACT.SubmarineLedger.UI.v1.5.0-preview.png` | v1.5.0「深海小潜号」175% DPI 本地 WinForms 渲染预览（仅供看排版，不等于真实 ACT 验收） |
| `docs/ACT.SubmarineLedger.UI.v1.3.1-preview.png` | v1.3.1 旧界面预览图（历史保留） |
| `release/ACT.SubmarineLedger.Plugin.v1.5.0.zip` | 当前发布包，仅含 `ACT.SubmarineLedger.dll` 与 `item-catalog.json` |
| `release/ACT.SubmarineLedger.Plugin.v1.4.1.zip` | v1.4.1 历史发布包（界面改版前最后一版） |
| `release/ACT.SubmarineLedger.Plugin.v1.4.0.zip` | v1.4.0 历史发布包（新增检查更新功能的首个版本） |
| `release/ACT.SubmarineLedger.Plugin.v1.3.1.zip` | v1.3.1 历史发布包（保留不覆盖） |
| `update/latest.json` | 插件内更新清单：最新版本号、安装包仓库相对路径、SHA-256、更新说明 |

## 界面皮肤：「深海小潜号」（v1.5.0）

WinForms 界面整体重绘为 FF14 夜海 × 可爱贴纸手账风格，全部在 `UI/LedgerSkin.cs` 中以 GDI+ 自绘完成，不依赖第三方控件库：

- **色板**：深海墨 `#06182A` / 夜色 `#0A2236` / 海蓝面板 `#113A57` / 潮蓝描边 `#1F5878` / 泡沫白 `#F2FBF6` / 雾蓝 `#A9C9D6` / 珊瑚粉 `#FF8393` / 金币黄 `#FFD36E` / 薄荷夜光 `#7CF2DA`。
- **字体**：标题、按钮、大号估值与票根数字使用内嵌的 **ZCOOL KuaiLe（站酷快乐体）**（`PrivateFontCollection` 从程序集资源加载，SIL OFL 1.1）；正文与表格使用系统「Microsoft YaHei UI」。
- **吉祥物与卡片**：`LedgerMark` 自绘小潜号（奶油艇身、珊瑚尾鳍、绒球天线与气泡），空状态绘制睡着的小潜号与 `z z Z`；面板为圆角卡片，顶部主卡带金色描边，汇总条为带票根缺口与虚线齿孔的「收成单」。
- **控件**：果冻胶囊按钮（珊瑚主按钮 / 深蓝幽灵按钮，带底边与按压缩放）、胶囊开关卡片、圆角输入框；下拉框与数字步进框右侧用自绘遮罩替换系统白色按钮；`LedgerDatePicker` 取代原生 `DateTimePicker`（点击弹出日历，支持键盘左右键改日期、Esc 收起）。
- **表格**：表头深色分组着色（商店回收为暖金、市场估值为薄荷），行间虚线分隔，选中行珊瑚色左侧条；HQ 为珊瑚色星标贴纸、NQ 为描边胶囊；价格来源按「U价·大区 / 手动价」绘制为胶囊标签；滚动条通过 `SetWindowTheme("DarkMode_Explorer")` 适配暗色（旧系统不支持时自动忽略）。
- **弹窗**：`ManualPriceDialog` 改为无边框圆角金色描边弹窗；`ManualPriceDialog(DisplayLootRow, hostDpi)` 签名与 `UnitPrice` 不变。
- **兼容性**：保留原有控件名称、布局尺寸与 175% DPI 手动缩放逻辑；`tests/Program.cs` 中 `DateTimePicker` 引用同步改为 `LedgerDatePicker`，其余 23 项测试全部保留并通过。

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

预期最后一行：`测试结果：通过 23，失败 0。`

## 插件内检查更新（v1.4.0 新增）

插件状态栏右下角有「检查更新」入口。点击后从本仓库 `main` 分支读取 `update/latest.json`（主源 `raw.githubusercontent.com`，备用源 `cdn.jsdelivr.net`），与当前程序集版本比较：

1. 有新版本时弹窗显示版本号与更新说明，确认后下载清单 `package` 指向的 ZIP；
2. 校验 SHA-256、ZIP 根目录仅允许 `ACT.SubmarineLedger.dll` 与 `item-catalog.json`，并核对包内 DLL 程序集版本与清单版本一致；
3. 替换插件目录中的两个文件。DLL 未被占用时直接替换并提示重启 ACT 生效；
4. 若 DLL 正被 ACT 占用，则启动隐藏的 PowerShell 更新助手：等待 ACT 退出（最长 30 分钟）后替换文件并自动重启 ACT；若用户取消，暂存文件保留在 `%TEMP%\ACT.SubmarineLedger-update` 并提示手动复制路径。

更新只读取本仓库的公开文件，不上传账本或任何本机数据。

## 发布新版本（更新功能生效必须）

1. 修改 `ACT.SubmarineLedger/Properties/AssemblyInfo.cs` 的 `AssemblyVersion` / `AssemblyFileVersion`（如 `1.4.0.0`），按要求构建并跑完全部测试；
2. 生成运行时包 `release/ACT.SubmarineLedger.Plugin.vX.Y.Z.zip`，ZIP 根目录只放 `ACT.SubmarineLedger.dll` 与 `item-catalog.json`；
3. 计算包 SHA-256（`certutil -hashfile release\ACT.SubmarineLedger.Plugin.vX.Y.Z.zip SHA256`）；
4. 更新 `update/latest.json` 的 `version`、`package`、`sha256`、`notes`、`publishedAt`。`version` 与 DLL 程序集版本必须一致（四段比较，`1.4.0` 等价于 `1.4.0.0`）；
5. 将 ZIP 与清单放在同一个提交里推送到 `main`，不要只改清单不提交 ZIP；
6. 打标签并推送，GitHub Actions 会校验清单与包并自动创建 Release，只上传运行时 ZIP 作为附件：

```powershell
git tag vX.Y.Z
git push origin vX.Y.Z
```

## 本地数据位置

默认数据目录为 `%LOCALAPPDATA%\ACT.SubmarineLedger`，包含账本 `voyages.json`、价格 `prices.json`、设置 `settings.json`、可选 `item-names.json`、诊断 `diagnostics.jsonl` 与 `initialization-error.log`。这些属于用户本机数据，**不应提交到仓库**（已由 `.gitignore` 排除常见数据/构建产物）。

## 已知限制

- v1.3.1 已完成构建、175% 预览、离线测试，但尚未在真实 ACT 宿主中完成端到端加载与实机收艇验收。
- v1.4.0 / v1.4.1 已通过 23 项离线测试（含更新清单校验、安装包替换、延迟安装脚本与界面入口）。
- v1.5.0 已通过 23 项离线测试，并在本地 WinForms 宿主中按 175% DPI 实测渲染（1280 逻辑宽度、768 逻辑宽度窄工具栏、空状态、指定日期、高级设置与手动单价弹窗）；**新版界面尚未在真实 ACT 宿主中加载验收**，实机若有字距、缩放或遮挡问题请反馈截图。
- v1.4.0 → v1.4.1 的插件内「检查更新」自动更新链路已于 2026-12-18 在真实 ACT 中实测通过（检查清单、下载、SHA/版本校验、替换并重启生效）。
- 默认 Opcode（探索结果 `02C3`、状态列表 `0150`）、包长度与字段偏移与游戏/解析插件版本耦合，游戏更新后需先诊断核对再修改。
- 收艇结果包本身不含潜艇身份；仅在状态列表 30 分钟窗口内、返航时间 15 分钟窗口内且唯一候选时才自动关联艇名，否则保留“未确认”。

## 许可与第三方

源码为本插件作者所有。ACT、FFXIV_ACT_Plugin 等第三方程序集不在本仓库中，其权利归各自作者所有。

界面内嵌的 ZCOOL KuaiLe（站酷快乐体）字体由 The ZCOOL KuaiLe Project Authors 提供，依据 SIL Open Font License 1.1 授权，许可全文见 `ACT.SubmarineLedger/Resources/ZCOOLKuaiLe-OFL.txt`（同时内嵌于 DLL 资源中）；该字体仅用于界面显示文字。
