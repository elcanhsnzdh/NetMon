using Microsoft.EntityFrameworkCore;
using NetMon.Core.Dtos;
using NetMon.Core.Entities;
using NetMon.Core.Enums;
using NetMon.Core.Exceptions;
using NetMon.Core.Interfaces;
using NetMon.Infrastructure.Data;

namespace NetMon.Infrastructure.Services;

public class DeviceService(NetMonDbContext db) : IDeviceService
{
    public async Task<IReadOnlyList<DeviceDto>> ListAsync(CancellationToken ct) =>
        (await db.Devices.AsNoTracking().OrderBy(d => d.Name).ToListAsync(ct)).Select(d => d.ToDto()).ToList();

    public async Task<DeviceDto?> GetAsync(int id, CancellationToken ct) =>
        (await db.Devices.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id, ct))?.ToDto();

    public async Task<DeviceDto> CreateAsync(DeviceSaveDto dto, int userId, CancellationToken ct)
    {
        Validate(dto);
        var ip = dto.IpAddress.Trim();
        if (await db.Devices.AnyAsync(d => d.IpAddress == ip, ct))
            throw new ConflictException($"{ip} adresli bir cihaz zaten kayıtlı.");

        var device = new Device { IsUp = false };
        Apply(device, dto, isNew: true);
        db.Devices.Add(device);
        db.Audit(userId, "DeviceCreate", $"{device.Name} ({device.IpAddress})");
        await db.SaveChangesAsync(ct);
        return device.ToDto();
    }

    public async Task<DeviceDto?> UpdateAsync(int id, DeviceSaveDto dto, int userId, CancellationToken ct)
    {
        Validate(dto);
        var device = await db.Devices.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (device is null) return null;

        var ip = dto.IpAddress.Trim();
        if (await db.Devices.AnyAsync(d => d.IpAddress == ip && d.Id != id, ct))
            throw new ConflictException($"{ip} adresli bir cihaz zaten kayıtlı.");

        Apply(device, dto, isNew: false);
        db.Audit(userId, "DeviceUpdate", $"{device.Name} ({device.IpAddress})");
        await db.SaveChangesAsync(ct);
        return device.ToDto();
    }

    public async Task<bool> DeleteAsync(int id, int userId, CancellationToken ct)
    {
        var device = await db.Devices.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (device is null) return false;

        db.Devices.Remove(device);
        db.Audit(userId, "DeviceDelete", $"{device.Name} ({device.IpAddress})");
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<InterfaceDto>> ListInterfacesAsync(int deviceId, CancellationToken ct) =>
        (await db.DeviceInterfaces.AsNoTracking().Where(i => i.DeviceId == deviceId)
            .OrderBy(i => i.IfIndex).ToListAsync(ct)).Select(i => i.ToDto()).ToList();

    private static void Validate(DeviceSaveDto dto)
    {
        if (dto.SnmpVersion == SnmpVersion.V3 && string.IsNullOrWhiteSpace(dto.SnmpV3Username))
            throw new InvalidRequestException("SNMPv3 için kullanıcı adı zorunludur.");
        if (dto.SnmpVersion == SnmpVersion.V3
            && (dto.PrivProtocol ?? PrivProtocol.None) != PrivProtocol.None
            && (dto.AuthProtocol ?? AuthProtocol.None) == AuthProtocol.None)
            throw new InvalidRequestException("SNMPv3 gizlilik (şifreleme) için kimlik doğrulama protokolü de seçilmelidir.");
    }

    /// <summary>DTO'yu entity'ye uygular; düzenlemede boş gelen gizli alanlar mevcut değeri korur.</summary>
    private static void Apply(Device d, DeviceSaveDto dto, bool isNew)
    {
        d.Name = dto.Name.Trim();
        d.IpAddress = dto.IpAddress.Trim();
        d.SnmpVersion = dto.SnmpVersion;
        d.PollIntervalSec = dto.PollIntervalSec;
        d.SnmpV3Username = dto.SnmpV3Username;
        d.AuthProtocol = dto.AuthProtocol;
        d.PrivProtocol = dto.PrivProtocol;

        if (isNew || !string.IsNullOrEmpty(dto.SnmpCommunity)) d.SnmpCommunity = Blank(dto.SnmpCommunity);
        if (isNew || !string.IsNullOrEmpty(dto.SnmpWriteCommunity)) d.SnmpWriteCommunity = Blank(dto.SnmpWriteCommunity);
        if (isNew || !string.IsNullOrEmpty(dto.AuthPassword)) d.AuthPassword = Blank(dto.AuthPassword);
        if (isNew || !string.IsNullOrEmpty(dto.PrivPassword)) d.PrivPassword = Blank(dto.PrivPassword);
    }

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
