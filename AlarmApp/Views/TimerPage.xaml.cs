using AlarmApp.ViewModels;

namespace AlarmApp.Views;

public partial class TimerPage : ContentPage
{
    public TimerPage()
    {
        InitializeComponent();
        BindingContext = new TimerViewModel();
    }
}
