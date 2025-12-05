using System;
using AlarmApp.Models;
using AlarmApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AlarmApp.ViewModels;

public partial class AddAlarmViewModel : ObservableObject
{
    private readonly AlarmService _alarmService;

    [ObservableProperty] private string title = string.Empty;
    [ObservableProperty] private string description = string.Empty;
    [ObservableProperty] private TimeSpan timeSpan = TimeSpan.Zero;

    public AddAlarmViewModel(AlarmService alarmService)
    {
        _alarmService = alarmService;
    }

    [RelayCommand]
    private async Task SaveAlarm()
    {
        // ЯВНО указываем, что берём СВОЙСТВО (this.TimeSpan)
        var selectedTime = TimeOnly.FromTimeSpan(this.TimeSpan);

        var newAlarm = new Alarm
        {
            Title = Title,
            Description = Description,
            Time = selectedTime,
            IsEnabled = true,
            IsRepeating = false
        };

        await _alarmService.SaveAlarmAsync(newAlarm);
        await Shell.Current.GoToAsync("//mainpage");
    }

    [RelayCommand]
    private async Task Cancel()
    {
        await Shell.Current.GoToAsync("//mainpage");
    }
}
