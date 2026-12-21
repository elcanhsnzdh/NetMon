# NetMon — SNMP ve Syslog Temelli Ağ Yönetim ve İzleme

Ağ cihazlarını SNMP (GET/WALK/SET) ve Syslog (UDP) ile izleyen/yöneten web uygulaması.
`NetMon.Api` (REST + JWT) ve `NetMon.Web` (MVC istemci, Chart.js) olmak üzere iki uygulamadan oluşur; veriler PostgreSQL'dedir.

## Hızlı başlangıç

```bash
docker compose up -d                                   # PostgreSQL
dotnet ef database update -p src/NetMon.Infrastructure -s src/NetMon.Api   # şemayı uygula

# Gizli değerler (bir kez):
cd src/NetMon.Api
dotnet user-secrets set "Jwt:Key" "<en az 32 karakterlik rastgele değer>"
dotnet user-secrets set "Seed:AdminPassword" "<ilk yönetici parolası>"   # kullanıcı yoksa 'admin' hesabı oluşturulur
dotnet user-secrets set "Encryption:Key" "$(openssl rand -base64 32)"   # cihaz sırlarını şifreler (Base64, 32 bayt)

dotnet run --project src/NetMon.Api    # https://localhost:7141 (Swagger: /swagger)
dotnet run --project src/NetMon.Web    # Web; API adresi: appsettings.json -> Api:BaseUrl
```

Ortam değişkeni ile de verilebilir: `Jwt__Key`, `Seed__AdminPassword`, `Encryption__Key`, `ConnectionStrings__Default`.

> **Önemli:** `Encryption:Key` kaybolursa veritabanındaki community/v3 parolaları çözülemez; anahtarı güvenli bir yerde yedekleyin. Anahtar yoksa API başlamaz.

## Modüller
| Modül | Açıklama |
|---|---|
| Cihaz yönetimi | Ekle/düzenle/sil (Admin). Community/v3 parolaları API'den asla dönmez. |
| SNMP izleme | `SnmpPollingService`: cihaz başına/genel aralıkla sysUpTime + arayüz sayaçları + alarm kuralı OID'leri; Up/Down durumu. |
| SNMP yönetimi | GET / WALK (Admin+Viewer), SET (yalnızca Admin, denetim kaydı). |
| Arayüz keşfi | ifTable yürüyüşü ile arayüzler kaydedilir. |
| Syslog | `SyslogReceiverService` (UDP, `Syslog:Port`, varsayılan 514); RFC 3164/5424; cihaz IP'sine göre eşleştirme. |
| Alarmlar | Metrik eşiği ve syslog anahtar kelime kuralları; tekrar önleme (`Alarm:DedupMinutes`); onaylama (Admin). |
| Veri temizliği | `DataRetentionService`: `Retention:Days` (ve tür bazlı geçersiz kılmalar). |
| Panel | Cihaz durumu, syslog dağılımı, son alarmlar (Chart.js). |
| Kullanıcılar / Denetim | Admin: kullanıcı yönetimi ve işlem denetim kayıtları. |

## Roller
`Admin`: tüm işlemler. `Viewer`: yalnızca okuma uçları.

## SNMP sürümleri
SNMP erişimi `ISnmpClient` arkasındadır; `SnmpClientFactory` cihazın sürümüne göre uygulamayı seçer.

- **v1/v2c:** `SharpSnmpClient`.
- **v3 (USM):** `SharpSnmpV3Client` — noAuthNoPriv, authNoPriv, authPriv. Kimlik doğrulama: MD5, SHA-1, SHA-256/384/512. Gizlilik: DES, AES-128/192/256. Parolalar en az 8 karakter olmalıdır (RFC 3414). MD5/SHA-1/DES güvensiz sayılır ancak eski cihazlar yalnızca bunları sunduğu için seçilebilir bırakılmıştır.
- Cihaz portu cihaz bazında değil, genel `Snmp:Port` ayarındadır.

## Gizli alanların şifrelenmesi
Community (okuma/yazma) ve SNMPv3 auth/priv parolaları veritabanında **AES-256-GCM** ile şifreli saklanır (`enc:v1:{anahtarId}:...`). Şifreleme EF Core değer dönüştürücüsü ile şeffaf yapılır; API'ler bu değerleri zaten dışarı vermez.

- Açılışta, şifrelenmemiş veya eski anahtarla şifrelenmiş kayıtlar otomatik olarak güncel anahtarla yeniden yazılır.
- **Anahtar değişimi:** yeni anahtarı `Encryption:Key` yapın, eskisini `Encryption:PreviousKeys` listesine ekleyin ve API'yi yeniden başlatın. Tüm kayıtlar yeniden şifrelendikten sonra eski anahtar listeden çıkarılabilir.
- Şifre çözme hataları (yanlış anahtar, bozulmuş veri) değeri loglamaz.

## Test
`dotnet test` — birim testleri, gerçek UDP üzerinden sahte SNMP ajanı ile istemci testleri, şifreleme testleri ve API yetkilendirme entegrasyon testleri.

**Gerçek ajan testleri** (varsayılan olarak atlanır): gerçek bir net-snmp (`snmpd` 5.9) ajanına karşı v1/v2c/v3 GET/WALK/SET sınaması.
```bash
docker compose -f docker-compose.snmp-test.yml up -d --build      # ajan UDP 1161
NETMON_SNMP_TEST_HOST=127.0.0.1 dotnet test --filter RealAgentTests
```
Ajan kimlik bilgileri `docker/snmpd/snmpd.conf` içindedir ve yalnızca test içindir. Uygulamayı bu ajana karşı denemek için API'yi `Snmp__Port=1161` ile başlatın.

## Notlar
- Syslog alarmı yalnızca kayıtlı cihazlardan gelen mesajlar için üretilir (Alert kaydı cihaza bağlıdır).
- Dev ortamında Web, API'ye `https://localhost:7141` üzerinden bağlanır (`dotnet dev-certs https --trust`).
