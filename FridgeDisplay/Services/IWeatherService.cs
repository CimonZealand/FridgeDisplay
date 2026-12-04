using FridgeDisplay.Models;

namespace FridgeDisplay.Services
{
    public interface IWeatherService
    {
        Task<WeatherDto> GetCurrentWeatherAsync();
    }
}
