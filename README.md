# ff14-submarine-ledger

《最终幻想14》**山末的潜水艇收益计算器** — Advanced Combat Tracker（ACT）插件。

通过 FFXIV_ACT_Plugin 的 `NetworkReceived` 网络事件识别收艇结果，保存物品明细，并结合本地商店价、Universalis 市场均价和用户手动单价估算收益。

- 当前版本：**v1.6.2**（程序集版本 1.6.2.0）；`release/ACT.SubmarineLedger.Plugin.v1.6.2.zip` 为当前发布包（粉白主色调界面 + 收益看板/收益报表；修复更新下载在 raw.githubusercontent.com 不可达时不会切换可用镜像的问题）
- 运行平台：.NET Framework 4.8，C# 5，AnyCPU / MSIL
- 项目边界：不读取游戏内存、不注入或修改游戏、不主动上传账本；仅在刷新估价时按物品 ID 和大区向 Universalis 公共接口查询价格

## 仓库内容

| 路径 | 说明 |
|---|---|
| `ACT.SubmarineLedger.sln` | 主工程解决方案（仅包含主工程） |
| `ACT.SubmarineLedger/` | 插件源码（采集解析、控制器、存储、服务、界面；`UI/LedgerSkin.cs` 为「粉白小潜号」皮肤层） |
| `ACT.SubmarineLedger/Resources/ZCOOLKuaiLe-Regular.ttf`、`ZCOOLKuaiLe-OFL.txt` | 内嵌的站酷快乐体字库（仅用于标题/按钮/票根数字）与 SIL OFL 1.1 许可文本 |
| `ACT.SubmarineLedger/Resources/item-catalog.json` | 随包物品名称与商店价目录（51,228 条） |
| `tests/` | 离线测试工程（27 项，使用独立临时目录，不读真实账本） |
| `docs/山末的潜水艇收益计算器_插件交接说明.html` | 插件交接与维护说明 |
| `docs/ACT.SubmarineLedger.UI.v1.6.1-preview.png` | v1.6.1 双估值收益看板本地 WinForms 渲染预览（1280×720，市场估值/商店回收分列） |
| `docs/ACT.SubmarineLedger.UI.v1.6.0-preview.png` | v1.6.0 收益看板初始预览（历史保留，仅市场估值） |
| `docs/ACT.SubmarineLedger.UI.v1.5.1-preview.png` | v1.5.1「粉白小潜号」175% DPI 本地 WinForms 渲染预览（历史保留） |
| `docs/ACT.SubmarineLedger.UI.v1.5.0-preview.png` | v1.5.0「深海小潜号」预览图（历史保留，深色主色调版本） |
| `docs/ACT.SubmarineLedger.UI.v1.3.1-preview.png` | v1.3.1 旧界面预览图（历史保留） |
| `release/ACT.SubmarineLedger.Plugin.v1.6.2.zip` | 当前发布包，仅含 `ACT.SubmarineLedger.dll` 与 `item-catalog.json` |
| `release/ACT.SubmarineLedger.Plugin.v1.6.1.zip` | v1.6.1 历史发布包（双估值看板） |
| `release/ACT.SubmarineLedger.Plugin.v1.6.0.zip` | v1.6.0 历史发布包（收益看板与报表首版） |
| `release/ACT.SubmarineLedger.Plugin.v1.5.1.zip` | v1.5.1 历史发布包（粉白主色调界面） |
| `release/ACT.SubmarineLedger.Plugin.v1.5.0.zip` | v1.5.0 历史发布包（深海深色界面） |
| `release/ACT.SubmarineLedger.Plugin.v1.4.1.zip` | v1.4.1 历史发布包（界面改版前最后一版） |
| `release/ACT.SubmarineLedger.Plugin.v1.4.0.zip` | v1.4.0 历史发布包（新增检查更新功能的首个版本） |
| `release/ACT.SubmarineLedger.Plugin.v1.3.1.zip` | v1.3.1 历史发布包（保留不覆盖） |
| `update/latest.json` | 插件内更新清单：最新版本号、安装包仓库相对路径、SHA-256、更新说明 |

## 界面皮肤：「粉白小潜号」（v1.5.1）

WinForms 界面整体为 FF14 萌系手账风格，全部在 `UI/LedgerSkin.cs` 中以 GDI+ 自绘完成，不依赖第三方控件库。v1.5.0 首发为深海深色主题；v1.5.1 按用户要求改为**粉白主色调**：

