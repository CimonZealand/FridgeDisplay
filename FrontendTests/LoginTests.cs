
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using Xunit;

namespace FrontendTests;

public class LoginTest
{
    [Fact]
    public void LoginEditor_CanBeOpened()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(20));

        // Åbner hjemmesiden uden en administratorsession.
        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Act
        // Finder knappen til at åbne login-formularen.
        var loginButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.CssSelector("button[aria-label='Log ind']"));

            return buttons.Count > 0 && buttons[0].Displayed
                ? buttons[0]
                : null;
        });

        // Klikker på login-knappen.
        loginButton.Click();

        // Assert
        // Venter på, at login-formularen vises.
        var heading = wait.Until(d =>
        {
            var element = d.FindElement(By.XPath("//h1"));

            return element.Displayed && element.Text == "Log ind"
                ? element
                : null;
        });

        Assert.Equal("Log ind", heading.Text);

        // Kontrollerer, at brugernavn og adgangskode vises.
        var usernameField = driver.FindElement(
            By.CssSelector("input[type='text']"));

        var passwordField = driver.FindElement(
            By.CssSelector("input[type='password']"));

        Assert.True(usernameField.Displayed);
        Assert.True(passwordField.Displayed);

        // Kontrollerer, at login-knappen findes.
        var submitButton = driver.FindElement(
            By.XPath("//form[contains(@class, 'interval-editor')]//button[@type='submit']"));

        Assert.True(submitButton.Displayed);
    }


    [Fact]
    public void LoginEditor_CanBeClosed()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(20));

        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Act
        // Finder og klikker på Log ind-knappen.
        var loginButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.CssSelector("button[aria-label='Log ind']"));

            return buttons.Count > 0 && buttons[0].Displayed
                ? buttons[0]
                : null;
        });

        loginButton.Click();

        // Venter på, at login-formularen vises.
        wait.Until(d =>
            d.FindElement(By.XPath("//h1")).Text == "Log ind");

        // Finder og klikker på Luk-knappen.
        var closeButton = driver.FindElement(
            By.XPath("//form[contains(@class, 'interval-editor')]//button[@type='button' and normalize-space(.)='Luk']"));

        closeButton.Click();

        // Assert
        // Venter på, at login-formularen lukkes.
        wait.Until(d =>
            d.FindElements(By.XPath("//h1"))
                .All(heading => heading.Text != "Log ind"));

        // Kontrollerer, at monitorvisningen er tilbage.
        var monitor = wait.Until(d =>
        {
            var elements = d.FindElements(
                By.CssSelector(".monitor"));

            return elements.Count > 0 && elements[0].Displayed
                ? elements[0]
                : null;
        });

        Assert.True(monitor.Displayed);

        // Kontrollerer, at login-formularens felter er væk.
        Assert.Empty(driver.FindElements(
            By.CssSelector(".login-fields input")));
    }


    [Fact]
    public void Login_ShowsErrorForInvalidCredentials()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(20));

        // Simulerer et forkert login, inden siden indlæses.
        driver.ExecuteCdpCommand(
            "Page.addScriptToEvaluateOnNewDocument",
            new Dictionary<string, object?>
            {
                ["source"] = """
                Object.defineProperty(window, "axios", {
                    configurable: true,
                    set(value) {
                        value.post = (url, ...args) => {
                            if (url.includes("/api/login/login")) {
                                return Promise.reject({
                                    response: {
                                        status: 401,
                                        data: "Forkert brugernavn eller adgangskode"
                                    }
                                });
                            }

                            return Promise.reject(
                                new Error("Uventet POST-anmodning")
                            );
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

        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Åbner login-formularen.
        var loginButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.CssSelector("button[aria-label='Log ind']"));

            return buttons.Count > 0 && buttons[0].Displayed
                ? buttons[0]
                : null;
        });

        loginButton.Click();

        // Finder loginfelterne.
        var usernameField = wait.Until(d =>
            d.FindElement(By.CssSelector(".login-fields input[type='text']")));

        var passwordField = driver.FindElement(
            By.CssSelector(".login-fields input[type='password']"));

        // Indtaster testoplysninger.
        usernameField.SendKeys("forkert-brugernavn");
        passwordField.SendKeys("forkert-adgangskode");

        // Act
        // Sender loginformularen.
        driver.FindElement(
            By.XPath("//form[contains(@class, 'interval-editor')]//button[@type='submit']"))
            .Click();

        // Assert
        // Venter på fejlbeskeden.
        var errorMessage = wait.Until(d =>
        {
            var elements = d.FindElements(By.CssSelector(".login-error"));

            return elements.Count > 0 &&
                   elements[0].Displayed &&
                   !string.IsNullOrWhiteSpace(elements[0].Text)
                ? elements[0]
                : null;
        });

        Assert.Equal(
            "Forkert brugernavn eller adgangskode.",
            errorMessage.Text);

        // Kontrollerer, at loginformularen stadig er åben.
        Assert.Equal("Log ind", driver.FindElement(By.XPath("//h1")).Text);
    }


    [Fact]
    public void Login_ShowsPasswordWhileButtonIsHeld()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(20));

        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Åbner login-formularen.
        var loginButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.CssSelector("button[aria-label='Log ind']"));

            return buttons.Count > 0 && buttons[0].Displayed
                ? buttons[0]
                : null;
        });

        loginButton.Click();

        // Finder adgangskodefeltet og øje-knappen.
        var passwordField = wait.Until(d =>
            d.FindElement(By.CssSelector(".login-fields input[type='password']")));

        var showPasswordButton = driver.FindElement(
            By.CssSelector(".show-password-button"));

        // Indtaster en test-adgangskode.
        passwordField.SendKeys("test-adgangskode");

        // Kontrollerer, at adgangskoden som udgangspunkt er skjult.
        Assert.Equal("password", passwordField.GetAttribute("type"));

        // Act
        // Holder øje-knappen nede.
        ((IJavaScriptExecutor)driver).ExecuteScript("""
        arguments[0].dispatchEvent(
            new PointerEvent("pointerdown", { bubbles: true })
        );
        """, showPasswordButton);

        // Assert
        // Kontrollerer, at adgangskoden nu vises som almindelig tekst.
        Assert.Equal("text", passwordField.GetAttribute("type"));

        // Slipper øje-knappen.
        ((IJavaScriptExecutor)driver).ExecuteScript("""
        arguments[0].dispatchEvent(
            new PointerEvent("pointerup", { bubbles: true })
        );
        """, showPasswordButton);

        // Kontrollerer, at adgangskoden igen er skjult.
        Assert.Equal("password", passwordField.GetAttribute("type"));
    }

    [Fact]
    public void Login_HidesPasswordWhenFocusIsLost()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(20));

        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Åbner login-formularen.
        var loginButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.CssSelector("button[aria-label='Log ind']"));

            return buttons.Count > 0 && buttons[0].Displayed
                ? buttons[0]
                : null;
        });

        loginButton.Click();

        // Finder adgangskodefeltet og øje-knappen.
        var passwordField = wait.Until(d =>
            d.FindElement(By.CssSelector(".login-fields input[type='password']")));

        var showPasswordButton = driver.FindElement(
            By.CssSelector(".show-password-button"));

        // Indtaster en test-adgangskode.
        passwordField.SendKeys("test-adgangskode");

        // Act
        // Holder øje-knappen nede.
        ((IJavaScriptExecutor)driver).ExecuteScript("""
        arguments[0].dispatchEvent(
            new PointerEvent("pointerdown", { bubbles: true })
        );
        """, showPasswordButton);

        // Kontrollerer, at adgangskoden vises.
        Assert.Equal("text", passwordField.GetAttribute("type"));

        // Mister fokus på øje-knappen.
        ((IJavaScriptExecutor)driver).ExecuteScript("""
        arguments[0].dispatchEvent(
            new FocusEvent("blur", { bubbles: false })
        );
        """, showPasswordButton);

        // Assert
        // Kontrollerer, at adgangskoden skjules igen.
        Assert.Equal("password", passwordField.GetAttribute("type"));
    }

    [Fact]
    public void Login_HidesPasswordWhenPointerLeavesButton()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(20));

        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Åbner login-formularen.
        var loginButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.CssSelector("button[aria-label='Log ind']"));

            return buttons.Count > 0 && buttons[0].Displayed
                ? buttons[0]
                : null;
        });

        loginButton.Click();

        // Finder adgangskodefeltet og øje-knappen.
        var passwordField = wait.Until(d =>
            d.FindElement(By.CssSelector(".login-fields input[type='password']")));

        var showPasswordButton = driver.FindElement(
            By.CssSelector(".show-password-button"));

        // Indtaster en test-adgangskode.
        passwordField.SendKeys("test-adgangskode");

        // Holder øje-knappen nede.
        ((IJavaScriptExecutor)driver).ExecuteScript("""
        arguments[0].dispatchEvent(
            new PointerEvent("pointerdown", { bubbles: true })
        );
        """, showPasswordButton);

        // Kontrollerer, at adgangskoden vises.
        Assert.Equal("text", passwordField.GetAttribute("type"));

        // Act
        // Simulerer, at musen forlader øje-knappen.
        ((IJavaScriptExecutor)driver).ExecuteScript("""
        arguments[0].dispatchEvent(
            new PointerEvent("pointerleave", { bubbles: false })
        );
        """, showPasswordButton);

        // Assert
        // Kontrollerer, at adgangskoden skjules igen.
        Assert.Equal("password", passwordField.GetAttribute("type"));
    }


    [Fact]
    public void Login_HidesPasswordWhenPointerIsCancelled()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();
        WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(20));

        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Åbner login-formularen.
        var loginButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.CssSelector("button[aria-label='Log ind']"));

            return buttons.Count > 0 && buttons[0].Displayed
                ? buttons[0]
                : null;
        });

        loginButton.Click();

        // Finder adgangskodefeltet og øje-knappen.
        var passwordField = wait.Until(d =>
            d.FindElement(By.CssSelector(".login-fields input[type='password']")));

        var showPasswordButton = driver.FindElement(
            By.CssSelector(".show-password-button"));

        // Indtaster en test-adgangskode.
        passwordField.SendKeys("test-adgangskode");

        // Holder øje-knappen nede.
        ((IJavaScriptExecutor)driver).ExecuteScript("""
        arguments[0].dispatchEvent(
            new PointerEvent("pointerdown", { bubbles: true })
        );
        """, showPasswordButton);

        // Kontrollerer, at adgangskoden vises.
        Assert.Equal("text", passwordField.GetAttribute("type"));

        // Act
        // Simulerer, at pointer-interaktionen bliver afbrudt.
        ((IJavaScriptExecutor)driver).ExecuteScript("""
        arguments[0].dispatchEvent(
            new PointerEvent("pointercancel", { bubbles: true })
        );
        """, showPasswordButton);

        // Assert
        // Kontrollerer, at adgangskoden skjules igen.
        Assert.Equal("password", passwordField.GetAttribute("type"));
    }

    [Fact]
    public void Login_RequiresUsernameAndPassword()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();

        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Finder knappen til at åbne login-formularen.
        var loginButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.CssSelector("button[aria-label='Log ind']"));

            return buttons.FirstOrDefault(button => button.Displayed);
        });

        loginButton.Click();

        // Finder formularens felter og knap.
        var usernameField = driver.FindElement(
            By.CssSelector(".login-fields input[type='text']"));

        var passwordField = driver.FindElement(
            By.CssSelector(".login-fields input[type='password']"));

        var submitButton = driver.FindElement(
            By.XPath("//form[contains(@class, 'interval-editor')]//button[@type='submit']"));

        // Forsøger at indsende formularen med begge felter tomme.
        submitButton.Click();

        Assert.False(IsValid(driver, usernameField));
        Assert.False(IsValid(driver, passwordField));

        // Indtaster kun et brugernavn.
        usernameField.SendKeys("test-bruger");

        Assert.True(IsValid(driver, usernameField));
        Assert.False(IsValid(driver, passwordField));

        // Kontrollerer, at login-formularen stadig er åben.
        Assert.Equal("Log ind", driver.FindElement(By.XPath("//h1")).Text);
    }

    // Hjælpefunktion til at kontrollere HTML-feltets validering.
    private static bool IsValid(IWebDriver driver, IWebElement field)
    {
        return (bool)((IJavaScriptExecutor)driver).ExecuteScript(
            "return arguments[0].checkValidity();",
            field)!;
    }


    [Fact]
    public void Login_ClearsFieldsWhenClosed()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();

        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Åbner login-formularen.
        var loginButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.CssSelector("button[aria-label='Log ind']"));

            return buttons.FirstOrDefault(button => button.Displayed);
        });

        loginButton.Click();

        // Finder formularens felter.
        var usernameField = driver.FindElement(
            By.CssSelector(".login-fields input[type='text']"));

        var passwordField = driver.FindElement(
            By.CssSelector(".login-fields input[type='password']"));

        // Indtaster testdata.
        usernameField.SendKeys("test-bruger");
        passwordField.SendKeys("test-adgangskode");

        // Kontrollerer, at felterne indeholder tekst.
        Assert.Equal("test-bruger", usernameField.GetAttribute("value"));
        Assert.Equal("test-adgangskode", passwordField.GetAttribute("value"));

        // Lukker login-formularen.
        driver.FindElement(
            By.XPath("//form[contains(@class, 'interval-editor')]//button[normalize-space(.)='Luk']")
        ).Click();

        // Åbner login-formularen igen.
        // Venter på, at login-knappen er synlig og kan klikkes.
        var reopenLoginButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.CssSelector("button[aria-label='Log ind']"));

            return buttons.FirstOrDefault(button =>
                button.Displayed && button.Enabled);
        });

        reopenLoginButton.Click();
        // Finder felterne igen efter genåbning.
        usernameField = wait.Until(d =>
            d.FindElement(By.CssSelector(".login-fields input[type='text']")));

        passwordField = driver.FindElement(
            By.CssSelector(".login-fields input[type='password']"));

        // Assert: Kontrollerer, at begge felter er blevet tømt.
        Assert.Empty(usernameField.GetAttribute("value") ?? "");
        Assert.Empty(passwordField.GetAttribute("value") ?? "");
    }


    [Fact]
    public void Login_ShowsErrorWhenServerIsUnavailable()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();

        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        // Mock'er login-kaldet, så serveren simuleres som utilgængelig.
        driver.ExecuteCdpCommand(
            "Page.addScriptToEvaluateOnNewDocument",
            new Dictionary<string, object?>
            {
                ["source"] = """
                Object.defineProperty(window, "axios", {
                    configurable: true,
                    set(value) {
                        value.post = (url, ...args) => {
                            if (url.includes("/api/login/login")) {
                                return Promise.reject(
                                    new Error("Network Error")
                                );
                            }
                            return Promise.reject(
                                new Error("Uventet POST-anmodning")
                            );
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

        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Åbner login-formularen.
        var loginButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.CssSelector("button[aria-label='Log ind']"));

            return buttons.FirstOrDefault(button => button.Displayed);
        });

        loginButton.Click();

        // Indtaster testoplysninger.
        driver.FindElement(
            By.CssSelector(".login-fields input[type='text']")
        ).SendKeys("test-bruger");

        driver.FindElement(
            By.CssSelector(".login-fields input[type='password']")
        ).SendKeys("test-adgangskode");

        // Forsøger at logge ind.
        driver.FindElement(
            By.XPath("//form[contains(@class, 'interval-editor')]//button[@type='submit']")
        ).Click();

        // Assert: Kontrollerer, at login-formularen viser en fejl.
        var errorMessage = wait.Until(d =>
        {
            var errors = d.FindElements(By.ClassName("login-error"));

            return errors.FirstOrDefault(error =>
                error.Displayed && !string.IsNullOrWhiteSpace(error.Text));
        });

        Assert.True(errorMessage.Displayed);
    }


    [Fact]
    public void Login_SetsUserAsAdminWhenCredentialsAreCorrect()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();

        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        // Mock'er et vellykket login-svar fra backend.
        driver.ExecuteCdpCommand(
            "Page.addScriptToEvaluateOnNewDocument",
            new Dictionary<string, object?>
            {
                ["source"] = """
                Object.defineProperty(window, "axios", {
                    configurable: true,
                    set(value) {
                        const originalPost = value.post.bind(value);

                        value.post = (url, ...args) => {
                            if (url.includes("/api/login/login")) {
                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        access_token: "test-token"
                                    }
                                });
                            }

                            return originalPost(url, ...args);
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

        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Åbner login-formularen.
        var loginButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.CssSelector("button[aria-label='Log ind']"));

            return buttons.FirstOrDefault(button => button.Displayed);
        });

        loginButton.Click();

        // Indtaster loginoplysninger.
        driver.FindElement(
            By.CssSelector(".login-fields input[type='text']")
        ).SendKeys("test-bruger");

        driver.FindElement(
            By.CssSelector(".login-fields input[type='password']")
        ).SendKeys("test-adgangskode");

        // Forsøger at logge ind.
        driver.FindElement(
            By.XPath("//form[contains(@class, 'interval-editor')]//button[@type='submit']")
        ).Click();

        // Venter på, at administratorens log ud-knap bliver synlig.
        var logoutButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.CssSelector("button[aria-label='Log ud']"));

            return buttons.FirstOrDefault(button => button.Displayed);
        });

        // Assert: Kontrollerer, at administratoren er logget ind.
        Assert.True(logoutButton.Displayed);

        // Kontrollerer, at administratorfunktionen er tilgængelig.
        var intervalButton = driver.FindElement(
            By.XPath("//button[contains(normalize-space(.), 'Indstil grænser')]"));

        Assert.True(intervalButton.Displayed);
    }

    [Fact]
    public void Login_SavesTokenInSessionStorage()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();

        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        // Mock'er et vellykket login-svar fra backend.
        driver.ExecuteCdpCommand(
            "Page.addScriptToEvaluateOnNewDocument",
            new Dictionary<string, object?>
            {
                ["source"] = """
                Object.defineProperty(window, "axios", {
                    configurable: true,
                    set(value) {
                        const originalPost = value.post.bind(value);

                        value.post = (url, ...args) => {
                            if (url.includes("/api/login/login")) {
                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        access_token: "test-token"
                                    }
                                });
                            }

                            return originalPost(url, ...args);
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

        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Åbner login-formularen.
        var loginButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.CssSelector("button[aria-label='Log ind']"));

            return buttons.FirstOrDefault(button => button.Displayed);
        });

        loginButton.Click();

        // Indtaster loginoplysninger.
        driver.FindElement(
            By.CssSelector(".login-fields input[type='text']")
        ).SendKeys("test-bruger");

        driver.FindElement(
            By.CssSelector(".login-fields input[type='password']")
        ).SendKeys("test-adgangskode");

        // Forsøger at logge ind.
        driver.FindElement(
            By.XPath("//form[contains(@class, 'interval-editor')]//button[@type='submit']")
        ).Click();

        // Venter på, at administratoren er logget ind.
        wait.Until(d =>
            d.FindElements(By.CssSelector("button[aria-label='Log ud']"))
                .Any(button => button.Displayed));

        // Henter token fra sessionStorage.
        var savedToken = ((IJavaScriptExecutor)driver).ExecuteScript(
            "return sessionStorage.getItem('adminToken');");

        // Assert: Kontrollerer, at det korrekte token er gemt.
        Assert.Equal("test-token", savedToken);
    }


    [Fact]
    public void Login_AdminSessionSurvivesPageReload()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();

        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        // Mock'er et vellykket login-svar fra backend.
        driver.ExecuteCdpCommand(
            "Page.addScriptToEvaluateOnNewDocument",
            new Dictionary<string, object?>
            {
                ["source"] = """
                Object.defineProperty(window, "axios", {
                    configurable: true,
                    set(value) {
                        const originalPost = value.post.bind(value);

                        value.post = (url, ...args) => {
                            if (url.includes("/api/login/login")) {
                                return Promise.resolve({
                                    status: 200,
                                    data: {
                                        access_token: "test-token"
                                    }
                                });
                            }

                            return originalPost(url, ...args);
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

        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Åbner login-formularen.
        var loginButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.CssSelector("button[aria-label='Log ind']"));

            return buttons.FirstOrDefault(button => button.Displayed);
        });

        loginButton.Click();

        // Indtaster loginoplysninger.
        driver.FindElement(
            By.CssSelector(".login-fields input[type='text']")
        ).SendKeys("test-bruger");

        driver.FindElement(
            By.CssSelector(".login-fields input[type='password']")
        ).SendKeys("test-adgangskode");

        // Logger ind.
        driver.FindElement(
            By.XPath("//form[contains(@class, 'interval-editor')]//button[@type='submit']")
        ).Click();

        // Venter på, at administratoren er logget ind.
        wait.Until(d =>
            d.FindElements(By.CssSelector("button[aria-label='Log ud']"))
                .Any(button => button.Displayed));

        // Act: Genindlæser siden.
        driver.Navigate().Refresh();

        // Assert: Kontrollerer, at administratoren stadig er logget ind.
        var logoutButton = wait.Until(d =>
        {
            var buttons = d.FindElements(
                By.CssSelector("button[aria-label='Log ud']"));

            return buttons.FirstOrDefault(button => button.Displayed);
        });

        Assert.True(logoutButton.Displayed);

        // Kontrollerer, at token stadig findes i sessionStorage.
        var savedToken = ((IJavaScriptExecutor)driver).ExecuteScript(
            "return sessionStorage.getItem('adminToken');");

        Assert.Equal("test-token", savedToken);
    }


    [Fact]
    public void Login_AdminSessionExpires()
    {
        // Arrange
        using ChromeDriver driver = new ChromeDriver();

        WebDriverWait wait = new WebDriverWait(
            driver, TimeSpan.FromSeconds(20));

        driver.Navigate().GoToUrl(TestConfiguration.BaseUrl);

        // Opretter en administratorsession, der allerede er udløbet.
        ((IJavaScriptExecutor)driver).ExecuteScript("""
        sessionStorage.setItem("adminToken", "test-token");
        sessionStorage.setItem("adminExpires", String(Date.now() - 1000));
        """);

        // Act: Genindlæser siden med den udløbne session.
        driver.Navigate().Refresh();

        // Assert: Kontrollerer, at administratorfunktionerne ikke vises.
        wait.Until(d =>
            d.FindElements(By.CssSelector("button[aria-label='Log ind']"))
                .Any(button => button.Displayed));

        var logoutButtons = driver.FindElements(
            By.CssSelector("button[aria-label='Log ud']"));

        Assert.DoesNotContain(logoutButtons, button => button.Displayed);

        // Kontrollerer, at administrator-token ikke aktiverer en session.
        var isAdmin = ((IJavaScriptExecutor)driver).ExecuteScript(
            "return document.querySelector('button[aria-label=\"Log ud\"]') !== null;");

        Assert.False((bool)isAdmin!);
    }




}
