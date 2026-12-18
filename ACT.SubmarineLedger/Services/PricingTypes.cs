using System;
using System.Text;
using System.Runtime.Serialization;

namespace ACT.SubmarineLedger.Services
{
    [DataContract]
    internal sealed class UniversalisResponse
    {
        [DataMember(Name = "averagePriceNQ")]
        public double AveragePriceNq { get; set; }

        [DataMember(Name = "averagePriceHQ")]
        public double AveragePriceHq { get; set; }

        [DataMember(Name = "lastUploadTime")]
        public long LastUploadTime { get; set; }
    }

    internal static class PriceKey
    {
        public static string Create(uint itemId, bool isHq)
        {
            return itemId.ToString() + (isHq ? ":HQ" : ":NQ");
        }
    }

    internal static class GilMath
    {
        public static long RoundUnitPrice(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0 || value > long.MaxValue)
                return 0;

            return (long)Math.Round(value, 0, MidpointRounding.AwayFromZero);
        }

        public static long Total(long unitPrice, int quantity)
        {
            if (unitPrice < 0 || quantity < 0)
                throw new ArgumentOutOfRangeException();

            return checked(unitPrice * quantity);
        }
    }
}
