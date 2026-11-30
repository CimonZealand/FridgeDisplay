using FridgeDisplay.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace TestingGround.TestRepositories
{
    public class AlarmRepoListTest
    {
        [Fact]
        public void TestAlarmEvent()
        {
            // Arrange
            var alarm = new Alarm();
            bool eventFired = false;
            alarm.AlarmEvent += (sender, e) => eventFired = true;

            // Act
            alarm.AlarmEvent?.Invoke(alarm, EventArgs.Empty);

            // Assert
            Assert.True(eventFired);
        }
    }
}
