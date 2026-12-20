using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ACT.SubmarineLedger.Capture;
using ACT.SubmarineLedger.Models;
using ACT.SubmarineLedger.Services;
using ACT.SubmarineLedger.Storage;

namespace ACT.SubmarineLedger
{
    public sealed class LedgerSummary
    {
        public int VoyageCount { get; set; }
        public int LootRowCount { get; set; }
        public long TotalEstimatedGil { get; set; }
        public long TotalShopGil { get; set; }
        public int UnpricedRowCount { get; set; }
        public int ShopUnpricedRowCount { get; set; }
        public bool HasOverflow { get; set; }
        public bool HasShopOverflow { get; set; }
    }

    public sealed class LedgerController
    {
        public event EventHandler Changed;
        public event EventHandler PricesChanged;
        public event Action<string> StatusChanged;

        private readonly SubmarineCaptureEngine _captureEngine = new SubmarineCaptureEngine();
        private readonly UniversalisPriceService _priceService = new UniversalisPriceService();
        private readonly PluginUpdateService _updateService = new PluginUpdateService();
        private readonly LedgerStore _ledgerStore;
        private readonly PriceBook _priceBook;
        private readonly SettingsStore _settingsStore;
        private readonly ItemCatalog _itemCatalog;
        private int _refreshing;

        public string DataDirectory { get; private set; }

        public string PluginDirectory { get; private set; }

        public LedgerController(string dataDirectory, string bundledCatalogPath)
        {
            DataDirectory = dataDirectory;
            PluginDirectory = string.IsNullOrWhiteSpace(bundledCatalogPath)
                ? string.Empty
                : (Path.GetDirectoryName(bundledCatalogPath) ?? string.Empty);
            Directory.CreateDirectory(dataDirectory);
            _ledgerStore = new LedgerStore(Path.Combine(dataDirectory, "voyages.json"));
            _priceBook = new PriceBook(Path.Combine(dataDirectory, "prices.json"));
            _settingsStore = new SettingsStore(Path.Combine(dataDirectory, "settings.json"));
            _itemCatalog = new ItemCatalog(bundledCatalogPath, Path.Combine(dataDirectory, "item-names.json"));
            _captureEngine.IdentityResolved += OnIdentityResolved;
        }

        public PluginSettings GetSettings()
        {
            return _settingsStore.Get();
        }

        public void SaveSettings(PluginSettings settings)
        {
            ValidateSettings(settings);
            _settingsStore.Save(settings);
            RaiseStatus("设置已保存");
        }

        public void ProcessNetworkMessage(byte[] message)
        {
            PluginSettings settings = _settingsStore.Get();
            CaptureOutcome outcome = _captureEngine.ProcessMessage(message, settings, DateTime.Now);
            if (outcome.Kind == CaptureOutcomeKind.None)
                return;

            if (settings.DiagnosticsEnabled && outcome.RawMessage != null)
                SaveDiagnostic(outcome);

            if (outcome.Kind == CaptureOutcomeKind.VoyageCaptured)
            {
                bool isDuplicate;
                bool added = _ledgerStore.AddVoyage(outcome.Voyage, out isDuplicate);
                if (added)
                {
                    RaiseStatus(outcome.Message + "，已写入账本");
                    RaiseChanged();
                    if (settings.AutoPriceEnabled)
                        QueuePriceRefresh(false);
                }
                else if (isDuplicate)
                {
                    RaiseStatus("检测到 10 分钟内的重复收艇包，已跳过");
                }
                return;
            }

            RaiseStatus(outcome.Message);
        }

        private void OnIdentityResolved(VoyageRecord voyage)
        {
            if (voyage == null)
                return;
            if (!_ledgerStore.UpdateIdentity(voyage.Id, voyage.SubmarineName, voyage.SubmarineSlot,
                    voyage.RegisterTime, voyage.IdentitySource))
                return;
            RaiseStatus("已识别艇名：" + voyage.SubmarineName);
            RaiseChanged();
        }

