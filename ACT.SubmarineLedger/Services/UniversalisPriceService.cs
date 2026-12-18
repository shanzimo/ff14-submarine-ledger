using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.Serialization.Json;
using System.Threading.Tasks;

namespace ACT.SubmarineLedger.Services
{
    public sealed class PriceFetchResult
    {
        public bool Success { get; set; }
        public long UnitPrice { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string Error { get; set; }
    }

    public sealed class UniversalisPriceService
    {
        public async Task<PriceFetchResult> FetchAsync(uint itemId, bool isHq, string dataCenter, int entries)
        {
            string url = "https://universalis.app/api/v2/" +
                         Uri.EscapeDataString(dataCenter) + "/" +
                         itemId.ToString(CultureInfo.InvariantCulture) +
                         "?listings=0&entries=" + entries.ToString(CultureInfo.InvariantCulture) +
                         "&fields=itemID,lastUploadTime,averagePriceNQ,averagePriceHQ";

            try
            {
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
                request.Method = "GET";
                request.Accept = "application/json";
                request.UserAgent = "ACT.SubmarineLedger/1.0";
                request.Timeout = 15000;
                request.ReadWriteTimeout = 15000;

                using (WebResponse response = await request.GetResponseAsync().ConfigureAwait(false))
                using (Stream stream = response.GetResponseStream())
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(UniversalisResponse));
                    UniversalisResponse data = (UniversalisResponse)serializer.ReadObject(stream);
                    double rawPrice = isHq ? data.AveragePriceHq : data.AveragePriceNq;
                    long roundedPrice = GilMath.RoundUnitPrice(rawPrice);
                    if (roundedPrice <= 0)
                    {
                        return new PriceFetchResult
                        {
                            Success = false,
                            Error = "没有近期 " + (isHq ? "HQ" : "NQ") + " 成交记录"
                        };
                    }

                    return new PriceFetchResult
                    {
                        Success = true,
                        UnitPrice = roundedPrice,
                        UpdatedAt = FromUnixMilliseconds(data.LastUploadTime)
                    };
                }
            }
            catch (Exception exception)
            {
                return new PriceFetchResult
                {
                    Success = false,
                    Error = exception.Message
                };
            }
        }

        private static DateTime FromUnixMilliseconds(long milliseconds)
        {
            if (milliseconds <= 0)
                return DateTime.Now;

            return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                .AddMilliseconds(milliseconds)
                .ToLocalTime();
        }
    }
}
