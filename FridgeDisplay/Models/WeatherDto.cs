namespace FridgeDisplay.Models
{
    public class WeatherDto
    {
        public string Location { get; set; } = string.Empty;
        public double Temperature { get; set; }
        public double Humidity { get; set; }
        public int WeatherCode { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
