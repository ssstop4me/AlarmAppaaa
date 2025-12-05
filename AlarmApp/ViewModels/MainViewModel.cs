using AlarmApp.Models;
using AlarmApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace AlarmApp.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly AlarmService _alarmService;

    [ObservableProperty] private ObservableCollection<Alarm> alarms = new();

    public MainViewModel(AlarmService alarmService)
    {
        _alarmService = alarmService;
        LoadAlarmsCommand.Execute(null);
    }

    [RelayCommand]
    private async Task LoadAlarms()
    {
        var alarmList = await _alarmService.GetAlarmsAsync();
        Alarms.Clear();
        foreach (var alarm in alarmList) Alarms.Add(alarm);
    }

    [RelayCommand]
    private async Task DeleteAlarm(Alarm alarm)
    {
        if (alarm != null)
        {
            await _alarmService.DeleteAlarmAsync(alarm.Id);
            var existing = Alarms.FirstOrDefault(a => a.Id == alarm.Id);
            if (existing != null) Alarms.Remove(existing);
        }
    }

    [RelayCommand]
    private async Task ToggleAlarm(Alarm alarm)
    {
        if (alarm != null)
        {
            alarm.IsEnabled = !alarm.IsEnabled;
            await _alarmService.SaveAlarmAsync(alarm);
        }
    }

    [RelayCommand]
    private async Task AddAlarm() => await Shell.Current.GoToAsync("//addalarmpage");
}
