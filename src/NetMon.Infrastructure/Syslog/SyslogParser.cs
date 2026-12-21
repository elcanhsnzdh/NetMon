using System.Text.RegularExpressions;

namespace NetMon.Infrastructure.Syslog;

/// <summary>Çözümlenmiş syslog mesajı.</summary>
public sealed record ParsedSyslog(int Facility, int Severity, string? Hostname, string Message);

/// <summary>RFC 3164 ve RFC 5424 biçimlerini hoşgörülü biçimde çözümler.</summary>
public static partial class SyslogParser
{
    [GeneratedRegex(@"^<(?<pri>\d{1,3})>(?<rest>.*)$", RegexOptions.Singleline)]
    private static partial Regex PriRegex();

    // RFC 3164: "Mmm dd hh:mm:ss HOST MSG"
    [GeneratedRegex(@"^[A-Z][a-z]{2}\s+\d{1,2}\s\d{2}:\d{2}:\d{2}\s(?<host>\S+)\s(?<msg>.*)$", RegexOptions.Singleline)]
    private static partial Regex Rfc3164Regex();

    // RFC 5424: "1 TIMESTAMP HOST APP PROCID MSGID SD MSG"
    [GeneratedRegex(@"^\d\s\S+\s(?<host>\S+)\s(?<app>\S+)\s\S+\s\S+\s(?<sd>-|\[.*?\])\s?(?<msg>.*)$", RegexOptions.Singleline)]
    private static partial Regex Rfc5424Regex();

    public static ParsedSyslog Parse(string raw)
    {
        raw = raw.TrimEnd('\0', '\r', '\n', ' ');

        var pri = PriRegex().Match(raw);
        if (!pri.Success)
            return new ParsedSyslog(1, 5, null, raw); // PRI yoksa user.notice varsayılır

        var value = int.Parse(pri.Groups["pri"].Value);
        if (value > 191) value = 13; // geçersiz PRI
        var facility = value / 8;
        var severity = value % 8;
        var rest = pri.Groups["rest"].Value;

        var m5424 = Rfc5424Regex().Match(rest);
        if (m5424.Success)
        {
            var app = m5424.Groups["app"].Value;
            var msg = m5424.Groups["msg"].Value;
            return new ParsedSyslog(facility, severity, NilToNull(m5424.Groups["host"].Value),
                app == "-" ? msg : $"{app}: {msg}");
        }

        var m3164 = Rfc3164Regex().Match(rest);
        if (m3164.Success)
            return new ParsedSyslog(facility, severity, m3164.Groups["host"].Value, m3164.Groups["msg"].Value);

        return new ParsedSyslog(facility, severity, null, rest.TrimStart());
    }

    private static string? NilToNull(string s) => s == "-" ? null : s;
}
