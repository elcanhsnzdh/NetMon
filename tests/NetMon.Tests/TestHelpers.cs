using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NetMon.Core.Entities;
using NetMon.Core.Enums;
using NetMon.Core.Interfaces;
using Microsoft.EntityFrameworkCore.Infrastructure;
using NetMon.Core.Options;
using NetMon.Infrastructure.Data;
using NetMon.Infrastructure.Security;

namespace NetMon.Tests;

internal static class TestHelpers
{
    /// <summary>Testlerde kullanılan sabit AES-256 anahtarı (Base64, 32 bayt).</summary>
    public static readonly string TestEncryptionKey = Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)i).ToArray());

    public static AesGcmSecretProtector NewProtector(string? key = null, params string[] previous) =>
        new(Options.Create(new EncryptionOptions { Key = key ?? TestEncryptionKey, PreviousKeys = previous }));

    /// <summary>Gerçek uygulamadaki gibi gizli alanları şifreleyen bağlam.</summary>
    public static NetMonDbContext NewDb(string? name = null, ISecretProtector? protector = null) =>
        new(new DbContextOptionsBuilder<NetMonDbContext>()
            .UseInMemoryDatabase(name ?? Guid.NewGuid().ToString())
            .ReplaceService<IModelCacheKeyFactory, SecretModelCacheKeyFactory>().Options,
            protector ?? SharedProtector);

    private static readonly AesGcmSecretProtector SharedProtector = NewProtector();

    /// <summary>Dönüştürücüsüz bağlam: veritabanında fiilen saklanan ham değerleri görmek için.</summary>
    public static NetMonDbContext NewRawDb(string name) =>
        new(new DbContextOptionsBuilder<NetMonDbContext>().UseInMemoryDatabase(name)
            .ReplaceService<IModelCacheKeyFactory, SecretModelCacheKeyFactory>().Options);

    public static IOptions<T> Opts<T>(T value) where T : class => Options.Create(value);

    public static Device NewDevice(string ip = "10.0.0.1", string name = "R1") => new()
    {
        Name = name, IpAddress = ip, SnmpVersion = SnmpVersion.V2c, SnmpCommunity = "public"
    };
}

/// <summary>Testler için sahte SNMP istemcisi: önceden tanımlı yanıtlar döner veya hata fırlatır.</summary>
internal sealed class FakeSnmpClient : ISnmpClient
{
    public Func<IEnumerable<string>, IReadOnlyList<SnmpVarBind>> OnGet { get; set; } = _ => [];
    public Func<string, IReadOnlyList<SnmpVarBind>> OnWalk { get; set; } = _ => [];
    public List<SnmpSetValue> SetCalls { get; } = [];
    public Exception? Failure { get; set; }

    public bool Supports(SnmpVersion version) => version != SnmpVersion.V3;

    public Task<IReadOnlyList<SnmpVarBind>> GetAsync(SnmpTarget target, IEnumerable<string> oids, CancellationToken ct) =>
        Failure is null ? Task.FromResult(OnGet(oids)) : Task.FromException<IReadOnlyList<SnmpVarBind>>(Failure);

    public Task<IReadOnlyList<SnmpVarBind>> WalkAsync(SnmpTarget target, string rootOid, CancellationToken ct) =>
        Failure is null ? Task.FromResult(OnWalk(rootOid)) : Task.FromException<IReadOnlyList<SnmpVarBind>>(Failure);

    public Task SetAsync(SnmpTarget target, IEnumerable<SnmpSetValue> values, CancellationToken ct)
    {
        if (Failure is not null) return Task.FromException(Failure);
        SetCalls.AddRange(values);
        return Task.CompletedTask;
    }
}

internal sealed class FakeClientFactory(ISnmpClient client) : ISnmpClientFactory
{
    public ISnmpClient GetClient(SnmpVersion version) => client;
}
