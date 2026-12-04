using FridgeDisplay.Services;
using Moq;
using Moq.Protected;
using System.Net;
using System.Text;
using Xunit;

public class WeatherServiceTests
{
    [Fact]
    public async Task GetCurrentWeatherAsync_ReturnsCorrectWeatherData()
    {
        // Arrange
        string json = """
        {
            "current": {
                "time": "2026-12-03T13:15",
                "temperature_2m": 6.1,
                "relative_humidity_2m": 94,
                "weather_code": 1
            }
        }
        """;

        var mockHandler = new Mock<HttpMessageHandler>();

        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(
                    json, Encoding.UTF8, "application/json")
            });

        var httpClient = new HttpClient(mockHandler.Object);
        var service = new WeatherService(httpClient);

        // Act
        var result = await service.GetCurrentWeatherAsync();

        // Assert
        Assert.Equal("Roskilde", result.Location);
        Assert.Equal(6.1, result.Temperature);
        Assert.Equal(94.0, result.Humidity);
        Assert.Equal(1, result.WeatherCode);
        Assert.Equal(new DateTime(2026, 12, 3, 13, 15, 0), result.Timestamp);
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_ApiUnavailable_ThrowsException()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();

        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.ServiceUnavailable
            });

        var httpClient = new HttpClient(mockHandler.Object);
        var service = new WeatherService(httpClient);

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(
            () => service.GetCurrentWeatherAsync());
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_MissingCurrentData_ThrowsException()
    {
        // Arrange
        string json = "{}";

        var mockHandler = new Mock<HttpMessageHandler>();

        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(
                    json, Encoding.UTF8, "application/json")
            });

        var httpClient = new HttpClient(mockHandler.Object);
        var service = new WeatherService(httpClient);

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(
            () => service.GetCurrentWeatherAsync());
    }

    [Theory] // Theory tester for hver manglende vejrdata-egenskab (temperature_2m, relative_humidity_2m, weather_code, time). Fact kører kun en gang.
    [InlineData("temperature_2m")]
    [InlineData("relative_humidity_2m")]
    [InlineData("weather_code")]
    [InlineData("time")]
    public async Task GetCurrentWeatherAsync_MissingProperty_ThrowsException(
    string missingProperty)
    {
        // Arrange
        var weatherData = new Dictionary<string, object>
    {
        { "temperature_2m", 6.1 },
        { "relative_humidity_2m", 94 },
        { "weather_code", 1 },
        { "time", "2026-12-03T13:15" }
    };

        weatherData.Remove(missingProperty);

        string json = System.Text.Json.JsonSerializer.Serialize(
            new { current = weatherData });

        var mockHandler = new Mock<HttpMessageHandler>();

        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(
                    json, Encoding.UTF8, "application/json")
            });

        var httpClient = new HttpClient(mockHandler.Object);
        var service = new WeatherService(httpClient);

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(
            () => service.GetCurrentWeatherAsync());
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_InvalidJson_ThrowsException()
    {
        // Arrange
        string json = "Invalid JSON";

        var mockHandler = new Mock<HttpMessageHandler>();

        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(
                    json, Encoding.UTF8, "application/json")
            });

        var httpClient = new HttpClient(mockHandler.Object);
        var service = new WeatherService(httpClient);

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(
            () => service.GetCurrentWeatherAsync());
    }

    [Fact]
    public async Task GetCurrentWeatherAsync_Timeout_ThrowsException()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();

        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new TaskCanceledException());

        var httpClient = new HttpClient(mockHandler.Object);
        var service = new WeatherService(httpClient);

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(
            () => service.GetCurrentWeatherAsync());
    }

}