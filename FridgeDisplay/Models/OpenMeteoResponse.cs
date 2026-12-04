namespace FridgeDisplay.Models
{
    using System.Text.Json.Serialization;

    namespace FridgeDisplay.Models
    {
        public class OpenMeteoResponse
        {
            [JsonPropertyName("current")]
            public OpenMeteoCurrent Current { get; set; } = new();
        }

        public class OpenMeteoCurrent
        {
            [JsonPropertyName("temperature_2m")]
            public double Temperature { get; set; }

            [JsonPropertyName("relative_humidity_2m")]
            public double Humidity { get; set; }

            [JsonPropertyName("weather_code")]
            public int WeatherCode { get; set; }

            [JsonPropertyName("time")]
            public DateTime Time { get; set; }
        }
    }
}