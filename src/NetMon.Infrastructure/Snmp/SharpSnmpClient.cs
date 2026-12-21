using Lextm.SharpSnmpLib;
using Lextm.SharpSnmpLib.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetMon.Core.Enums;
using NetMon.Core.Interfaces;
using NetMon.Core.Options;
using CoreVersion = NetMon.Core.Enums.SnmpVersion;
using SnmpException = NetMon.Core.Exceptions.SnmpException;

namespace NetMon.Infrastructure.Snmp;

/// <summary>SharpSnmpLib ile SNMP v1/v2c istemcisi. Her çağrı timeout + retry ile yapılır.</summary>
public class SharpSnmpClient(IOptions<SnmpOptions> options, ILogger<SharpSnmpClient> logger) : ISnmpClient
{
    private readonly SnmpOptions _options = options.Value;

    public bool Supports(CoreVersion version) => version is CoreVersion.V1 or CoreVersion.V2c;

    public async Task<IReadOnlyList<SnmpVarBind>> GetAsync(SnmpTarget target, IEnumerable<string> oids, CancellationToken ct)
    {
        var variables = oids.Select(o => new Variable(SnmpHelpers.ParseOid(o))).ToList();
        var result = await ExecuteAsync(target, (endpoint, community, version, token) =>
            Messenger.GetAsync(version, endpoint, community, variables, token), ct);

        return result.Where(v => !SnmpHelpers.IsMissing(v)).Select(SnmpHelpers.ToVarBind).ToList();
    }

    public async Task<IReadOnlyList<SnmpVarBind>> WalkAsync(SnmpTarget target, string rootOid, CancellationToken ct)
    {
        var root = SnmpHelpers.ParseOid(rootOid);
        var list = new List<Variable>();
        await ExecuteAsync(target, async (endpoint, community, version, token) =>
        {
            list.Clear(); // yeniden denemede kısmi sonuçları at
            await Messenger.WalkAsync(version, endpoint, community, root, list, WalkMode.WithinSubtree, token);
            return list;
        }, ct);

        return list.Take(_options.MaxWalkResults).Select(SnmpHelpers.ToVarBind).ToList();
    }

    public async Task SetAsync(SnmpTarget target, IEnumerable<SnmpSetValue> values, CancellationToken ct)
    {
        var variables = values.Select(v => new Variable(SnmpHelpers.ParseOid(v.Oid), SnmpHelpers.ToData(v.Type, v.Value))).ToList();
        await ExecuteAsync(target, (endpoint, community, version, token) =>
            Messenger.SetAsync(version, endpoint, community, variables, token), ct);
    }

    private async Task<IList<Variable>> ExecuteAsync(
        SnmpTarget target,
        Func<System.Net.IPEndPoint, OctetString, VersionCode, CancellationToken, Task<IList<Variable>>> action,
        CancellationToken ct)
    {
        if (!Supports(target.Version))
            throw new SnmpException($"SNMP {target.Version} bu istemci tarafından desteklenmiyor.");

        var endpoint = await SnmpHelpers.ResolveEndpointAsync(target, _options, ct);
        var community = new OctetString(string.IsNullOrEmpty(target.Community) ? _options.DefaultCommunity : target.Community);
        var version = target.Version == CoreVersion.V1 ? VersionCode.V1 : VersionCode.V2;

        return await SnmpHelpers.RetryAsync(target, _options, logger,
            token => action(endpoint, community, version, token), ct);
    }
}
