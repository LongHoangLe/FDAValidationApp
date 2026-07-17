using CommunityToolkit.Mvvm.ComponentModel;

namespace TestApp.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _greeting = "Welcome to Avalonia!";

    public MainViewModel()
    {
        // Constructor can be left empty; the field is initialized above.
    }
}
