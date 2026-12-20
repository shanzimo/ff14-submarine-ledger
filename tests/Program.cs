using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;
using ACT.SubmarineLedger.Capture;
using ACT.SubmarineLedger.Models;
using ACT.SubmarineLedger.Services;
using ACT.SubmarineLedger.Storage;
using ACT.SubmarineLedger.UI;

namespace ACT.SubmarineLedger.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static int _failed;
        private static string _scratchRoot;

        [STAThread]
        private static int Main()
        {
            _scratchRoot = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TestScratch");
            if (Directory.Exists(_scratchRoot))
                Directory.Delete(_scratchRoot, true);
            Directory.CreateDirectory(_scratchRoot);

            Run("Opcode 解析", TestOpcodeParsing);
            Run("合法收艇包与五个航点", TestValidExplorationPacket);
            Run("畸形收艇包拒绝写入", TestMalformedExplorationPackets);
            Run("状态列表与唯一艇名匹配", TestUniqueIdentityAssociation);
            Run("返航待报告状态识别艇名", TestReturnedStatusIdentity);
            Run("收艇后状态刷新补全艇名并落盘", TestPendingReturnedIdentityResolution);
            Run("多艇相近返航及过期状态不关联", TestAmbiguousAndStaleIdentity);
            Run("十分钟去重与账本持久化", TestLedgerDeduplicationAndPersistence);
            Run("NQ/HQ 物价与手动价格优先", TestPriceBook);
            Run("控制器收艇、估价、筛选和汇总", TestControllerIntegration);
            Run("商店静态价格与市场价格独立汇总", TestShopPriceIntegration);
            Run("汇总金额溢出保护", TestSummaryOverflow);
            Run("CSV 中文、逗号、引号和换行转义", TestCsvEscaping);
            Run("物品目录与 ID 回退", TestItemCatalog);
            Run("诊断样本默认关闭且仅本地保存", TestDiagnosticsOptIn);
            Run("ACT 内存加载时的插件路径回退", TestPluginPathResolution);
            Run("WinForms 界面初始化", TestLedgerPageConstruction);
            Run("WinForms 响应式布局与表格列宽", TestLedgerPageResponsiveLayout);
            Run("ACT 宿主 175% DPI 缩放布局", TestHostDpiScaling);
            Run("高级设置展开、收起与保存", TestAdvancedSettingsVisibility);
            Run("指定日期自然日边界与界面联动", TestSpecificDateFilter);
            Run("WinForms 有数据时单元格文字完整显示", TestLedgerPagePopulatedTextLayout);
            Run("ACT 175% 窄窗口重排与文字余量", TestCompactHostDpiLayout);
            Run("插件更新清单校验与安装包替换", TestUpdateManifestAndPackage);
            Run("界面检查更新入口与延迟安装脚本", TestUpdateUiAndDeferredScript);
            Run("收益看板统计：排行、累计趋势与时间边界", TestRevenueAnalytics);
            Run("今天/本周/本月筛选与自然日边界", TestRangeResolutionAndFilter);
            Run("收益报表 CSV：总览、排行、趋势与明细", TestReportCsv);
            Run("收益看板视图切换与筛选数据联动", TestDashboardViewAndRangeUi);

            Console.WriteLine();
            Console.WriteLine("测试结果：通过 " + _passed + "，失败 " + _failed + "。");
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine("[通过] " + name);
            }
            catch (Exception exception)
            {
                _failed++;
                Console.WriteLine("[失败] " + name);
                Console.WriteLine(exception);
            }
        }

        private static void TestOpcodeParsing()
        {
            ushort opcode;
            AssertTrue(SubmarinePacketParser.TryParseOpcode("0x02C3", out opcode), "带 0x 的 Opcode 应可解析");
            AssertEqual((ushort)0x02C3, opcode, "Opcode 大小写解析错误");
            AssertTrue(SubmarinePacketParser.TryParseOpcode("0150", out opcode), "四位十六进制应可解析");
            AssertEqual((ushort)0x0150, opcode, "状态 Opcode 解析错误");
            AssertTrue(!SubmarinePacketParser.TryParseOpcode("XYZ", out opcode), "非法 Opcode 不应通过");
            AssertTrue(!SubmarinePacketParser.TryParseOpcode("10000", out opcode), "超出 UInt16 的 Opcode 不应通过");
        }

        private static void TestValidExplorationPacket()
        {
            byte[] message = CreateResult(5);
            VoyageRecord voyage;
            string error;
            AssertTrue(SubmarinePacketParser.TryParseExplorationResult(message, 0x02C3, out voyage, out error), error);
            AssertEqual(5, voyage.Sectors.Count, "航点数量错误");
            AssertEqual(10, voyage.Sectors.Sum(delegate(SectorRecord sector) { return sector.Items.Count; }), "物品记录数量错误");
            AssertEqual((ushort)250, voyage.Rating, "总评级解析错误");
            AssertEqual((ushort)120, voyage.Speed, "速度解析错误");
            AssertEqual((byte)1, voyage.Sectors[0].SectorId, "航点 ID 解析错误");
            AssertEqual((uint)1000, voyage.Sectors[0].Items[0].ItemId, "主物品 ID 解析错误");
            AssertEqual((ushort)2, voyage.Sectors[0].Items[0].Quantity, "主物品数量解析错误");
            AssertTrue(!voyage.Sectors[0].Items[0].IsHq, "主物品 NQ 标记错误");
            AssertTrue(voyage.Sectors[0].Items[1].IsHq, "副物品 HQ 标记错误");
            AssertEqual(64, voyage.PacketHash.Length, "收艇包应使用 SHA-256 指纹");
        }

        private static void TestMalformedExplorationPackets()
        {
            VoyageRecord voyage;
            string error;
            AssertTrue(!SubmarinePacketParser.TryParseExplorationResult(new byte[20], 0x02C3, out voyage, out error), "短包不应通过");

            byte[] wrongOpcode = CreateResult(1);
            SetUInt16(wrongOpcode, 0x12, 0x0999);
            AssertTrue(!SubmarinePacketParser.TryParseExplorationResult(wrongOpcode, 0x02C3, out voyage, out error), "错误 Opcode 不应通过");

            byte[] badItem = CreateResult(1);
            SetUInt32(badItem, SectorOffset(0) + 0x10, 1000001);
            AssertTrue(!SubmarinePacketParser.TryParseExplorationResult(badItem, 0x02C3, out voyage, out error), "异常物品 ID 不应通过");

            byte[] badQuantity = CreateResult(1);
            SetUInt16(badQuantity, SectorOffset(0) + 0x18, 0);
            AssertTrue(!SubmarinePacketParser.TryParseExplorationResult(badQuantity, 0x02C3, out voyage, out error), "有物品但数量为零不应通过");

            byte[] badHq = CreateResult(1);
            badHq[SectorOffset(0) + 0x1C] = 2;
            AssertTrue(!SubmarinePacketParser.TryParseExplorationResult(badHq, 0x02C3, out voyage, out error), "非法 HQ 标记不应通过");

            byte[] occupiedEmptySector = CreateResult(1);
            occupiedEmptySector[SectorOffset(0)] = 0;
            AssertTrue(!SubmarinePacketParser.TryParseExplorationResult(occupiedEmptySector, 0x02C3, out voyage, out error), "空航点带物品不应通过");

            byte[] noSectors = CreateResult(0);
            AssertTrue(!SubmarinePacketParser.TryParseExplorationResult(noSectors, 0x02C3, out voyage, out error), "零航点结果不应写入");
        }

        private static void TestUniqueIdentityAssociation()
        {
            DateTime now = DateTime.Now;
            SubmarineCaptureEngine engine = new SubmarineCaptureEngine();
            CaptureOutcome status = engine.ProcessMessage(CreateStatus(new[] { now, now.AddHours(2) }), new PluginSettings(), now);
            AssertEqual(CaptureOutcomeKind.StatusUpdated, status.Kind, "状态列表未更新");

            CaptureOutcome result = engine.ProcessMessage(CreateResult(1), new PluginSettings(), now.AddSeconds(20));
            AssertEqual(CaptureOutcomeKind.VoyageCaptured, result.Kind, "收艇结果未识别");
            AssertEqual("测试潜艇1", result.Voyage.SubmarineName, "唯一艇名匹配错误");
            AssertEqual(1, result.Voyage.SubmarineSlot, "潜艇槽位匹配错误");
            AssertEqual((uint)100000, result.Voyage.RegisterTime, "注册时间匹配错误");
            AssertEqual("返航时间唯一匹配", result.Voyage.IdentitySource, "身份来源说明错误");
        }

        private static void TestReturnedStatusIdentity()
        {
            DateTime now = DateTime.Now;
            byte[] status = CreateStatus(new[]
            {
                now.AddHours(2), now, now.AddHours(5), now.AddHours(3)
            });
            MarkReturned(status, 1, "红宝石神兵");

            List<SubmarineInfo> parsed;
            string error;
            AssertTrue(SubmarinePacketParser.TryParseStatusList(status, 0x0150, out parsed, out error),
                "真实结构状态列表解析失败：" + error);
            AssertEqual(4, parsed.Count, "状态列表应解析出 4 艘潜艇");
            AssertEqual((ushort)1, parsed[1].Status, "待报告潜艇 status 应为 1");
            AssertEqual((uint)0, parsed[1].ReturnTime, "待报告潜艇返航时间应清零");
            AssertEqual("红宝石神兵", parsed[1].Name, "中文艇名解码错误");

            SubmarineCaptureEngine engine = new SubmarineCaptureEngine();
            engine.ProcessMessage(status, new PluginSettings(), now);
            CaptureOutcome result = engine.ProcessMessage(CreateResult(1), new PluginSettings(), now.AddSeconds(5));
            AssertEqual(CaptureOutcomeKind.VoyageCaptured, result.Kind, "收艇结果未识别");
            AssertEqual("红宝石神兵", result.Voyage.SubmarineName, "待报告状态应匹配到唯一艇名");
            AssertEqual(2, result.Voyage.SubmarineSlot, "待报告状态艇位错误");
            AssertEqual("返航待报告状态唯一匹配", result.Voyage.IdentitySource, "待报告状态来源说明错误");

            byte[] doubleReady = CreateStatus(new[] { now, now });
            MarkReturned(doubleReady, 0, "甲艇");
            MarkReturned(doubleReady, 1, "乙艇");
            SubmarineCaptureEngine ambiguous = new SubmarineCaptureEngine();
            ambiguous.ProcessMessage(doubleReady, new PluginSettings(), now);
            CaptureOutcome ambiguousResult = ambiguous.ProcessMessage(CreateResult(1), new PluginSettings(), now.AddSeconds(5));
            AssertEqual("未确认", ambiguousResult.Voyage.SubmarineName, "多艘待报告时不应猜测艇名");
            AssertContains(ambiguousResult.Voyage.IdentitySource, "多艘潜艇同时处于待报告状态",
                "多艘待报告应说明歧义原因");
        }

        private static void TestPendingReturnedIdentityResolution()
        {
            string directory = NewScratch("identity-pending");
            LedgerController controller = new LedgerController(directory, string.Empty);
            PluginSettings settings = controller.GetSettings();
            settings.AutoPriceEnabled = false;
            controller.SaveSettings(settings);

            DateTime now = DateTime.Now;
            // 实测流程：返航待报告前，状态列表里多个潜艇均为 status=2 且返航时间已过期；
            // 收艇结果包先到，随后约 1 秒状态列表才把被领取的潜艇刷新为 status=1、returnTime=0。
            byte[] exploring = CreateStatus(new[]
            {
                now.AddHours(-20), now.AddHours(-19), now.AddHours(-18), now.AddHours(-17)
            });
            for (int index = 0; index < 4; index++)
                SetEntryStatus(exploring, index, 2);
            controller.ProcessNetworkMessage(exploring);

            byte[] result = CreateResult(1);
            FillSector(result, 0, 12, 21792, 3, 0, 0, 0, 0);
            controller.ProcessNetworkMessage(result);
            DisplayLootRow before = controller.GetDisplayRows(null, null, string.Empty).Single();
            AssertEqual("未确认", before.SubmarineName, "状态刷新前的艇名不应猜测");

            byte[] ready = CreateStatus(new[]
            {
                now.AddHours(-20), now.AddHours(-19), now.AddHours(-18), now.AddHours(-17)
            });
            for (int index = 0; index < 4; index++)
                SetEntryStatus(ready, index, 2);
            MarkReturned(ready, 1, "红宝石神兵");
            controller.ProcessNetworkMessage(ready);
            DisplayLootRow after = controller.GetDisplayRows(null, null, string.Empty).Single();
            AssertEqual("红宝石神兵", after.SubmarineName, "后续状态刷新未补全艇名");
            AssertEqual(2, after.SubmarineSlot, "后续状态刷新未补全艇位");

            VoyageRecord saved = new LedgerStore(Path.Combine(directory, "voyages.json")).Snapshot().Single();
            AssertEqual("红宝石神兵", saved.SubmarineName, "补全的艇名未落盘");
            AssertEqual(2, saved.SubmarineSlot, "补全的艇位未落盘");
            AssertEqual("返航后状态刷新匹配", saved.IdentitySource, "补全的身份来源未落盘");
        }

        private static void TestAmbiguousAndStaleIdentity()
        {
            DateTime now = DateTime.Now;
            SubmarineCaptureEngine ambiguous = new SubmarineCaptureEngine();
            ambiguous.ProcessMessage(CreateStatus(new[] { now, now.AddMinutes(2) }), new PluginSettings(), now);
            CaptureOutcome ambiguousResult = ambiguous.ProcessMessage(CreateResult(1), new PluginSettings(), now);
            AssertEqual("未确认", ambiguousResult.Voyage.SubmarineName, "多艇相近返航时不应猜测艇名");
            AssertEqual(0, ambiguousResult.Voyage.SubmarineSlot, "多艇相近返航时不应填写槽位");

            SubmarineCaptureEngine stale = new SubmarineCaptureEngine();
            stale.ProcessMessage(CreateStatus(new[] { now }), new PluginSettings(), now.AddMinutes(-31));
            CaptureOutcome staleResult = stale.ProcessMessage(CreateResult(1), new PluginSettings(), now);
            AssertEqual("未确认", staleResult.Voyage.SubmarineName, "过期状态不应关联艇名");
            AssertContains(staleResult.Voyage.IdentitySource, "没有近期", "过期状态应说明原因");
        }

        private static void TestLedgerDeduplicationAndPersistence()
        {
            string directory = NewScratch("ledger");
            string path = Path.Combine(directory, "voyages.json");
            LedgerStore store = new LedgerStore(path);
            DateTime now = DateTime.Now;
            bool duplicate;
            AssertTrue(store.AddVoyage(NewVoyage(now, "same-hash"), out duplicate), "首条收艇记录应写入");
            AssertTrue(!duplicate, "首条记录不应标记重复");
            AssertTrue(!store.AddVoyage(NewVoyage(now.AddMinutes(10), "same-hash"), out duplicate), "十分钟内相同指纹应跳过");
            AssertTrue(duplicate, "重复记录未设置标记");
            AssertTrue(store.AddVoyage(NewVoyage(now.AddMinutes(10).AddSeconds(1), "same-hash"), out duplicate), "超过窗口的相同掉落应保留");
            AssertEqual(2, store.Snapshot().Count, "账本记录数量错误");
            AssertEqual(2, new LedgerStore(path).Snapshot().Count, "重新加载后账本记录丢失");
            AssertEqual(0, Directory.GetFiles(directory, "*.tmp-*").Length, "原子保存后不应残留临时文件");
        }

        private static void TestPriceBook()
        {
            string directory = NewScratch("prices");
            string path = Path.Combine(directory, "prices.json");
            DateTime before = DateTime.Now.AddSeconds(-2);
            PriceBook book = new PriceBook(path);
            book.SetMarket(21792, false, 100, "陆行鸟", DateTime.Now.AddHours(-2));
            PriceSnapshot market = book.Get(21792, false);
            AssertEqual(100L, market.UnitPrice, "NQ 市场价错误");
            AssertTrue(market.FetchedAt >= before, "应单独记录本地查询时间");

            book.SetManual(21792, false, 250);
            book.SetMarket(21792, false, 999, "陆行鸟", DateTime.Now);
            AssertEqual(250L, book.Get(21792, false).UnitPrice, "市场价不应覆盖手动价");
            AssertEqual(250L, new PriceBook(path).Get(21792, false).UnitPrice, "手动价未持久化");

            book.ClearManual(21792, false);
            AssertTrue(book.Get(21792, false) == null, "清除手动价后应等待重新估价");
            book.SetMarket(21792, false, 150, "陆行鸟", DateTime.Now);
            book.SetMarket(21792, true, 300, "陆行鸟", DateTime.Now);
            AssertEqual(150L, book.Get(21792, false).UnitPrice, "NQ 价格被 HQ 覆盖");
            AssertEqual(300L, book.Get(21792, true).UnitPrice, "HQ 价格错误");
        }

        private static void TestControllerIntegration()
        {
            string directory = NewScratch("controller");
            LedgerController controller = new LedgerController(directory, Path.Combine(directory, "missing-catalog.json"));
            PluginSettings settings = controller.GetSettings();
            settings.AutoPriceEnabled = false;
            controller.SaveSettings(settings);

            byte[] result = CreateResult(1);
            FillSector(result, 0, 12, 21792, 3, 0, 21793, 2, 1);
            controller.ProcessNetworkMessage(result);
            controller.ProcessNetworkMessage(result);
            List<DisplayLootRow> rows = controller.GetDisplayRows(null, null, string.Empty);
            AssertEqual(2, rows.Count, "重复收艇包不应产生重复明细");

            controller.SetManualPrice(21792, false, 100);
            controller.SetManualPrice(21793, true, 200);
            rows = controller.GetDisplayRows(null, null, string.Empty);
            DisplayLootRow nq = rows.Single(delegate(DisplayLootRow row) { return row.ItemId == 21792; });
            DisplayLootRow hq = rows.Single(delegate(DisplayLootRow row) { return row.ItemId == 21793; });
            AssertEqual(100L, nq.UnitPrice.Value, "控制器 NQ 单价错误");
            AssertEqual(300L, nq.TotalPrice.Value, "控制器 NQ 总估值错误");
            AssertEqual(200L, hq.UnitPrice.Value, "控制器 HQ 单价错误");
            AssertEqual(400L, hq.TotalPrice.Value, "控制器 HQ 总估值错误");
            AssertContains(nq.PriceSource, "手动", "手动价格来源未展示");

            LedgerSummary summary = controller.Summarize(rows);
            AssertEqual(1, summary.VoyageCount, "收艇次数汇总错误");
            AssertEqual(2, summary.LootRowCount, "物品条数汇总错误");
            AssertEqual(700L, summary.TotalEstimatedGil, "总估值汇总错误");
            AssertEqual(0, summary.UnpricedRowCount, "待估价条数错误");
            AssertEqual(1, controller.GetDisplayRows(null, null, "21792").Count, "按物品 ID 筛选失败");
            AssertEqual(1, controller.GetDisplayRows(null, null, "物品 #21793").Count, "按回退物品名筛选失败");
        }

        private static void TestShopPriceIntegration()
        {
            string directory = NewScratch("shop-prices");
            string catalogPath = Path.Combine(directory, "catalog.json");
            ItemCatalogData catalog = new ItemCatalogData();
            catalog.Items.Add(new ItemNameRecord { ItemId = 21792, Name = "测试主物品", ShopPrice = 16 });
            catalog.Items.Add(new ItemNameRecord { ItemId = 21793, Name = "测试副物品", ShopPrice = 16 });
            catalog.Items.Add(new ItemNameRecord { ItemId = 21794, Name = "无回收物品", ShopPrice = 0 });
            WriteJson(catalogPath, catalog);

            LedgerController controller = new LedgerController(directory, catalogPath);
            PluginSettings settings = controller.GetSettings();
            settings.AutoPriceEnabled = false;
            controller.SaveSettings(settings);
            byte[] result = CreateResult(2);
            FillSector(result, 0, 12, 21792, 3, 0, 21793, 2, 1);
            FillSector(result, 1, 13, 21794, 2, 0, 0, 0, 0);
            controller.ProcessNetworkMessage(result);
            controller.SetManualPrice(21792, false, 100);

            List<DisplayLootRow> rows = controller.GetDisplayRows(null, null, string.Empty);
            DisplayLootRow nq = rows.Single(delegate(DisplayLootRow row) { return row.ItemId == 21792; });
            DisplayLootRow hq = rows.Single(delegate(DisplayLootRow row) { return row.ItemId == 21793; });
            DisplayLootRow zero = rows.Single(delegate(DisplayLootRow row) { return row.ItemId == 21794; });
            AssertEqual(16L, nq.ShopUnitPrice.Value, "NQ 商店静态单价错误");
            AssertEqual(48L, nq.ShopTotalPrice.Value, "NQ 商店总价错误");
            AssertEqual(100L, nq.UnitPrice.Value, "商店价格不应覆盖手动单价");
            AssertEqual(300L, nq.TotalPrice.Value, "商店价格不应覆盖市场总估值");
            AssertEqual(16L, hq.ShopUnitPrice.Value, "HQ 应使用同一物品静态商店价");
            AssertEqual(32L, hq.ShopTotalPrice.Value, "HQ 商店总价错误");
            AssertTrue(!hq.UnitPrice.HasValue && !hq.TotalPrice.HasValue, "商店价格不应伪造市场价");
            AssertEqual(0L, zero.ShopUnitPrice.Value, "零商店价物品仍保留目录单价");
            AssertTrue(!zero.ShopTotalPrice.HasValue, "零商店价不应计为有商店回收价");

            LedgerSummary summary = controller.Summarize(rows);
            AssertEqual(80L, summary.TotalShopGil, "商店回收汇总错误");
            AssertEqual(300L, summary.TotalEstimatedGil, "市场估值汇总不应包含商店价格");
            AssertEqual(2, summary.UnpricedRowCount, "有商店价但无市场价时仍应计为待估价");
            AssertEqual(1, summary.ShopUnpricedRowCount, "无商店回收价条数统计错误");
        }

        private static void TestSummaryOverflow()
        {
            string directory = NewScratch("summary-overflow");
            LedgerController controller = new LedgerController(directory, string.Empty);
            List<DisplayLootRow> rows = new List<DisplayLootRow>
            {
                new DisplayLootRow { VoyageId = "a", TotalPrice = long.MaxValue, ShopTotalPrice = long.MaxValue },
                new DisplayLootRow { VoyageId = "a", TotalPrice = 1, ShopTotalPrice = 1 }
            };
            LedgerSummary summary = controller.Summarize(rows);
            AssertTrue(summary.HasOverflow, "总估值溢出应被标记");
            AssertEqual(long.MaxValue, summary.TotalEstimatedGil, "溢出后应使用安全占位值");
            AssertTrue(summary.HasShopOverflow, "商店回收金额溢出应被单独标记");
            AssertEqual(long.MaxValue, summary.TotalShopGil, "商店金额溢出后应使用安全占位值");
        }

        private static void TestCsvEscaping()
        {
            string directory = NewScratch("csv");
            string path = Path.Combine(directory, "明细.csv");
            List<DisplayLootRow> rows = new List<DisplayLootRow>
            {
                new DisplayLootRow
                {
                    VoyageId = "v1",
                    CollectedAt = new DateTime(2026, 12, 16, 8, 30, 0),
                    SubmarineName = "测试艇 \"A\"",
                    SubmarineSlot = 1,
                    SectorId = 12,
                    ItemId = 21792,
                    ItemName = "中文, \"稀有\"\n物品",
                    Quantity = 3,
                    IsHq = false,
                    ShopUnitPrice = 16,
                    ShopTotalPrice = 48,
                    UnitPrice = 100,
                    TotalPrice = 300,
                    PriceSource = "手动,测试"
                }
            };
            CsvExporter.Export(path, rows);
            byte[] bytes = File.ReadAllBytes(path);
            AssertTrue(bytes.Length > 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, "CSV 应包含 UTF-8 BOM");
            string csv = File.ReadAllText(path, Encoding.UTF8);
            AssertContains(csv, "\"测试艇 \"\"A\"\"\"", "潜水艇名称引号转义错误");
            AssertContains(csv, "\"中文, \"\"稀有\"\"\n物品\"", "物品名称逗号、引号或换行转义错误");
            AssertContains(csv, "\"手动,测试\"", "价格来源逗号转义错误");
            AssertContains(csv, "2026-12-16 08:30:00", "CSV 时间格式错误");
            AssertContains(csv, "商店单价Gil,商店总价Gil,市场单价Gil,市场总估值Gil", "CSV 缺少商店价格或市场列表头");
            AssertContains(csv, "NQ,16,48,100,300", "CSV 商店价或市场价字段顺序错误");
        }

        private static void TestItemCatalog()
        {
            string directory = NewScratch("catalog");
            string bundled = Path.Combine(directory, "bundled.json");
            string cached = Path.Combine(directory, "cached.json");
            ItemCatalogData bundledData = new ItemCatalogData();
            bundledData.Items.Add(new ItemNameRecord { ItemId = 21792, Name = "旧名称", ShopPrice = 16 });
            bundledData.Items.Add(new ItemNameRecord { ItemId = 1, Name = "目录物品", ShopPrice = 0 });
            WriteJson(bundled, bundledData);
            File.WriteAllText(cached, "{\"Items\":[{\"ItemId\":21792,\"Name\":\"新名称\"}]}", new UTF8Encoding(false));

            ItemCatalog catalog = new ItemCatalog(bundled, cached);
            AssertEqual("新名称", catalog.GetDisplayName(21792), "本地目录应覆盖内置目录");
            AssertEqual("目录物品", catalog.GetDisplayName(1), "目录名称读取失败");
            AssertEqual("物品 #999999", catalog.GetDisplayName(999999), "未知物品应回退到 ID");
            AssertEqual(2, catalog.Count, "目录数量错误");
            AssertEqual(16L, catalog.GetShopPrice(21792).Value, "旧缓存缺少商店字段时不应清除内置商店价");
            AssertEqual(0L, catalog.GetShopPrice(1).Value, "商店价格零值应表示无回收价值");
            AssertTrue(!catalog.GetShopPrice(999999).HasValue, "未知物品的商店价应保持未知");
            AssertEqual(2, catalog.ShopPriceCount, "商店价格目录数量错误");
        }

        private static void TestDiagnosticsOptIn()
        {
            string directory = NewScratch("diagnostics");
            LedgerController controller = new LedgerController(directory, string.Empty);
            PluginSettings settings = controller.GetSettings();
            settings.AutoPriceEnabled = false;
            controller.SaveSettings(settings);
            byte[] unknown = new byte[SubmarinePacketParser.ExplorationMessageSize];
            SetUInt16(unknown, 0x12, 0x0999);
            controller.ProcessNetworkMessage(unknown);
            string path = Path.Combine(directory, "diagnostics.jsonl");
            AssertTrue(!File.Exists(path), "默认关闭诊断时不应保存原始包");

            settings.DiagnosticsEnabled = true;
            controller.SaveSettings(settings);
            controller.ProcessNetworkMessage(unknown);
            AssertTrue(File.Exists(path), "开启诊断后应保存本地样本");
            string content = File.ReadAllText(path, Encoding.UTF8);
            AssertContains(content, "Base64", "诊断样本缺少原始包内容");
            AssertContains(content, "0999", "诊断样本缺少消息类型");
            AssertEqual(0, new LedgerStore(Path.Combine(directory, "voyages.json")).Snapshot().Count, "未知包不应写入收艇账本");
        }

        private static void TestPluginPathResolution()
        {
            string fallback = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string assemblyFile = Path.Combine(fallback, "ACT.SubmarineLedger.dll");
            string hostDirectory = Path.Combine(fallback, "ACT-Host");
            string hostFile = Path.Combine(hostDirectory, "ACT.SubmarineLedger.dll");

            AssertEqual(fallback, PluginPathResolver.ResolvePluginDirectory(assemblyFile, hostFile, fallback),
                "应优先使用有效的程序集路径");
            AssertEqual(hostDirectory, PluginPathResolver.ResolvePluginDirectory(string.Empty, hostFile, fallback),
                "Assembly.Location 为空时应使用 ACT 提供的插件文件路径");
            AssertEqual(fallback, PluginPathResolver.ResolvePluginDirectory(null, string.Empty, fallback),
                "程序集和宿主路径均为空时应回退到应用目录");
            AssertEqual(hostDirectory, PluginPathResolver.ResolvePluginDirectory("bad\0path", hostFile, fallback),
                "非法程序集路径不应中断插件初始化");

            System.Reflection.Assembly memoryAssembly = System.Reflection.Assembly.Load(
                File.ReadAllBytes(typeof(PluginPathResolver).Assembly.Location));
            AssertTrue(string.IsNullOrEmpty(memoryAssembly.Location), "从字节数组加载时 Assembly.Location 应为空");
            Type memoryResolver = memoryAssembly.GetType("ACT.SubmarineLedger.PluginPathResolver", true);
            string resolved = (string)memoryResolver.GetMethod("ResolvePluginDirectory").Invoke(
                null, new object[] { memoryAssembly.Location, hostFile, fallback });
            AssertEqual(hostDirectory, resolved, "真实内存程序集应使用 ACT 插件文件路径");
        }

        private static void TestLedgerPageConstruction()
        {
            string directory = NewScratch("ui");
            LedgerController controller = new LedgerController(directory, string.Empty);
            using (LedgerPage page = new LedgerPage(controller))
            {
                page.Width = 1280;
                page.Height = 720;
                page.CreateControl();
                AssertTrue(page.Controls.Count > 0, "ACT 标签页未生成控件");
            }
        }

        private static void TestLedgerPageResponsiveLayout()
        {
            string directory = NewScratch("ui-layout");
            LedgerController controller = new LedgerController(directory, string.Empty);
            PluginSettings settings = controller.GetSettings();
            settings.AutoPriceEnabled = false;
            controller.SaveSettings(settings);

            using (Form host = new Form())
            {
                host.ClientSize = new Size(1280, 720);
                host.ShowInTaskbar = false;
                host.Opacity = 0D;
                using (LedgerPage page = new LedgerPage(controller))
                {
                    page.Dock = DockStyle.Fill;
                    host.Controls.Add(page);
                    host.CreateControl();
                    page.CreateControl();
                    host.Show();

                    Label title = FindControl<Label>(page, "TitleLabel");
                    AssertTrue(title != null, "未找到插件标题");
                    AssertEqual("山末的潜水艇收益计算器", title.Text, "插件显示名称错误");
                    Label shopSummary = FindControl<Label>(page, "ShopSummary");
                    AssertTrue(shopSummary != null && shopSummary.Text.IndexOf("商店回收", StringComparison.Ordinal) >= 0,
                        "未找到商店回收汇总");
                    Label shopPriceHint = FindControl<Label>(page, "ShopPriceHint");
                    AssertTrue(shopPriceHint != null, "未找到商店价格说明");
                    Button advancedToggle = FindControl<Button>(page, "AdvancedSettingsButton");
                    AssertTrue(advancedToggle != null, "未找到高级设置按钮");
                    advancedToggle.PerformClick();
                    Application.DoEvents();
                    string[] expectedColumns =
                    {
                        "colTime", "colSubmarine", "colSector", "colItemId", "colItemName", "colQuantity", "colQuality",
                        "colShopUnitPrice", "colShopTotalPrice", "colUnitPrice", "colTotalPrice", "colPriceSource", "colPriceTime"
                    };

                    int[] widths = { 960, 1280, 1440, 1920 };
                    foreach (int width in widths)
                    {
                        host.ClientSize = new Size(width, 720);
                        host.PerformLayout();
                        TableLayoutPanel root = FindControl<TableLayoutPanel>(page, "RootLayout");
                        AssertTrue(root != null, "未找到根布局");
                        root.PerformLayout();

                        DataGridView grid = FindControl<DataGridView>(page, "LedgerGrid");
                        AssertTrue(grid != null, "未找到明细表格");
                        grid.PerformLayout();
                        AssertEqual(DataGridViewAutoSizeColumnsMode.Fill, grid.AutoSizeColumnsMode, "表格未启用填充列宽");
                        AssertEqual(13, grid.Columns.Count, "明细列数量错误");
                        for (int columnIndex = 0; columnIndex < expectedColumns.Length; columnIndex++)
                            AssertEqual(expectedColumns[columnIndex], grid.Columns[columnIndex].Name, "明细列顺序错误");
                        AssertTrue(TextRenderer.MeasureText(title.Text, title.Font).Width + 4 <= title.ClientSize.Width,
                            width + " 宽度下插件标题空间不足");
                        AssertTrue(TextRenderer.MeasureText(shopPriceHint.Text, shopPriceHint.Font).Width <= shopPriceHint.ClientSize.Width,
                            width + " 宽度下商店价格说明会折行");

                        int columnTotal = 0;
                        Font headerFont = grid.ColumnHeadersDefaultCellStyle.Font ?? grid.Font;
                        foreach (DataGridViewColumn column in grid.Columns)
                        {
                            AssertTrue(column.Width >= column.MinimumWidth,
                                width + " 宽度下列 " + column.Name + " 小于最小宽度");
                            int requiredHeaderWidth = TextRenderer.MeasureText(column.HeaderText, headerFont).Width + 22;
                            AssertTrue(requiredHeaderWidth <= column.Width,
                                width + " 宽度下表头 " + column.HeaderText + " 空间不足");
                            columnTotal += column.Width;
                        }

                        if (width >= 1440)
                        {
                            int availableWidth = grid.ClientSize.Width - 2;
                            AssertTrue(Math.Abs(columnTotal - availableWidth) <= 4,
                                width + " 宽度下表格未铺满。列宽合计 " + columnTotal + "，可用 " + availableWidth);
                            AssertTrue(grid.Columns["colPriceTime"].Width > grid.Columns["colPriceTime"].MinimumWidth,
                                width + " 宽度下最后一列未参与填充");
                        }

                        string[] buttonNames =
                        {
                            "SaveSettingsButton", "RefreshPricesButton", "ManualPriceButton", "ExportButton", "OpenDataButton", "AdvancedSettingsButton"
                        };
                        foreach (string buttonName in buttonNames)
                        {
                            Button button = FindControl<Button>(page, buttonName);
                            AssertTrue(button != null, "未找到按钮 " + buttonName);
                            button.Parent.PerformLayout();
                            AssertTrue(button.Left >= 0 && button.Right <= button.Parent.ClientSize.Width,
                                width + " 宽度下按钮 " + button.Text + " 超出容器");
                            int requiredButtonWidth = TextRenderer.MeasureText(button.Text, button.Font).Width + 20;
                            AssertTrue(requiredButtonWidth <= button.ClientSize.Width,
                                width + " 宽度下按钮 " + button.Text + " 文字空间不足");
                        }

                        Label emptyState = FindControl<Label>(page, "EmptyState");
                        AssertTrue(emptyState != null && emptyState.Visible, "空账本未显示引导提示");
                    }
                }
            }
        }

        private static void TestHostDpiScaling()
        {
            string directory = NewScratch("host-dpi-175");
            LedgerController controller = new LedgerController(directory, string.Empty);
            using (Form host = new Form())
            {
                host.ClientSize = new Size(1680, 945);
                host.ShowInTaskbar = false;
                host.Opacity = 0D;
                using (LedgerPage page = new LedgerPage(controller, 168))
                {
                    page.Dock = DockStyle.Fill;
                    host.Controls.Add(page);
                    host.CreateControl();
                    page.CreateControl();
                    host.Show();
                    AssertEqual(AutoScaleMode.None, page.AutoScaleMode, "插件不应被宿主重复自动缩放");

                    DataGridView grid = FindControl<DataGridView>(page, "LedgerGrid");
                    AssertEqual(277, grid.Columns["colTime"].MinimumWidth, "175% 收取时间列宽错误");
                    AssertEqual(252, grid.Columns["colPriceTime"].MinimumWidth, "175% 价格更新时间列宽错误");
                    AssertEqual(63, grid.ColumnHeadersHeight, "175% 表头高度错误");
                    TableLayoutPanel root = FindControl<TableLayoutPanel>(page, "RootLayout");
                    AssertEqual(119, (int)root.RowStyles[0].Height, "175% 顶栏高度错误");
                    AssertEqual(210, (int)root.RowStyles[1].Height, "175% 设置区高度错误");

                    ComboBox range = FindControl<ComboBox>(page, "RangeInput");
                    range.SelectedIndex = LedgerRangeOptions.SpecificDate;
                    Application.DoEvents();
                    TableLayoutPanel dateRow = FindControl<TableLayoutPanel>(page, "SpecificDateRow");
                    AssertTrue(dateRow.Visible, "175% 下指定日期行未展开");
                    AssertEqual(63, (int)((TableLayoutPanel)dateRow.Parent).RowStyles[1].Height,
                        "175% 日期行高度错误");
                    LedgerDatePicker dateInput = FindControl<LedgerDatePicker>(page, "SpecificDateInput");
                    AssertTrue(dateInput.Left >= 0 && dateInput.Right <= dateInput.Parent.ClientSize.Width,
                        "175% 下日期选择器超出容器");

                    DisplayLootRow row = new DisplayLootRow { ItemId = 21792, ItemName = "测试物品", IsHq = false, UnitPrice = 100 };
                    using (ManualPriceDialog dialog = new ManualPriceDialog(row, 168))
                    {
                        AssertEqual(735, dialog.Width, "175% 手动价格窗口宽度错误");
                        AssertEqual(368, dialog.Height, "175% 手动价格窗口高度错误");
                        foreach (Button button in dialog.Controls.OfType<Button>())
                        {
                            AssertTrue(button.Right <= dialog.ClientSize.Width, "175% 下弹窗按钮超出窗口");
                            AssertTrue(TextRenderer.MeasureText(button.Text, button.Font).Width + 20 <= button.Width,
                                "175% 下弹窗按钮文字空间不足");
                        }
                    }
                }
            }
        }

        private static void TestAdvancedSettingsVisibility()
        {
            string directory = NewScratch("advanced-settings");
            LedgerController controller = new LedgerController(directory, string.Empty);
            PluginSettings settings = controller.GetSettings();
            settings.AutoPriceEnabled = false;
            controller.SaveSettings(settings);
            using (Form host = new Form())
            {
                host.ClientSize = new Size(1280, 720);
                host.ShowInTaskbar = false;
                host.Opacity = 0D;
                using (LedgerPage page = new LedgerPage(controller))
                {
                    page.Dock = DockStyle.Fill;
                    host.Controls.Add(page);
                    host.Show();
                    TableLayoutPanel root = FindControl<TableLayoutPanel>(page, "RootLayout");
                    TableLayoutPanel advanced = FindControl<TableLayoutPanel>(page, "AdvancedSettingsPanel");
                    Button toggle = FindControl<Button>(page, "AdvancedSettingsButton");
                    TextBox resultOpcode = FindControl<TextBox>(page, "ResultOpcodeInput");
                    CheckBox autoPrice = FindControl<CheckBox>(page, "AutoPriceInput");
                    AssertTrue(root != null && advanced != null && toggle != null && resultOpcode != null && autoPrice != null,
                        "高级设置控件未完整创建");
                    AssertTrue(autoPrice.Visible, "常用设置不应被折叠");
                    AssertTrue(!advanced.Visible, "高级设置默认应收起");
                    float collapsedHeight = root.RowStyles[1].Height;

                    toggle.PerformClick();
                    Application.DoEvents();
                    AssertTrue(advanced.Visible && resultOpcode.Visible, "高级设置展开后内容不可见");
                    AssertTrue(root.RowStyles[1].Height > collapsedHeight, "展开高级设置后设置区未增高");
                    AssertEqual("收起高级", toggle.Text, "高级设置展开按钮文字错误");

                    resultOpcode.Text = "02C4";
                    toggle.PerformClick();
                    Application.DoEvents();
                    AssertTrue(!advanced.Visible, "高级设置再次点击后未收起");
                    AssertEqual("02C4", resultOpcode.Text, "收起高级设置后输入值丢失");
                    FindControl<Button>(page, "SaveSettingsButton").PerformClick();
                    AssertEqual("02C4", controller.GetSettings().ExplorationResultOpcode,
                        "高级设置收起后无法保存原输入值");
                }
            }
        }

        private static void TestSpecificDateFilter()
        {
            string directory = NewScratch("specific-date-filter");
            LedgerStore store = new LedgerStore(Path.Combine(directory, "voyages.json"));
            DateTime selectedDay = DateTime.Today.AddDays(-3);
            AddVoyageWithLoot(store, selectedDay, "day-start", 21792, 2, false, "目标艇A");
            AddVoyageWithLoot(store, selectedDay.AddHours(23).AddMinutes(59).AddSeconds(59), "day-end", 21793, 3, true, "目标艇B");
            AddVoyageWithLoot(store, selectedDay.AddSeconds(-1), "previous-day", 3000, 1, false, "前日艇");
            AddVoyageWithLoot(store, selectedDay.AddDays(1), "next-day", 4000, 1, false, "次日艇");

            LedgerController controller = new LedgerController(directory, string.Empty);
            List<DisplayLootRow> boundaryRows = controller.GetDisplayRows(selectedDay, selectedDay.AddDays(1), string.Empty);
            AssertEqual(2, boundaryRows.Count, "指定日期应只包含当天自然日记录");
            AssertTrue(boundaryRows.Any(delegate(DisplayLootRow row) { return row.ItemId == 21792; }), "当天 00:00 记录应包含");
            AssertTrue(boundaryRows.Any(delegate(DisplayLootRow row) { return row.ItemId == 21793; }), "当天 23:59:59 记录应包含");
            AssertTrue(!boundaryRows.Any(delegate(DisplayLootRow row) { return row.ItemId == 3000 || row.ItemId == 4000; }),
                "前一天末尾和次日 00:00 不应包含");

            using (Form host = new Form())
            {
                host.ClientSize = new Size(960, 720);
                host.ShowInTaskbar = false;
                host.Opacity = 0D;
                using (LedgerPage page = new LedgerPage(controller))
                {
                    page.Dock = DockStyle.Fill;
                    host.Controls.Add(page);
                    host.CreateControl();
                    page.CreateControl();
                    host.Show();
                    ComboBox range = FindControl<ComboBox>(page, "RangeInput");
                    LedgerDatePicker dateInput = FindControl<LedgerDatePicker>(page, "SpecificDateInput");
                    TableLayoutPanel dateRow = FindControl<TableLayoutPanel>(page, "SpecificDateRow");
                    DataGridView grid = FindControl<DataGridView>(page, "LedgerGrid");
                    TextBox keyword = FindControl<TextBox>(page, "KeywordInput");
                    AssertTrue(range != null && dateInput != null && dateRow != null && grid != null && keyword != null,
                        "指定日期筛选控件未完整创建");
                    AssertTrue(!dateRow.Visible, "默认全部时间不应显示日期选择行");

                    range.SelectedIndex = LedgerRangeOptions.SpecificDate;
                    dateInput.Value = selectedDay;
                    Application.DoEvents();
                    AssertTrue(dateRow.Visible, "选择指定日期后应显示日期选择行。范围=" + range.SelectedIndex +
                        "，行高=" + ((TableLayoutPanel)dateRow.Parent).RowStyles[1].Height +
                        "，父容器=" + dateRow.Parent.Visible + "，宿主=" + host.Visible);
                    AssertEqual(2, grid.Rows.Count, "界面指定日期筛选结果错误");
                    AssertEqual("收艇 2 次", FindControl<Label>(page, "VoyageSummary").Text, "指定日期收艇汇总错误");
                    AssertEqual("物品明细 2 条", FindControl<Label>(page, "LootSummary").Text, "指定日期物品汇总错误");

                    keyword.Text = "21792";
                    Application.DoEvents();
                    AssertEqual(1, grid.Rows.Count, "指定日期与关键词组合筛选失败");
                    keyword.Clear();
                    Application.DoEvents();
                    AssertEqual(2, grid.Rows.Count, "清除关键词后指定日期结果未恢复");

                    List<DisplayLootRow> filteredRows = new List<DisplayLootRow>();
                    foreach (DataGridViewRow row in grid.Rows)
                        filteredRows.Add((DisplayLootRow)row.Tag);
                    string csvPath = Path.Combine(directory, "selected-day.csv");
                    controller.ExportCsv(csvPath, filteredRows);
                    string csv = File.ReadAllText(csvPath, Encoding.UTF8);
                    AssertContains(csv, "21792", "指定日期导出缺少当天首条记录");
                    AssertContains(csv, "21793", "指定日期导出缺少当天末条记录");
                    AssertTrue(!csv.Contains("3000") && !csv.Contains("4000"), "指定日期导出混入其他日期记录");

                    dateInput.Value = selectedDay.AddDays(1);
                    Application.DoEvents();
                    AssertEqual(1, grid.Rows.Count, "切换日期后结果未更新");
                    AssertEqual((uint)4000, ((DisplayLootRow)grid.Rows[0].Tag).ItemId, "切换日期后显示了错误记录");

                    range.SelectedIndex = 0;
                    Application.DoEvents();
                    AssertTrue(!dateRow.Visible, "恢复全部时间后日期选择行应收起");
                    AssertEqual(4, grid.Rows.Count, "恢复全部时间后记录数量错误");
                }
            }
        }

        private static void TestLedgerPagePopulatedTextLayout()
        {
            string directory = NewScratch("ui-populated-text");
            PriceBook prices = new PriceBook(Path.Combine(directory, "prices.json"));
            prices.SetMarket(21792, false, 12800, "陆行鸟", DateTime.Now);
            prices.SetMarket(21793, true, 25600, "陆行鸟", DateTime.Now);
            LedgerController controller = new LedgerController(directory, string.Empty);
            PluginSettings settings = controller.GetSettings();
            settings.AutoPriceEnabled = false;
            controller.SaveSettings(settings);
            byte[] result = CreateResult(1);
            FillSector(result, 0, 12, 21792, 3, 0, 21793, 2, 1);
            DateTime identityTime = DateTime.Now;
            controller.ProcessNetworkMessage(CreateStatus(new DateTime[] { identityTime, identityTime.AddHours(2) }));
            controller.ProcessNetworkMessage(result);

            using (Form host = new Form())
            {
                host.ClientSize = new Size(1280, 720);
                host.ShowInTaskbar = false;
                host.Opacity = 0D;
                using (LedgerPage page = new LedgerPage(controller))
                {
                    page.Dock = DockStyle.Fill;
                    host.Controls.Add(page);
                    host.CreateControl();
                    page.CreateControl();
                    host.Show();
                    ComboBox range = FindControl<ComboBox>(page, "RangeInput");
                    LedgerDatePicker dateInput = FindControl<LedgerDatePicker>(page, "SpecificDateInput");
                    TableLayoutPanel dateRow = FindControl<TableLayoutPanel>(page, "SpecificDateRow");
                    range.SelectedIndex = LedgerRangeOptions.SpecificDate;
                    dateInput.Value = DateTime.Today;
                    Application.DoEvents();
                    AssertTrue(dateRow.Visible, "有数据布局测试未展开指定日期行。范围=" + range.SelectedIndex +
                        "，行高=" + ((TableLayoutPanel)dateRow.Parent).RowStyles[1].Height +
                        "，父容器=" + dateRow.Parent.Visible + "，宿主=" + host.Visible);
                    Label dateLabel = FindControl<Label>(page, "SpecificDateLabel");
                    int[] widths = { 800, 960, 1280, 1440 };
                    foreach (int width in widths)
                    {
                        host.ClientSize = new Size(width, 720);
                        host.PerformLayout();
                        Application.DoEvents();
                        DataGridView grid = FindControl<DataGridView>(page, "LedgerGrid");
                        AssertTrue(grid != null, "有数据布局测试未找到明细表格");
                        grid.PerformLayout();
                        AssertEqual(2, grid.Rows.Count, "有数据布局测试明细数量错误");
                        foreach (DataGridViewRow row in grid.Rows)
                        {
                            AssertEqual("U价·陆行鸟", ((DisplayLootRow)row.Tag).PriceSource, "市场价格来源未使用紧凑格式");
                            AssertEqual("测试潜艇1", ((DisplayLootRow)row.Tag).SubmarineName, "自动识别艇名未写入显示模型");
                            AssertEqual(1, ((DisplayLootRow)row.Tag).SubmarineSlot, "自动识别艇位未写入显示模型");
                        }
                        AssertTrue(dateInput.Left >= 0 && dateInput.Right <= dateInput.Parent.ClientSize.Width,
                            width + " 宽度下日期选择器超出容器");
                        AssertTrue(TextRenderer.MeasureText(dateLabel.Text, dateLabel.Font).Width <= dateLabel.ClientSize.Width,
                            width + " 宽度下指定日期标签空间不足");
                        foreach (DataGridViewRow row in grid.Rows)
                        {
                            foreach (DataGridViewCell cell in row.Cells)
                            {
                                string text = Convert.ToString(cell.FormattedValue);
                                if (string.IsNullOrEmpty(text))
                                    continue;
                                Font font = cell.InheritedStyle.Font ?? grid.Font;
                                int requiredWidth = TextRenderer.MeasureText(text, font).Width +
                                    cell.InheritedStyle.Padding.Horizontal + 4;
                                AssertTrue(requiredWidth <= cell.Size.Width,
                                    width + " 宽度下列 " + grid.Columns[cell.ColumnIndex].Name +
                                    " 内容未完整显示：" + text + "，需要 " + requiredWidth +
                                    "，实际 " + cell.Size.Width);
                            }
                        }
                    }
                }
            }
        }

        private static void TestCompactHostDpiLayout()
        {
            string directory = NewScratch("ui-compact-host-dpi");
            PriceBook prices = new PriceBook(Path.Combine(directory, "prices.json"));
            prices.SetMarket(21792, false, 12800, "陆行鸟", DateTime.Now);
            prices.SetMarket(21793, true, 25600, "陆行鸟", DateTime.Now);
            LedgerController controller = new LedgerController(directory, string.Empty);
            PluginSettings settings = controller.GetSettings();
            settings.AutoPriceEnabled = false;
            controller.SaveSettings(settings);
            byte[] result = CreateResult(1);
            FillSector(result, 0, 12, 21792, 3, 0, 21793, 2, 1);
            DateTime identityTime = DateTime.Now;
            controller.ProcessNetworkMessage(CreateStatus(new DateTime[] { identityTime, identityTime.AddHours(2) }));
            controller.ProcessNetworkMessage(result);

            using (Form host = new Form())
            {
                host.ClientSize = new Size(960, 900);
                host.ShowInTaskbar = false;
                host.Opacity = 0D;
                using (LedgerPage page = new LedgerPage(controller, 168))
                {
                    page.Dock = DockStyle.Fill;
                    host.Controls.Add(page);
                    host.Show();
                    ComboBox range = FindControl<ComboBox>(page, "RangeInput");
                    range.SelectedIndex = LedgerRangeOptions.SpecificDate;
                    FindControl<LedgerDatePicker>(page, "SpecificDateInput").Value = DateTime.Today;
                    Application.DoEvents();

                    int[] widths = { 960, 1280, 1680, 2041 };
                    foreach (int width in widths)
                    {
                        host.ClientSize = new Size(width, 900);
                        host.PerformLayout();
                        Application.DoEvents();
                        string context = width + " 宽度 / 175% DPI";
                        string[] labelNames =
                        {
                            "TitleLabel", "DataCenterLabel", "EntriesLabel", "RangeLabel",
                            "KeywordLabel", "SpecificDateLabel", "SpecificDateHint"
                        };
                        foreach (string name in labelNames)
                        {
                            Label label = FindControl<Label>(page, name);
                            AssertTrue(label != null, context + " 未找到 " + name);
                            if (!label.Visible)
                                continue;
                            AssertControlInside(page, label, context + " " + name);
                            AssertTextFits(label, 4, context + " " + name);
                        }

                        Control viewTabs = FindControl<Control>(page, "ViewTabs");
                        AssertTrue(viewTabs != null, context + " 未找到视图切换");
                        AssertControlInside(page, viewTabs, context + " 视图切换");
                        AssertTrue(viewTabs.Width >= 40 && viewTabs.Height >= 20, context + " 视图切换空间不足");

                        string[] buttonNames =
                        {
                            "SaveSettingsButton", "OpenDataButton", "AdvancedSettingsButton",
                            "RefreshPricesButton", "ManualPriceButton", "ExportButton"
                        };
                        foreach (string name in buttonNames)
                        {
                            Button button = FindControl<Button>(page, name);
                            AssertControlInside(page, button, context + " " + name);
                            AssertTextFits(button, 20, context + " " + name);
                        }

                        foreach (string name in new string[] { "AutoPriceInput", "AutoIdentityInput" })
                        {
                            CheckBox option = FindControl<CheckBox>(page, name);
                            AssertControlInside(page, option, context + " " + name);
                            AssertTextFits(option, 40, context + " " + name);
                        }

                        AssertControlInside(page, range, context + " 范围下拉框");
                        AssertTextFits(range, 44, context + " 范围下拉框");
                        AssertTrue(FindControl<TextBox>(page, "KeywordInput").Width >= 140,
                            context + " 关键词输入框过窄");
                        AssertControlInside(page, FindControl<LedgerDatePicker>(page, "SpecificDateInput"),
                            context + " 指定日期");

                        Label settingsHint = FindControl<Label>(page, "SettingsHint");
                        AssertTrue(settingsHint.Visible, context + " 常用状态应显示价格说明");
                        string[] hintLines = settingsHint.Text.Split(new string[] { "\r\n" }, StringSplitOptions.None);
                        foreach (string line in hintLines)
                            AssertTrue(TextRenderer.MeasureText(line, settingsHint.Font).Width <= settingsHint.ClientSize.Width,
                                context + " 价格说明行空间不足：" + line);
                        int hintHeight = TextRenderer.MeasureText("价格说明", settingsHint.Font).Height * hintLines.Length + 4;
                        AssertTrue(hintHeight <= settingsHint.ClientSize.Height, context + " 价格说明高度不足");

                        Label market = FindControl<Label>(page, "GilSummary");
                        using (Font valueFont = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold))
                            AssertTrue(TextRenderer.MeasureText("89,600 Gil", valueFont).Width <=
                                market.ClientSize.Width - market.Padding.Horizontal, context + " 市场估值被省略");
                    }

                    host.ClientSize = new Size(960, 900);
                    host.PerformLayout();
                    Application.DoEvents();
                    Button advancedToggle = FindControl<Button>(page, "AdvancedSettingsButton");
                    advancedToggle.PerformClick();
                    Application.DoEvents();
                    AssertTrue(!FindControl<Label>(page, "SettingsHint").Visible,
                        "紧凑高级设置展开时应收起重复价格说明");
                    foreach (string name in new string[]
                    {
                        "ResultOpcodeLabel", "StatusOpcodeLabel", "ResultOpcodeInput",
                        "StatusOpcodeInput", "DiagnosticsInput"
                    })
                    {
                        Control control = FindControl<Control>(page, name);
                        AssertTrue(control.Visible, "175% 紧凑高级设置未显示 " + name);
                        AssertControlInside(page, control, "175% 紧凑高级设置 " + name);
                    }
                    DataGridView grid = FindControl<DataGridView>(page, "LedgerGrid");
                    AssertTrue(grid.Height >= grid.ColumnHeadersHeight,
                        "175% 紧凑高级设置展开后明细表头被挤出");

                    advancedToggle.PerformClick();
                    Application.DoEvents();
                    AssertTrue(FindControl<Label>(page, "SettingsHint").Visible,
                        "收起紧凑高级设置后价格说明未恢复");
                }
            }
        }

        private static void TestUpdateManifestAndPackage()
        {
            PluginUpdateService service = new PluginUpdateService();
            Version current = new Version(1, 4, 0, 0);
            AssertEqual(new Version(2, 0, 1, 0), PluginUpdateService.ParseVersion("v2.0.1"), "v 前缀版本号解析错误");
            AssertEqual(new Version(2, 0, 1, 0), PluginUpdateService.ParseVersion("2.0.1-beta"), "预发布后缀版本号解析错误");
            AssertTrue(PluginUpdateService.ParseVersion("abc") == null, "非法版本号不应解析成功");
            AssertTrue(PluginUpdateService.IsNewerVersion(new Version(1, 4, 1), current), "补丁版本应视为更新");
            AssertTrue(!PluginUpdateService.IsNewerVersion(new Version(1, 4, 0, 0), current), "相同版本不应视为更新");
            AssertTrue(!PluginUpdateService.IsNewerVersion(new Version(1, 3, 9), current), "旧版本不应视为更新");

            UpdateManifest manifest = new UpdateManifest();
            manifest.Version = "1.5.0";
            manifest.Package = "release/ACT.SubmarineLedger.Plugin.v1.5.0.zip";
            manifest.Sha256 = new string('a', 64);
            manifest.Notes = "修复若干问题";

            UpdateCheckResult check = service.EvaluateManifest(ToJson(manifest), current);
            AssertTrue(check.Success, "更新清单解析失败：" + check.Error);
            AssertTrue(check.IsUpdateAvailable, "较新清单应提示可更新");
            AssertEqual(new Version(1, 5, 0, 0), check.LatestVersion, "最新版本解析错误");
            AssertContains(check.DownloadUrl,
                "raw.githubusercontent.com/shanzimo/ff14-submarine-ledger/main/release/", "主下载地址错误");
            string[] manifestUrls = service.BuildResourceUrls(PluginUpdateService.ManifestPath);
            AssertEqual(7, manifestUrls.Length, "更新源镜像数量错误");
            AssertEqual("https://raw.githubusercontent.com/shanzimo/ff14-submarine-ledger/main/update/latest.json",
                manifestUrls[0], "主更新源地址错误");
            AssertTrue(Array.IndexOf(manifestUrls,
                "https://gcore.jsdelivr.net/gh/shanzimo/ff14-submarine-ledger@main/update/latest.json") > 0,
                "缺少 gcore.jsdelivr.net 备源");
            AssertTrue(Array.IndexOf(manifestUrls,
                "https://testingcf.jsdelivr.net/gh/shanzimo/ff14-submarine-ledger@main/update/latest.json") > 0,
                "缺少 testingcf.jsdelivr.net 备源");
            AssertTrue(Array.IndexOf(manifestUrls,
                "https://cdn.jsdelivr.net/gh/shanzimo/ff14-submarine-ledger@main/update/latest.json") > 0,
                "缺少 cdn.jsdelivr.net 备源");
            AssertTrue(Array.IndexOf(manifestUrls,
                "https://gh-proxy.com/https://raw.githubusercontent.com/shanzimo/ff14-submarine-ledger/main/update/latest.json") > 0,
                "缺少 gh-proxy.com 备源");

            UpdateManifest same = new UpdateManifest();
            same.Version = "1.4.0";
            same.Package = "release/ACT.SubmarineLedger.Plugin.v1.4.0.zip";
            UpdateCheckResult sameCheck = service.EvaluateManifest(ToJson(same), current);
            AssertTrue(sameCheck.Success && !sameCheck.IsUpdateAvailable, "相同版本不应提示更新");
            AssertTrue(!service.EvaluateManifest("{\"version\":\"abc\",\"package\":\"release/x.zip\"}", current).Success,
                "非法版本号清单不应通过校验");
            AssertTrue(!service.EvaluateManifest("not-json", current).Success, "损坏 JSON 不应通过校验");
            UpdateManifest traversal = new UpdateManifest();
            traversal.Version = "1.5.0";
            traversal.Package = "../secret.zip";
            AssertTrue(!service.EvaluateManifest(ToJson(traversal), current).Success,
                "路径穿越的更新包路径不应通过校验");
            UpdateManifest absolute = new UpdateManifest();
            absolute.Version = "1.5.0";
            absolute.Package = "https://example.com/evil.zip";
            AssertTrue(!service.EvaluateManifest(ToJson(absolute), current).Success,
                "绝对地址更新包路径不应通过校验");

            string updateRoot = NewScratch("update-package");
            string assemblyPath = typeof(LedgerController).Assembly.Location;
            Version assemblyVersion = typeof(LedgerController).Assembly.GetName().Version;
            string catalogPath = Path.Combine(updateRoot, "catalog.json");
            File.WriteAllText(catalogPath,
                "{\"Items\":[{\"ItemId\":21792,\"Name\":\"测试物品\",\"ShopPrice\":16}]}",
                new UTF8Encoding(false));

            string packageZip = Path.Combine(updateRoot, "valid.zip");
            CreateZip(packageZip, assemblyPath, catalogPath, null, null);
            string packageSha = PluginUpdateService.ComputeSha256(packageZip);

            UpdateManifest packageManifest = new UpdateManifest();
            packageManifest.Version = assemblyVersion.ToString();
            packageManifest.Package = "release/ACT.SubmarineLedger.Plugin.v1.4.0.zip";
            packageManifest.Sha256 = packageSha;
            packageManifest.Notes = "测试更新";

            UpdateManifest wrongSha = new UpdateManifest();
            wrongSha.Version = assemblyVersion.ToString();
            wrongSha.Package = packageManifest.Package;
            wrongSha.Sha256 = new string('0', 64);
            UpdateDownloadResult badShaResult = service.PreparePackage(packageZip, wrongSha, updateRoot);
            AssertTrue(!badShaResult.Success && badShaResult.Error.IndexOf("SHA-256", StringComparison.Ordinal) >= 0,
                "校验值不一致的更新包不应通过");

            UpdateManifest wrongVersion = new UpdateManifest();
            wrongVersion.Version = "9.9.9.0";
            wrongVersion.Package = packageManifest.Package;
            wrongVersion.Sha256 = packageSha;
            UpdateDownloadResult badVersionResult = service.PreparePackage(packageZip, wrongVersion, updateRoot);
            AssertTrue(!badVersionResult.Success &&
                       badVersionResult.Error.IndexOf("不一致", StringComparison.Ordinal) >= 0,
                "程序集版本不一致的更新包不应通过");

            string badZip = Path.Combine(updateRoot, "bad-entry.zip");
            CreateZip(badZip, assemblyPath, catalogPath, "../evil.txt", "evil");
            UpdateManifest badEntryManifest = new UpdateManifest();
            badEntryManifest.Version = assemblyVersion.ToString();
            badEntryManifest.Package = packageManifest.Package;
            badEntryManifest.Sha256 = PluginUpdateService.ComputeSha256(badZip);
            UpdateDownloadResult badEntryResult = service.PreparePackage(badZip, badEntryManifest, updateRoot);
            AssertTrue(!badEntryResult.Success &&
                       badEntryResult.Error.IndexOf("未允许", StringComparison.Ordinal) >= 0,
                "包含额外条目的更新包不应通过");

            UpdateDownloadResult prepared = service.PreparePackage(packageZip, packageManifest, updateRoot);
            AssertTrue(prepared.Success, "更新包准备失败：" + prepared.Error);
            AssertTrue(File.Exists(prepared.DllPath) && File.Exists(prepared.CatalogPath), "更新暂存文件缺失");

            string pluginDir = Path.Combine(updateRoot, "plugin");
            Directory.CreateDirectory(pluginDir);
            File.WriteAllText(Path.Combine(pluginDir, "ACT.SubmarineLedger.dll"), "old-dll");
            File.WriteAllText(Path.Combine(pluginDir, "item-catalog.json"), "{}");
            UpdateApplyResult apply = service.ApplyStagedUpdate(prepared, pluginDir);
            AssertTrue(apply.Success, "应用更新失败：" + apply.Error);
            AssertEqual(PluginUpdateService.ComputeSha256(assemblyPath),
                PluginUpdateService.ComputeSha256(Path.Combine(pluginDir, "ACT.SubmarineLedger.dll")),
                "更新后插件 DLL 与更新包不一致");
            AssertContains(File.ReadAllText(Path.Combine(pluginDir, "item-catalog.json")), "测试物品",
                "更新后物品目录未替换");
            AssertTrue(!File.Exists(Path.Combine(pluginDir, "ACT.SubmarineLedger.dll.bak")),
                "更新后备份文件未清理");
        }

        private static void TestUpdateUiAndDeferredScript()
        {
            UpdateDownloadResult staged = new UpdateDownloadResult();
            staged.Success = true;
            staged.DllPath = "C:\\暂存目录\\O'Brien\\ACT.SubmarineLedger.dll";
            staged.CatalogPath = "C:\\暂存目录\\O'Brien\\item-catalog.json";
            string script = PluginUpdateService.BuildDeferredApplyScript(staged,
                "D:\\插件目录\\It's", 4321, "C:\\Program Files\\ACT\\Advanced Combat Tracker.exe");
            AssertContains(script, "Get-Process -Id 4321", "延迟更新脚本缺少进程等待");
            AssertContains(script, "O''Brien", "延迟更新脚本未转义暂存路径单引号");
            AssertContains(script, "It''s", "延迟更新脚本未转义插件目录单引号");
            AssertContains(script, "Start-Process -FilePath 'C:\\Program Files\\ACT\\Advanced Combat Tracker.exe'",
                "延迟更新脚本缺少重启命令");
            string encoded = PluginUpdateService.EncodePowerShellCommand(script);
            AssertEqual(script, Encoding.Unicode.GetString(Convert.FromBase64String(encoded)),
                "延迟更新脚本编码往返不一致");

            string directory = NewScratch("ui-update");
            string pluginDirectory = Path.Combine(directory, "plugin");
            Directory.CreateDirectory(pluginDirectory);
            LedgerController controller = new LedgerController(Path.Combine(directory, "data"),
                Path.Combine(pluginDirectory, "item-catalog.json"));
            AssertEqual(pluginDirectory, controller.PluginDirectory, "控制器未解析插件目录");
            AssertTrue(controller.CurrentVersion != null, "控制器未提供当前版本");

            using (Form host = new Form())
            {
                host.ClientSize = new Size(960, 720);
                host.ShowInTaskbar = false;
                host.Opacity = 0D;
                using (LedgerPage page = new LedgerPage(controller))
                {
                    page.Dock = DockStyle.Fill;
                    host.Controls.Add(page);
                    host.Show();
                    Application.DoEvents();

                    StatusStrip strip = FindControl<StatusStrip>(page, "StatusStrip");
                    AssertTrue(strip != null, "未找到状态栏");
                    ToolStripItem updateItem = null;
                    foreach (ToolStripItem item in strip.Items)
                    {
                        if (item.Name == "CheckUpdateButton")
                        {
                            updateItem = item;
                            break;
                        }
                    }
                    AssertTrue(updateItem != null, "未找到检查更新入口");
                    AssertTrue(updateItem.Visible, "检查更新入口不可见");
                    AssertEqual("检查更新", updateItem.Text, "检查更新入口文字错误");
                    AssertTrue(updateItem.Bounds.Left >= 0 && updateItem.Bounds.Right <= strip.ClientSize.Width,
                        "检查更新入口超出状态栏");
                    int requiredWidth = TextRenderer.MeasureText(updateItem.Text, updateItem.Font).Width + 8;
                    AssertTrue(requiredWidth <= updateItem.Bounds.Width,
                        "检查更新入口文字空间不足，需要 " + requiredWidth + "，实际 " + updateItem.Bounds.Width);

                    ToolStripItem versionItem = null;
                    foreach (ToolStripItem item in strip.Items)
                    {
                        if (item.Name == "VersionLabel")
                        {
                            versionItem = item;
                            break;
                        }
                    }
                    AssertTrue(versionItem != null && versionItem.Visible, "未找到界面版本号");
                    AssertEqual("v" + controller.CurrentVersion.Major + "." + controller.CurrentVersion.Minor + "." +
                        controller.CurrentVersion.Build, versionItem.Text, "界面版本号与程序集版本不一致");
                    AssertTrue(versionItem.Bounds.Left >= 0 && versionItem.Bounds.Right <= strip.ClientSize.Width,
                        "版本号超出状态栏");
                }
            }
        }

        private static void TestRevenueAnalytics()
        {
            List<DisplayLootRow> rows = new List<DisplayLootRow>
            {
                new DisplayLootRow
                {
                    VoyageId = "v1", CollectedAt = new DateTime(2026, 12, 14, 10, 0, 0),
                    ItemId = 100, ItemName = "草莓", IsHq = false, Quantity = 2, TotalPrice = 300, ShopTotalPrice = 40
                },
                new DisplayLootRow
                {
                    VoyageId = "v1", CollectedAt = new DateTime(2026, 12, 14, 10, 0, 0),
                    ItemId = 200, ItemName = "奶油", IsHq = true, Quantity = 1, TotalPrice = 500, ShopTotalPrice = 30
                },
                new DisplayLootRow
                {
                    VoyageId = "v2", CollectedAt = new DateTime(2026, 12, 16, 9, 0, 0),
                    ItemId = 100, ItemName = "草莓", IsHq = false, Quantity = 3, TotalPrice = 450, ShopTotalPrice = 50
                },
                new DisplayLootRow
                {
                    VoyageId = "v2", CollectedAt = new DateTime(2026, 12, 16, 9, 0, 0),
                    ItemId = 300, ItemName = "仅回收", IsHq = false, Quantity = 1, TotalPrice = null, ShopTotalPrice = 24
                },
                new DisplayLootRow
                {
                    VoyageId = "v3", CollectedAt = new DateTime(2026, 12, 16, 9, 0, 0),
                    ItemId = 400, ItemName = "仅市场", IsHq = false, Quantity = 4, TotalPrice = 999, ShopTotalPrice = null
                }
            };

            List<ItemRevenueRank> ranking = LedgerAnalytics.BuildItemRanking(rows, 0);
            AssertEqual(3, ranking.Count, "看板排行应只统计有商店回收价的物品并区分 NQ/HQ");
            AssertEqual((uint)100, ranking[0].ItemId, "排行第一名物品错误");
            AssertEqual(5L, ranking[0].Quantity, "同物品 NQ 数量未合并");
            AssertEqual(90L, ranking[0].ShopGil, "同物品 NQ 商店回收未合并");
            AssertEqual(2, ranking[0].RowCount, "排行条目计数错误");
            AssertEqual((uint)200, ranking[1].ItemId, "排行第二名物品错误");
            AssertEqual(30L, ranking[1].ShopGil, "排行第二名商店回收错误");
            AssertEqual((uint)300, ranking[2].ItemId, "只有商店回收价的物品也应进入排行");
            AssertEqual(24L, ranking[2].ShopGil, "仅商店回收物品金额错误");
            AssertEqual(1, LedgerAnalytics.BuildItemRanking(rows, 1).Count, "排行 TopN 截断失败");

            List<DailyRevenuePoint> trend = LedgerAnalytics.BuildCumulativeTrend(rows, 30);
            AssertEqual(3, trend.Count, "趋势应按自然日补齐空档");
            AssertEqual(new DateTime(2026, 12, 14), trend[0].Date, "趋势首日错误");
            AssertEqual(70L, trend[0].DayGil, "趋势首日当日商店回收错误");
            AssertEqual(70L, trend[0].CumulativeGil, "趋势首日商店回收累计错误");
            AssertEqual(new DateTime(2026, 12, 15), trend[1].Date, "趋势中间日应补齐");
            AssertEqual(0L, trend[1].DayGil, "趋势空档日当日回收应为零");
            AssertEqual(70L, trend[1].CumulativeGil, "趋势空档日商店回收累计应持平");
            AssertEqual(74L, trend[2].DayGil, "趋势末日当日商店回收错误");
            AssertEqual(144L, trend[2].CumulativeGil, "趋势末日商店回收累计错误");

            List<DailyRevenuePoint> coarse = LedgerAnalytics.BuildCumulativeTrend(rows, 2);
            AssertTrue(coarse.Count <= 2, "趋势合并后点数不应超过上限");
            AssertEqual(144L, coarse[coarse.Count - 1].CumulativeGil, "合并后商店回收累计总额应保持一致");
            AssertEqual(0, LedgerAnalytics.BuildCumulativeTrend(new List<DisplayLootRow>(), 10).Count,
                "无数据时趋势应为空");
            List<DisplayLootRow> marketOnlyRows = new List<DisplayLootRow>
            {
                new DisplayLootRow
                {
                    ItemId = 400, ItemName = "仅市场", Quantity = 4,
                    CollectedAt = new DateTime(2026, 12, 16), TotalPrice = 999, ShopTotalPrice = null
                }
            };
            AssertEqual(0, LedgerAnalytics.BuildCumulativeTrend(marketOnlyRows, 10).Count,
                "只有市场价时商店回收趋势应为空");
            AssertEqual(0, LedgerAnalytics.BuildItemRanking(marketOnlyRows, 5).Count,
                "只有市场价的物品不应进入商店回收排行");
            AssertEqual(0, LedgerAnalytics.BuildItemRanking(null, 5).Count, "空输入排行应为空");

            List<DisplayLootRow> overflowRows = new List<DisplayLootRow>
            {
                new DisplayLootRow
                {
                    ItemId = 1, ItemName = "大额", Quantity = 1,
                    CollectedAt = new DateTime(2026, 12, 18), ShopTotalPrice = long.MaxValue
                },
                new DisplayLootRow
                {
                    ItemId = 1, ItemName = "大额", Quantity = 1,
                    CollectedAt = new DateTime(2026, 12, 18), ShopTotalPrice = 1
                }
            };
            AssertEqual(long.MaxValue, LedgerAnalytics.BuildItemRanking(overflowRows, 5)[0].ShopGil,
                "排行商店回收金额溢出应封顶");
            AssertEqual(long.MaxValue, LedgerAnalytics.BuildCumulativeTrend(overflowRows, 5)[0].CumulativeGil,
                "趋势商店回收金额溢出应封顶");
        }

        private static void TestRangeResolutionAndFilter()
        {
            DateTime today = new DateTime(2026, 12, 16); // 周三
            DateTime? from;
            DateTime? to;
            string label;
            LedgerRangeOptions.Resolve(LedgerRangeOptions.Today, today, today, out from, out to, out label);
            AssertEqual(today, from.Value, "今天起始错误");
            AssertEqual(today.AddDays(1), to.Value, "今天结束错误");
            LedgerRangeOptions.Resolve(LedgerRangeOptions.ThisWeek, today, today, out from, out to, out label);
            AssertEqual(new DateTime(2026, 12, 14), from.Value, "本周应从周一开始");
            AssertEqual(new DateTime(2026, 12, 21), to.Value, "本周应到下周一边界");
            LedgerRangeOptions.Resolve(LedgerRangeOptions.ThisMonth, today, today, out from, out to, out label);
            AssertEqual(new DateTime(2026, 12, 1), from.Value, "本月起始错误");
            AssertEqual(new DateTime(2027, 1, 1), to.Value, "本月结束边界错误");
            LedgerRangeOptions.Resolve(LedgerRangeOptions.Last7Days, today, today, out from, out to, out label);
            AssertEqual(new DateTime(2026, 12, 10), from.Value, "近 7 天起始错误");
            LedgerRangeOptions.Resolve(LedgerRangeOptions.Last30Days, today, today, out from, out to, out label);
            AssertEqual(new DateTime(2026, 11, 17), from.Value, "近 30 天起始错误");
            LedgerRangeOptions.Resolve(LedgerRangeOptions.All, today, today, out from, out to, out label);
            AssertTrue(!from.HasValue && !to.HasValue, "全部时间不应限制边界");
            AssertEqual(7, LedgerRangeOptions.Labels.Length, "时间范围选项数量错误");
            AssertEqual("指定日期", LedgerRangeOptions.Labels[LedgerRangeOptions.SpecificDate], "指定日期选项索引错误");

            string directory = NewScratch("range-filter");
            LedgerStore store = new LedgerStore(Path.Combine(directory, "voyages.json"));
            AddVoyageWithLoot(store, new DateTime(2026, 12, 16, 9, 0, 0), "today", 21792, 1, false, "今日艇");
            AddVoyageWithLoot(store, new DateTime(2026, 12, 14, 9, 0, 0), "monday", 21793, 1, false, "本周艇");
            AddVoyageWithLoot(store, new DateTime(2026, 12, 13, 23, 0, 0), "sunday", 21794, 1, false, "上周艇");
            AddVoyageWithLoot(store, new DateTime(2026, 11, 30, 9, 0, 0), "lastmonth", 21795, 1, false, "上月艇");
            LedgerController controller = new LedgerController(directory, string.Empty);

            LedgerRangeOptions.Resolve(LedgerRangeOptions.ThisWeek, today, today, out from, out to, out label);
            List<DisplayLootRow> weekRows = controller.GetDisplayRows(from, to, string.Empty);
            AssertEqual(2, weekRows.Count, "本周筛选结果错误");
            AssertTrue(weekRows.Any(delegate(DisplayLootRow row) { return row.ItemId == 21792; }), "本周缺少今天记录");
            AssertTrue(weekRows.Any(delegate(DisplayLootRow row) { return row.ItemId == 21793; }), "本周缺少周一记录");
            AssertTrue(!weekRows.Any(delegate(DisplayLootRow row) { return row.ItemId == 21794 || row.ItemId == 21795; }),
                "本周不应包含上周或上月记录");

            LedgerRangeOptions.Resolve(LedgerRangeOptions.ThisMonth, today, today, out from, out to, out label);
            List<DisplayLootRow> monthRows = controller.GetDisplayRows(from, to, string.Empty);
            AssertEqual(3, monthRows.Count, "本月筛选结果错误");
            AssertTrue(!monthRows.Any(delegate(DisplayLootRow row) { return row.ItemId == 21795; }),
                "本月不应包含上月记录");

            LedgerRangeOptions.Resolve(LedgerRangeOptions.Today, today, today, out from, out to, out label);
            AssertEqual(1, controller.GetDisplayRows(from, to, string.Empty).Count, "今天筛选结果错误");
        }

        private static void TestReportCsv()
        {
            string directory = NewScratch("report-csv");
            string path = Path.Combine(directory, "报表.csv");
            List<DisplayLootRow> rows = new List<DisplayLootRow>
            {
                new DisplayLootRow
                {
                    VoyageId = "v1", CollectedAt = new DateTime(2026, 12, 16, 8, 30, 0),
                    SubmarineName = "测试艇", SubmarineSlot = 1, SectorId = 12,
                    ItemId = 21792, ItemName = "草莓,\"蛋糕\"", Quantity = 3, IsHq = false,
                    ShopUnitPrice = 16, ShopTotalPrice = 48, UnitPrice = 100, TotalPrice = 300,
                    PriceSource = "手动,测试", PriceUpdatedAt = new DateTime(2026, 12, 16, 9, 0, 0)
                },
                new DisplayLootRow
                {
                    VoyageId = "v2", CollectedAt = new DateTime(2026, 12, 17, 8, 30, 0),
                    SubmarineName = "测试艇", SubmarineSlot = 1, SectorId = 13,
                    ItemId = 21793, ItemName = "奶油", Quantity = 1, IsHq = true,
                    UnitPrice = 200, TotalPrice = 200, PriceSource = "U价·陆行鸟"
                },
                new DisplayLootRow
                {
                    VoyageId = "v3", CollectedAt = new DateTime(2026, 12, 16, 9, 0, 0),
                    SubmarineName = "测试艇", SubmarineSlot = 1, SectorId = 12,
                    ItemId = 21794, ItemName = "待估价物品", Quantity = 4, IsHq = false,
                    PriceSource = "暂无价格"
                }
            };
            LedgerController controller = new LedgerController(directory, string.Empty);
            controller.ExportReportCsv(path, rows, "本周 12-14 ~ 12-20");
            byte[] bytes = File.ReadAllBytes(path);
            AssertTrue(bytes.Length > 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF,
                "收益报表应包含 UTF-8 BOM");
            string csv = File.ReadAllText(path, Encoding.UTF8);
            AssertContains(csv, "统计范围,本周 12-14 ~ 12-20", "收益报表缺少统计范围");
            AssertContains(csv, "【收成总览】", "收益报表缺少总览段");
            AssertContains(csv, "收艇次数,3", "收益报表收艇次数错误");
            AssertContains(csv, "物品明细条数,3", "收益报表明细条数错误");
            AssertContains(csv, "商店回收(Gil),48", "收益报表商店回收错误");
            AssertContains(csv, "无商店回收价条数,2", "收益报表无商店回收价条数错误");
            AssertTrue(!csv.Contains("市场估值(Gil)"), "收益报表不应再输出市场估值列");
            AssertContains(csv, "【物品回收排行】", "收益报表缺少排行段");
            AssertContains(csv, "排名,物品ID,物品名称,品质,数量,商店回收(Gil),回收占比", "收益报表排行表头错误");
            AssertContains(csv, "1,21792,\"草莓,\"\"蛋糕\"\"\",NQ,3,48,100.0%", "收益报表排行内容或转义错误");
            AssertTrue(!csv.Contains("21793,奶油,HQ") && !csv.Contains("21794,待估价物品,NQ"), "无商店回收价物品不应进入排行");
            AssertContains(csv, "【每日商店回收趋势】", "收益报表缺少趋势段");
            AssertContains(csv, "日期,当日商店回收(Gil),累计商店回收(Gil)", "收益报表趋势表头错误");
            AssertContains(csv, "2026-12-16,48,48", "收益报表趋势首日错误");
            AssertTrue(!csv.Contains("2026-12-17,0"), "无商店回收价的日期不应生成趋势行");
            AssertContains(csv, "【收艇明细】", "收益报表缺少明细段");
            AssertContains(csv, "\"手动,测试\"", "收益报表明细未转义价格来源");
            AssertContains(csv, "待估价物品", "收益报表明细缺少未估价条目");
        }

        private static void TestDashboardViewAndRangeUi()
        {
            string directory = NewScratch("ui-dashboard");
            string catalogPath = Path.Combine(directory, "catalog.json");
            ItemCatalogData catalog = new ItemCatalogData();
            catalog.Items.Add(new ItemNameRecord { ItemId = 21792, Name = "今日果", ShopPrice = 10 });
            catalog.Items.Add(new ItemNameRecord { ItemId = 21793, Name = "本周果", ShopPrice = 20 });
            catalog.Items.Add(new ItemNameRecord { ItemId = 21794, Name = "月内果", ShopPrice = 5 });
            WriteJson(catalogPath, catalog);
            LedgerStore store = new LedgerStore(Path.Combine(directory, "voyages.json"));
            DateTime today = DateTime.Today;
            AddVoyageWithLoot(store, today.AddHours(9), "dashboard-today", 21792, 2, false, "今日艇");
            AddVoyageWithLoot(store, today.AddDays(-3).AddHours(9), "dashboard-week", 21793, 1, false, "本周艇");
            AddVoyageWithLoot(store, today.AddDays(-20).AddHours(9), "dashboard-month", 21794, 5, false, "月内艇");

            LedgerController controller = new LedgerController(directory, catalogPath);
            PluginSettings settings = controller.GetSettings();
            settings.AutoPriceEnabled = false;
            controller.SaveSettings(settings);
            controller.SetManualPrice(21792, false, 100);
            controller.SetManualPrice(21793, false, 200);

            using (Form host = new Form())
            {
                host.ClientSize = new Size(1280, 720);
                host.ShowInTaskbar = false;
                host.Opacity = 0D;
                using (LedgerPage page = new LedgerPage(controller))
                {
                    page.Dock = DockStyle.Fill;
                    host.Controls.Add(page);
                    host.Show();
                    Application.DoEvents();

                    ComboBox range = FindControl<ComboBox>(page, "RangeInput");
                    DataGridView grid = FindControl<DataGridView>(page, "LedgerGrid");
                    LedgerViewTabs tabs = FindControl<LedgerViewTabs>(page, "ViewTabs");
                    LedgerDashboardView dashboard = FindControl<LedgerDashboardView>(page, "DashboardView");
                    Button export = FindControl<Button>(page, "ExportButton");
                    AssertTrue(range != null && grid != null && tabs != null && dashboard != null && export != null,
                        "收益看板相关控件未完整创建");
                    AssertEqual(7, range.Items.Count, "时间范围选项数量错误");
                    AssertEqual("本周", range.Items[LedgerRangeOptions.ThisWeek].ToString(), "缺少本周选项");
                    AssertEqual("本月", range.Items[LedgerRangeOptions.ThisMonth].ToString(), "缺少本月选项");
                    AssertEqual(LedgerRangeOptions.SpecificDate, range.Items.Count - 1, "指定日期应位于选项末尾");

                    AssertEqual(3, grid.Rows.Count, "默认全部时间明细数量错误");
                    AssertTrue(grid.Visible && !dashboard.Visible, "默认应显示收艇明细");
                    AssertEqual("导出当前明细", export.Text, "默认导出按钮文字错误");

                    tabs.SelectedIndex = 1;
                    Application.DoEvents();
                    AssertTrue(!grid.Visible && dashboard.Visible, "切换到看板后未显示收益看板");
                    AssertEqual("导出收益报表", export.Text, "看板视图导出按钮文字错误");
                    Label gilSummary = FindControl<Label>(page, "GilSummary");
                    Label shopSummary = FindControl<Label>(page, "ShopSummary");
                    Label unpricedSummary = FindControl<Label>(page, "UnpricedSummary");
                    AssertTrue(gilSummary != null && gilSummary.Width <= 1, "看板视图不应显示市场估值汇总");
                    AssertTrue(shopSummary != null && shopSummary.Visible && shopSummary.Width > 50,
                        "看板视图应保留商店回收汇总");
                    AssertTrue(unpricedSummary != null && unpricedSummary.Text.IndexOf("无回收价", StringComparison.Ordinal) >= 0,
                        "看板视图汇总条未切换为无回收价条数");
                    AssertEqual(3, dashboard.Ranking.Count, "看板排行未包含全部有商店回收价的物品");
                    AssertTrue(dashboard.Trend.Count >= 1, "看板趋势为空");
                    AssertEqual(65L, dashboard.Trend[dashboard.Trend.Count - 1].CumulativeGil,
                        "看板趋势商店回收累计错误");
                    long rankingShopTotal = 0;
                    bool hasShopOnlyItem = false;
                    for (int index = 0; index < dashboard.Ranking.Count; index++)
                    {
                        rankingShopTotal += dashboard.Ranking[index].ShopGil;
                        if (dashboard.Ranking[index].ItemId == 21794 && dashboard.Ranking[index].ShopGil == 25)
                            hasShopOnlyItem = true;
                    }
                    AssertEqual(65L, rankingShopTotal, "看板排行商店回收合计错误");
                    AssertTrue(hasShopOnlyItem, "只有商店回收价的物品未显示在看板排行");

                    range.SelectedIndex = LedgerRangeOptions.Today;
                    Application.DoEvents();
                    AssertEqual(1, grid.Rows.Count, "今天筛选应只保留 1 条记录");
                    AssertEqual((uint)21792, ((DisplayLootRow)grid.Rows[0].Tag).ItemId, "今天筛选记录错误");
                    AssertTrue(dashboard.Ranking.Count == 1 && dashboard.Ranking[0].ItemId == 21792,
                        "看板排行未跟随今天筛选更新");
                    AssertEqual(20L, dashboard.Trend[dashboard.Trend.Count - 1].CumulativeGil,
                        "看板趋势未跟随筛选更新");
                    AssertEqual(20L, dashboard.Ranking[0].ShopGil, "看板排行商店回收未跟随筛选更新");

                    DateTime? weekFrom;
                    DateTime? weekTo;
                    string weekLabel;
                    LedgerRangeOptions.Resolve(LedgerRangeOptions.ThisWeek, today, today,
                        out weekFrom, out weekTo, out weekLabel);
                    range.SelectedIndex = LedgerRangeOptions.ThisWeek;
                    Application.DoEvents();
                    AssertTrue(grid.Rows.Count >= 1 && grid.Rows.Count <= 3, "本周筛选结果数量异常");
                    for (int index = 0; index < grid.Rows.Count; index++)
                    {
                        DateTime collectedAt = ((DisplayLootRow)grid.Rows[index].Tag).CollectedAt;
                        AssertTrue(collectedAt >= weekFrom.Value && collectedAt < weekTo.Value, "本周筛选包含范围外记录");
                    }

                    range.SelectedIndex = LedgerRangeOptions.ThisMonth;
                    Application.DoEvents();
                    DateTime monthStart = new DateTime(today.Year, today.Month, 1);
                    DateTime nextMonth = monthStart.AddMonths(1);
                    AssertTrue(grid.Rows.Count >= 1, "本月筛选不应为空");
                    for (int index = 0; index < grid.Rows.Count; index++)
                    {
                        DateTime collectedAt = ((DisplayLootRow)grid.Rows[index].Tag).CollectedAt;
                        AssertTrue(collectedAt >= monthStart && collectedAt < nextMonth, "本月筛选包含范围外记录");
                    }
                    List<DisplayLootRow> monthRows = controller.GetDisplayRows(monthStart, nextMonth, string.Empty);
                    AssertEqual(monthRows.Count, grid.Rows.Count, "本月筛选与控制器结果不一致");
                    AssertEqual(monthRows.Count, dashboard.Ranking.Count, "看板排行数量应等于本月有价格物品种类");
                    long expectedMonthShop = 0;
                    for (int index = 0; index < monthRows.Count; index++)
                        expectedMonthShop += monthRows[index].ShopTotalPrice ?? 0L;
                    AssertEqual(expectedMonthShop, dashboard.Trend[dashboard.Trend.Count - 1].CumulativeGil,
                        "本月看板趋势商店回收累计错误");

                    tabs.SelectedIndex = 0;
                    Application.DoEvents();
                    AssertTrue(grid.Visible && !dashboard.Visible, "切回明细后表格未恢复");
                    AssertEqual("导出当前明细", export.Text, "切回明细后导出按钮文字错误");
                    AssertTrue(gilSummary.Width > 50, "切回明细后市场估值汇总未恢复");
                    AssertTrue(unpricedSummary.Text.IndexOf("待估价", StringComparison.Ordinal) >= 0,
                        "切回明细后汇总条未恢复待估价");

                    host.ClientSize = new Size(640, 480);
                    host.PerformLayout();
                    Application.DoEvents();
                    tabs.SelectedIndex = 1;
                    Application.DoEvents();
                    AssertTrue(dashboard.Visible && dashboard.Width > 0 && dashboard.Height > 0, "窄窗口下看板未正常布局");
                }
            }
        }

        private static string ToJson<T>(T value)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(T));
                serializer.WriteObject(stream, value);
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        private static void CreateZip(string zipPath, string dllPath, string catalogPath,
            string extraEntryName, string extraContent)
        {
            using (FileStream stream = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                AddZipFile(archive, "ACT.SubmarineLedger.dll", dllPath);
                AddZipFile(archive, "item-catalog.json", catalogPath);
                if (!string.IsNullOrEmpty(extraEntryName))
                {
                    ZipArchiveEntry extra = archive.CreateEntry(extraEntryName);
                    using (Stream output = extra.Open())
                    {
                        byte[] content = Encoding.UTF8.GetBytes(extraContent ?? "extra");
                        output.Write(content, 0, content.Length);
                    }
                }
            }
        }

        private static void AddZipFile(ZipArchive archive, string entryName, string sourcePath)
        {
            ZipArchiveEntry entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
            using (Stream output = entry.Open())
            using (FileStream input = File.OpenRead(sourcePath))
                input.CopyTo(output);
        }

        private static void AssertControlInside(Control page, Control control, string context)
        {
            AssertTrue(control != null, context + " 控件不存在");
            Point location = page.PointToClient(control.PointToScreen(Point.Empty));
            AssertTrue(location.X >= 0 && location.Y >= 0 &&
                location.X + control.Width <= page.ClientSize.Width &&
                location.Y + control.Height <= page.ClientSize.Height,
                context + " 超出可视区域：" + new Rectangle(location, control.Size).ToString());
        }

        private static void AssertTextFits(Control control, int extraWidth, string context)
        {
            int required = TextRenderer.MeasureText(control.Text, control.Font).Width + extraWidth;
            AssertTrue(required <= control.ClientSize.Width,
                context + " 文字空间不足，需要 " + required + "，实际 " + control.ClientSize.Width);
        }

        private static T FindControl<T>(Control parent, string name) where T : Control
        {
            foreach (Control child in parent.Controls)
            {
                T match = child as T;
                if (match != null && child.Name == name)
                    return match;
                T nested = FindControl<T>(child, name);
                if (nested != null)
                    return nested;
            }
            return null;
        }

        private static void AddVoyageWithLoot(LedgerStore store, DateTime collectedAt, string hash,
            uint itemId, ushort quantity, bool isHq, string submarineName)
        {
            VoyageRecord voyage = NewVoyage(collectedAt, hash);
            voyage.SubmarineName = submarineName;
            SectorRecord sector = new SectorRecord();
            sector.SectorId = 12;
            sector.Items.Add(new LootItemRecord { ItemId = itemId, Quantity = quantity, IsHq = isHq });
            voyage.Sectors.Add(sector);
            bool duplicate;
            AssertTrue(store.AddVoyage(voyage, out duplicate), "测试收艇记录写入失败：" + hash);
            AssertTrue(!duplicate, "测试收艇记录不应重复：" + hash);
        }

        private static VoyageRecord NewVoyage(DateTime collectedAt, string hash)
        {
            VoyageRecord voyage = new VoyageRecord();
            voyage.CollectedAt = collectedAt;
            voyage.PacketHash = hash;
            return voyage;
        }

        private static byte[] CreateResult(int sectorCount)
        {
            byte[] message = new byte[SubmarinePacketParser.ExplorationMessageSize];
            SetUInt16(message, 0x12, 0x02C3);
            SetUInt16(message, SubmarinePacketParser.MessageHeaderSize, 250);
            SetUInt16(message, SubmarinePacketParser.MessageHeaderSize + 2, 120);
            for (int index = 0; index < sectorCount; index++)
            {
                FillSector(message, index, (byte)(index + 1),
                    (uint)(1000 + index * 10), (ushort)(2 + index), 0,
                    (uint)(2000 + index * 10), (ushort)(3 + index), 1);
            }
            return message;
        }

        private static void FillSector(byte[] message, int index, byte sectorId,
            uint primaryItemId, ushort primaryQuantity, byte primaryHq,
            uint additionalItemId, ushort additionalQuantity, byte additionalHq)
        {
            int offset = SectorOffset(index);
            message[offset] = sectorId;
            message[offset + 1] = 200;
            message[offset + 2] = 0;
            message[offset + 3] = 0;
            message[offset + 5] = 0;
            SetUInt32(message, offset + 0x0C, 12345);
            SetUInt32(message, offset + 0x10, primaryItemId);
            SetUInt32(message, offset + 0x14, additionalItemId);
            SetUInt16(message, offset + 0x18, primaryQuantity);
            SetUInt16(message, offset + 0x1A, additionalQuantity);
            message[offset + 0x1C] = primaryHq;
            message[offset + 0x1D] = additionalHq;
        }

        private static byte[] CreateStatus(DateTime[] returnTimes)
        {
            byte[] message = new byte[SubmarinePacketParser.StatusMessageSize];
            SetUInt16(message, 0x12, 0x0150);
            for (int index = 0; index < returnTimes.Length; index++)
            {
                int offset = SubmarinePacketParser.MessageHeaderSize + index * 0x3C;
                SetUInt16(message, offset + 0x02, (ushort)(50 + index));
                SetUInt32(message, offset + 0x04, (uint)(100000 + index));
                SetUInt32(message, offset + 0x08, ToUnix(returnTimes[index]));
                byte[] name = Encoding.UTF8.GetBytes("测试潜艇" + (index + 1));
                Array.Copy(name, 0, message, offset + 0x16, name.Length);
            }
            return message;
        }

        private static void SetEntryStatus(byte[] message, int index, ushort status)
        {
            int offset = SubmarinePacketParser.MessageHeaderSize + index * 0x3C;
            SetUInt16(message, offset, status);
        }

        private static void MarkReturned(byte[] message, int index, string name)
        {
            int offset = SubmarinePacketParser.MessageHeaderSize + index * 0x3C;
            SetEntryStatus(message, index, 1);
            SetUInt32(message, offset + 0x08, 0);
            for (int i = 0; i < 20; i++)
                message[offset + 0x16 + i] = 0;
            byte[] utf8 = Encoding.UTF8.GetBytes(name);
            Array.Copy(utf8, 0, message, offset + 0x16, Math.Min(utf8.Length, 20));
        }

        private static uint ToUnix(DateTime local)
        {
            DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            return (uint)(local.ToUniversalTime() - epoch).TotalSeconds;
        }

        private static int SectorOffset(int index)
        {
            return SubmarinePacketParser.MessageHeaderSize + 0x04 + index * 0x38;
        }

        private static void SetUInt16(byte[] buffer, int offset, ushort value)
        {
            buffer[offset] = (byte)(value & 0xFF);
            buffer[offset + 1] = (byte)((value >> 8) & 0xFF);
        }

        private static void SetUInt32(byte[] buffer, int offset, uint value)
        {
            buffer[offset] = (byte)(value & 0xFF);
            buffer[offset + 1] = (byte)((value >> 8) & 0xFF);
            buffer[offset + 2] = (byte)((value >> 16) & 0xFF);
            buffer[offset + 3] = (byte)((value >> 24) & 0xFF);
        }

        private static string NewScratch(string name)
        {
            string path = Path.Combine(_scratchRoot, name);
            Directory.CreateDirectory(path);
            return path;
        }

        private static void WriteJson<T>(string path, T value)
        {
            using (FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(T));
                serializer.WriteObject(stream, value);
            }
        }

        private static void AssertTrue(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }

        private static void AssertEqual<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new InvalidOperationException(message + "。期望：" + expected + "，实际：" + actual);
        }

        private static void AssertContains(string source, string expectedPart, string message)
        {
            if (source == null || source.IndexOf(expectedPart, StringComparison.Ordinal) < 0)
                throw new InvalidOperationException(message + "。未找到：" + expectedPart);
        }
    }
}
