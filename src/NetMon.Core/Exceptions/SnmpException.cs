namespace NetMon.Core.Exceptions;

/// <summary>SNMP erişim hatası (zaman aşımı, ulaşılamayan cihaz, desteklenmeyen sürüm vb.).</summary>
public class SnmpException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>İstenen işlem geçerli değil (ör. geçersiz OID/tip).</summary>
public class InvalidRequestException(string message) : Exception(message);

/// <summary>Kaynak çakışması (ör. aynı IP ile ikinci cihaz).</summary>
public class ConflictException(string message) : Exception(message);
