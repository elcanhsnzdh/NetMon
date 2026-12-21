namespace NetMon.Core.Interfaces;

/// <summary>Alarm kurallarını değerlendirip Alert kayıtları üretir.</summary>
public interface IAlarmEvaluator
{
    /// <summary>Metrik eşik kurallarını son metriklere karşı değerlendirir; üretilen alarm sayısını döner.</summary>
    Task<int> EvaluateMetricRulesAsync(CancellationToken ct);

    /// <summary>afterId'den büyük syslog kayıtlarını anahtar kelime kurallarına karşı değerlendirir.</summary>
    Task<(int Created, long LastId)> EvaluateSyslogRulesAsync(long afterId, CancellationToken ct);
}
