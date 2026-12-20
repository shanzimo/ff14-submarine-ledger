using System;
using System.Collections.Generic;
using System.Linq;
using ACT.SubmarineLedger.Models;

namespace ACT.SubmarineLedger.Storage
{
    public sealed class LedgerStore
    {
        private static readonly TimeSpan DuplicateWindow = TimeSpan.FromMinutes(10);
        private readonly object _syncRoot = new object();
        private readonly string _filePath;
        private LedgerData _data;

        public LedgerStore(string filePath)
        {
            _filePath = filePath;
            _data = JsonFile.Load<LedgerData>(filePath, new LedgerData());
            if (_data.Voyages == null)
                _data.Voyages = new List<VoyageRecord>();
        }

        public bool AddVoyage(VoyageRecord voyage, out bool isDuplicate)
        {
            if (voyage == null)
                throw new ArgumentNullException("voyage");

            lock (_syncRoot)
            {
                isDuplicate = _data.Voyages.Any(delegate(VoyageRecord existing)
                {
                    return !string.IsNullOrEmpty(existing.PacketHash) &&
                           string.Equals(existing.PacketHash, voyage.PacketHash, StringComparison.OrdinalIgnoreCase) &&
                           (existing.CollectedAt - voyage.CollectedAt).Duration() <= DuplicateWindow;
                });

                if (isDuplicate)
                    return false;

                _data.Voyages.Add(voyage);
                JsonFile.Save(_filePath, _data);
                return true;
            }
        }

        public bool UpdateIdentity(string voyageId, string submarineName, int submarineSlot,
            uint registerTime, string identitySource)
        {
            if (string.IsNullOrEmpty(voyageId))
                return false;

            lock (_syncRoot)
            {
                VoyageRecord target = _data.Voyages.FirstOrDefault(delegate(VoyageRecord voyage)
                {
                    return string.Equals(voyage.Id, voyageId, StringComparison.Ordinal);
                });
                if (target == null)
                    return false;

                target.SubmarineName = submarineName;
                target.SubmarineSlot = submarineSlot;
                target.RegisterTime = registerTime;
                target.IdentitySource = identitySource;
                JsonFile.Save(_filePath, _data);
                return true;
            }
        }

        public List<VoyageRecord> Snapshot()
        {
            lock (_syncRoot)
            {
                return new List<VoyageRecord>(_data.Voyages);
            }
        }
    }
}
