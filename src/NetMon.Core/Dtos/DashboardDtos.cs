namespace NetMon.Core.Dtos;

public class DashboardDto
{
    public int TotalDevices { get; set; }
    public int DevicesUp { get; set; }
    public int DevicesDown { get; set; }
    public int ActiveAlerts { get; set; }
    public int SyslogLast24h { get; set; }
    public Dictionary<int, int> SyslogBySeverity { get; set; } = new();
    public List<DeviceDto> DownDevices { get; set; } = new();
    public List<AlertDto> RecentAlerts { get; set; } = new();
    public List<SyslogMessageDto> RecentSyslog { get; set; } = new();
}