        public List<DisplayLootRow> GetDisplayRows(DateTime? from, DateTime? to, string keyword)
        {
            string normalizedKeyword = (keyword ?? string.Empty).Trim();
            List<DisplayLootRow> rows = new List<DisplayLootRow>();
            foreach (VoyageRecord voyage in _ledgerStore.Snapshot())
            {
                if (from.HasValue && voyage.CollectedAt < from.Value)
                    continue;
                if (to.HasValue && voyage.CollectedAt >= to.Value)
                    continue;

                foreach (SectorRecord sector in voyage.Sectors ?? new List<SectorRecord>())
                {
                    foreach (LootItemRecord loot in sector.Items ?? new List<LootItemRecord>())
                    {
                        string itemName = _itemCatalog.GetDisplayName(loot.ItemId);
                        if (!MatchesKeyword(normalizedKeyword, voyage, sector, loot, itemName))
                            continue;

                        DisplayLootRow row = new DisplayLootRow
                        {
                            VoyageId = voyage.Id,
                            CollectedAt = voyage.CollectedAt,
                            SubmarineName = voyage.SubmarineName,
                            SubmarineSlot = voyage.SubmarineSlot,
                            SectorId = sector.SectorId,
                            ItemId = loot.ItemId,
                            ItemName = itemName,
                            Quantity = loot.Quantity,
                            IsHq = loot.IsHq,
                            PriceSource = "暂无价格"
                        };

                        row.ShopUnitPrice = _itemCatalog.GetShopPrice(loot.ItemId);
                        if (row.ShopUnitPrice.HasValue && row.ShopUnitPrice.Value > 0)
                        {
                            try
                            {
                                row.ShopTotalPrice = GilMath.Total(row.ShopUnitPrice.Value, loot.Quantity);
                            }
                            catch (OverflowException)
                            {
                                row.ShopTotalPrice = null;
                            }
                        }

                        PriceSnapshot price = _priceBook.Get(loot.ItemId, loot.IsHq);
                        if (price != null)
                        {
                            row.UnitPrice = price.UnitPrice;
                            row.PriceSource = price.IsManual || string.IsNullOrEmpty(price.DataCenter)
                                ? price.Source
                                : "U价·" + price.DataCenter;
                            row.PriceUpdatedAt = price.UpdatedAt;
                            try
                            {
                                row.TotalPrice = GilMath.Total(price.UnitPrice, loot.Quantity);
                            }
                            catch (OverflowException)
                            {
                                row.TotalPrice = null;
                                row.PriceSource = "金额溢出，请检查单价";
                            }
                        }
                        rows.Add(row);
                    }
                }
            }

            return rows.OrderByDescending(delegate(DisplayLootRow row) { return row.CollectedAt; })
                       .ThenBy(delegate(DisplayLootRow row) { return row.SectorId; })
                       .ToList();
        }

        public LedgerSummary Summarize(IEnumerable<DisplayLootRow> rows)
        {
            LedgerSummary summary = new LedgerSummary();
            HashSet<string> voyageIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DisplayLootRow row in rows)
            {
                voyageIds.Add(row.VoyageId);
                summary.LootRowCount++;
                if (row.TotalPrice.HasValue)
                {
                    if (!summary.HasOverflow)
                    {
                        try
                        {
                            summary.TotalEstimatedGil = checked(summary.TotalEstimatedGil + row.TotalPrice.Value);
                        }
                        catch (OverflowException)
                        {
                            summary.TotalEstimatedGil = long.MaxValue;
                            summary.HasOverflow = true;
                        }
                    }
                }
                else
                {
                    summary.UnpricedRowCount++;
                }

                if (row.ShopTotalPrice.HasValue)
                {
                    if (!summary.HasShopOverflow)
                    {
                        try
                        {
                            summary.TotalShopGil = checked(summary.TotalShopGil + row.ShopTotalPrice.Value);
                        }
                        catch (OverflowException)
                        {
                            summary.TotalShopGil = long.MaxValue;
                            summary.HasShopOverflow = true;
                        }
                    }
                }
                else
                {
                    summary.ShopUnpricedRowCount++;
                }
            }
            summary.VoyageCount = voyageIds.Count;
            return summary;
        }

