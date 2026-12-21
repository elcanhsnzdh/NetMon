using NetMon.Infrastructure.Syslog;

namespace NetMon.Tests;

public class SyslogParserTests
{
    [Fact]
    public void Rfc3164_FacilityVeSeverityCozumlenir()
    {
        var r = SyslogParser.Parse("<34>Oct 11 22:14:15 mymachine su: 'su root' failed on /dev/pts/8");
        Assert.Equal(4, r.Facility);   // 34 / 8
        Assert.Equal(2, r.Severity);   // 34 % 8
        Assert.Equal("mymachine", r.Hostname);
        Assert.Equal("su: 'su root' failed on /dev/pts/8", r.Message);
    }

    [Fact]
    public void Rfc5424_HostVeMesajCozumlenir()
    {
        var r = SyslogParser.Parse("<165>1 2003-10-11T22:14:15.003Z mymachine.example.com evntslog - ID47 [exampleSDID@32473 iut=\"3\"] An application event");
        Assert.Equal(20, r.Facility);
        Assert.Equal(5, r.Severity);
        Assert.Equal("mymachine.example.com", r.Hostname);
        Assert.Equal("evntslog: An application event", r.Message);
    }

    [Fact]
    public void PriYoksa_VarsayilanDegerlerKullanilir()
    {
        var r = SyslogParser.Parse("düz bir mesaj");
        Assert.Equal(1, r.Facility);
        Assert.Equal(5, r.Severity);
        Assert.Null(r.Hostname);
        Assert.Equal("düz bir mesaj", r.Message);
    }

    [Fact]
    public void GecersizPri_Sinirlanir()
    {
        var r = SyslogParser.Parse("<999>Oct 11 22:14:15 h msg");
        Assert.InRange(r.Facility, 0, 23);
        Assert.InRange(r.Severity, 0, 7);
    }

    [Fact]
    public void SondakiNullVeSatirSonuTemizlenir()
    {
        var r = SyslogParser.Parse("<13>test mesajı\n\0");
        Assert.Equal("test mesajı", r.Message);
    }
}
