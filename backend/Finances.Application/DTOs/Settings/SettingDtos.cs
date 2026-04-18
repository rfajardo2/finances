namespace Finances.Application.DTOs.Settings;

public sealed class UserSettingDto { public string DashboardLayout { get; set; } = string.Empty; public string PreferredPeriod { get; set; } = "month"; public short CutoffDay { get; set; } = 1; public bool ShowChecklistOnHome { get; set; } = true; public bool ShowNotifications { get; set; } = true; }
