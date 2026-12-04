using FridgeDisplay.Controllers;
using FridgeDisplay.Models;
using FridgeDisplay.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

public class WeatherControllerTests
{
    [Fact]
    public async Task GetCurrentWeather_ReturnsOkWithWeatherData()
    {
        // Arrange
        var weather = new WeatherDto
        {
            Location = "Roskilde",
            Temperature = 6.1,
            Humidity = 94,
            WeatherCode = 1,
            Timestamp = new DateTime(2026, 12, 3, 13, 15, 0)
        };

        var mockService = new Mock<IWeatherService>();

        mockService
            .Setup(s => s.GetCurrentWeatherAsync())
            .ReturnsAsync(weather);

        var controller = new WeatherController(mockService.Object);

        // Act
        var result = await controller.GetCurrentWeather();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(weather, okResult.Value);
    }

    [Fact]
    public async Task GetCurrentWeather_ApiUnavailable_Returns503()
    {
        // Arrange
        var mockService = new Mock<IWeatherService>();

        mockService
            .Setup(s => s.GetCurrentWeatherAsync())
            .ThrowsAsync(new HttpRequestException());

        var controller = new WeatherController(mockService.Object);

        // Act
        var result = await controller.GetCurrentWeather();

        // Assert
        var statusResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(503, statusResult.StatusCode);
    }
}
