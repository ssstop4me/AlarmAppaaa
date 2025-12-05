using CommunityToolkit.Mvvm.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace AlarmApp.Models;

public partial class Alarm : ObservableObject
{
    [Key]
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    // Храним только время, без даты
    public TimeOnly Time { get; set; }

    public bool IsEnabled { get; set; }
    public bool IsRepeating { get; set; }
}
