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
