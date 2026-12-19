using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ACT.SubmarineLedger.Models;

namespace ACT.SubmarineLedger.Services
{
    /// <summary>收益看板使用的时间范围选项与自然日边界解析。</summary>
    public static class LedgerRangeOptions
    {
        public const int All = 0;
        public const int Today = 1;
        public const int ThisWeek = 2;
        public const int ThisMonth = 3;
        public const int Last7Days = 4;
        public const int Last30Days = 5;
        public const int SpecificDate = 6;

        public static readonly string[] Labels =
        {
            "全部时间", "今天", "本周", "本月", "近 7 天", "近 30 天", "指定日期"
        };

        /// <summary>
        /// 将下拉选项解析为左闭右开的本地时间边界；"本周"以周一为起点，"本月"按自然月。
        /// </summary>
        public static void Resolve(int selectedIndex, DateTime today, DateTime specificDate,
            out DateTime? from, out DateTime? to, out string label)
        {
            DateTime day = today.Date;
            switch (selectedIndex)
            {
                case Today:
                    from = day;
                    to = day.AddDays(1);
                    label = "今天 " + ShortDate(day);
                    return;
                case ThisWeek:
                    int offsetFromMonday = ((int)day.DayOfWeek + 6) % 7;
                    DateTime weekStart = day.AddDays(-offsetFromMonday);
                    from = weekStart;
                    to = weekStart.AddDays(7);
                    label = "本周 " + ShortDate(weekStart) + " ~ " + ShortDate(weekStart.AddDays(6));
                    return;
                case ThisMonth:
                    DateTime monthStart = new DateTime(day.Year, day.Month, 1);
                    DateTime nextMonth = monthStart.AddMonths(1);
                    from = monthStart;
                    to = nextMonth;
                    label = "本月 " + ShortDate(monthStart) + " ~ " + ShortDate(nextMonth.AddDays(-1));
                    return;
                case Last7Days:
                    from = day.AddDays(-6);
                    to = day.AddDays(1);
                    label = "近 7 天 " + ShortDate(day.AddDays(-6)) + " ~ " + ShortDate(day);
                    return;
                case Last30Days:
                    from = day.AddDays(-29);
                    to = day.AddDays(1);
                    label = "近 30 天 " + ShortDate(day.AddDays(-29)) + " ~ " + ShortDate(day);
                    return;
                case SpecificDate:
                    DateTime picked = specificDate.Date;
                    from = picked;
                    to = picked.AddDays(1);
                    label = picked.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    return;
                default:
                    from = null;
                    to = null;
                    label = "全部时间";
                    return;
            }
        }

        public static string ShortDate(DateTime date)
        {
            return date.ToString("MM-dd", CultureInfo.InvariantCulture);
        }
    }

    public sealed class ItemRevenueRank
    {
        public uint ItemId { get; set; }
        public bool IsHq { get; set; }
        public string ItemName { get; set; }
        public long Quantity { get; set; }
        public long EstimatedGil { get; set; }
        public long ShopGil { get; set; }
        public int RowCount { get; set; }
    }

    public sealed class DailyRevenuePoint
    {
        public DateTime Date { get; set; }
        public long DayGil { get; set; }
        public long CumulativeGil { get; set; }
        public long DayShopGil { get; set; }
        public long CumulativeShopGil { get; set; }
    }

    /// <summary>收益看板的聚合计算：物品收益排行与累计收益趋势（市场估价与商店回收分列）。均为纯函数，便于离线测试。</summary>
    public static class LedgerAnalytics
    {
        /// <summary>
        /// 按物品（NQ/HQ 分开）汇总市场估值与商店回收；只统计至少有一种价格的条目，按市场估值降序排列。
        /// </summary>
        public static List<ItemRevenueRank> BuildItemRanking(IEnumerable<DisplayLootRow> rows, int maxItems)
        {
            Dictionary<string, ItemRevenueRank> map = new Dictionary<string, ItemRevenueRank>(StringComparer.Ordinal);
            if (rows != null)
            {
                foreach (DisplayLootRow row in rows)
                {
                    if (row == null || (!row.TotalPrice.HasValue && !row.ShopTotalPrice.HasValue))
                        continue;
                    string key = row.ItemId.ToString(CultureInfo.InvariantCulture) + (row.IsHq ? "|HQ" : "|NQ");
                    ItemRevenueRank rank;
                    if (!map.TryGetValue(key, out rank))
                    {
                        rank = new ItemRevenueRank
                        {
                            ItemId = row.ItemId,
                            IsHq = row.IsHq,
                            ItemName = string.IsNullOrWhiteSpace(row.ItemName)
                                ? "物品 #" + row.ItemId
                                : row.ItemName
                        };
                        map[key] = rank;
                    }
                    rank.RowCount++;
                    rank.Quantity = AddCapped(rank.Quantity, row.Quantity);
                    if (row.TotalPrice.HasValue)
                        rank.EstimatedGil = AddCapped(rank.EstimatedGil, row.TotalPrice.Value);
                    if (row.ShopTotalPrice.HasValue)
                        rank.ShopGil = AddCapped(rank.ShopGil, row.ShopTotalPrice.Value);
                }
            }

            List<ItemRevenueRank> ordered = map.Values.ToList();
            ordered.Sort(delegate(ItemRevenueRank left, ItemRevenueRank right)
            {
                int byGil = right.EstimatedGil.CompareTo(left.EstimatedGil);
                if (byGil != 0)
                    return byGil;
                int byShop = right.ShopGil.CompareTo(left.ShopGil);
                if (byShop != 0)
                    return byShop;
                int byQuantity = right.Quantity.CompareTo(left.Quantity);
                if (byQuantity != 0)
                    return byQuantity;
                int byName = string.Compare(left.ItemName, right.ItemName, StringComparison.CurrentCulture);
                if (byName != 0)
                    return byName;
                return left.ItemId.CompareTo(right.ItemId);
            });
            if (maxItems > 0 && ordered.Count > maxItems)
                ordered = ordered.GetRange(0, maxItems);
            return ordered;
        }

