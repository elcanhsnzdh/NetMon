using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using NetMon.Core.Exceptions;

namespace NetMon.Api.Infrastructure;

/// <summary>Yakalanmamış istisnaları ProblemDetails'e çevirir.</summary>
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            InvalidRequestException => (StatusCodes.Status400BadRequest, "Geçersiz istek"),
            ConflictException => (StatusCodes.Status409Conflict, "Çakışma"),
            SnmpException => (StatusCodes.Status502BadGateway, "SNMP hatası"),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Yetkisiz"),
            OperationCanceledException => (StatusCodes.Status499ClientClosedRequest, "İstek iptal edildi"),
            _ => (StatusCodes.Status500InternalServerError, "Sunucu hatası")
        };

        if (status >= 500) logger.LogError(exception, "Beklenmeyen hata: {Path}", context.Request.Path);
        else logger.LogWarning("İstek hatası ({Status}): {Message}", status, exception.Message);

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = title,
            // 500'de iç ayrıntılar sızdırılmaz
            Detail = status >= 500 && exception is not SnmpException ? "Beklenmeyen bir hata oluştu." : exception.Message
        }, ct);
        return true;
    }
}
