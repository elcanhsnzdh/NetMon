namespace NetMon.Core.Dtos;

public class SyslogMessageDto
{
    public long Id { get; set; }
    public string Host { get; set; } = string.Empty;
    public int? DeviceId { get; set; }
    public string? DeviceName { get; set; }
    public int Facility { get; set; }
    public int Severity { get; set; }
    public DateTime Timestamp { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class SyslogQueryDto
{
    public int? DeviceId { get; set; }
    public int? MaxSeverity { get; set; }
    public string? Search { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public class PagedResultDto<T>
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
}
