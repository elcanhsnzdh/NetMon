using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetMon.Core.Interfaces;
using NetMon.Core.Options;

namespace NetMon.Infrastructure.BackgroundServices;

/// <summary>UDP üzerinden syslog mesajlarını dinler ve kaydeder.</summary>
public class SyslogReceiverService(
    IServiceScopeFactory scopeFactory,
    IOptions<SyslogOptions> options,
    ILogger<SyslogReceiverService> logger) : BackgroundService
{
    private readonly SyslogOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            logger.LogInformation("Syslog alıcısı devre dışı.");
            return;
        }

        UdpClient udp;
        try
        {
            var address = IPAddress.TryParse(_options.ListenAddress, out var ip) ? ip : IPAddress.Any;
            udp = new UdpClient(new IPEndPoint(address, _options.Port));
        }
        catch (SocketException ex)
        {
            // Port dolu/izin yok: uygulamanın geri kalanı çalışmaya devam eder
            logger.LogError(ex, "Syslog UDP {Port} portu dinlenemiyor.", _options.Port);
            return;
        }

        using (udp)
        {
            logger.LogInformation("Syslog alıcısı {Port} UDP portunu dinliyor.", _options.Port);
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var result = await udp.ReceiveAsync(stoppingToken);
                    var source = result.RemoteEndPoint.Address;
                    if (source.IsIPv4MappedToIPv6) source = source.MapToIPv4();
                    var text = Encoding.UTF8.GetString(result.Buffer);

                    using var scope = scopeFactory.CreateScope();
                    await scope.ServiceProvider.GetRequiredService<ISyslogService>()
                        .IngestAsync(source.ToString(), text, stoppingToken);
                }
                catch (OperationCanceledException) { break; }
                catch (SocketException ex)
                {
                    // ICMP port-unreachable gibi geçici hatalar döngüyü durdurmaz
                    logger.LogWarning("Syslog soket hatası: {Message}", ex.Message);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Syslog mesajı işlenemedi.");
                }
            }
        }
    }
}
