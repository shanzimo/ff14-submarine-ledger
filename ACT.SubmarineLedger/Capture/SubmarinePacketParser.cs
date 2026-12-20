using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ACT.SubmarineLedger.Models;

namespace ACT.SubmarineLedger.Capture
{
    public static class SubmarinePacketParser
    {
        public const int MessageHeaderSize = 0x20;
        public const int ExplorationPayloadSize = 0x120;
        public const int ExplorationMessageSize = MessageHeaderSize + ExplorationPayloadSize;
        public const int StatusPayloadSize = 0xF0;
        public const int StatusMessageSize = MessageHeaderSize + StatusPayloadSize;

        public static bool TryParseOpcode(string text, out ushort opcode)
        {
            string normalized = (text ?? string.Empty).Trim();
            if (normalized.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                normalized = normalized.Substring(2);

            return ushort.TryParse(normalized, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out opcode);
        }

        public static ushort GetMessageType(byte[] message)
        {
            if (message == null || message.Length < MessageHeaderSize)
                return 0;

            return ReadUInt16(message, 0x12);
        }

        public static bool TryParseExplorationResult(byte[] message, ushort expectedOpcode, out VoyageRecord voyage, out string error)
        {
            voyage = null;
            error = null;

            if (message == null)
            {
                error = "消息为空";
                return false;
            }

            if (message.Length < ExplorationMessageSize)
            {
                error = "收艇结果包长度不足，需要至少 0x140 字节";
                return false;
            }

            ushort actualOpcode = GetMessageType(message);
            if (actualOpcode != expectedOpcode)
            {
                error = "消息类型不匹配";
                return false;
            }

            voyage = new VoyageRecord();
            voyage.CollectedAt = DateTime.Now;
            voyage.Rating = ReadUInt16(message, MessageHeaderSize);
            voyage.Speed = ReadUInt16(message, MessageHeaderSize + 0x02);
            voyage.PacketHash = ComputePayloadHash(message);

            int validSectorCount = 0;
            for (int index = 0; index < 5; index++)
            {
                int baseOffset = MessageHeaderSize + 0x04 + (index * 0x38);
                byte sectorId = message[baseOffset];
                uint primaryItemId = ReadUInt32(message, baseOffset + 0x10);
                uint additionalItemId = ReadUInt32(message, baseOffset + 0x14);
                ushort primaryQuantity = ReadUInt16(message, baseOffset + 0x18);
                ushort additionalQuantity = ReadUInt16(message, baseOffset + 0x1A);
                byte primaryHq = message[baseOffset + 0x1C];
                byte additionalHq = message[baseOffset + 0x1D];

                if (sectorId == 0)
                {
                    if (primaryItemId != 0 || additionalItemId != 0 || primaryQuantity != 0 || additionalQuantity != 0)
                    {
                        error = "空航点包含物品数据，已拒绝写入";
                        voyage = null;
                        return false;
                    }
                    continue;
                }

                if (!IsValidItem(primaryItemId, primaryQuantity, primaryHq) ||
                    !IsValidItem(additionalItemId, additionalQuantity, additionalHq))
                {
                    error = "物品 ID、数量或 HQ 标记未通过结构校验，已拒绝写入";
                    voyage = null;
                    return false;
                }

                validSectorCount++;
                SectorRecord sector = new SectorRecord();
                sector.SectorId = sectorId;
                sector.Rating = message[baseOffset + 0x01];
                sector.UnlockedSectorId = message[baseOffset + 0x02];
                sector.FirstTimeExploration = message[baseOffset + 0x03] != 0;
                sector.DoubleDip = message[baseOffset + 0x05] != 0;
                sector.Experience = ReadUInt32(message, baseOffset + 0x0C);

                if (primaryItemId != 0)
                    sector.Items.Add(CreateLoot(primaryItemId, primaryQuantity, primaryHq != 0, 1));
                if (additionalItemId != 0)
                    sector.Items.Add(CreateLoot(additionalItemId, additionalQuantity, additionalHq != 0, 2));

                voyage.Sectors.Add(sector);
            }

            if (validSectorCount == 0)
            {
                error = "结果包没有有效航点，已拒绝写入";
                voyage = null;
                return false;
            }

            return true;
        }

        public static bool TryParseStatusList(byte[] message, ushort expectedOpcode, out List<SubmarineInfo> submarines, out string error)
        {
            submarines = new List<SubmarineInfo>();
            error = null;

            if (message == null || message.Length < StatusMessageSize)
            {
                error = "潜艇状态包长度不足";
                return false;
            }

            if (GetMessageType(message) != expectedOpcode)
            {
                error = "消息类型不匹配";
                return false;
            }

            for (int index = 0; index < 4; index++)
            {
                int baseOffset = MessageHeaderSize + (index * 0x3C);
                uint registerTime = ReadUInt32(message, baseOffset + 0x04);
                if (registerTime == 0)
                    continue;

                string name = ReadUtf8String(message, baseOffset + 0x16, 20);
                submarines.Add(new SubmarineInfo
                {
                    Slot = index + 1,
                    Status = ReadUInt16(message, baseOffset),
                    Rank = ReadUInt16(message, baseOffset + 0x02),
                    RegisterTime = registerTime,
                    ReturnTime = ReadUInt32(message, baseOffset + 0x08),
                    Name = name
                });
            }

            return true;
        }

        public static DateTime FromUnixTime(uint seconds)
        {
            return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(seconds).ToLocalTime();
        }

        private static bool IsValidItem(uint itemId, ushort quantity, byte hq)
        {
            if (itemId == 0)
                return quantity == 0 && hq == 0;

            return itemId <= 1000000 && quantity > 0 && quantity <= 9999 && hq <= 1;
        }

        private static LootItemRecord CreateLoot(uint itemId, ushort quantity, bool isHq, int slot)
        {
            return new LootItemRecord
            {
                ItemId = itemId,
                Quantity = quantity,
                IsHq = isHq,
                LootSlot = slot
            };
        }

        private static string ComputePayloadHash(byte[] message)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] hash = sha256.ComputeHash(message, MessageHeaderSize, ExplorationPayloadSize);
                StringBuilder builder = new StringBuilder(hash.Length * 2);
                foreach (byte value in hash)
                    builder.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return builder.ToString();
            }
        }

        private static ushort ReadUInt16(byte[] buffer, int offset)
        {
            return (ushort)(buffer[offset] | (buffer[offset + 1] << 8));
        }

        private static uint ReadUInt32(byte[] buffer, int offset)
        {
            return (uint)(buffer[offset] |
                          (buffer[offset + 1] << 8) |
                          (buffer[offset + 2] << 16) |
                          (buffer[offset + 3] << 24));
        }

        private static string ReadUtf8String(byte[] buffer, int offset, int count)
        {
            int length = 0;
            while (length < count && buffer[offset + length] != 0)
                length++;

            return Encoding.UTF8.GetString(buffer, offset, length).Trim();
        }
    }
}
