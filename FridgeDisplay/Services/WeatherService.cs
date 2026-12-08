using FridgeDisplay.Models;
using FridgeDisplay.Models.FridgeDisplay.Models;
using System.Net.Http.Json;
using System.Text.Json;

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

            OpenMeteoResponse? response;

            try
            {
                response = await _httpClient.GetFromJsonAsync<OpenMeteoResponse>(url);
            }
            catch (JsonException ex)
            {
                throw new HttpRequestException(
                    "Open-Meteo returnerede ugyldig JSON.", ex);
            }
            catch (TaskCanceledException ex)
            {
                throw new HttpRequestException(
                    "Open-Meteo svarede ikke inden for tidsgrænsen.", ex);
            }

            if (response == null || response.Current == null)
            {
                throw new HttpRequestException("Open-Meteo returnerede ingen vejrdata.");
            }
            if (response.Current.Temperature == null ||
                response.Current.Humidity == null ||
                response.Current.WeatherCode == null ||
                response.Current.Time == null)
            {
                throw new HttpRequestException("Open-Meteo returnerede ufuldstændige vejrdata.");
            }
            return new WeatherDto
            {
                Location = "Roskilde",
                Temperature = response.Current.Temperature.Value,
                Humidity = response.Current.Humidity.Value,
                WeatherCode = response.Current.WeatherCode.Value,
                Timestamp = response.Current.Time.Value
            };
        }
    }
}