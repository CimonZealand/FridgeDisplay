namespace FrontendTests;

// Set FRONTEND_URL in PowerShell before running tests to override the default URL:
// $env:FRONTEND_URL = "http://localhost:5501"
// dotnet test

public static class TestConfiguration
{
    public static string BaseUrl =>
        Environment.GetEnvironmentVariable("FRONTEND_URL")
        ?? "http://127.0.0.1:5500";
}