        /// <summary>
        /// 按自然日分别汇总市场估值与商店回收并累加；数据跨度大于 maxPoints 天时按等距桶合并，点日期取桶的最后一天。
        /// 两类价格都没有数据时返回空列表。
        /// </summary>
        public static List<DailyRevenuePoint> BuildCumulativeTrend(IEnumerable<DisplayLootRow> rows, int maxPoints)
        {
            Dictionary<DateTime, long> marketByDay = new Dictionary<DateTime, long>();
            Dictionary<DateTime, long> shopByDay = new Dictionary<DateTime, long>();
            if (rows != null)
            {
                foreach (DisplayLootRow row in rows)
                {
                    if (row == null)
                        continue;
                    DateTime day = row.CollectedAt.Date;
                    if (row.TotalPrice.HasValue)
                    {
                        long existing;
                        marketByDay.TryGetValue(day, out existing);
                        marketByDay[day] = AddCapped(existing, row.TotalPrice.Value);
                    }
                    if (row.ShopTotalPrice.HasValue)
                    {
                        long existingShop;
                        shopByDay.TryGetValue(day, out existingShop);
                        shopByDay[day] = AddCapped(existingShop, row.ShopTotalPrice.Value);
                    }
                }
            }

            List<DailyRevenuePoint> points = new List<DailyRevenuePoint>();
            if (marketByDay.Count == 0 && shopByDay.Count == 0)
                return points;

            DateTime first = DateTime.MaxValue;
            DateTime last = DateTime.MinValue;
            foreach (DateTime day in marketByDay.Keys)
            {
                if (day < first)
                    first = day;
                if (day > last)
                    last = day;
            }
            foreach (DateTime day in shopByDay.Keys)
            {
                if (day < first)
                    first = day;
                if (day > last)
                    last = day;
            }
            if (maxPoints < 1)
                maxPoints = 1;
            int totalDays = (last - first).Days + 1;
            int bucketDays = totalDays <= maxPoints ? 1 : (totalDays + maxPoints - 1) / maxPoints;
            long cumulativeMarket = 0;
            long cumulativeShop = 0;
            for (DateTime bucketStart = first; bucketStart <= last; bucketStart = bucketStart.AddDays(bucketDays))
            {
                DateTime bucketEnd = bucketStart.AddDays(bucketDays - 1);
                if (bucketEnd > last)
                    bucketEnd = last;
                long bucketMarket = 0;
                long bucketShop = 0;
                for (int offset = 0; offset < bucketDays; offset++)
                {
                    DateTime day = bucketStart.AddDays(offset);
                    if (day > bucketEnd)
                        break;
                    long marketValue;
                    if (marketByDay.TryGetValue(day, out marketValue))
                        bucketMarket = AddCapped(bucketMarket, marketValue);
                    long shopValue;
                    if (shopByDay.TryGetValue(day, out shopValue))
                        bucketShop = AddCapped(bucketShop, shopValue);
                }
                cumulativeMarket = AddCapped(cumulativeMarket, bucketMarket);
                cumulativeShop = AddCapped(cumulativeShop, bucketShop);
                points.Add(new DailyRevenuePoint
                {
                    Date = bucketEnd,
                    DayGil = bucketMarket,
                    CumulativeGil = cumulativeMarket,
                    DayShopGil = bucketShop,
                    CumulativeShopGil = cumulativeShop
                });
            }
            return points;
        }

        internal static long AddCapped(long left, long right)
        {
            if (right <= 0)
                return left;
            if (long.MaxValue - left < right)
                return long.MaxValue;
            return left + right;
        }
    }
}
