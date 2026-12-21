using System.ComponentModel.DataAnnotations;
using NetMon.Core.Dtos;

namespace NetMon.Web.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "Kullanıcı adı zorunludur.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Parola zorunludur.")]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public class DeviceDetailsViewModel
{
    public DeviceDto Device { get; set; } = null!;
    public IReadOnlyList<InterfaceDto> Interfaces { get; set; } = [];
}

public class SnmpToolViewModel
{
    public IReadOnlyList<DeviceDto> Devices { get; set; } = [];
    public int? DeviceId { get; set; }
    public string Oid { get; set; } = "1.3.6.1.2.1.1";
    public string Operation { get; set; } = "walk";
    public string SetType { get; set; } = "OctetString";
    public string? SetValue { get; set; }
    public IReadOnlyList<SnmpValueDto>? Results { get; set; }
}

public class SyslogViewModel
{
    public SyslogQueryDto Query { get; set; } = new();
    public PagedResultDto<SyslogMessageDto> Result { get; set; } = new();
    public IReadOnlyList<DeviceDto> Devices { get; set; } = [];
}

public class AlertsViewModel
{
    public bool? Acknowledged { get; set; }
    public PagedResultDto<AlertDto> Result { get; set; } = new();
}

public class AlertRuleFormViewModel
{
    public int? Id { get; set; }
    public AlertRuleSaveDto Rule { get; set; } = new();
    public IReadOnlyList<DeviceDto> Devices { get; set; } = [];
}
