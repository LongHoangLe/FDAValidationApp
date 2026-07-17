using CommunityToolkit.Mvvm.ComponentModel;

namespace FDAValidationApp.UI.ViewModels
{
    /// <summary>
    /// Base class for all ViewModels in the application
    /// </summary>
    public abstract class ViewModelBase : ObservableObject
    {
        private bool _isBusy;
        private string _statusMessage;

        public bool IsBusy
        {
            get => _isBusy;
            set => SetProperty(ref _isBusy, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        protected void SetBusyState(bool isBusy, string message = null)
        {
            IsBusy = isBusy;
            if (!string.IsNullOrEmpty(message))
                StatusMessage = message;
        }
    }
}
