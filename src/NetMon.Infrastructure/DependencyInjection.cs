using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NetMon.Infrastructure.Security;
using NetMon.Core.Entities;
using NetMon.Core.Interfaces;
using NetMon.Core.Options;
using NetMon.Infrastructure.BackgroundServices;
using NetMon.Infrastructure.Data;
using NetMon.Infrastructure.Services;
using NetMon.Infrastructure.Snmp;

namespace NetMon.Infrastructure;

/// <summary>Infrastructure katmanının DI kayıtları.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default ayarı bulunamadı.");

        services.AddDbContext<NetMonDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsAssembly(typeof(NetMonDbContext).Assembly.FullName))
                .ReplaceService<IModelCacheKeyFactory, SecretModelCacheKeyFactory>());

        // Options pattern: tüm ayarlar appsettings.json'dan
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<SnmpOptions>(configuration.GetSection(SnmpOptions.SectionName));
        services.Configure<SyslogOptions>(configuration.GetSection(SyslogOptions.SectionName));
        services.Configure<RetentionOptions>(configuration.GetSection(RetentionOptions.SectionName));
        services.Configure<PollingOptions>(configuration.GetSection(PollingOptions.SectionName));
        services.Configure<AlarmOptions>(configuration.GetSection(AlarmOptions.SectionName));
        services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.SectionName));

        // Gizli alanların şifrelenmesi: anahtar yoksa/geçersizse uygulama başlamaz (yanlışlıkla düz metin yazılmasın)
        services.Configure<EncryptionOptions>(configuration.GetSection(EncryptionOptions.SectionName));
        var encryption = configuration.GetSection(EncryptionOptions.SectionName).Get<EncryptionOptions>() ?? new EncryptionOptions();
        services.AddSingleton<ISecretProtector>(new AesGcmSecretProtector(Options.Create(encryption)));

        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

        // SNMP: v1/v2c ve v3 ayrı ISnmpClient uygulamalarıdır; fabrika sürüme göre seçer
        services.AddSingleton<ISnmpClient, SharpSnmpClient>();
        services.AddSingleton<ISnmpClient, SharpSnmpV3Client>();
        services.AddSingleton<ISnmpClientFactory, SnmpClientFactory>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IDeviceService, DeviceService>();
        services.AddScoped<IDevicePoller, DevicePoller>();
        services.AddScoped<ISnmpManagementService, SnmpManagementService>();
        services.AddScoped<IMetricService, MetricService>();
        services.AddScoped<ISyslogService, SyslogService>();
        services.AddScoped<IAlertService, AlertService>();
        services.AddScoped<IAlarmEvaluator, AlarmEvaluator>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IUserService, UserService>();

        return services;
    }

    /// <summary>Arka plan servislerini ve ilk yönetici tohumlamasını ekler (yalnızca API ana makinesi için).</summary>
    public static IServiceCollection AddNetMonBackgroundServices(this IServiceCollection services)
    {
        services.AddHostedService<DatabaseSeeder>();
        services.AddHostedService<SnmpPollingService>();
        services.AddHostedService<SyslogReceiverService>();
        services.AddHostedService<AlarmEvaluationService>();
        services.AddHostedService<DataRetentionService>();
        return services;
    }
}
