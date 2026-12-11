using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using Xunit;

namespace FrontendTests;

public class BrowserTests
{
    [Fact]
    public void Chrome_CanOpenPage()
    {
        // Arrange
        using IWebDriver driver = new ChromeDriver();

        // Act
        driver.Navigate().GoToUrl("about:blank");

        // Assert
        Assert.Equal("about:blank", driver.Url);
    }
}