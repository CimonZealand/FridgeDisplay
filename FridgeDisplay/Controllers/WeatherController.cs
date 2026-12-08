using FridgeDisplay.Services;
using Microsoft.AspNetCore.Mvc;

namespace FridgeDisplay.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WeatherController : ControllerBase
    {
        private readonly IWeatherService _weatherService;

        public WeatherController(IWeatherService weatherService)
        {
            _weatherService = weatherService;
        }

        [HttpGet]
        public async Task<IActionResult> GetCurrentWeather()
        {
            try
            {
                var weather = await _weatherService.GetCurrentWeatherAsync();

                return Ok(weather);
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, "Vejrdata er midlertidigt utilgængelige.");
            }
        }
    }
}