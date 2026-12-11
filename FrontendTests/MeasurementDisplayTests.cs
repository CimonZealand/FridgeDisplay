
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using Xunit;

namespace FrontendTests;

public class MeasurementDisplayTests
{
    [Fact]
    public void MeasurementDisplay_ShowsTemperatureAndHumidity()
    {
        // Arrange
        using IWebDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(20));

        // Act
        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        var readings = wait.Until(d =>
        {
            var elements = d.FindElements(
                By.CssSelector(".readings .reading-number"));

            return elements.Count == 2 &&
                   elements.All(e => e.Displayed &&
                                     !string.IsNullOrWhiteSpace(e.Text))
                ? elements
                : null;
        });

        // Assert
        // Kontrollerer, at vi har fundet begge målingsfelter.
        Assert.Equal(2, readings.Count);

        // Kontrollerer, at temperaturværdien ikke er tom.
        Assert.False(string.IsNullOrWhiteSpace(readings[0].Text));

        // Finder temperaturens enhed (°C) i HTML'en.
        var temperatureUnit = driver.FindElement(
            By.CssSelector("[aria-labelledby='temperature-heading'] .reading-unit"));

        // Kontrollerer, at temperaturen vises med enheden °C.
        Assert.Equal("°C", temperatureUnit.Text);

        // Kontrollerer, at luftfugtighedsværdien ikke er tom.
        Assert.False(string.IsNullOrWhiteSpace(readings[1].Text));

        // Finder luftfugtighedens enhed (%) i HTML'en.
        var humidityUnit = driver.FindElement(
            By.CssSelector("[aria-labelledby='humidity-heading'] .reading-unit"));

