using System.ComponentModel.DataAnnotations.Schema;

namespace FridgeDisplay.Models
{
    public class Measurement
    {
        public int Id { get; set; }
        public double Temperature { get; set; }
        public double Humidity { get; set; }
        public bool DoorClosed { get; set; } = true;
        public DateTime? Timestamp { get; set; } 

        [NotMapped]
        public bool IsTestData { get; internal set; } 
    }
}
