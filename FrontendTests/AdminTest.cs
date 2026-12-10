
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using Xunit;

namespace FrontendTests;

public class AdminTest
{
    [Fact]
    public void IntervalEditor_CanBeOpened()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();

        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        // Åbner hjemmesiden.
        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Opretter en admin-session i browseren.
        driver.ExecuteScript("""
            sessionStorage.setItem("adminToken", "test-token");
            sessionStorage.setItem(
                "adminExpires",
                String(Date.now() + 30 * 60 * 1000)
            );
            """);

        // Genindlæser siden, så Vue læser admin-sessionen.
        driver.Navigate().Refresh();

        // Venter på, at knappen til at indstille grænser vises.
        var editorButton = wait.Until(d =>
        {
            var element = d.FindElement(
                By.XPath("//button[contains(normalize-space(.), 'Indstil grænser')]"));

            return element.Displayed ? element : null;
        });

        // Åbner interval-editoren.
        editorButton.Click();

        // Venter på, at interval-editorens overskrift vises.
        var editorHeading = wait.Until(d =>
        {
            var element = d.FindElement(By.Id("interval-heading"));

            return element.Displayed ? element : null;
        });

        // Assert
        Assert.Equal("Indstil grænser", editorHeading.Text);
    }

    [Fact]
    public void IntervalEditor_ShowsMockedIntervalValues()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();

        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        // Åbner hjemmesiden.
        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Opretter en admin-session i browseren.
        driver.ExecuteScript("""
            sessionStorage.setItem("adminToken", "test-token");
            sessionStorage.setItem(
                "adminExpires",
                String(Date.now() + 30 * 60 * 1000)
            );
            """);

        // Installerer Axios-mocken, før sidens scripts indlæses.
        driver.ExecuteCdpCommand(
            "Page.addScriptToEvaluateOnNewDocument",
            new Dictionary<string, object?>
            {
                ["source"] = """
                    Object.defineProperty(window, "axios", {
                        configurable: true,
                        set(value) {
                            const originalGet = value.get.bind(value);

                            value.get = (url, ...args) => {
                                if (url.includes("/api/interval")) {
                                    return Promise.resolve({
                                        status: 200,
                                        data: {
                                            id: 1,
                                            minTemperature: 2,
                                            maxTemperature: 6,
                                            minHumidity: 30,
                                            maxHumidity: 70,
                                            humidityWarningMargin: 5
                                        }
                                    });
                                }

                                return originalGet(url, ...args);
                            };

                            Object.defineProperty(window, "axios", {
                                value,
                                writable: true,
                                configurable: true
                            });
                        }
                    });
                    """
            });

        // Genindlæser siden, så mocken installeres før Axios bruges.
        driver.Navigate().Refresh();

        // Act
        // Venter på knappen til at indstille grænser.
        var editorButton = wait.Until(d =>
        {
            var element = d.FindElement(
                By.XPath("//button[contains(normalize-space(.), 'Indstil grænser')]"));

            return element.Displayed && element.Enabled ? element : null;
        });

        // Åbner interval-editoren.
        editorButton.Click();

        // Venter på, at editoren vises.
        wait.Until(d =>
            d.FindElement(By.Id("interval-heading")).Displayed);

        // Finder de fire inputfelter.
        var inputs = driver.FindElements(
            By.CssSelector(".interval-fields input[type='number']"));

        // Assert
        // Kontrollerer, at alle fire inputfelter findes.
        Assert.Equal(4, inputs.Count);

        // Kontrollerer temperaturgrænserne.
        Assert.Equal("2", inputs[0].GetAttribute("value"));
        Assert.Equal("6", inputs[1].GetAttribute("value"));

        // Kontrollerer luftfugtighedsgrænserne.
        Assert.Equal("30", inputs[2].GetAttribute("value"));
        Assert.Equal("70", inputs[3].GetAttribute("value"));
    }


    [Fact]
    public void IntervalEditor_CanChangeIntervalValues()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();

        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        // Åbner hjemmesiden.
        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Opretter en admin-session i browseren.
        driver.ExecuteScript("""
        sessionStorage.setItem("adminToken", "test-token");
        sessionStorage.setItem(
            "adminExpires",
            String(Date.now() + 30 * 60 * 1000)
        );
        """);

        // Installerer Axios-mocken, før sidens scripts indlæses.
        driver.ExecuteCdpCommand(
            "Page.addScriptToEvaluateOnNewDocument",
            new Dictionary<string, object?>
            {
                ["source"] = """
                Object.defineProperty(window, "axios", {
                    configurable: true,
                    set(value) {
                        const originalGet = value.get.bind(value);

                        value.get = (url, ...args) => {
                            if (url.includes("/api/interval")) {
                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        id: 1,
                                        minTemperature: 2,
                                        maxTemperature: 6,
                                        minHumidity: 30,
                                        maxHumidity: 70,
                                        humidityWarningMargin: 5
                                    }
                                });
                            }

                            return originalGet(url, ...args);
                        };

                        Object.defineProperty(window, "axios", {
                            value,
                            writable: true,
                            configurable: true
                        });
                    }
                });
                """
            });

        // Genindlæser siden, så mocken installeres før Axios bruges.
        driver.Navigate().Refresh();

        // Venter på, at knappen til at indstille grænser vises.
        var editorButton = wait.Until(d =>
        {
            var element = d.FindElement(
                By.XPath("//button[contains(normalize-space(.), 'Indstil grænser')]"));

            return element.Displayed && element.Enabled ? element : null;
        });

        // Åbner interval-editoren.
        editorButton.Click();

        // Venter på, at editoren vises.
        wait.Until(d =>
            d.FindElement(By.Id("interval-heading")).Displayed);

        // Finder de fire inputfelter.
        var inputs = driver.FindElements(
            By.CssSelector(".interval-fields input[type='number']"));

        // Kontrollerer, at alle fire inputfelter findes.
        Assert.Equal(4, inputs.Count);

        // Act
        // Ændrer temperaturens minimum og maksimum.
        inputs[0].Clear();
        inputs[0].SendKeys("1");

        inputs[1].Clear();
        inputs[1].SendKeys("7");

        // Ændrer luftfugtighedens minimum og maksimum.
        inputs[2].Clear();
        inputs[2].SendKeys("40");

        inputs[3].Clear();
        inputs[3].SendKeys("75");

        // Assert
        // Kontrollerer de nye temperaturgrænser.
        Assert.Equal("1", inputs[0].GetAttribute("value"));
        Assert.Equal("7", inputs[1].GetAttribute("value"));

        // Kontrollerer de nye luftfugtighedsgrænser.
        Assert.Equal("40", inputs[2].GetAttribute("value"));
        Assert.Equal("75", inputs[3].GetAttribute("value"));
    }


    [Fact]
    public void IntervalEditor_CanSaveNewIntervalValues()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();

        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Opretter en admin-session.
        driver.ExecuteScript("""
        sessionStorage.setItem("adminToken", "test-token");
        sessionStorage.setItem(
            "adminExpires",
            String(Date.now() + 30 * 60 * 1000)
        );
        """);

        // Installerer Axios-mock før sidens scripts indlæses.
        driver.ExecuteCdpCommand(
            "Page.addScriptToEvaluateOnNewDocument",
            new Dictionary<string, object?>
            {
                ["source"] = """
                Object.defineProperty(window, "axios", {
                    configurable: true,
                    set(value) {
                        const originalGet = value.get.bind(value);
                        const originalPut = value.put.bind(value);

                        // Mock af GET /api/interval.
                        value.get = (url, ...args) => {
                            if (url.includes("/api/interval")) {
                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        id: 1,
                                        minTemperature: 2,
                                        maxTemperature: 6,
                                        minHumidity: 30,
                                        maxHumidity: 70,
                                        humidityWarningMargin: 5
                                    }
                                });
                            }

                            return originalGet(url, ...args);
                        };

                        // Gemmer PUT-requestens data til senere kontrol.
                        window.savedIntervalRequest = null;

                        value.put = (url, data, ...args) => {
                            if (url.includes("/api/interval")) {
                                window.savedIntervalRequest = data;

                                return Promise.resolve({
                                    status: 200,
                                    data: data
                                });
                            }

                            return originalPut(url, data, ...args);
                        };

                        Object.defineProperty(window, "axios", {
                            value,
                            writable: true,
                            configurable: true
                        });
                    }
                });
                """
            });

        // Genindlæser siden, så mocken bliver installeret.
        driver.Navigate().Refresh();

        // Venter på admin-knappen.
        var editorButton = wait.Until(d =>
        {
            var element = d.FindElement(
                By.XPath("//button[contains(normalize-space(.), 'Indstil grænser')]"));

            return element.Displayed && element.Enabled ? element : null;
        });

        // Åbner interval-editoren.
        editorButton.Click();

        // Venter på editoren.
        wait.Until(d =>
            d.FindElement(By.Id("interval-heading")).Displayed);

        // Finder inputfelterne.
        var inputs = driver.FindElements(
            By.CssSelector(".interval-fields input[type='number']"));

        Assert.Equal(4, inputs.Count);

        // Act
        // Ændrer temperaturgrænserne.
        inputs[0].Clear();
        inputs[0].SendKeys("1");

        inputs[1].Clear();
        inputs[1].SendKeys("7");

        // Ændrer luftfugtighedsgrænserne.
        inputs[2].Clear();
        inputs[2].SendKeys("40");

        inputs[3].Clear();
        inputs[3].SendKeys("75");

        // Klikker på Gem.
        driver.FindElement(
            By.XPath("//button[@type='submit' and normalize-space(.)='Gem']"))
            .Click();

        // Venter på, at PUT-requesten bliver registreret.
        wait.Until(d =>
            ((IJavaScriptExecutor)d).ExecuteScript(
                "return window.savedIntervalRequest !== null;") is true);

        // Henter de data, som frontend sendte til API'et.
        var savedValues = (Dictionary<string, object>)driver.ExecuteScript("""
        return window.savedIntervalRequest;
        """)!;

        // Assert
        // Kontrollerer, at PUT-requesten indeholder de nye værdier.
        Assert.Equal(1, Convert.ToDouble(savedValues["minTemperature"]));
        Assert.Equal(7, Convert.ToDouble(savedValues["maxTemperature"]));
        Assert.Equal(40, Convert.ToDouble(savedValues["minHumidity"]));
        Assert.Equal(75, Convert.ToDouble(savedValues["maxHumidity"]));
    }



    [Fact]
    public void Admin_CanResetIntervalValues()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();

        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Opretter en admin-session.
        driver.ExecuteScript("""
        sessionStorage.setItem("adminToken", "test-token");
        sessionStorage.setItem(
            "adminExpires",
            String(Date.now() + 30 * 60 * 1000)
        );
        """);

        // Installerer Axios-mock før sidens scripts indlæses.
        driver.ExecuteCdpCommand(
            "Page.addScriptToEvaluateOnNewDocument",
            new Dictionary<string, object?>
            {
                ["source"] = """
                Object.defineProperty(window, "axios", {
                    configurable: true,
                    set(value) {
                        const originalGet = value.get.bind(value);
                        const originalPost = value.post.bind(value);

                        // Mock af GET /api/interval.
                        value.get = (url, ...args) => {
                            if (url.includes("/api/interval")) {
                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        id: 1,
                                        minTemperature: 2,
                                        maxTemperature: 6,
                                        minHumidity: 30,
                                        maxHumidity: 70,
                                        humidityWarningMargin: 5
                                    }
                                });
                            }

                            return originalGet(url, ...args);
                        };

                        // Mock af POST /api/interval/reset.
                        value.post = (url, data, ...args) => {
                            if (url.includes("/api/interval/reset")) {
                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        id: 1,
                                        minTemperature: 3,
                                        maxTemperature: 5,
                                        minHumidity: 60,
                                        maxHumidity: 80,
                                        humidityWarningMargin: 5
                                    }
                                });
                            }

                            return originalPost(url, data, ...args);
                        };

                        Object.defineProperty(window, "axios", {
                            value,
                            writable: true,
                            configurable: true
                        });
                    }
                });
                """
            });

        // Genindlæser siden, så mocken bliver installeret.
        driver.Navigate().Refresh();

        // Venter på admin-knappen til nulstilling.
        var resetButton = wait.Until(d =>
        {
            var element = d.FindElement(
                By.XPath("//button[contains(normalize-space(.), 'Nulstil grænser')]"));

            return element.Displayed && element.Enabled ? element : null;
        });

        // Act
        // Klikker på Nulstil grænser.
        resetButton.Click();

        // Venter på, at temperatur- og fugtighedsintervallerne opdateres.
        wait.Until(d =>
            d.FindElement(By.CssSelector(
                "[aria-labelledby='temperature-heading'] .reading-detail"))
                .Text.Contains("3") &&
            d.FindElement(By.CssSelector(
                "[aria-labelledby='humidity-heading'] .reading-detail"))
                .Text.Contains("60"));

        // Assert
        // Kontrollerer, at de nulstillede temperaturgrænser vises.
        var temperatureInterval = driver.FindElement(
            By.CssSelector(
                "[aria-labelledby='temperature-heading'] .reading-detail strong"));

        Assert.Contains("3", temperatureInterval.Text);
        Assert.Contains("5", temperatureInterval.Text);

        // Kontrollerer, at de nulstillede fugtighedsgrænser vises.
        var humidityInterval = driver.FindElement(
            By.CssSelector(
                "[aria-labelledby='humidity-heading'] .reading-detail strong"));

        Assert.Contains("60", humidityInterval.Text);
        Assert.Contains("80", humidityInterval.Text);
    }


    [Fact]
    public void Admin_CanLogout()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(20));

        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Giver browseren en test-administratorsession.
        driver.ExecuteScript("""
        sessionStorage.setItem("adminToken", "test-token");
        sessionStorage.setItem(
            "adminExpires",
            String(Date.now() + 30 * 60 * 1000)
        );
        """);

        // Genindlæser siden, så Vue læser administratorsessionen.
        driver.Navigate().Refresh();

        // Act
        // Venter på, at admin-knappen vises.
        var intervalButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.XPath("//button[contains(normalize-space(.), 'Indstil grænser')]"));

            return buttons.Count > 0 && buttons[0].Displayed
                ? buttons[0]
                : null;
        });

        // Kontrollerer, at admin er logget ind.
        Assert.True(intervalButton.Displayed);

        // Finder og klikker på log ud-knappen.
        var logoutButton = driver.FindElement(
            By.CssSelector("button[aria-label='Log ud']"));

        logoutButton.Click();

        // Assert
        // Venter på, at admin-knapperne forsvinder.
        wait.Until(d =>
            d.FindElements(
                By.XPath("//button[contains(normalize-space(.), 'Indstil grænser')]"))
                .All(button => !button.Displayed));

        // Kontrollerer, at lås-knappen nu viser Log ind.
        var loginButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.CssSelector("button[aria-label='Log ind']"));

            return buttons.Count > 0 && buttons[0].Displayed
                ? buttons[0]
                : null;
        });

        Assert.True(loginButton.Displayed);

        // Kontrollerer, at administratorsessionen er fjernet.
        var token = driver.ExecuteScript(
            "return sessionStorage.getItem('adminToken');");

        Assert.Null(token);
    }


    [Fact]
    public void Admin_CanOpenPasswordEditor()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(20));

        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Opretter en falsk administratorsession.
        driver.ExecuteScript("""
        sessionStorage.setItem("adminToken", "test-token");
        sessionStorage.setItem(
            "adminExpires",
            String(Date.now() + 30 * 60 * 1000)
        );
        """);

        // Genindlæser siden, så Vue registrerer admin-sessionen.
        driver.Navigate().Refresh();

        // Act
        // Venter på knappen til at skifte adgangskode.
        var passwordButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.XPath("//button[contains(normalize-space(.), 'Skift adgangskode')]"));

            return buttons.Count > 0 && buttons[0].Displayed
                ? buttons[0]
                : null;
        });

        // Åbner formularen.
        passwordButton.Click();

        // Assert
        // Venter på overskriften.
        var heading = wait.Until(d =>
        {
            var element = d.FindElement(By.XPath("//h1"));
            return element.Displayed &&
                   element.Text == "Skift adgangskode"
                ? element
                : null;
        });

        Assert.Equal("Skift adgangskode", heading.Text);

        // Kontrollerer, at alle tre adgangskodefelter findes.
        var passwordFields = driver.FindElements(
            By.CssSelector(".login-fields input[type='password']"));

        Assert.Equal(3, passwordFields.Count);

        // Kontrollerer, at felterne er synlige.
        Assert.All(passwordFields, field => Assert.True(field.Displayed));

        // Vi indtaster ikke noget og gemmer ikke noget.
        // Administratorens rigtige adgangskode bliver derfor ikke ændret.
    }


    [Fact]
    public void Admin_CanClosePasswordEditor()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(20));

        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Opretter en falsk administratorsession.
        driver.ExecuteScript("""
        sessionStorage.setItem("adminToken", "test-token");
        sessionStorage.setItem(
            "adminExpires",
            String(Date.now() + 30 * 60 * 1000)
        );
        """);

        // Genindlæser siden, så Vue registrerer admin-sessionen.
        driver.Navigate().Refresh();

        // Act
        // Venter på knappen til at skifte adgangskode.
        var passwordButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.XPath("//button[contains(normalize-space(.), 'Skift adgangskode')]"));

            return buttons.Count > 0 && buttons[0].Displayed
                ? buttons[0]
                : null;
        });

        // Åbner password-editoren.
        passwordButton.Click();

        // Venter på, at editoren vises.
        wait.Until(d =>
            d.FindElement(By.XPath("//h1")).Text == "Skift adgangskode");

        // Finder og klikker på Luk-knappen.
        var closeButton = driver.FindElement(
            By.XPath("//form[contains(@class, 'interval-editor')]//button[@type='button' and normalize-space(.)='Luk']"));

        closeButton.Click();

        // Assert
        // Venter på, at password-editoren lukkes.
        wait.Until(d =>
            d.FindElements(By.XPath("//h1"))
                .All(heading => heading.Text != "Skift adgangskode"));

        // Kontrollerer, at admin igen kan se monitorvisningen.
        var intervalButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.XPath("//button[contains(normalize-space(.), 'Indstil grænser')]"));

            return buttons.Count > 0 && buttons[0].Displayed
                ? buttons[0]
                : null;
        });

        Assert.True(intervalButton.Displayed);

        // Kontrollerer, at password-editoren ikke længere vises.
        Assert.Empty(driver.FindElements(
            By.CssSelector(".login-fields input[type='password']")));
    }

}
