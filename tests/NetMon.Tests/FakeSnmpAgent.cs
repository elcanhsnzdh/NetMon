using System.Net;
using System.Net.Sockets;
using Lextm.SharpSnmpLib;
using Lextm.SharpSnmpLib.Messaging;
using Lextm.SharpSnmpLib.Security;

namespace NetMon.Tests;

/// <summary>Gerçek UDP üzerinden GET/GETNEXT/GETBULK/SET yanıtlayan küçük SNMP v1/v2c ajanı (test amaçlı).</summary>
internal sealed class FakeSnmpAgent : IDisposable
{
    private readonly UdpClient _udp = new(new IPEndPoint(IPAddress.Loopback, 0));
    private readonly CancellationTokenSource _cts = new();
    private readonly SortedDictionary<ObjectIdentifier, ISnmpData> _data = new();
    private readonly Task _loop;

    public string Community { get; }
    public int Port => ((IPEndPoint)_udp.Client.LocalEndPoint!).Port;

    public FakeSnmpAgent(string community = "public")
    {
        Community = community;
        _loop = Task.Run(RunAsync);
    }

    public void Add(string oid, ISnmpData value) => _data[new ObjectIdentifier(oid)] = value;
    public ISnmpData? Get(string oid) => _data.GetValueOrDefault(new ObjectIdentifier(oid));

    private async Task RunAsync()
    {
        while (!_cts.IsCancellationRequested)
        {
            UdpReceiveResult received;
            try { received = await _udp.ReceiveAsync(_cts.Token); }
            catch { break; }

            try
            {
                var message = MessageFactory.ParseMessages(received.Buffer, new UserRegistry()).First();
                if (message.Parameters.UserName.ToString() != Community) continue; // yanlış community: yanıt yok

                var pdu = message.Pdu();
                var response = new List<Variable>();
                switch (pdu.TypeCode)
                {
                    case SnmpType.GetRequestPdu:
                        foreach (var v in pdu.Variables)
                            response.Add(new Variable(v.Id, _data.GetValueOrDefault(v.Id) ?? new NoSuchInstance()));
                        break;
                    case SnmpType.GetNextRequestPdu:
                        foreach (var v in pdu.Variables) response.Add(Next(v.Id));
                        break;
                    case SnmpType.GetBulkRequestPdu:
                        var bulk = (GetBulkRequestPdu)pdu;
                        foreach (var v in pdu.Variables)
                        {
                            var id = v.Id;
                            for (var i = 0; i < bulk.ErrorIndex.ToInt32(); i++)
                            {
                                var n = Next(id);
                                response.Add(n);
                                if (n.Data is EndOfMibView) break;
                                id = n.Id;
                            }
                        }
                        break;
                    case SnmpType.SetRequestPdu:
                        foreach (var v in pdu.Variables) { _data[v.Id] = v.Data; response.Add(v); }
                        break;
                }

                var reply = new ResponseMessage(pdu.RequestId.ToInt32(), message.Version,
                    new OctetString(Community), ErrorCode.NoError, 0, response);
                await _udp.SendAsync(reply.ToBytes(), received.RemoteEndPoint);
            }
            catch { /* bozuk paketleri yoksay */ }
        }
    }

    private Variable Next(ObjectIdentifier id)
    {
        foreach (var kv in _data)
            if (kv.Key.CompareTo(id) > 0) return new Variable(kv.Key, kv.Value);
        return new Variable(id, new EndOfMibView());
    }

    public void Dispose()
    {
        _cts.Cancel();
        _udp.Dispose();
        try { _loop.Wait(500); } catch { /* yoksay */ }
    }
}
