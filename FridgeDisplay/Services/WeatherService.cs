using FridgeDisplay.Models;
using FridgeDisplay.Models.FridgeDisplay.Models;
using System.Net.Http.Json;

namespace FridgeDisplay.Services
{
    public class WeatherService : IWeatherService
    {
        private readonly HttpClient _httpClient;

        public WeatherService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<WeatherDto> GetCurrentWeatherAsync()
        {
            string url = "https://api.open-meteo.com/v1/forecast?latitude=55.64&longitude=12.08&current=temperature_2m,relative_humidity_2m,weather_code&timezone=Europe%2FCopenhagen";

            var response = await _httpClient.GetFromJsonAsync<OpenMeteoResponse>(url);

            return new WeatherDto
            {
                Location = "Roskilde",
                Temperature = response.Current.Temperature,
                Humidity = response.Current.Humidity,
                WeatherCode = response.Current.WeatherCode,
                Timestamp = response.Current.Time
            };
        }
    }
}