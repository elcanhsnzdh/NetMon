using NetMon.Core.Dtos;

namespace NetMon.Core.Interfaces;

public interface ISyslogService
{
    Task<PagedResultDto<SyslogMessageDto>> QueryAsync(SyslogQueryDto query, CancellationToken ct);

    /// <summary>Ham UDP paketini çözümleyip kaydeder.</summary>
    Task IngestAsync(string sourceIp, string rawMessage, CancellationToken ct);
}
