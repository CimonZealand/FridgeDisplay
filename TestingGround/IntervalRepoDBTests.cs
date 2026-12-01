using FridgeAid.Api.Data;
using FridgeDisplay.Models;
using FridgeDisplay.Repositories;
using Microsoft.EntityFrameworkCore;

namespace TestingGround.TestRepositories
{
    public class IntervalRepoDBTests
    {
        private static FridgeAidDbContext CreateContext(string databaseName)
        {
            DbContextOptions<FridgeAidDbContext> options = new DbContextOptionsBuilder<FridgeAidDbContext>()
                .UseInMemoryDatabase(databaseName)
                .Options;
            return new FridgeAidDbContext(options);
        }

        [Fact]
        public void GetInterval_EmptyDatabase_ReturnsDefaultValues()
        {
            // Arrange
            IIntervalRepo repo = new IntervalRepoDB(CreateContext(Guid.NewGuid().ToString()));

            // Act
            Interval result = repo.GetInterval();

            // Assert
            Assert.Equal(3.0, result.MinTemperature);
            Assert.Equal(5.0, result.MaxTemperature);
            Assert.Equal(60.0, result.MinHumidity);
            Assert.Equal(80.0, result.MaxHumidity);
        }

        [Fact]
        public void UpdateInterval_ValuesSurviveRestart()
        {
            // Arrange
            string databaseName = Guid.NewGuid().ToString();

            // Act 1: køkkenet sætter sine egne værdier
            IIntervalRepo repoBeforeRestart = new IntervalRepoDB(CreateContext(databaseName));
            repoBeforeRestart.UpdateInterval(new Interval
            {
                MinTemperature = 2.0,
                MaxTemperature = 6.0,
                MinHumidity = 45.0,
                MaxHumidity = 65.0
            });

            // Act 2: "strømsvigt" – helt ny context og nyt repository, samme database
            IIntervalRepo repoAfterRestart = new IntervalRepoDB(CreateContext(databaseName));
            Interval result = repoAfterRestart.GetInterval();

            // Assert: køkkenets værdier er der stadig, ikke default-værdierne
            Assert.Equal(2.0, result.MinTemperature);
            Assert.Equal(6.0, result.MaxTemperature);
            Assert.Equal(45.0, result.MinHumidity);
            Assert.Equal(65.0, result.MaxHumidity);
        }

        [Fact]
        public void UpdateInterval_CalledTwice_KeepsOnlyOneRow()
        {
            // Arrange
            FridgeAidDbContext context = CreateContext(Guid.NewGuid().ToString());
            IIntervalRepo repo = new IntervalRepoDB(context);

            // Act
            repo.UpdateInterval(new Interval { MinTemperature = 2.0, MaxTemperature = 6.0, MinHumidity = 45.0, MaxHumidity = 65.0 });
            repo.UpdateInterval(new Interval { MinTemperature = 3.0, MaxTemperature = 7.0, MinHumidity = 46.0, MaxHumidity = 66.0 });

            // Assert
            Interval result = repo.GetInterval();
            Assert.Equal(3.0, result.MinTemperature);
            Assert.Equal(7.0, result.MaxTemperature);
            Assert.Equal(46.0, result.MinHumidity);
            Assert.Equal(66.0, result.MaxHumidity);
        }
    }
}