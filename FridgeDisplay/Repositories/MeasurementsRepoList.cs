using FridgeDisplay.Models;
namespace FridgeDisplay.Repositories
{
    public class MeasurementsRepoList : IMeasurementRepo
    {
        private readonly List<Measurement> _measurements = new List<Measurement>();
        private int _nextId = 1;

        public MeasurementsRepoList(bool includesTestData = false)
        {
            if (includesTestData == true)
            {
                //Tilføj testdata her
                AddMeasurement(new Measurement { Temperature = 25.5, Humidity = 60, DoorClosed = true, IsTestData = true });
                AddMeasurement(new Measurement { Temperature = 30.2, Humidity = 55, DoorClosed = false, IsTestData = true });
                AddMeasurement(new Measurement { Temperature = 28.7, Humidity = 65, DoorClosed = true, IsTestData = true });
            }

        }

        public Measurement AddMeasurement(Measurement measurement)
        {
            measurement.Id = _nextId++;

            if (measurement.Timestamp == null)
            {
                measurement.Timestamp = DateTime.UtcNow;
            }

            _measurements.Add(measurement);
            return measurement;
        }

        public Measurement GetLatest()
        {
            //Metoden skal returnere det seneste measurement i listen. Hvis listen er tom, skal den returnere null.
            if (_measurements.Count == 0)
            {
                return null;
            }
            return _measurements.Last();
        }
    }
}