        public void QueuePriceRefresh(bool force)
        {
            RefreshPricesAsync(force).ContinueWith(delegate(Task task)
            {
                AggregateException exception = task.Exception;
                if (exception != null)
                    RaiseStatus("物价更新失败：" + exception.GetBaseException().Message);
            }, TaskContinuationOptions.OnlyOnFaulted);
        }

        public async Task RefreshPricesAsync(bool force)
        {
            if (Interlocked.CompareExchange(ref _refreshing, 1, 0) != 0)
            {
                RaiseStatus("物价更新正在进行");
                return;
            }

            try
            {
                PluginSettings settings = _settingsStore.Get();
                List<PriceRequest> requests = GetPriceRequests();
                int updated = 0;
                int failed = 0;
                int skipped = 0;

                for (int index = 0; index < requests.Count; index++)
                {
                    PriceRequest request = requests[index];
                    PriceSnapshot cached = _priceBook.Get(request.ItemId, request.IsHq);
                    if (cached != null && cached.IsManual)
                    {
                        skipped++;
                        continue;
                    }

                    if (!force && cached != null && !cached.IsManual &&
                        string.Equals(cached.DataCenter, settings.DataCenter, StringComparison.OrdinalIgnoreCase) &&
                        (DateTime.Now - cached.FetchedAt).Duration() <= TimeSpan.FromMinutes(30))
                    {
                        skipped++;
                        continue;
                    }

                    RaiseStatus("正在更新物价 " + (index + 1) + "/" + requests.Count + "：物品 " + request.ItemId);
                    PriceFetchResult result = await _priceService.FetchAsync(
                        request.ItemId, request.IsHq, settings.DataCenter, settings.PriceEntries).ConfigureAwait(false);

                    if (result.Success)
                    {
                        _priceBook.SetMarket(request.ItemId, request.IsHq, result.UnitPrice, settings.DataCenter, result.UpdatedAt);
                        updated++;
                        RaisePricesChanged();
                    }
                    else
                    {
                        failed++;
                    }
                }

                RaiseStatus("物价更新完成：成功 " + updated + "，无成交或失败 " + failed + "，跳过 " + skipped);
                RaisePricesChanged();
            }
            catch (Exception exception)
            {
                RaiseStatus("物价更新中断：" + exception.Message);
            }
            finally
            {
                Interlocked.Exchange(ref _refreshing, 0);
            }
        }

        public void SetManualPrice(uint itemId, bool isHq, long unitPrice)
        {
            _priceBook.SetManual(itemId, isHq, unitPrice);
            RaisePricesChanged();
            RaiseStatus("已保存手动单价");
        }

        public void ClearManualPrice(uint itemId, bool isHq)
        {
            _priceBook.ClearManual(itemId, isHq);
            RaisePricesChanged();
            RaiseStatus("已清除手动单价；如需市场均价请点击刷新物价");
        }

        public void ExportCsv(string path, IEnumerable<DisplayLootRow> rows)
        {
            CsvExporter.Export(path, rows);
            RaiseStatus("CSV 已导出：" + path);
        }

        public void ExportReportCsv(string path, IEnumerable<DisplayLootRow> rows, string rangeLabel)
        {
            List<DisplayLootRow> materialized = rows == null
                ? new List<DisplayLootRow>()
                : new List<DisplayLootRow>(rows);
            LedgerSummary summary = Summarize(materialized);
            List<ItemRevenueRank> ranking = LedgerAnalytics.BuildItemRanking(materialized, 10);
            List<DailyRevenuePoint> trend = LedgerAnalytics.BuildCumulativeTrend(materialized, 400);
            CsvExporter.ExportReport(path, materialized, summary, ranking, trend,
                string.IsNullOrWhiteSpace(rangeLabel) ? "全部时间" : rangeLabel, DateTime.Now);
            RaiseStatus("收益报表已导出：" + path);
        }

        public Version CurrentVersion
        {
            get { return Assembly.GetExecutingAssembly().GetName().Version; }
        }

        public Task<UpdateCheckResult> CheckForUpdatesAsync()
        {
            return _updateService.CheckForUpdateAsync(CurrentVersion);
        }

        public Task<UpdateDownloadResult> DownloadUpdateAsync(UpdateManifest manifest)
        {
            return _updateService.DownloadPackageAsync(manifest);
        }

