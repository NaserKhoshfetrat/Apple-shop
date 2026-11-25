using AppleShop.Services.ShoppingCartApi.Models.Dtos;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AppleShop.Services.ShoppingCartApi.Repository
{
    public interface ICouponRepository
    {
        Task<CouponDto> GetCoupon(string couponName);
    }

    public class CouponRepository : ICouponRepository
    {
        private readonly HttpClient client;
        private readonly IConfiguration configuration;
        private readonly string relativeUrl;

        public CouponRepository(HttpClient client, IConfiguration configuration)
        {
            this.client = client;
            this.configuration = configuration;
            relativeUrl = configuration["ServiceConfiguration:CouponApi:GetCouponRelativeUrl"]!;
        }

        public async Task<CouponDto> GetCoupon(string couponName)
        {
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
            string path = $"{relativeUrl}/{couponName}";

            var response = await client.GetAsync(path);
            var apiContent = await response.Content.ReadAsStringAsync();
            var resp = JsonSerializer.Deserialize<BaseResponseDto<CouponDto>>(apiContent, options);
            if (resp.IsSuccessful)
            {
                return resp.Result;
            }

            return new CouponDto();
        }
    }
}