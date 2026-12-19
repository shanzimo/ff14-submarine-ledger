using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using ACT.SubmarineLedger.Models;

namespace ACT.SubmarineLedger.Services
{
    public static class CsvExporter
    {
        public static void Export(string path, IEnumerable<DisplayLootRow> rows)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("收取时间,潜水艇,槽位,航点,物品ID,物品名称,数量,品质,商店单价Gil,商店总价Gil,市场单价Gil,市场总估值Gil,价格来源,价格更新时间");
            foreach (DisplayLootRow row in rows)
            {
                string[] fields =
                {
                    row.CollectedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                    row.SubmarineName,
                    row.SubmarineSlot == 0 ? string.Empty : row.SubmarineSlot.ToString(CultureInfo.InvariantCulture),
                    row.SectorId.ToString(CultureInfo.InvariantCulture),
                    row.ItemId.ToString(CultureInfo.InvariantCulture),
                    row.ItemName,
                    row.Quantity.ToString(CultureInfo.InvariantCulture),
                    row.IsHq ? "HQ" : "NQ",
                    NullableToString(row.ShopUnitPrice),
                    NullableToString(row.ShopTotalPrice),
                    NullableToString(row.UnitPrice),
                    NullableToString(row.TotalPrice),
                    row.PriceSource,
                    row.PriceUpdatedAt.HasValue ? row.PriceUpdatedAt.Value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) : string.Empty
                };

                for (int index = 0; index < fields.Length; index++)
                {
                    if (index > 0)
                        builder.Append(',');
                    AppendEscaped(builder, fields[index]);
                }
                builder.AppendLine();
            }