- **色板**：粉白底 `#FFF5F8` / 卡片白 `#FFFFFF` / 淡粉交替行 `#FFF7FA` / 头部粉 `#FFE4EC` / 收成单粉 `#FFE9F0` / 粉色描边 `#F1BBCB` / 深梅文字 `#46202F` / 雾莓次要文字 `#85586A` / 草莓粉 `#E8577F` / 深莓强调 `#C22E5E` / 薄荷青 `#0D7F6D` / 玫瑰金 `#C9862A` / 贴纸描边 `#431B2B`。
- **字体**：标题、按钮、大号估值与票根数字使用内嵌的 **ZCOOL KuaiLe（站酷快乐体）**（`PrivateFontCollection` 从程序集资源加载，SIL OFL 1.1）；正文与表格使用系统「Microsoft YaHei UI」。
- **吉祥物与卡片**：`LedgerMark` 自绘粉白艇身的小潜号（粉色艇首、莓红尾鳍、玫瑰金螺旋桨、薄荷舷窗、珊瑚腮红与粉色气泡，带柔粉光晕），空状态绘制睡着的小潜号与 `z z Z`；面板为白色圆角卡片配粉色描边，顶部主卡为淡粉底莓红描边，汇总条为带票根缺口与粉色虚线齿孔的「收成单」。
- **控件**：果冻胶囊按钮（草莓粉主按钮 / 白粉幽灵按钮，带底边与按压缩放）、粉色胶囊开关卡片、白底粉边输入框；下拉框与数字步进框右侧用自绘遮罩替换系统按钮（粉色箭头）；`LedgerDatePicker` 取代原生 `DateTimePicker`（白底粉边、粉色日历图标，弹出月历为粉色标题栏，支持键盘左右键改日期、Esc 收起）；检查更新为白粉胶囊配莓红文字。
- **表格**：表头浅粉底分组着色（商店回收为暖棕橙 `#9A4E12`、市场估值为深薄荷 `#146F61`），行间粉色虚线分隔，选中行为浅粉 `#FFD3E0` 并带草莓粉左侧条；HQ 为草莓粉星标贴纸、NQ 为白底描边胶囊；价格来源按「U价·大区 / 手动价」绘制为薄荷 / 莓红胶囊标签；浅色主题下表格滚动条使用系统默认浅色样式。
- **弹窗**：`ManualPriceDialog` 为淡粉底无边框圆角莓红描边弹窗，内含白底物品框与玫瑰金币章；`ManualPriceDialog(DisplayLootRow, hostDpi)` 签名与 `UnitPrice` 不变。
- **高 DPI 修正**：收成单小标题行高按字体实际高度计算（此前在 175% 缩放下顶部会被裁切）。
- **兼容性**：保留原有控件名称、布局尺寸与 175% DPI 手动缩放逻辑；`tests/Program.cs` 中 `DateTimePicker` 引用为 `LedgerDatePicker`，27 项测试全部通过。

## 收益看板与收益报表（v1.6.0 新增，v1.6.1 估值分列市场估价 / 商店回收）

### 时间维度筛选

范围下拉新增 **本周** 与 **本月**，完整选项为：全部时间 / 今天 / 本周 / 本月 / 近 7 天 / 近 30 天 / 指定日期。边界按本地自然日计算：本周从周一 00:00 到下周一 00:00，本月从当月 1 日到下月 1 日；筛选对明细表格、汇总收成单、收益看板与导出内容同时生效。

### 收益看板（工具栏切到「看板」）

- 工具栏左侧原有「收艇明细」标题改为 **明细 / 看板** 胶囊切换；两个视图共用同一套范围、关键词与汇总条，切换不丢筛选。
- **物品收益排行**：按市场估值降序显示前 5 项（NQ/HQ 分开统计，同物品跨收艇合并数量、市场估值与商店回收），每行带排名圆章、数量与两列数值——粉色「市场估值」与琥珀色「商店回收」，底部两条细占比条分别按各自最高项缩放；有未估价条目时底部提示“另有 N 条待估价，未计入排行”。v1.6.1 起两列估值分开显示，只有商店回收价、没有市场价的条目也会进入排行（排在已估价条目之后）。
- **累计收益趋势**：按自然日分别汇总市场估值与商店回收并累加，空档日自动持平；跨度较大时按等距桶合并（最多 180 点）。粉色面积+折线为市场估价（左轴），琥珀色折线为商店回收（右轴），右上角图例分别显示两者累计值；窄窗口自动上下堆叠，高度不足时可滚动。
- 新文件：`Services/LedgerAnalytics.cs`（`LedgerRangeOptions`、`LedgerAnalytics` 纯函数聚合，排行/趋势均同时产出市场与回收两套数据）、`UI/LedgerDashboard.cs`（自绘双轴看板），`UI/LedgerSkin.cs` 新增 `LedgerViewTabs` 自绘胶囊切换。

### 导出账本

- **明细视图**：「导出当前明细」保持不变，导出当前筛选后的逐条物品明细 CSV。
- **看板视图**：同一按钮变为「导出收益报表」，一键导出多段式 CSV（UTF-8 BOM，Excel 可直接打开）：收成总览 → 物品收益排行 → 每日收益趋势 → 收艇明细；排行同时列出市场估值/市场占比与商店回收/回收占比，趋势同时列出当日/累计的市场估值与商店回收；包含统计范围、导出时间与估值口径说明，字段按 CSV 规则转义，适合存档、Excel 对账或转发给部队成员。
- 控制器新增 `ExportReportCsv(path, rows, rangeLabel)`；`CsvExporter.ExportReport(...)` 可独立调用。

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

预期最后一行：`测试结果：通过 27，失败 0。`

## 插件内检查更新（v1.4.0 新增）

