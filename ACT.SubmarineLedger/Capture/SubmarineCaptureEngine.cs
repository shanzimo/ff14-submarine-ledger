using System;
using System.Collections.Generic;
using System.Linq;
using ACT.SubmarineLedger.Models;

namespace ACT.SubmarineLedger.Capture
{
    public enum CaptureOutcomeKind
    {
        None,
        StatusUpdated,
        VoyageCaptured,
        Diagnostic,
        Error
    }

    public sealed class CaptureOutcome
    {
        public CaptureOutcomeKind Kind { get; set; }
        public string Message { get; set; }
        public VoyageRecord Voyage { get; set; }
        public byte[] RawMessage { get; set; }

        public CaptureOutcome()
        {
            Kind = CaptureOutcomeKind.None;
            Message = string.Empty;
        }
    }

    public sealed class SubmarineCaptureEngine
    {
        private const double PendingResolutionSeconds = 120D;
        private readonly object _syncRoot = new object();
        private List<SubmarineInfo> _lastSubmarines = new List<SubmarineInfo>();
        private DateTime _lastStatusAt = DateTime.MinValue;
        private VoyageRecord _pendingVoyage;
        private DateTime _pendingAt = DateTime.MinValue;

        /// <summary>收艇时未能唯一确认身份的记录，在随后状态列表刷出唯一待报告潜艇时补全身份。</summary>
        public event Action<VoyageRecord> IdentityResolved;

        public CaptureOutcome ProcessMessage(byte[] message, PluginSettings settings, DateTime receivedAt)
        {
            if (message == null || message.Length < SubmarinePacketParser.MessageHeaderSize || settings == null)
                return new CaptureOutcome();

            ushort resultOpcode;
            ushort statusOpcode;
            if (!SubmarinePacketParser.TryParseOpcode(settings.ExplorationResultOpcode, out resultOpcode) ||
                !SubmarinePacketParser.TryParseOpcode(settings.StatusListOpcode, out statusOpcode))
            {
                return new CaptureOutcome
                {
                    Kind = CaptureOutcomeKind.Error,
                    Message = "Opcode 配置无效，请使用四位十六进制值"
                };
            }

            ushort messageType = SubmarinePacketParser.GetMessageType(message);
            if (messageType == statusOpcode)
            {
                List<SubmarineInfo> submarines;
                string statusError;
                if (!SubmarinePacketParser.TryParseStatusList(message, statusOpcode, out submarines, out statusError))
                {
                    return new CaptureOutcome
                    {
                        Kind = CaptureOutcomeKind.Error,
                        Message = statusError,
                        RawMessage = message
                    };
                }

                VoyageRecord resolvedVoyage;
                lock (_syncRoot)
                {
                    _lastSubmarines = submarines;
                    _lastStatusAt = receivedAt;
                    resolvedVoyage = ResolvePendingLocked(submarines, receivedAt);
                }

                if (resolvedVoyage != null)
                {
                    Action<VoyageRecord> handler = IdentityResolved;
                    if (handler != null)
                        handler(resolvedVoyage);
                }

                return new CaptureOutcome
                {
                    Kind = CaptureOutcomeKind.StatusUpdated,
                    Message = "已更新 " + submarines.Count + " 艘潜艇的状态缓存",
                    RawMessage = message
                };
            }

            if (messageType == resultOpcode)
            {
                VoyageRecord voyage;
                string resultError;
                if (!SubmarinePacketParser.TryParseExplorationResult(message, resultOpcode, out voyage, out resultError))
                {
                    return new CaptureOutcome
                    {
                        Kind = CaptureOutcomeKind.Error,
                        Message = resultError,
                        RawMessage = message
                    };
                }

                voyage.CollectedAt = receivedAt;
                if (settings.AutoAssociateIdentity)
                    AssociateIdentity(voyage, receivedAt);

                return new CaptureOutcome
                {
                    Kind = CaptureOutcomeKind.VoyageCaptured,
                    Message = "识别到收艇结果：" + voyage.Sectors.Count + " 个航点",
                    Voyage = voyage,
                    RawMessage = message
                };
            }

            if (settings.DiagnosticsEnabled && message.Length == SubmarinePacketParser.ExplorationMessageSize)
            {
                return new CaptureOutcome
                {
                    Kind = CaptureOutcomeKind.Diagnostic,
                    Message = "发现同长度未识别包 0x" + messageType.ToString("X4") + "，未写入账本",
                    RawMessage = message
                };
            }

            return new CaptureOutcome();
        }

