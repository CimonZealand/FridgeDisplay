using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using Xunit;

namespace FrontendTests;

public class WeatherDisplayTests
{
    [Fact]
    public void WeatherDisplay_ShowsWeatherData()
    {
        // Arrange
        using IWebDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        // Act
        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        IWebElement weatherContent = wait.Until(d =>
            d.FindElement(By.ClassName("weather-content")));

        // Assert
        Assert.True(weatherContent.Displayed);
        Assert.Contains("Roskilde", weatherContent.Text);
        Assert.Contains("Temperatur", weatherContent.Text);
        Assert.Contains("Luftfugtighed", weatherContent.Text);

        var weatherValues = weatherContent.FindElements(
            By.ClassName("weather-value"));

        Assert.Equal(2, weatherValues.Count);
        Assert.Contains("°C", weatherValues[0].Text);
        Assert.Contains("%", weatherValues[1].Text);

        Assert.Contains("Vejrdata fra", weatherContent.Text);
    }

    [Fact]
    public void WeatherDisplay_ShowsErrorWhenUnavailable()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();

        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        driver.ExecuteCdpCommand("Network.enable",
            new Dictionary<string, object?>());

        driver.ExecuteCdpCommand("Network.setBlockedURLs",
            new Dictionary<string, object?>
            {
                { "urls", new[] { "*/api/weather*" } }
            });

        // Act
        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Assert
        Assert.True(wait.Until(d =>
            d.FindElement(By.ClassName("weather-display"))
                .Text.Contains("Vejrdata er midlertidigt utilgængelige.")));
        var readings = wait.Until(d =>
        {
            var elements = d.FindElements(
                By.CssSelector(".readings .reading-number"));

            return elements.Count == 2 &&
                   elements.All(e => e.Displayed &&
                                     e.Text != "—" &&
                                     !string.IsNullOrWhiteSpace(e.Text))
                ? elements
                : null;
        });

        Assert.Equal(2, readings.Count);
    }
}