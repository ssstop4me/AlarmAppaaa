using AlarmApp.Data;
using AlarmApp.Services;
using AlarmApp.ViewModels;
using AlarmApp.Views;
using Microsoft.EntityFrameworkCore;
using Plugin.Maui.Audio;
using CommunityToolkit.Maui;

namespace AlarmApp;
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>().ConfigureFonts(fonts => fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular")).UseMauiCommunityToolkit();
        // Регистрируем контекст базы данных с SQLite
        builder.Services.AddDbContext<AlarmDbContext>(options =>options.UseSqlite($"Data Source={Path.Combine(FileSystem.AppDataDirectory, "alarms.db")}"));
        builder.Services.AddSingleton<AlarmService>();
        builder.AddAudio();
        builder.Services.AddTransient(sp => new MainPage(sp.GetRequiredService<MainViewModel>()));
        builder.Services.AddTransient(sp => new AddAlarmPage(sp.GetRequiredService<AddAlarmViewModel>()));
        builder.Services.AddTransient<MainViewModel>();
        builder.Services.AddTransient<AddAlarmViewModel>();
        return builder.Build();
    }
}