            File.WriteAllText(path, builder.ToString(), new UTF8Encoding(true));
        }

        /// <summary>
        /// 导出收益报表：同一份 CSV 内依次包含收成总览、物品收益排行、每日收益趋势与收艇明细，
        /// 方便用 Excel 对账或直接转发给部队成员。
        /// </summary>
        public static void ExportReport(string path, IEnumerable<DisplayLootRow> rows, LedgerSummary summary,
            IEnumerable<ItemRevenueRank> ranking, IEnumerable<DailyRevenuePoint> trend,
            string rangeLabel, DateTime exportedAt)
        {
            if (summary == null)
                throw new ArgumentNullException("summary");
            List<DisplayLootRow> detail = rows == null ? new List<DisplayLootRow>() : new List<DisplayLootRow>(rows);
            List<ItemRevenueRank> rankList = ranking == null
                ? new List<ItemRevenueRank>()
                : new List<ItemRevenueRank>(ranking);
            List<DailyRevenuePoint> trendList = trend == null
                ? new List<DailyRevenuePoint>()
                : new List<DailyRevenuePoint>(trend);

            StringBuilder builder = new StringBuilder();
            AppendLine(builder, "山末的潜水艇收益计算器 · 收益报表");
            AppendLine(builder, "导出时间", exportedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            AppendLine(builder, "统计范围", rangeLabel ?? string.Empty);
            AppendLine(builder, "数据说明", "市场估值为已估价条目的市场价合计；商店回收为本地静态商店价合计；两类金额分别统计，排行按市场估值降序。");
            builder.AppendLine();

            AppendLine(builder, "【收成总览】");
            AppendLine(builder, "指标", "数值");
            AppendLine(builder, "收艇次数", summary.VoyageCount.ToString(CultureInfo.InvariantCulture));
            AppendLine(builder, "物品明细条数", summary.LootRowCount.ToString(CultureInfo.InvariantCulture));
            AppendLine(builder, "市场估值(Gil)", summary.HasOverflow
                ? "金额超出显示范围"
                : summary.TotalEstimatedGil.ToString(CultureInfo.InvariantCulture));
            AppendLine(builder, "商店回收(Gil)", summary.HasShopOverflow
                ? "金额超出显示范围"
                : summary.TotalShopGil.ToString(CultureInfo.InvariantCulture));
            AppendLine(builder, "待估价条数", summary.UnpricedRowCount.ToString(CultureInfo.InvariantCulture));
            builder.AppendLine();

            AppendLine(builder, "【物品收益排行】");
            AppendLine(builder, "排名", "物品ID", "物品名称", "品质", "数量",
                "市场估值(Gil)", "市场占比", "商店回收(Gil)", "回收占比");
            long marketTotalForShare = summary.HasOverflow ? 0 : summary.TotalEstimatedGil;
            long shopTotalForShare = summary.HasShopOverflow ? 0 : summary.TotalShopGil;
            for (int index = 0; index < rankList.Count; index++)
            {
                ItemRevenueRank rank = rankList[index];
                string share = "0.0%";
                if (marketTotalForShare > 0)
                    share = ((double)rank.EstimatedGil * 100D / marketTotalForShare)
                        .ToString("0.0", CultureInfo.InvariantCulture) + "%";
                string shopShare = "0.0%";
                if (shopTotalForShare > 0)
                    shopShare = ((double)rank.ShopGil * 100D / shopTotalForShare)
                        .ToString("0.0", CultureInfo.InvariantCulture) + "%";
                AppendLine(builder,
                    (index + 1).ToString(CultureInfo.InvariantCulture),
                    rank.ItemId.ToString(CultureInfo.InvariantCulture),
                    rank.ItemName,
                    rank.IsHq ? "HQ" : "NQ",
                    rank.Quantity.ToString(CultureInfo.InvariantCulture),
                    rank.EstimatedGil.ToString(CultureInfo.InvariantCulture),
                    share,
                    rank.ShopGil.ToString(CultureInfo.InvariantCulture),
                    shopShare);
            }
            builder.AppendLine();

            AppendLine(builder, "【每日收益趋势】");
            AppendLine(builder, "日期", "当日市场估值(Gil)", "累计市场估值(Gil)", "当日商店回收(Gil)", "累计商店回收(Gil)");
            foreach (DailyRevenuePoint point in trendList)
            {
                AppendLine(builder,
                    point.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    point.DayGil.ToString(CultureInfo.InvariantCulture),
                    point.CumulativeGil.ToString(CultureInfo.InvariantCulture),
                    point.DayShopGil.ToString(CultureInfo.InvariantCulture),
                    point.CumulativeShopGil.ToString(CultureInfo.InvariantCulture));
            }
            builder.AppendLine();

            AppendLine(builder, "【收艇明细】");
            AppendLine(builder, "收取时间", "潜水艇", "槽位", "航点", "物品ID", "物品名称", "数量", "品质",
                "商店单价Gil", "商店总价Gil", "市场单价Gil", "市场总估值Gil", "价格来源", "价格更新时间");
            foreach (DisplayLootRow row in detail)
            {
                AppendLine(builder,
                    row.CollectedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                    row.SubmarineName,
                    row.SubmarineSlot == 0 ? string.Empty : row.SubmarineSlot.ToString(CultureInfo.InvariantCulture),
                    row.SectorId.ToString(CultureInfo.InvariantCulture),
                    row.ItemId.ToString(CultureInfo.InvariantCulture),
                    row.ItemName,
                    row.Quantity.ToString(CultureInfo.InvariantCulture),
                    row.IsHq ? "HQ" : "NQ",
                    NullableToString(row.ShopUnitPrice),
                    NullableToString(row.ShopTotalPrice),
                    NullableToString(row.UnitPrice),
                    NullableToString(row.TotalPrice),
                    row.PriceSource,
                    row.PriceUpdatedAt.HasValue
                        ? row.PriceUpdatedAt.Value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
                        : string.Empty);
            }

            File.WriteAllText(path, builder.ToString(), new UTF8Encoding(true));
        }

        private static void AppendLine(StringBuilder builder, params string[] fields)
        {
            for (int index = 0; index < fields.Length; index++)
            {
                if (index > 0)
                    builder.Append(',');
                AppendEscaped(builder, fields[index]);
            }
            builder.AppendLine();
        }

        private static string NullableToString(long? value)
        {
            return value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : string.Empty;
        }

        private static void AppendEscaped(StringBuilder builder, string value)
        {
            string text = value ?? string.Empty;
            if (text.Contains(",") || text.Contains("\"") || text.Contains("\r") || text.Contains("\n"))
            {
                builder.Append('"');
                builder.Append(text.Replace("\"", "\"\""));
                builder.Append('"');
            }
            else
            {
                builder.Append(text);
            }
        }
    }
}