        public UpdateApplyResult InstallUpdate(UpdateDownloadResult download)
        {
            return _updateService.ApplyStagedUpdate(download, PluginDirectory);
        }

        private List<PriceRequest> GetPriceRequests()
        {
            Dictionary<string, PriceRequest> requests = new Dictionary<string, PriceRequest>(StringComparer.OrdinalIgnoreCase);
            foreach (VoyageRecord voyage in _ledgerStore.Snapshot())
            {
                foreach (SectorRecord sector in voyage.Sectors ?? new List<SectorRecord>())
                {
                    foreach (LootItemRecord loot in sector.Items ?? new List<LootItemRecord>())
                    {
                        string key = PriceKey.Create(loot.ItemId, loot.IsHq);
                        if (!requests.ContainsKey(key))
                            requests[key] = new PriceRequest { ItemId = loot.ItemId, IsHq = loot.IsHq };
                    }
                }
            }
            return requests.Values.OrderBy(delegate(PriceRequest request) { return request.ItemId; }).ToList();
        }

        private static bool MatchesKeyword(string keyword, VoyageRecord voyage, SectorRecord sector, LootItemRecord loot, string itemName)
        {
            if (string.IsNullOrEmpty(keyword))
                return true;

            return Contains(itemName, keyword) ||
                   Contains(loot.ItemId.ToString(), keyword) ||
                   Contains(voyage.SubmarineName, keyword) ||
                   Contains(sector.SectorId.ToString(), keyword);
        }

        private static bool Contains(string source, string value)
        {
            return (source ?? string.Empty).IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void ValidateSettings(PluginSettings settings)
        {
            if (settings == null)
                throw new ArgumentNullException("settings");

            ushort ignored;
            if (!SubmarinePacketParser.TryParseOpcode(settings.ExplorationResultOpcode, out ignored) ||
                !SubmarinePacketParser.TryParseOpcode(settings.StatusListOpcode, out ignored))
                throw new ArgumentException("Opcode 必须是 0 到 FFFF 的十六进制值");

            string[] validDataCenters = { "陆行鸟", "莫古力", "猫小胖", "豆豆柴" };
            if (!validDataCenters.Contains(settings.DataCenter))
                throw new ArgumentException("不支持的国服大区");

            if (settings.PriceEntries < 5 || settings.PriceEntries > 100)
                throw new ArgumentException("成交样本数必须在 5 到 100 之间");
        }

        private void SaveDiagnostic(CaptureOutcome outcome)
        {
            try
            {
                DiagnosticEntry entry = new DiagnosticEntry
                {
                    Timestamp = DateTime.Now,
                    Kind = outcome.Kind.ToString(),
                    Message = outcome.Message,
                    MessageType = "0x" + SubmarinePacketParser.GetMessageType(outcome.RawMessage).ToString("X4"),
                    Length = outcome.RawMessage.Length,
                    Base64 = Convert.ToBase64String(outcome.RawMessage)
                };
                string line = JsonFile.ToJson(entry) + Environment.NewLine;
                File.AppendAllText(Path.Combine(DataDirectory, "diagnostics.jsonl"), line, new UTF8Encoding(false));
            }
            catch (Exception exception)
            {
                RaiseStatus("诊断样本保存失败：" + exception.Message);
            }
        }

        private void RaiseChanged()
        {
            EventHandler handler = Changed;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }

        private void RaisePricesChanged()
        {
            EventHandler handler = PricesChanged;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }

        private void RaiseStatus(string message)
        {
            Action<string> handler = StatusChanged;
            if (handler != null)
                handler(message);
        }

        private sealed class PriceRequest
        {
            public uint ItemId { get; set; }
            public bool IsHq { get; set; }
        }

        [DataContract]
        private sealed class DiagnosticEntry
        {
            [DataMember(Order = 1)] public DateTime Timestamp { get; set; }
            [DataMember(Order = 2)] public string Kind { get; set; }
            [DataMember(Order = 3)] public string Message { get; set; }
            [DataMember(Order = 4)] public string MessageType { get; set; }
            [DataMember(Order = 5)] public int Length { get; set; }
            [DataMember(Order = 6)] public string Base64 { get; set; }
        }
    }
}
