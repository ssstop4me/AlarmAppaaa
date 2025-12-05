using AlarmApp.Data;
using AlarmApp.Models;
using Microsoft.EntityFrameworkCore;
using Plugin.Maui.Audio;
using Microsoft.Maui.Dispatching;
using System;

namespace AlarmApp.Services;

public class AlarmService : IDisposable
{
    private readonly AlarmDbContext _context;
    private readonly IAudioManager _audioManager;
    private IAudioPlayer? _currentPlayer;
    private IDispatcherTimer _dispatcherTimer;
    private bool _firing = false;

    public AlarmService(AlarmDbContext context, IAudioManager audioManager)
    {
        _context = context;
        _audioManager = audioManager;
        _context.Database.EnsureCreated();

        // Правильная подписка на DispatcherTimer с сигнатурой EventHandler
        _dispatcherTimer = Application.Current.Dispatcher.CreateTimer();
        _dispatcherTimer.Interval = TimeSpan.FromSeconds(1);
        _dispatcherTimer.Tick += OnTimerTick;
        _dispatcherTimer.Start();
    }

    private async void OnTimerTick(object? sender, EventArgs e)
    {
        await CheckAlarmsAsync();
    }

    public async Task<List<Alarm>> GetAlarmsAsync()
    {
        return await _context.Alarms.AsNoTracking().ToListAsync();
    }

    public async Task SaveAlarmAsync(Alarm alarm)
    {
        if (alarm.Id == 0)
        {
            _context.Alarms.Add(alarm);
        }
        else
        {
            var existing = await _context.Alarms.FirstOrDefaultAsync(a => a.Id == alarm.Id);
            if (existing != null)
            {
                existing.Title = alarm.Title;
                existing.Description = alarm.Description;
                existing.Time = alarm.Time;
                existing.IsEnabled = alarm.IsEnabled;
                existing.IsRepeating = alarm.IsRepeating;
            }
            else
            {
                _context.Alarms.Attach(alarm);
                _context.Entry(alarm).State = EntityState.Modified;
            }
        }
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAlarmAsync(int alarmId)
    {
        var alarm = await _context.Alarms.FindAsync(alarmId);
        if (alarm != null)
        {
            _context.Alarms.Remove(alarm);
            await _context.SaveChangesAsync();
        }
    }

    private async Task CheckAlarmsAsync()
    {
        if (_firing) return;

        try
        {
            _firing = true;
            var now = TimeOnly.FromDateTime(DateTime.Now);
            System.Diagnostics.Debug.WriteLine($"[CHECK] Now: {now}");

            var activeAlarms = await _context.Alarms.Where(a => a.IsEnabled).ToListAsync();
            var alarmsToFire = activeAlarms
                .Where(a => a.Time.Hour == now.Hour && a.Time.Minute == now.Minute)
                .ToList();

            foreach (var alarm in alarmsToFire)
            {
                System.Diagnostics.Debug.WriteLine($"[FIRE] Alarm: {alarm.Title} {alarm.Time}");

                // ПЕРВЫМ запускаем звук
                PlayAlarmSound();

                var window = Application.Current?.Windows?.FirstOrDefault(w => w?.Page != null);
                if (window?.Page != null)
                {
                    await window.Page.DisplayAlert(
       "Будильник!",
       $"{alarm.Title}\nВремя: {alarm.Time:HH:mm}",
       "Выключить"
   );
                    StopAlarmSound();
                }

                if (!alarm.IsRepeating)
                {
                    alarm.IsEnabled = false;
                    await _context.SaveChangesAsync();
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Alarm check error: {ex.Message}");
        }
        finally
        {
            _firing = false;
        }
    }
    public void StopAlarmSound()
    {
        if (_currentPlayer != null)
        {
            _currentPlayer.Stop();
            _currentPlayer.Dispose();
            _currentPlayer = null;
        }
    }


    private async void PlayAlarmSound()
    {
        try
        {
            // Останавливаем предыдущий звук
            if (_currentPlayer != null)
            {
                _currentPlayer.Stop();
                _currentPlayer.Dispose();
                _currentPlayer = null;
            }

            // Загружаем и проигрываем новый
            var stream = await FileSystem.OpenAppPackageFileAsync("alarm.mp3");
            _currentPlayer = _audioManager.CreatePlayer(stream);
            _currentPlayer.Volume = 1.0f;
            _currentPlayer.Loop = true; // Зацикливаем
            _currentPlayer.Play();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Sound error: {ex.Message}");
        }
    }

    public void Dispose()
    {
        _dispatcherTimer?.Stop();
        _dispatcherTimer.Tick -= OnTimerTick;

        if (_currentPlayer != null)
        {
            _currentPlayer.Stop();
            _currentPlayer.Dispose();
            _currentPlayer = null;
        }

        _context?.Dispose();
    }
}
