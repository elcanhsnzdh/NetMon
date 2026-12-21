using NetMon.Core.Enums;
using NetMon.Core.Exceptions;
using NetMon.Core.Interfaces;

namespace NetMon.Infrastructure.Snmp;

/// <summary>Kayıtlı ISnmpClient uygulamalarından sürüme uygun olanı seçer. v3 uygulaması eklenince otomatik devreye girer.</summary>
public class SnmpClientFactory(IEnumerable<ISnmpClient> clients) : ISnmpClientFactory
{
    public ISnmpClient GetClient(SnmpVersion version) =>
        clients.FirstOrDefault(c => c.Supports(version))
        ?? throw new SnmpException($"SNMP {version} henüz desteklenmiyor.");
}
