using System;
using System.Collections.Generic;
using System.Linq;
using ACT.SubmarineLedger.Models;
using ACT.SubmarineLedger.Services;

namespace ACT.SubmarineLedger.Storage
{
    public sealed class PriceBook
    {
        private readonly object _syncRoot = new object();
        private readonly string _filePath;
        private readonly Dictionary<string, PriceSnapshot> _prices;

        public PriceBook(string filePath)
        {
            _filePath = filePath;
            PriceBookData data = JsonFile.Load<PriceBookData>(filePath, new PriceBookData());
            _prices = new Dictionary<string, PriceSnapshot>(StringComparer.OrdinalIgnoreCase);
            foreach (PriceSnapshot price in data.Prices ?? new List<PriceSnapshot>())
                _prices[PriceKey.Create(price.ItemId, price.IsHq)] = price;
        }

        public PriceSnapshot Get(uint itemId, bool isHq)
        {
            lock (_syncRoot)
            {
                PriceSnapshot value;
                return _prices.TryGetValue(PriceKey.Create(itemId, isHq), out value) ? value.Clone() : null;
            }
        }

        public void SetMarket(uint itemId, bool isHq, long unitPrice, string dataCenter, DateTime updatedAt)
        {
            lock (_syncRoot)
            {
                string key = PriceKey.Create(itemId, isHq);
                PriceSnapshot existing;
                if (_prices.TryGetValue(key, out existing) && existing.IsManual)
                    return;

                _prices[key] = new PriceSnapshot
                {
                    ItemId = itemId,
                    IsHq = isHq,
                    UnitPrice = unitPrice,
                    Source = "Universalis 近期平均成交价",
                    UpdatedAt = updatedAt,
                    FetchedAt = DateTime.Now,
                    DataCenter = dataCenter,
                    IsManual = false
                };
                SaveLocked();
            }
        }

        public void SetManual(uint itemId, bool isHq, long unitPrice)
        {
            if (unitPrice < 0)
                throw new ArgumentOutOfRangeException("unitPrice");

            lock (_syncRoot)
            {
                _prices[PriceKey.Create(itemId, isHq)] = new PriceSnapshot
                {
                    ItemId = itemId,
                    IsHq = isHq,
                    UnitPrice = unitPrice,
                    Source = "手动单价",
                    UpdatedAt = DateTime.Now,
                    FetchedAt = DateTime.Now,
                    DataCenter = string.Empty,
                    IsManual = true
                };
                SaveLocked();
            }
        }

        public void ClearManual(uint itemId, bool isHq)
        {
            lock (_syncRoot)
            {
                string key = PriceKey.Create(itemId, isHq);
                PriceSnapshot existing;
                if (_prices.TryGetValue(key, out existing) && existing.IsManual)
                {
                    _prices.Remove(key);
                    SaveLocked();
                }
            }
        }

        public List<PriceSnapshot> Snapshot()
        {
            lock (_syncRoot)
            {
                return _prices.Values.Select(delegate(PriceSnapshot price) { return price.Clone(); }).ToList();
            }
        }

        private void SaveLocked()
        {
            PriceBookData data = new PriceBookData();
            data.Prices = _prices.Values.Select(delegate(PriceSnapshot price) { return price.Clone(); }).ToList();
            JsonFile.Save(_filePath, data);
        }
    }
}
