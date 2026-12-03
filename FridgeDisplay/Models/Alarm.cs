//namespace FridgeDisplay.Models
//{
//    public class Alarm
//    {
//        private bool _lastKnownStatusWasCritical;
//        public event EventHandler? AlarmCleared;

//        // Andre klasser kan abbonere på dette event
//        public event EventHandler? AlarmTriggered;

//        public void UpdateStatus(bool newStatusIsCritical)
//        {
//            // Udløs eventet, når status skifter fra normal til kritisk
//            if (newStatusIsCritical && !_lastKnownStatusWasCritical)
//            {
//                _lastKnownStatusWasCritical = true;
//                AlarmTriggered?.Invoke(this, EventArgs.Empty);
//            }
//            // Udløs eventet, når status skifter fra kritisk til normal
//            else if (!newStatusIsCritical && _lastKnownStatusWasCritical)
//            {
//                _lastKnownStatusWasCritical = false;
//                AlarmCleared?.Invoke(this, EventArgs.Empty);
//            }
//        }
//    }
//}