插件状态栏右下角有「检查更新」入口。点击后从本仓库 `main` 分支读取 `update/latest.json`（主源 `raw.githubusercontent.com`，备用源 `cdn.jsdelivr.net`），与当前程序集版本比较：

1. 有新版本时弹窗显示版本号与更新说明，确认后下载清单 `package` 指向的 ZIP；
2. 校验 SHA-256、ZIP 根目录仅允许 `ACT.SubmarineLedger.dll` 与 `item-catalog.json`，并核对包内 DLL 程序集版本与清单版本一致；
3. 替换插件目录中的两个文件。DLL 未被占用时直接替换并提示重启 ACT 生效；
4. 若 DLL 正被 ACT 占用，则启动隐藏的 PowerShell 更新助手：等待 ACT 退出（最长 30 分钟）后替换文件并自动重启 ACT；若用户取消，暂存文件保留在 `%TEMP%\ACT.SubmarineLedger-update` 并提示手动复制路径。

更新只读取本仓库的公开文件，不上传账本或任何本机数据。

**更新源与容错（v1.6.2 增强）**：清单与安装包按顺序尝试 7 个源——`raw.githubusercontent.com`、`gcore.jsdelivr.net`、`testingcf.jsdelivr.net`、`cdn.jsdelivr.net`、`fastly.jsdelivr.net`、`gh-proxy.com`、`ghproxy.net`。下载请求不自动跟随跳转，避免部分 jsDelivr 节点把 ZIP 301 到无法解析的 raw 域名后直接失败；每个源下载后立刻核对清单内的 SHA-256，不一致则删除并换下一个源。全部源失败时，弹窗按源列出失败原因（如“域名解析失败”“HTTP 301”），并提示可前往 GitHub Releases 手动下载。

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
- v1.5.0 已通过 23 项离线测试与本地 175% DPI 渲染核对，并由用户在真实 ACT 宿主中加载确认界面正常。
- v1.5.1（粉白主色调改版 + 收成单小标题高 DPI 裁切修复）已通过 23 项离线测试与本地 WinForms 渲染核对（1280 逻辑宽度、768 逻辑宽度窄工具栏、空状态、指定日期、高级设置与手动单价弹窗）；**粉白界面尚未在真实 ACT 宿主中确认**，实机若有颜色对比或文字遮挡问题请反馈截图。
- v1.6.0（收益看板：今天/本周/本月筛选、物品收益排行、累计收益趋势图；多段式收益报表导出；紧凑工具栏按钮宽度微调）已通过 27 项离线测试与本地 WinForms 渲染核对；v1.6.0 仅展示市场估值，已被 v1.6.1 取代。
- v1.6.1（看板估值分列：物品收益排行按「市场估值 / 商店回收」双列显示并各带占比条，累计收益趋势改为市场粉色面积线 + 回收琥珀色折线的双轴图，报表 CSV 同步增加回收列）已通过 27 项离线测试（扩充了排行/趋势/报表/界面联动测试中的商店回收断言、仅有回收价条目与独立溢出保护）与本地 WinForms 渲染核对（1280×720、680 宽堆叠、175% DPI）；**v1.6.1 尚未在真实 ACT 宿主中确认**。
- v1.6.2（修复更新下载）：实测在 `raw.githubusercontent.com` 域名解析失败、且 `cdn.jsdelivr.net` 对 ZIP 返回 301 的网络环境中，更新服务能自动切换到 `gcore.jsdelivr.net` 完成清单获取、ZIP 下载、SHA-256 校验与解包暂存；27 项离线测试通过。**注意**：v1.6.1 及更早版本的内置更新器仍是旧镜像逻辑，无法自行下载 v1.6.2，需要手动安装一次 v1.6.2，之后的新版本即可自动更新。用户已手动安装 v1.6.2 并在真实 ACT 中确认插件内更新恢复正常（2026-12-19）。
- v1.6.0 的看板入口位于工具栏左侧「明细 / 看板」胶囊切换；旧版本升级后默认仍为明细视图，筛选范围恢复默认「全部时间」。
- v1.4.0 → v1.4.1 的插件内「检查更新」自动更新链路已于 2026-12-18 在真实 ACT 中实测通过（检查清单、下载、SHA/版本校验、替换并重启生效）。
- 默认 Opcode（探索结果 `02C3`、状态列表 `0150`）、包长度与字段偏移与游戏/解析插件版本耦合，游戏更新后需先诊断核对再修改。
- 收艇结果包本身不含潜艇身份；仅在状态列表 30 分钟窗口内、返航时间 15 分钟窗口内且唯一候选时才自动关联艇名，否则保留“未确认”。

## 许可与第三方

源码为本插件作者所有。ACT、FFXIV_ACT_Plugin 等第三方程序集不在本仓库中，其权利归各自作者所有。

界面内嵌的 ZCOOL KuaiLe（站酷快乐体）字体由 The ZCOOL KuaiLe Project Authors 提供，依据 SIL Open Font License 1.1 授权，许可全文见 `ACT.SubmarineLedger/Resources/ZCOOLKuaiLe-OFL.txt`（同时内嵌于 DLL 资源中）；该字体仅用于界面显示文字。