        // Kontrollerer, at luftfugtigheden vises med enheden %.
        Assert.Equal("%", humidityUnit.Text);
    }


    [Fact]
    public void MeasurementDisplay_ShowsCorrectSummaryStatus()
    {
        // Arrange
        using IWebDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        // Act
        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Vent på, at begge målingers status bliver vist.
        wait.Until(d =>
            d.FindElements(By.CssSelector(".reading-detail .status-label"))
                .Count == 2 &&
            d.FindElements(By.CssSelector(".reading-detail .status-label"))
                .All(e => e.Displayed && !string.IsNullOrWhiteSpace(e.Text)));

        // Hent status for temperatur og luftfugtighed.
        var statuses = driver.FindElements(
            By.CssSelector(".reading-detail .status-label"));

        string temperatureStatus = statuses[0].Text.Trim();
        string humidityStatus = statuses[1].Text.Trim();

        // Find den samlede status.
        string summaryStatus = driver.FindElement(
            By.CssSelector(".monitor-status .status-label")).Text.Trim();

        // Beregn den forventede samlede status ud fra de individuelle statusser.
        string expectedStatus;

        if (temperatureStatus == "Alarm" || humidityStatus == "Alarm")
            expectedStatus = "Alarm";
        else if (temperatureStatus == "Advarsel" || humidityStatus == "Advarsel")
            expectedStatus = "Advarsel";
        else if (temperatureStatus == "Optimal" && humidityStatus == "Optimal")
            expectedStatus = "Optimal";
        else
            expectedStatus = "Måling eller grænser mangler";

        // Assert
        // Kontrollerer, at den samlede status stemmer med de individuelle statusser.
        Assert.Equal(expectedStatus, summaryStatus);
    }

    [Fact]
    public void MeasurementWarning_ShowsWhenMeasurementIsOlderThanFiveMinutes()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        // Får browserens ur til at gå seks minutter frem.
        // Det ændrer ikke computerens rigtige ur.
        driver.ExecuteCdpCommand(
            "Page.addScriptToEvaluateOnNewDocument",
            new Dictionary<string, object?>
            {
                {
                    "source",
                    "const originalDateNow = Date.now.bind(Date); " +
                    "Date.now = () => originalDateNow() + 6 * 60 * 1000;"
                }
            });

        // Act
        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Venter på, at advarslen bliver vist.
        var warning = wait.Until(d =>
        {
            var element = d.FindElement(
                By.CssSelector(".measurement-warning"));

            return element.Displayed ? element : null;
        });

        // Assert
        Assert.Contains(
            "Vi modtager ikke nye målinger fra køleskabet.",
            warning.Text);
    }



    [Fact]
    public void MeasurementWarning_DoesNotShowWhenMeasurementIsNew()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        // Erstatter API-svaret med en ny testmåling.
        driver.ExecuteCdpCommand(
            "Page.addScriptToEvaluateOnNewDocument",
            new Dictionary<string, object?>
            {
            {
                "source",
                """
                Object.defineProperty(window, "axios", {
                    configurable: true,
                    set(value) {
                        const originalGet = value.get.bind(value);

                        value.get = (url, ...args) => {
                            if (url.includes("/api/measurements/latest")) {
                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        temperature: 4,
                                        humidity: 50,
                                        doorClosed: true,
                                        timestamp: new Date().toISOString().slice(0, -1)
                                    }
                                });
                            }

                            return originalGet(url, ...args);
                        };

                        Object.defineProperty(window, "axios", {
                            value: value,
                            writable: true,
                            configurable: true
                        });
                    }
                });
                """
            }
            });

        // Act
        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Venter på, at målingen er hentet og vises.
        wait.Until(d =>
            d.FindElements(By.CssSelector(".readings .reading-number"))
                .Count == 2 &&
            d.FindElements(By.CssSelector(".readings .reading-number"))
                .All(e => e.Displayed &&
                          !string.IsNullOrWhiteSpace(e.Text)));

        // Assert
        var warnings = driver.FindElements(
            By.CssSelector(".measurement-warning"));

        // Kontrollerer, at advarslen ikke vises.
        Assert.DoesNotContain(warnings, warning => warning.Displayed);
    }

    [Fact]
    public void MeasurementWarning_ShowsWhenTimestampIsMissing()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        // Erstatter API-svaret med en testmåling uden timestamp.
        driver.ExecuteCdpCommand(
            "Page.addScriptToEvaluateOnNewDocument",
            new Dictionary<string, object?>
            {
            {
                "source",
                """
                Object.defineProperty(window, "axios", {
                    configurable: true,
                    set(value) {
                        const originalGet = value.get.bind(value);

                        value.get = (url, ...args) => {
                            if (url.includes("/api/measurements/latest")) {
                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        temperature: 4,
                                        humidity: 50,
                                        doorClosed: true,
                                        timestamp: null
                                    }
                                });
                            }

                            return originalGet(url, ...args);
                        };

                        Object.defineProperty(window, "axios", {
                            value: value,
                            writable: true,
                            configurable: true
                        });
                    }
                });
                """
            }
            });

        // Act
        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Venter på, at målingen er hentet og vises.
        wait.Until(d =>
            d.FindElements(By.CssSelector(".readings .reading-number"))
                .Count == 2 &&
            d.FindElements(By.CssSelector(".readings .reading-number"))
                .All(e => e.Displayed &&
                          !string.IsNullOrWhiteSpace(e.Text)));

        // Assert
        var warning = wait.Until(d =>
        {
            var element = d.FindElement(
                By.CssSelector(".measurement-warning"));

            return element.Displayed ? element : null;
        });

        // Kontrollerer, at advarslen vises.
        Assert.Contains(
            "Vi modtager ikke nye målinger fra køleskabet.",
            warning.Text);
    }


    [Fact]
    public void MeasurementWarning_DisappearsWhenNewMeasurementArrives()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(30));

        // Returnerer først en gammel måling og derefter en ny måling.
        driver.ExecuteCdpCommand(
            "Page.addScriptToEvaluateOnNewDocument",
            new Dictionary<string, object?>
            {
            {
                "source",
                """
                Object.defineProperty(window, "axios", {
                    configurable: true,
                    set(value) {
                        const originalGet = value.get.bind(value);
                        let measurementRequestCount = 0;

                        value.get = (url, ...args) => {
                            if (url.includes("/api/measurements/latest")) {
                                measurementRequestCount++;

                                const isFirstRequest =
                                    measurementRequestCount === 1;

                                const timestamp = isFirstRequest
                                    ? new Date(Date.now() - 6 * 60 * 1000)
                                    : new Date();

                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        temperature: 4,
                                        humidity: 50,
                                        doorClosed: true,
                                        timestamp: timestamp.toISOString().slice(0, -1)
                                    }
                                });
                            }

                            return originalGet(url, ...args);
                        };

                        Object.defineProperty(window, "axios", {
                            value: value,
                            writable: true,
                            configurable: true
                        });
                    }
                });
                """
            }
            });

        // Act
        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Venter på, at advarslen vises for den gamle måling.
        var warning = wait.Until(d =>
        {
            var element = d.FindElement(
                By.CssSelector(".measurement-warning"));

            return element.Displayed ? element : null;
        });

        // Kontrollerer, at advarslen vises.
        Assert.True(warning.Displayed);

        // Venter på, at næste måling modtages, og advarslen forsvinder.
        wait.Until(d =>
        {
            var warnings = d.FindElements(
                By.CssSelector(".measurement-warning"));

            return warnings.Count == 0 ||
                   warnings.All(element => !element.Displayed);
        });

        // Assert

        //tester om advarslen forsvinder. Kan ikke benytte 'Assert.Empty()', da der er en transition på advarslen. 
        var warnings = driver.FindElements(
    By.CssSelector(".measurement-warning"));

        // Kontrollerer, at advarslen ikke længere er synlig.
        Assert.DoesNotContain(warnings, warning => warning.Displayed);
    }

    [Fact]
    public void MeasurementDisplay_ShowsAlarmWhenTemperatureIsOutsideInterval()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        // Erstatter API-svarene med vores egne testdata.
        driver.ExecuteCdpCommand(
            "Page.addScriptToEvaluateOnNewDocument",
            new Dictionary<string, object?>
            {
            {
                "source",
                """
                Object.defineProperty(window, "axios", {
                    configurable: true,
                    set(value) {
                        const originalGet = value.get.bind(value);

                        value.get = (url, ...args) => {
                            if (url.includes("/api/measurements/latest")) {
                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        temperature: 20,
                                        humidity: 50,
                                        doorClosed: true,
                                        timestamp: new Date().toISOString().slice(0, -1)
                                    }
                                });
                            }

                            if (url.includes("/api/interval")) {
                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        id: 1,
                                        minTemperature: 2,
                                        maxTemperature: 5,
                                        minHumidity: 30,
                                        maxHumidity: 70,
                                        humidityWarningMargin: 5
                                    }
                                });
                            }

                            return originalGet(url, ...args);
                        };

                        Object.defineProperty(window, "axios", {
                            value: value,
                            writable: true,
                            configurable: true
                        });
                    }
                });
                """
            }
            });

        // Act
        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Venter på, at den samlede status bliver Alarm.
        var alarmStatus = wait.Until(d =>
        {
            var element = d.FindElement(
                By.CssSelector(".monitor-status .status-label"));

            return element.Displayed && element.Text.Contains("Alarm")
                ? element
                : null;
        });

        // Assert
        Assert.Contains("Alarm", alarmStatus.Text);
    }


    [Fact]
    public void AlarmControls_CanSnoozeAlarm()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        // Erstatter API-svarene med vores egne testdata.
        driver.ExecuteCdpCommand(
            "Page.addScriptToEvaluateOnNewDocument",
            new Dictionary<string, object?>
            {
            {
                "source",
                """
                Object.defineProperty(window, "axios", {
                    configurable: true,
                    set(value) {
                        const originalGet = value.get.bind(value);

                        value.get = (url, ...args) => {
                            if (url.includes("/api/measurements/latest")) {
                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        temperature: 20,
                                        humidity: 50,
                                        doorClosed: true,
                                        timestamp: new Date().toISOString().slice(0, -1)
                                    }
                                });
                            }

                            if (url.includes("/api/interval")) {
                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        id: 1,
                                        minTemperature: 2,
                                        maxTemperature: 5,
                                        minHumidity: 30,
                                        maxHumidity: 70,
                                        humidityWarningMargin: 5
                                    }
                                });
                            }

                            return originalGet(url, ...args);
                        };

                        Object.defineProperty(window, "axios", {
                            value: value,
                            writable: true,
                            configurable: true
                        });
                    }
                });
                """
            }
            });

        // Act
        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Venter på, at pauseknappen bliver vist.
        var pauseButton = wait.Until(d =>
        {
            var element = d.FindElement(
                By.ClassName("alarm-pause-button"));

            return element.Displayed ? element : null;
        });

        // Klikker på Pause alarm.
        pauseButton.Click();

        // Venter på, at nedtællingen bliver vist.
        var countdown = wait.Until(d =>
        {
            var element = d.FindElement(
                By.ClassName("alarm-countdown"));

            return element.Displayed ? element : null;
        });

        // Assert
        // Kontrollerer, at knappen er markeret som sat på pause.
        Assert.Contains(
            "is-snoozed",
            driver.FindElement(By.ClassName("alarm-pause-button"))
                .GetAttribute("class"));

        // Kontrollerer, at nedtællingen vises.
        Assert.Matches(@"0:0[1-5]", countdown.Text.Trim());
    }


    [Fact]
    public void AlarmControls_CanStopAlarmSound()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        // Erstatter API-svarene med vores egne testdata.
        driver.ExecuteCdpCommand(
            "Page.addScriptToEvaluateOnNewDocument",
            new Dictionary<string, object?>
            {
            {
                "source",
                """
                Object.defineProperty(window, "axios", {
                    configurable: true,
                    set(value) {
                        const originalGet = value.get.bind(value);

                        value.get = (url, ...args) => {
                            if (url.includes("/api/measurements/latest")) {
                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        temperature: 20,
                                        humidity: 50,
                                        doorClosed: true,
                                        timestamp: new Date().toISOString().slice(0, -1)
                                    }
                                });
                            }

                            if (url.includes("/api/interval")) {
                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        id: 1,
                                        minTemperature: 2,
                                        maxTemperature: 5,
                                        minHumidity: 30,
                                        maxHumidity: 70,
                                        humidityWarningMargin: 5
                                    }
                                });
                            }

                            return originalGet(url, ...args);
                        };

                        Object.defineProperty(window, "axios", {
                            value: value,
                            writable: true,
                            configurable: true
                        });
                    }
                });
                """
            }
            });

        // Act
        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Venter på, at alarmknapperne bliver vist.
        var stopButton = wait.Until(d =>
        {
            var element = d.FindElement(
                By.ClassName("alarm-stop-button"));

            return element.Displayed ? element : null;
        });

        // Klikker på Stop alarmlyden.
        stopButton.Click();

        // Venter på, at alarmknapperne forsvinder.
        wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.ClassName("alarm-stop-button"));

            return buttons.Count == 0 ||
                   buttons.All(button => !button.Displayed);
        });

        // Assert
        // Kontrollerer, at alarmstatus stadig er aktiv.
        var summaryStatus = driver.FindElement(
            By.CssSelector(".monitor-status .status-label"));

        Assert.Contains("Alarm", summaryStatus.Text);

        // Kontrollerer, at alarmknapperne ikke længere vises.
        var remainingButtons = driver.FindElements(
            By.ClassName("alarm-stop-button"));

        Assert.DoesNotContain(
            remainingButtons,
            button => button.Displayed);
    }


    [Fact]
    public void AlarmControls_AlarmCanBeActivatedAgainAfterBeingStopped()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(35));

        // Returnerer først en alarmmåling, derefter en normal måling
        // og til sidst endnu en alarmmåling.
        driver.ExecuteCdpCommand(
            "Page.addScriptToEvaluateOnNewDocument",
            new Dictionary<string, object?>
            {
            {
                "source",
                """
                Object.defineProperty(window, "axios", {
                    configurable: true,
                    set(value) {
                        const originalGet = value.get.bind(value);
                        let measurementRequestCount = 0;

                        value.get = (url, ...args) => {
                            if (url.includes("/api/measurements/latest")) {
                                measurementRequestCount++;

                                const temperature =
                                    measurementRequestCount === 2 ? 4 : 20;

                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        temperature: temperature,
                                        humidity: 50,
                                        doorClosed: true,
                                        timestamp: new Date().toISOString().slice(0, -1)
                                    }
                                });
                            }

                            if (url.includes("/api/interval")) {
                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        id: 1,
                                        minTemperature: 2,
                                        maxTemperature: 5,
                                        minHumidity: 30,
                                        maxHumidity: 70,
                                        humidityWarningMargin: 5
                                    }
                                });
                            }

                            return originalGet(url, ...args);
                        };

                        Object.defineProperty(window, "axios", {
                            value: value,
                            writable: true,
                            configurable: true
                        });
                    }
                });
                """
            }
            });

        // Act
        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Venter på, at den første alarm aktiveres.
        var stopButton = wait.Until(d =>
        {
            var element = d.FindElement(
                By.ClassName("alarm-stop-button"));

            return element.Displayed ? element : null;
        });

        // Stopper alarmlyden.
        stopButton.Click();

        // Venter på, at den næste måling fjerner alarmstatussen.
        wait.Until(d =>
            d.FindElement(
                By.CssSelector(".monitor-status .status-label"))
            .Text.Trim() == "Optimal");

        // Venter på, at den tredje måling aktiverer alarmen igen.
        var newStopButton = wait.Until(d =>
        {
            var element = d.FindElement(
                By.ClassName("alarm-stop-button"));

            return element.Displayed ? element : null;
        });

        // Assert
        // Kontrollerer, at alarmstatus er aktiv igen.
        Assert.Contains(
            "Alarm",
            driver.FindElement(
                By.CssSelector(".monitor-status .status-label")).Text);

        // Kontrollerer, at alarmknapperne er synlige igen.
        Assert.True(newStopButton.Displayed);
    }


    [Fact]
    public void MeasurementDisplay_AlarmDisappearsWhenTemperatureReturnsToNormal()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(25));

        // Returnerer først en alarmmåling og derefter en normal måling.
        driver.ExecuteCdpCommand(
            "Page.addScriptToEvaluateOnNewDocument",
            new Dictionary<string, object?>
            {
            {
                "source",
                """
                Object.defineProperty(window, "axios", {
                    configurable: true,
                    set(value) {
                        const originalGet = value.get.bind(value);
                        let measurementRequestCount = 0;

                        value.get = (url, ...args) => {
                            if (url.includes("/api/measurements/latest")) {
                                measurementRequestCount++;

                                const temperature =
                                    measurementRequestCount === 1 ? 20 : 4;

                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        temperature: temperature,
                                        humidity: 50,
                                        doorClosed: true,
                                        timestamp: new Date().toISOString().slice(0, -1)
                                    }
                                });
                            }

                            if (url.includes("/api/interval")) {
                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        id: 1,
                                        minTemperature: 2,
                                        maxTemperature: 5,
                                        minHumidity: 30,
                                        maxHumidity: 70,
                                        humidityWarningMargin: 5
                                    }
                                });
                            }

                            return originalGet(url, ...args);
                        };

                        Object.defineProperty(window, "axios", {
                            value: value,
                            writable: true,
                            configurable: true
                        });
                    }
                });
                """
            }
            });

        // Act
        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Venter på, at den første alarm aktiveres.
        wait.Until(d =>
            d.FindElement(
                By.CssSelector(".monitor-status .status-label"))
            .Text.Trim() == "Alarm");

        // Venter på, at næste måling fjerner alarmen.
        var normalStatus = wait.Until(d =>
        {
            var element = d.FindElement(
                By.CssSelector(".monitor-status .status-label"));

            return element.Text.Trim() == "Optimal"
                ? element
                : null;
        });

        // Assert
        Assert.Equal("Optimal", normalStatus.Text.Trim());

        // Kontrollerer, at alarmknapperne ikke længere vises.
        var alarmButtons = driver.FindElements(
            By.ClassName("alarm-stop-button"));

        Assert.DoesNotContain(
            alarmButtons,
            button => button.Displayed);
    }

}
