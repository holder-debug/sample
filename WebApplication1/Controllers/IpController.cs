using Microsoft.AspNetCore.Mvc;

namespace WebApplication1.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class IpController : ControllerBase
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public IpController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        // آی‌پی عمومی سرور (از ipify)
        [HttpGet("[action]")]
        public async Task<IActionResult> GetPublicIp()
        {
            try
            {
                var ip = await FetchPublicIpAsync();
                return Ok(new { Ip = ip });
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, $"خطا در ارتباط: {ex.Message}");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(504, "Timeout");
            }
        }

        // کشور کلاینت
        // لوکال: آی‌پی عمومی اینترنت خودتان
        // سرور واقعی: آی‌پی کاربری که API را صدا زده
        [HttpGet("[action]")]
        public async Task<IActionResult> GetClientCountry()
        {
            try
            {
                var remoteIp = HttpContext.Connection.RemoteIpAddress;

                if (remoteIp != null && remoteIp.IsIPv4MappedToIPv6)
                    remoteIp = remoteIp.MapToIPv4();

                string ip;
                if (remoteIp == null || System.Net.IPAddress.IsLoopback(remoteIp))
                    ip = await FetchPublicIpAsync();
                else
                    ip = remoteIp.ToString();

                return await LookupCountry(ip);
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, $"خطا در ارتباط: {ex.Message}");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(504, "Timeout");
            }
        }

        // کشور آی‌پی عمومی خودِ سرور
        [HttpGet("[action]")]
        public async Task<IActionResult> GetPublicCountry()
        {
            try
            {
                var ip = await FetchPublicIpAsync();
                return await LookupCountry(ip);
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, $"خطا در ارتباط: {ex.Message}");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(504, "Timeout");
            }
        }

        // ---------- متدهای کمکی ----------

        private async Task<string> FetchPublicIpAsync()
        {
            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);

            return (await client.GetStringAsync("https://api.ipify.org")).Trim();
        }

        private async Task<IActionResult> LookupCountry(string ip)
        {
            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);

            try
            {
                var info = await client.GetFromJsonAsync<GeoInfo>($"https://ipapi.co/{ip}/json/");
                return Ok(new
                {
                    Ip = ip,
                    Country = info?.Country_Name,
                    CountryCode = info?.Country_Code,
                    City = info?.City
                });
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, $"خطا در دریافت کشور: {ex.Message}");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(504, "Timeout");
            }
        }
    }

    public record GeoInfo(string Ip, string Country_Name, string Country_Code, string City);
}