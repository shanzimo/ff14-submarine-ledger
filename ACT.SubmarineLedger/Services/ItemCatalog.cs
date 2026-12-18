using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using ACT.SubmarineLedger.Storage;

namespace ACT.SubmarineLedger.Services
{
    [DataContract]
    public sealed class ItemCatalogData
    {
        [DataMember(Order = 1)]
        public List<ItemNameRecord> Items { get; set; }

        public ItemCatalogData()
        {
            Items = new List<ItemNameRecord>();
        }
    }

    [DataContract]
    public sealed class ItemNameRecord
    {
        [DataMember(Order = 1)]
        public uint ItemId { get; set; }

        [DataMember(Order = 2)]
        public string Name { get; set; }

        [DataMember(Order = 3)]
        public long? ShopPrice { get; set; }
    }

    public sealed class ItemCatalog
    {
        private readonly Dictionary<uint, string> _names = new Dictionary<uint, string>();
        private readonly Dictionary<uint, long> _shopPrices = new Dictionary<uint, long>();

        public ItemCatalog(string bundledCatalogPath, string cachedCatalogPath)
        {
            Load(bundledCatalogPath);
            Load(cachedCatalogPath);
        }

        public string GetDisplayName(uint itemId)
        {
            string name;
            return _names.TryGetValue(itemId, out name) && !string.IsNullOrWhiteSpace(name)
                ? name
                : "物品 #" + itemId;
        }

        public long? GetShopPrice(uint itemId)
        {
            long price;
            return _shopPrices.TryGetValue(itemId, out price) ? (long?)price : null;
        }

        public int ShopPriceCount
        {
            get { return _shopPrices.Count; }
        }

        public int Count
        {
            get { return _names.Count; }
        }

        private void Load(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return;

            ItemCatalogData data = JsonFile.Load<ItemCatalogData>(path, new ItemCatalogData());
            foreach (ItemNameRecord item in data.Items ?? new List<ItemNameRecord>())
            {
                if (item.ItemId != 0 && !string.IsNullOrWhiteSpace(item.Name))
                    _names[item.ItemId] = item.Name.Trim();
                if (item.ItemId != 0 && item.ShopPrice.HasValue && item.ShopPrice.Value >= 0)
                    _shopPrices[item.ItemId] = item.ShopPrice.Value;
            }
        }
    }
}
