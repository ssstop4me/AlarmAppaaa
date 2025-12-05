using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui.Dispatching;
using Plugin.Maui.Audio;

namespace AlarmApp.ViewModels
{
    public class TimerViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        void OnPropertyChanged([CallerMemberName] string name = "") =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        private bool _isTimerPaused;
        private bool _isStopwatchPaused;

        // ---- Аудио ----
        private readonly IAudioManager _audioManager = AudioManager.Current;
        private IAudioPlayer? _player;

        // ---- Режимы ----
        private bool _isTimerMode = true;
        public bool IsTimerMode
        {
            get => _isTimerMode;
            set
            {
                if (_isTimerMode == value) return;
                _isTimerMode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TimerButtonColor));
                OnPropertyChanged(nameof(StopwatchButtonColor));
            }
        }

        public string TimerButtonColor => IsTimerMode ? "#F97316" : "#2D4A40";
        public string StopwatchButtonColor => IsTimerMode ? "#2D4A40" : "#F97316";

        // ---- Отображаемое время ----
        private string _displayTime = "00:00:00";
        public string DisplayTime
        {
            get => _displayTime;
            set
            {
                if (_displayTime == value) return;
                _displayTime = value;
                OnPropertyChanged();
            }
        }

        // ---- Внутренние значения таймера ----
        private int _hours;
        private int _minutes;
        private int _seconds;

        // ---- Поля ввода (биндим к Entry) ----
        public string TimerHours
        {
            get => _hours.ToString();
            set
            {
                var h = ParseOrZero(value);
                if (h < 0) h = 0;
                if (h > 23) h = 23;
                if (_hours == h) return;
                _hours = h;
                OnPropertyChanged();
                UpdateDisplayFromFields();
            }
        }

        public string TimerMinutes
        {
            get => _minutes.ToString();
            set
            {
                var m = ParseOrZero(value);
                if (m < 0) m = 0;
                if (m > 59) m = 59;
                if (_minutes == m) return;
                _minutes = m;
                OnPropertyChanged();
                UpdateDisplayFromFields();
            }
        }

        public string TimerSeconds
        {
            get => _seconds.ToString();
            set
            {
                var s = ParseOrZero(value);
                if (s < 0) s = 0;
                if (s > 59) s = 59;
                if (_seconds == s) return;
                _seconds = s;
                OnPropertyChanged();
                UpdateDisplayFromFields();
            }
        }

        // ---- Таймер ----
        private readonly IDispatcherTimer? _dispatcherTimer;
        private TimeSpan _timerRemaining;
        private bool _isRunning;

        // ---- Секундомер ----
        private readonly Stopwatch _stopwatch = new();

        // ---- Команды ----
        public ICommand SetModeCommand { get; }
        public ICommand StartCommand { get; }
        public ICommand PauseCommand { get; }
        public ICommand ResetCommand { get; }
        public ICommand StopSoundCommand { get; }

        public TimerViewModel()
        {
            SetModeCommand = new Command<string>(SetMode);
            StartCommand = new Command(Start);
            PauseCommand = new Command(Pause);
            ResetCommand = new Command(Reset);
            StopSoundCommand = new Command(StopSound);

var app = Application.Current;
            if (app?.Dispatcher != null)
            {
                _dispatcherTimer = app.Dispatcher.CreateTimer();
                _dispatcherTimer.Interval = TimeSpan.FromMilliseconds(100);
                _dispatcherTimer.Tick += OnTimerTick;
            }
        }

        // ---- Логика ----
        private void SetMode(string? mode)
        {
            IsTimerMode = string.Equals(mode, "Timer", StringComparison.OrdinalIgnoreCase);
            Reset();
        }

        private void Start()
        {
            if (_dispatcherTimer == null)
                return;

            if (IsTimerMode)
            {
                _timerRemaining = new TimeSpan(_hours, _minutes, _seconds);
                if (_timerRemaining <= TimeSpan.Zero)
                    return;

                var max = new TimeSpan(23, 59, 59);
                if (_timerRemaining > max)
                    _timerRemaining = max;

                _isRunning = true;
                _dispatcherTimer.Start();
                UpdateDisplayFromTimer();
            }
            else
            {
                if (!_stopwatch.IsRunning)
                {
                    _stopwatch.Start();
                    _dispatcherTimer.Start();
                }
            }
        }

        private void Pause()
        {
            if (IsTimerMode)
            {
                if (!_isRunning)
                    return;

                // если уже на паузе – продолжаем
                if (_isTimerPaused)
                {
                    _isTimerPaused = false;
                }
                else
                {
                    // ставим на паузу
                    _isTimerPaused = true;
                }
            }
            else
            {
                if (_stopwatch.IsRunning && !_isStopwatchPaused)
                {
                    _stopwatch.Stop();
                    _isStopwatchPaused = true;
                }
                else if (_isStopwatchPaused)
                {
                    _stopwatch.Start();
                    _isStopwatchPaused = false;
                }
            }
        }


        private void Reset()
        {
            if (IsTimerMode)
            {
                _isRunning = false;
                _timerRemaining = TimeSpan.Zero;
                _hours = _minutes = _seconds = 0;
                OnPropertyChanged(nameof(TimerHours));
                OnPropertyChanged(nameof(TimerMinutes));
                OnPropertyChanged(nameof(TimerSeconds));
                DisplayTime = "00:00:00";
            }
            else
            {
                _stopwatch.Reset();
                DisplayTime = "00:00:00";
            }

            _dispatcherTimer?.Stop();
            StopSound(); // на всякий случай глушим звук
        }

        private void OnTimerTick(object? sender, EventArgs e)
        {
            if (_dispatcherTimer == null)
                return;

            if (IsTimerMode)
            {
                if (!_isRunning)
                    return;

                _timerRemaining -= TimeSpan.FromMilliseconds(100);

                if (_timerRemaining <= TimeSpan.Zero)
                {
                    _timerRemaining = TimeSpan.Zero;
                    _isRunning = false;
                    _dispatcherTimer.Stop();
                    DisplayTime = "00:00:00";

                    _ = PlayAlarmAsync();
                    return;
                }

                UpdateDisplayFromTimer();
            }
            else if (_stopwatch.IsRunning)
            {
                var t = _stopwatch.Elapsed;
                DisplayTime = $"{t.Hours:00}:{t.Minutes:00}:{t.Seconds:00}";
            }
        }

        private async Task PlayAlarmAsync()
        {
            try
            {
                StopSound(); // глушим прошлый плеер, если был

var stream = await FileSystem.OpenAppPackageFileAsync("alarm.mp3");
                _player = _audioManager.CreatePlayer(stream);
                _player.Volume = 1.0f;
                _player.Loop = true; // пусть орёт, пока не нажмут Отмена
                _player.Play();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Timer alarm sound error: {ex}");
            }
        }

        private void StopSound()
        {
            try
            {
                _player?.Stop();
                _player?.Dispose();
                _player = null;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Stop sound error: {ex}");
            }
        }

        private void UpdateDisplayFromTimer()
        {
            DisplayTime = $"{_timerRemaining.Hours:00}:{_timerRemaining.Minutes:00}:{_timerRemaining.Seconds:00}";
        }

        private void UpdateDisplayFromFields()
        {
            DisplayTime = $"{_hours:00}:{_minutes:00}:{_seconds:00}";
        }

        private int ParseOrZero(string? value) =>
            int.TryParse(value, out var n) && n >= 0 ? n : 0;
    }
}