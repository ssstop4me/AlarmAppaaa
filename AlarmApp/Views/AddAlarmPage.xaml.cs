using AlarmApp.ViewModels;

namespace AlarmApp.Views;

public partial class AddAlarmPage : ContentPage
{
    public AddAlarmPage(AddAlarmViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
