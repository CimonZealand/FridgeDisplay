using FridgeAid.Api.Data;
using FridgeDisplay.Models;

namespace FridgeDisplay.Repositories
{
    public class IntervalRepoDB : IIntervalRepo
    {
        private readonly FridgeAidDbContext _context;

        public IntervalRepoDB(FridgeAidDbContext context)
        {
            _context = context;
        }

        public Interval GetInterval()
        {
            Interval? interval = _context.Intervals.FirstOrDefault();
            if (interval == null)
            {
                return new Interval();
            }
            return interval;
        }

        public Interval UpdateInterval(Interval interval)
        {
            if (interval.MinTemperature > interval.MaxTemperature)
            {
                throw new ArgumentException("Minimum temperatur kan ikke være større end maksimum temperatur.");
            }
            if (interval.MinHumidity > interval.MaxHumidity)
            {
                throw new ArgumentException("Minimum luftfugtighed kan ikke være større end maksimum luftfugtighed.");
            }

            Interval? existing = _context.Intervals.FirstOrDefault();
            if (existing == null)
            {
                _context.Intervals.Add(interval);
                _context.SaveChanges();
                return interval;
            }

            existing.MinTemperature = interval.MinTemperature;
            existing.MaxTemperature = interval.MaxTemperature;
            existing.MinHumidity = interval.MinHumidity;
            existing.MaxHumidity = interval.MaxHumidity;
            _context.SaveChanges();
            return existing;
        }

        public Interval ResetInterval()
        {
            Interval? existing = _context.Intervals.FirstOrDefault();
            if (existing != null)
            {
                _context.Intervals.Remove(existing);
                _context.SaveChanges();
            }
            return new Interval();
        }
    }
}