        private void AssociateIdentity(VoyageRecord voyage, DateTime receivedAt)
        {
            List<SubmarineInfo> statuses;
            DateTime statusAt;
            lock (_syncRoot)
            {
                statuses = new List<SubmarineInfo>(_lastSubmarines);
                statusAt = _lastStatusAt;
            }

            if (statusAt == DateTime.MinValue || Math.Abs((receivedAt - statusAt).TotalMinutes) > 30)
            {
                voyage.IdentitySource = "没有近期潜艇状态列表，身份未确认";
                RememberPending(voyage, receivedAt);
                return;
            }

            // 实测 0x0150：返航待领报告的潜艇会被标记为 status=1 且 returnTime 清零，
            // 探索中为 status=2 并带预计返航时间；而该状态刷新常在收艇结果包之后约 1 秒才到达。
            List<SubmarineInfo> ready = GetReadyCandidates(statuses);
            if (ready.Count == 1)
            {
                ApplyMatch(voyage, ready[0], "返航待报告状态唯一匹配");
                ClearPending();
                return;
            }
            if (ready.Count > 1)
            {
                voyage.IdentitySource = "多艘潜艇同时处于待报告状态，未自动关联";
                RememberPending(voyage, receivedAt);
                return;
            }

            List<SubmarineInfo> candidates = statuses.Where(delegate(SubmarineInfo submarine)
            {
                if (submarine.ReturnTime == 0)
                    return false;

                DateTime returnAt = SubmarinePacketParser.FromUnixTime(submarine.ReturnTime);
                return Math.Abs((receivedAt - returnAt).TotalMinutes) <= 15;
            }).GroupBy(delegate(SubmarineInfo submarine) { return submarine.RegisterTime; })
              .Select(delegate(IGrouping<uint, SubmarineInfo> group) { return group.First(); })
              .ToList();

            if (candidates.Count != 1)
            {
                voyage.IdentitySource = candidates.Count == 0
                    ? "未找到 15 分钟窗口内的唯一返航记录"
                    : "多艘潜艇返航时间相近，未自动关联";
                RememberPending(voyage, receivedAt);
                return;
            }

            ApplyMatch(voyage, candidates[0], "返航时间唯一匹配");
            ClearPending();
        }

        private static List<SubmarineInfo> GetReadyCandidates(List<SubmarineInfo> statuses)
        {
            return statuses.Where(delegate(SubmarineInfo submarine)
            {
                return submarine.Status == 1;
            }).ToList();
        }

        private void RememberPending(VoyageRecord voyage, DateTime receivedAt)
        {
            lock (_syncRoot)
            {
                _pendingVoyage = voyage;
                _pendingAt = receivedAt;
            }
        }

        private void ClearPending()
        {
            lock (_syncRoot)
            {
                _pendingVoyage = null;
                _pendingAt = DateTime.MinValue;
            }
        }

        private VoyageRecord ResolvePendingLocked(List<SubmarineInfo> statuses, DateTime receivedAt)
        {
            VoyageRecord pending = _pendingVoyage;
            if (pending == null || Math.Abs((receivedAt - _pendingAt).TotalSeconds) > PendingResolutionSeconds)
                return null;

            List<SubmarineInfo> ready = GetReadyCandidates(statuses);
            if (ready.Count != 1)
                return null;

            ApplyMatch(pending, ready[0], "返航后状态刷新匹配");
            _pendingVoyage = null;
            _pendingAt = DateTime.MinValue;
            return pending;
        }

        private static void ApplyMatch(VoyageRecord voyage, SubmarineInfo match, string source)
        {
            voyage.SubmarineName = string.IsNullOrWhiteSpace(match.Name) ? "潜艇 " + match.Slot : match.Name;
            voyage.SubmarineSlot = match.Slot;
            voyage.RegisterTime = match.RegisterTime;
            voyage.IdentitySource = source;
        }
    }
}
