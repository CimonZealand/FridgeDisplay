namespace FridgeDisplay.Models
{
    public class Alarm
    {
        private bool _isCritical;
        public event EventHandler? AlarmCleared;

        //Andre klasser kan abbonere på dette event
        public event EventHandler? AlarmTriggered;

        public void UpdateStatus(bool isCritical)
        {
            // Udløs kun eventet ved skiftet til kritisk status
            if (isCritical && !_isCritical)
            {
                _isCritical = true;
                AlarmTriggered?.Invoke(this, EventArgs.Empty);
            }
            else if (!isCritical && _isCritical)
            {
                _isCritical = false;
                AlarmCleared?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
