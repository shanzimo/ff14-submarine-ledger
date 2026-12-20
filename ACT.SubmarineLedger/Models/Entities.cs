using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace ACT.SubmarineLedger.Models
{
    [DataContract]
    public sealed class LedgerData
    {
        [DataMember(Order = 1)]
        public int SchemaVersion { get; set; }

        [DataMember(Order = 2)]
        public List<VoyageRecord> Voyages { get; set; }

        public LedgerData()
        {
            SchemaVersion = 1;
            Voyages = new List<VoyageRecord>();
        }
    }

    [DataContract]
    public sealed class VoyageRecord
    {
        [DataMember(Order = 1)]
        public string Id { get; set; }

        [DataMember(Order = 2)]
        public DateTime CollectedAt { get; set; }

        [DataMember(Order = 3)]
        public string PacketHash { get; set; }

        [DataMember(Order = 4)]
        public ushort Rating { get; set; }

        [DataMember(Order = 5)]
        public ushort Speed { get; set; }

        [DataMember(Order = 6)]
        public string SubmarineName { get; set; }

        [DataMember(Order = 7)]
        public int SubmarineSlot { get; set; }

        [DataMember(Order = 8)]
        public uint RegisterTime { get; set; }

        [DataMember(Order = 9)]
        public string IdentitySource { get; set; }

        [DataMember(Order = 10)]
        public List<SectorRecord> Sectors { get; set; }

        public VoyageRecord()
        {
            Id = Guid.NewGuid().ToString("N");
            SubmarineName = "未确认";
            SubmarineSlot = 0;
            IdentitySource = "结果包不含潜艇身份";
            Sectors = new List<SectorRecord>();
        }
    }

    [DataContract]
    public sealed class SectorRecord
    {
        [DataMember(Order = 1)]
        public byte SectorId { get; set; }

        [DataMember(Order = 2)]
        public byte Rating { get; set; }

        [DataMember(Order = 3)]
        public byte UnlockedSectorId { get; set; }

        [DataMember(Order = 4)]
        public bool FirstTimeExploration { get; set; }

        [DataMember(Order = 5)]
        public bool DoubleDip { get; set; }

        [DataMember(Order = 6)]
        public uint Experience { get; set; }

        [DataMember(Order = 7)]
        public List<LootItemRecord> Items { get; set; }

        public SectorRecord()
        {
            Items = new List<LootItemRecord>();
        }
    }

    [DataContract]
    public sealed class LootItemRecord
    {
        [DataMember(Order = 1)]
        public uint ItemId { get; set; }

        [DataMember(Order = 2)]
        public ushort Quantity { get; set; }

        [DataMember(Order = 3)]
        public bool IsHq { get; set; }

        [DataMember(Order = 4)]
        public int LootSlot { get; set; }
    }

    public sealed class SubmarineInfo
    {
        public int Slot { get; set; }
        public ushort Status { get; set; }
        public ushort Rank { get; set; }
        public uint RegisterTime { get; set; }
        public uint ReturnTime { get; set; }
        public string Name { get; set; }
    }

    [DataContract]
    public sealed class PluginSettings
    {
        [DataMember(Order = 1)]
        public string DataCenter { get; set; }

        [DataMember(Order = 2)]
        public bool AutoPriceEnabled { get; set; }

        [DataMember(Order = 3)]
        public string ExplorationResultOpcode { get; set; }

        [DataMember(Order = 4)]
        public string StatusListOpcode { get; set; }

        [DataMember(Order = 5)]
        public int PriceEntries { get; set; }

        [DataMember(Order = 6)]
        public bool DiagnosticsEnabled { get; set; }

        [DataMember(Order = 7)]
        public bool AutoAssociateIdentity { get; set; }

        public PluginSettings()
        {
            DataCenter = "陆行鸟";
            AutoPriceEnabled = true;
            ExplorationResultOpcode = "02C3";
            StatusListOpcode = "0150";
            PriceEntries = 20;
            DiagnosticsEnabled = false;
            AutoAssociateIdentity = true;
        }

        public PluginSettings Clone()
        {
            return (PluginSettings)MemberwiseClone();
        }
    }

    [DataContract]
    public sealed class PriceBookData
    {
        [DataMember(Order = 1)]
        public int SchemaVersion { get; set; }

        [DataMember(Order = 2)]
        public List<PriceSnapshot> Prices { get; set; }

        public PriceBookData()
        {
            SchemaVersion = 1;
            Prices = new List<PriceSnapshot>();
        }
    }

    [DataContract]
    public sealed class PriceSnapshot
    {
        [DataMember(Order = 1)]
        public uint ItemId { get; set; }

        [DataMember(Order = 2)]
        public bool IsHq { get; set; }

        [DataMember(Order = 3)]
        public long UnitPrice { get; set; }

        [DataMember(Order = 4)]
        public string Source { get; set; }

        [DataMember(Order = 5)]
        public DateTime UpdatedAt { get; set; }

        [DataMember(Order = 6)]
        public string DataCenter { get; set; }

        [DataMember(Order = 7)]
        public bool IsManual { get; set; }

        [DataMember(Order = 8)]
        public DateTime FetchedAt { get; set; }

        public PriceSnapshot Clone()
        {
            return (PriceSnapshot)MemberwiseClone();
        }
    }

    public sealed class DisplayLootRow
    {
        public string VoyageId { get; set; }
        public DateTime CollectedAt { get; set; }
        public string SubmarineName { get; set; }
        public int SubmarineSlot { get; set; }
        public byte SectorId { get; set; }
        public uint ItemId { get; set; }
        public string ItemName { get; set; }
        public ushort Quantity { get; set; }
        public bool IsHq { get; set; }
        public long? UnitPrice { get; set; }
        public long? TotalPrice { get; set; }
        public long? ShopUnitPrice { get; set; }
        public long? ShopTotalPrice { get; set; }
        public string PriceSource { get; set; }
        public DateTime? PriceUpdatedAt { get; set; }
    }
}
