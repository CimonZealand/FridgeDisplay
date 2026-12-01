using FridgeDisplay.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace TestingGround.ModelClassTests
{
    public class AlarmTests
    {
        [Fact]
        public void ActivatesEvent_WhenStatusBecomesCritical()
        {
            var alarm = new Alarm();
            var eventWasRaised = false;

            alarm.AlarmTriggered += (_, _) => eventWasRaised = true;
            alarm.UpdateStatus(isCritical: true);
            Assert.True(eventWasRaised);
        }

        [Fact]
        public void DoesNotTriggerEvent_WhenStatusIsNotCritical()
        {
            var alarm = new Alarm();
            var eventWasRaised = false;

            alarm.AlarmTriggered += (_, _) => eventWasRaised = true;

            alarm.UpdateStatus(isCritical: false);
            Assert.False(eventWasRaised);
        }

        [Fact]
        public void ActivatesOnlyOnce_WhileStatusRemainsCritical()
        {
            var alarm = new Alarm();
            var eventCount = 0;

            alarm.AlarmTriggered += (_, _) => eventCount++;

            alarm.UpdateStatus(isCritical: true);
            alarm.UpdateStatus(isCritical: true);

            Assert.Equal(1, eventCount);
        }

        [Fact]
        public void ActivatesAgain_WhenStatusBecomesCriticalAfterReturningToNormal()
        {
            var alarm = new Alarm();
            var eventCount = 0;

            alarm.AlarmTriggered += (_, _) => eventCount++;

            alarm.UpdateStatus(isCritical: true);
            alarm.UpdateStatus(isCritical: false);
            alarm.UpdateStatus(isCritical: true);

            Assert.Equal(2, eventCount);
        }

        [Fact]
        public void TriggersAlarmCleared_WhenStatusChangedFromCriticalToNormal()
        {
            var alarm = new Alarm();
            var eventWasRaised = false;

            alarm.AlarmCleared += (_, _) => eventWasRaised = true;

            alarm.UpdateStatus(isCritical: true);
            alarm.UpdateStatus(isCritical: false);

            Assert.True(eventWasRaised);
        }
    }
}
