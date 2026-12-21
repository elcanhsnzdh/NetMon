# NetMon — Kullanım Kılavuzu

**SNMP ve Syslog Temelli Ağ Yönetim ve İzleme Sistemi**

Bu kılavuz; projenin ne olduğunu, nasıl kurulup çalıştırıldığını, her ekranın ne işe yaradığını, arka planda neyin nasıl çalıştığını ve sunumda nasıl gösterilip anlatılacağını anlatır. Baştan sona okunduğunda projeyi tanımayan biri de sistemi çalıştırıp açıklayabilmelidir.

## İçindekiler
1. [Proje nedir?](#1-proje-nedir)
2. [Mimari ve çalışma mantığı](#2-mimari-ve-çalışma-mantığı)
3. [Gereksinimler](#3-gereksinimler)
4. [Kurulum](#4-kurulum)
5. [Çalıştırma](#5-çalıştırma)
6. [Yapılandırma (appsettings.json)](#6-yapılandırma-appsettingsjson)
7. [Roller ve yetkiler](#7-roller-ve-yetkiler)
8. [Web arayüzü kılavuzu (ekran ekran)](#8-web-arayüzü-kılavuzu-ekran-ekran)
9. [SNMP ayrıntıları](#9-snmp-ayrıntıları)
10. [Syslog ayrıntıları](#10-syslog-ayrıntıları)
11. [Alarm sistemi](#11-alarm-sistemi)
12. [Eski veri temizliği](#12-eski-veri-temizliği)
13. [REST API başvurusu](#13-rest-api-başvurusu)
14. [Güvenlik](#14-güvenlik)
15. [Test](#15-test)
16. [Sunum senaryosu (adım adım demo)](#16-sunum-senaryosu-adım-adım-demo)
17. [Sunumda sorulabilecek sorular ve cevaplar](#17-sunumda-sorulabilecek-sorular-ve-cevaplar)
18. [Sorun giderme](#18-sorun-giderme)
19. [Bilinen sınırlar](#19-bilinen-sınırlar)
20. [Sözlük](#20-sözlük)

---

## 1. Proje nedir?

NetMon, ağdaki cihazları (switch, router, sunucu vb.) **iki yöntemle** izleyen ve yöneten bir web uygulamasıdır:

- **SNMP** (Simple Network Management Protocol): NetMon cihaza *sorar* (GET/WALK) ve gerekirse cihazın ayarını *değiştirir* (SET). Cihazın ayakta olup olmadığı, arayüzlerin durumu ve trafik sayaçları böyle öğrenilir.
- **Syslog**: Cihaz olay olduğunda NetMon'a kendiliğinden *mesaj gönderir* (UDP). NetMon bu mesajları dinler, kaydeder ve filtrelenebilir hale getirir.

Bu iki veri kaynağının üstüne şunlar eklenmiştir: alarm kuralları, panel (dashboard) grafikleri, rol bazlı kullanıcı yönetimi, denetim kaydı ve eski verilerin otomatik temizliği.

### Özellikler (modüller)

| Modül | Ne yapar? |
|---|---|
| Cihaz yönetimi | Cihaz ekler, düzenler, siler. Cihazın IP'si, SNMP sürümü, community/v3 bilgileri tutulur. |
| SNMP izleme | Arka planda cihazları düzenli yoklar: Up/Down durumu, sysUpTime, arayüz trafik ve hata sayaçları. |
| SNMP yönetimi | Elle GET / WALK (herkes), SET (yalnızca Admin). |
| Arayüz keşfi | Cihazın arayüzlerini (ifTable) otomatik bulup kaydeder. |
| Syslog alıcısı | UDP üzerinden syslog mesajlarını dinler (RFC 3164 ve RFC 5424), cihazla eşler. |
| Alarm kuralları | Metrik eşiği veya syslog anahtar kelimesine göre alarm üretir; tekrarı önler; onaylanabilir. |
| Veri temizliği | Eski metrik, syslog, alarm ve denetim kayıtlarını otomatik siler. |
| Panel | Cihaz durumu, son 24 saat syslog dağılımı, son alarmlar (Chart.js grafikleri). |
| Kullanıcı yönetimi / Denetim | Admin kullanıcı ekler, rol verir; kimin ne yaptığı denetim kaydında tutulur. |
| SNMPv3 | Kimlik doğrulama (MD5, SHA-1/256/384/512) ve gizlilik (DES, AES-128/192/256) desteklenir. |
| Gizli veri şifreleme | Community ve v3 parolaları veritabanında AES-256-GCM ile şifreli saklanır. |

### Kullanılan teknolojiler

| Alan | Teknoloji |
|---|---|
| Sunucu | ASP.NET Core Web API (.NET 10), JWT kimlik doğrulama, Swagger |
| İstemci | ASP.NET Core MVC, Bootstrap, Chart.js |
| Veritabanı | PostgreSQL 16 (docker-compose), Entity Framework Core (Npgsql) |
| SNMP | Lextm.SharpSnmpLib |
| Arka plan işleri | .NET `BackgroundService` |
| Test | xUnit |

---

## 2. Mimari ve çalışma mantığı

### 2.1 Genel şema

```
 ┌────────────────┐        HTTPS + JWT        ┌─────────────────────────────┐
 │   NetMon.Web   │ ────────────────────────► │         NetMon.Api          │
 │ (MVC istemci,  │   (HttpClient ile REST)   │ Controller'lar (ince katman)│
 │  Chart.js)     │ ◄──────────────────────── │ JWT, roller, Swagger        │
 └────────────────┘                           └──────────────┬──────────────┘
        ▲ tarayıcı                                           │ servis çağrıları
        │                                     ┌──────────────▼──────────────┐
   Kullanıcı                                  │     NetMon.Infrastructure   │
                                              │ Servisler, EF Core, SNMP,   │
                                              │ Syslog, BackgroundService'ler│
                                              └───┬──────────┬──────────┬───┘
                                                  │          │          │
                                         ┌────────▼───┐ ┌────▼─────┐ ┌──▼───────────┐
                                         │ PostgreSQL │ │ SNMP     │ │ Syslog UDP   │
                                         │            │ │ cihazlar │ │ 514 (dinler) │
                                         └────────────┘ └──────────┘ └──────────────┘
                                              NetMon.Core: entity, arayüz, DTO, Options
```

### 2.2 Katmanlar (çözüm yapısı)

| Proje | Sorumluluk |
|---|---|
| `src/NetMon.Core` | Entity'ler, enum'lar, DTO'lar, servis arayüzleri (`ISnmpClient`, `IDeviceService`…), Options sınıfları. Hiçbir dış bağımlılığı yoktur. |
| `src/NetMon.Infrastructure` | EF Core `DbContext` ve migration'lar, servis uygulamaları, SNMP istemcileri, syslog ayrıştırıcı, arka plan servisleri, şifreleme. |
| `src/NetMon.Api` | REST uçları (`api/v1/...`), JWT, rol yetkilendirme, hata yönetimi (ProblemDetails), Swagger. |
| `src/NetMon.Web` | MVC istemci. API'yi `HttpClient` ile çağırır. Giriş yapınca JWT şifreli bir çerezde saklanır. |
| `tests/NetMon.Tests` | Birim, entegrasyon ve gerçek SNMP ajanı testleri. |

**Tasarım kuralı:** Controller'da iş mantığı yoktur; controller → servis → veritabanı şeklinde akar. Entity'ler dışarı verilmez, DTO kullanılır.

### 2.3 Arka plan servisleri (sistemin "kalbi")

| Servis | Ne yapar? | İlgili ayar |
|---|---|---|
| `SnmpPollingService` | Her cihazı belirli aralıkla yoklar (`DevicePoller`): sysUpTime ile Up/Down kararı, arayüz durumu ve trafik sayaçları, alarm kurallarındaki OID'ler. Cihazlar paralel yoklanır. | `Polling:*` |
| `SyslogReceiverService` | UDP portunu dinler, gelen mesajı ayrıştırıp veritabanına yazar, kaynak IP'ye göre kayıtlı cihazla eşler. | `Syslog:*` |
| `AlarmEvaluationService` | Düzenli aralıkla alarm kurallarını değerlendirir, gerekirse `Alert` üretir. | `Alarm:*` |
| `DataRetentionService` | Eski kayıtları siler. | `Retention:*` |

### 2.4 Veri akışları

**SNMP izleme akışı:**
1. `SnmpPollingService` zamanı gelen cihazı seçer.
2. `DevicePoller` cihazın sürümüne göre doğru SNMP istemcisini alır (`SnmpClientFactory`: v1/v2c → `SharpSnmpClient`, v3 → `SharpSnmpV3Client`).
3. `sysUpTime` okunur. Cevap gelirse cihaz **Up**, `LastSeen` güncellenir. Zaman aşımı olursa cihaz **Down** olur.
4. Keşfedilmiş arayüz varsa operasyonel durum ve sayaçlar (`ifInOctets`, `ifOutOctets`, `ifInErrors`, `ifOutErrors`) okunup `SnmpMetric` olarak kaydedilir.
5. Alarm kurallarında geçen OID'ler de okunup metrik olarak kaydedilir.

**Syslog akışı:**
1. Cihaz UDP ile mesaj gönderir.
2. `SyslogParser` mesajı (RFC 3164 / 5424) çözer: facility, severity, host, metin.
3. Mesajın geldiği IP kayıtlı bir cihazın IP'siyle eşleşirse mesaj o cihaza bağlanır.
4. Mesaj `SyslogMessage` olarak kaydedilir.

**Alarm akışı:**
1. `AlarmEvaluationService` metrik kurallarında her (cihaz, arayüz) için en son örneği (son 1 saat içindeki) eşikle karşılaştırır.
2. Syslog kurallarında yeni gelen mesajlarda anahtar kelime arar.
3. Koşul sağlanırsa ve aynı kural+cihaz için süre içinde onaylanmamış alarm yoksa yeni `Alert` oluşturulur (tekrar önleme).

### 2.5 Veri modeli (tablolar)

| Tablo / Entity | Önemli alanlar |
|---|---|
| `Device` | Name, IpAddress, SnmpVersion, SnmpCommunity, SnmpWriteCommunity, v3 alanları (kullanıcı, auth/priv protokolü ve parolası), PollIntervalSec, IsUp, LastSeen |
| `DeviceInterface` | DeviceId, IfIndex, IfDescr, IfSpeed, IfOperStatus, IfAdminStatus |
| `SnmpMetric` | DeviceId, InterfaceId (boş olabilir), Oid, Name, Value, NumericValue, Timestamp |
| `SyslogMessage` | Host, DeviceId (boş olabilir), Facility, Severity, Timestamp, Message, RawMessage |
| `AlertRule` | Name, Type, DeviceId (boşsa tüm cihazlar), MetricName, Oid, Operator, Threshold, Keyword, MinSeverity, IsEnabled |
| `Alert` | AlertRuleId, DeviceId, Message, Severity, CreatedAt, IsAcknowledged, AcknowledgedAt, onaylayan kullanıcı |
| `User` | Username (benzersiz), PasswordHash, Role (Admin/Viewer), IsActive, CreatedAt |
| `AuditLog` | UserId, Action, Target, Timestamp |

Şema yalnızca EF Core migration'larıyla değişir (`InitialCreate`, `WidenSecretColumns`).

---

## 3. Gereksinimler

| Gereksinim | Not |
|---|---|
| .NET 10 SDK | `dotnet --version` ile kontrol edin. |
| Docker Desktop | PostgreSQL ve test SNMP ajanı için. Çalışır durumda olmalı. |
| `dotnet-ef` aracı | Migration uygulamak için: `dotnet tool install --global dotnet-ef` |
| Tarayıcı | Web arayüzü için. |
| (İsteğe bağlı) openssl | Şifreleme anahtarı üretmek için. Yoksa PowerShell ile de üretilebilir (aşağıda). |

---

## 4. Kurulum

Tüm komutlar proje kök klasöründe (`NetMon`) çalıştırılır. PowerShell kullanılmıştır.

### 4.1 Veritabanını başlat

İsteğe bağlı: `.env.example` dosyasını `.env` olarak kopyalayıp veritabanı adı/kullanıcı/parolasını değiştirin. Yapmazsanız varsayılanlar (`netmon` / `netmon` / `change-me`) kullanılır.

```powershell
docker compose up -d
```

### 4.2 Şemayı uygula (migration)

```powershell
dotnet tool install --global dotnet-ef
dotnet ef database update -p src/NetMon.Infrastructure -s src/NetMon.Api
```

> API açılışta migration **uygulamaz**; bu adımı elle yapmanız gerekir. Yapmazsanız tablolar olmaz.

### 4.3 Gizli değerleri ayarla (bir kez)

Gizli değerler `appsettings.json`'a yazılmaz; *user-secrets* ile tutulur (git'e girmez).

```powershell
cd src/NetMon.Api
dotnet user-secrets set "Jwt:Key" "<en az 32 karakterlik rastgele değer>"
dotnet user-secrets set "Seed:AdminPassword" "<ilk yönetici parolası>"
dotnet user-secrets set "Encryption:Key" "<Base64 olarak 32 bayt>"
cd ../..
```

32 baytlık Base64 şifreleme anahtarı üretmek için (openssl yoksa):

```powershell
[Convert]::ToBase64String((1..32 | ForEach-Object { Get-Random -Maximum 256 }) -as [byte[]])
```

| Değer | Ne işe yarar? |
|---|---|
| `Jwt:Key` | JWT imzalama anahtarı. Kısa ya da yer tutucu olursa güvenlik zayıflar. |
| `Seed:AdminPassword` | Veritabanında hiç kullanıcı yoksa `admin` kullanıcısı bu parolayla oluşturulur. Kullanıcı varsa dikkate alınmaz. |
| `Encryption:Key` | Community ve v3 parolalarını şifreleyen anahtar. **Yoksa API başlamaz.** |

> **Çok önemli:** `Encryption:Key` kaybolursa veritabanındaki community/v3 parolaları bir daha çözülemez. Anahtarı güvenli bir yere yedekleyin.

Ortam değişkeniyle de verilebilir: `Jwt__Key`, `Seed__AdminPassword`, `Encryption__Key`, `ConnectionStrings__Default` (iç içe ayarlar için çift alt çizgi kullanılır).

### 4.4 Geliştirme sertifikası (bir kez)

Web, API'ye `https://localhost:7141` üzerinden bağlanır. Sertifika güvenilir değilse bağlantı kurulamaz:

```powershell
dotnet dev-certs https --trust
```

---

## 5. Çalıştırma

İki ayrı terminal kullanın.

**Terminal 1 — API:**
```powershell
dotnet run --project src/NetMon.Api --launch-profile https
```

**Terminal 2 — Web arayüzü:**
```powershell
dotnet run --project src/NetMon.Web --launch-profile https
```

| Bileşen | Adres |
|---|---|
| API | `https://localhost:7141` |
| Swagger (yalnızca Development ortamı) | `https://localhost:7141/swagger` |
| Web arayüzü | `https://localhost:7261` |

Giriş: kullanıcı adı `admin`, parola `Seed:AdminPassword` olarak verdiğiniz değer. İlk girişten sonra **Kullanıcılar** sayfasından parolayı değiştirmeniz önerilir.

### 5.1 Test SNMP ajanı ile çalıştırma

Gerçek bir cihaz yoksa proje, Docker içinde gerçek bir `net-snmp` (snmpd) ajanı ile birlikte gelir:

```powershell
docker compose -f docker-compose.snmp-test.yml up -d --build
```

Ajan **UDP 1161** portunda dinler. **Önemli:** Cihaz portu cihaz bazında girilmez; genel `Snmp:Port` ayarı kullanılır (varsayılan 161). Bu yüzden API'yi test ajanına bağlamak için şöyle başlatın:

```powershell
$env:Snmp__Port = "1161"
dotnet run --project src/NetMon.Api --launch-profile https
```

Test ajanının kimlik bilgileri (yalnızca test içindir, `docker/snmpd/snmpd.conf`):

| Amaç | Değer |
|---|---|
| v1/v2c okuma community | `nmtest-ro` |
| v1/v2c yazma community | `nmtest-rw` |
| v3 kullanıcı `nm_noauth` | Kimlik doğrulamasız, şifresiz, salt okunur |
| v3 kullanıcı `nm_auth` | SHA, auth parolası `authpass123`, salt okunur |
| v3 kullanıcı `nm_priv` | SHA + AES-128, auth `authpass123`, priv `privpass123`, **okuma+yazma** |
| v3 diğerleri | `nm_sha256`, `nm_sha384`, `nm_sha512`, `nm_md5des` (aynı parolalarla) |
| Cihaz adresi | `127.0.0.1` |
| `sysLocation` değeri | "NetMon test laboratuvari" |

Ajanı kapatmak: `docker compose -f docker-compose.snmp-test.yml down`

---

## 6. Yapılandırma (appsettings.json)

Tüm ayarlar `src/NetMon.Api/appsettings.json` dosyasındadır; koda gömülü sabit yoktur. Değerler ortam değişkeni ile (`Bolum__Ayar`) geçersiz kılınabilir.

| Bölüm | Ayar | Varsayılan | Anlamı |
|---|---|---|---|
| `ConnectionStrings` | `Default` | localhost:5432, netmon | PostgreSQL bağlantı dizesi |
| `Jwt` | `Issuer`, `Audience` | NetMon, NetMon.Clients | Token kimliği |
| `Jwt` | `Key` | yer tutucu | **user-secrets ile verin** |
| `Jwt` | `ExpireMinutes` | 60 | Token ömrü (dk) |
| `Snmp` | `TimeoutMs` | 3000 | Bir SNMP isteğinin zaman aşımı |
| `Snmp` | `Retries` | 2 | Başarısızlıkta yeniden deneme sayısı |
| `Snmp` | `DefaultCommunity` | public | Cihazda community boşsa kullanılır |
| `Snmp` | `Port` | 161 | Tüm cihazlar için SNMP portu |
| `Snmp` | `MaxWalkResults` | 2000 | Bir WALK'ın döneceği en çok kayıt |
| `Snmp` | `BulkMaxRepetitions` | 10 | GETBULK tekrar sayısı |
| `Syslog` | `Enabled` | true | Syslog dinleyicisini aç/kapat |
| `Syslog` | `Port` | 514 | Dinlenecek UDP portu |
| `Syslog` | `ListenAddress` | 0.0.0.0 | Dinlenecek adres |
| `Polling` | `Enabled` | true | Otomatik yoklamayı aç/kapat |
| `Polling` | `IntervalSeconds` | 60 | Genel yoklama aralığı |
| `Polling` | `MaxParallelism` | 8 | Aynı anda yoklanan cihaz sayısı |
| `Alarm` | `Enabled` | true | Alarm değerlendirmesini aç/kapat |
| `Alarm` | `EvaluationIntervalSeconds` | 30 | Kuralların kaç sn'de bir değerlendirileceği |
| `Alarm` | `DedupMinutes` | 15 | Tekrar önleme süresi |
| `Retention` | `Days` | 30 | Genel saklama süresi (gün) |
| `Retention` | `MetricDays`, `SyslogDays`, `AlertDays`, `AuditDays` | boş | Tür bazlı geçersiz kılma |
| `Retention` | `RunIntervalHours` | 6 | Temizlik görevinin çalışma sıklığı |
| `Encryption` | `Key` | boş | **user-secrets ile verin** (Base64, 32 bayt) |
| `Encryption` | `PreviousKeys` | [] | Anahtar değişiminde eski anahtarlar |
| `Seed` | `AdminUsername` | admin | İlk yönetici kullanıcı adı |
| `Seed` | `AdminPassword` | boş | **user-secrets ile verin** |

Web istemcisinin ayarı `src/NetMon.Web/appsettings.json` içinde: `Api:BaseUrl` (varsayılan `https://localhost:7141`).

> **Syslog portu 514 açılmazsa** (yetki/çakışma) `Syslog:Port` değerini 5514 gibi yüksek bir porta alıp cihazlardan/test komutundan o porta gönderin.

---

## 7. Roller ve yetkiler

Sistemde iki rol vardır:

| Rol | Arayüzdeki adı | Yapabilecekleri |
|---|---|---|
| `Admin` | Yönetici | Her şey: cihaz/alarm kuralı ekle-düzenle-sil, SNMP SET, arayüz keşfi, "şimdi yokla", alarm onaylama, kullanıcı yönetimi, denetim kayıtlarını görme |
| `Viewer` | İzleyici | Yalnızca okuma: panel, cihaz listesi/ayrıntı, SNMP GET/WALK, syslog, alarmlar, alarm kuralları listesi |

Yetki kuralı **hem arayüzde hem API'de** uygulanır: İzleyici yazma düğmelerini görmez; yetkisiz bir API çağrısı **403 Forbidden** döner, token yoksa **401 Unauthorized**.

| İşlem | Admin | Viewer |
|---|:--:|:--:|
| Panel, cihaz listesi/ayrıntı, syslog, alarm listesi, kural listesi | ✔ | ✔ |
| SNMP GET / WALK | ✔ | ✔ |
| Cihaz ekle/düzenle/sil | ✔ | ✘ |
| SNMP **SET** | ✔ | ✘ |
| Arayüz keşfi, "Şimdi yokla" | ✔ | ✘ |
| Alarm kuralı ekle/düzenle/sil | ✔ | ✘ |
| Alarm onaylama | ✔ | ✘ |
| Kullanıcılar sayfası | ✔ | ✘ |
| Denetim kayıtları | ✔ | ✘ |

Kural: **Sistemdeki son aktif yönetici pasifleştirilemez veya rolü düşürülemez** (kendini kilitleme koruması).

---

## 8. Web arayüzü kılavuzu (ekran ekran)

Üst menü: **Panel · Cihazlar · SNMP Araçları · Syslog · Alarmlar · Alarm Kuralları** — Admin için ayrıca **Kullanıcılar · Denetim**. Sağ üstte çıkış düğmesi vardır.

### 8.1 Giriş
Kullanıcı adı ve parola girilir. Yanlış bilgi hata mesajı verir. Oturum, JWT'yi şifreli bir çerezde taşır. Giriş yapmadan hiçbir sayfa açılmaz (login'e yönlendirir).

### 8.2 Panel
Açılış sayfasıdır; **30 saniyede bir otomatik yenilenir.**

- **Dört kutu:** Toplam cihaz, Çevrimiçi (Up), Çevrimdışı (Down), Aktif (onaysız) alarm sayısı.
- **Cihaz durumu grafiği:** Up/Down dağılımı (Chart.js).
- **Son 24 saatte syslog grafiği:** Önem derecesine (Acil…Hata ayıklama) göre mesaj sayıları.
- **Çevrimdışı cihazlar listesi:** Son görülme zamanıyla birlikte; adına tıklayınca cihaz ayrıntısına gider.
- **Son alarmlar** ve **Son syslog mesajları** listeleri; "Tümü" bağlantıları ilgili sayfaya götürür.

### 8.3 Cihazlar
**Liste:** Durum (Up/Down rozeti), ad, IP, SNMP sürümü, son görülme. İşlemler: *Ayrıntı* (herkes); *Düzenle*, *Sil* ve *Cihaz ekle* (yalnızca Admin). Silme onay sorar ve cihazın metriklerini de siler.

**Cihaz ekle / düzenle formu:**

| Alan | Açıklama |
|---|---|
| Cihaz adı | Zorunlu, en çok 100 karakter |
| IP adresi / ana makine adı | Zorunlu. Syslog eşleştirmesi bu IP'ye göre yapılır |
| SNMP sürümü | V1, V2c veya V3. Seçime göre ilgili alanlar görünür |
| Community (okuma) | v1/v2c için; GET/WALK ve izleme bunu kullanır |
| Community (yazma / SET) | v1/v2c için; SET bunu kullanır |
| v3 kullanıcı adı | v3 için |
| Kimlik doğrulama protokolü / parolası | MD5, SHA1, SHA256, SHA384, SHA512 (parola en az 8 karakter) |
| Gizlilik protokolü / parolası | DES, AES128, AES192, AES256 (parola en az 8 karakter) |
| Polling aralığı (sn) | 5–86400. Boşsa genel `Polling:IntervalSeconds` kullanılır |

Düzenlerken gizli alanlar boş bırakılırsa **mevcut değer korunur.** Gizli değerler arayüzde ve API'de asla gösterilmez.

**Cihaz ayrıntısı:**
- Başlıkta cihaz adı ve Up/Down rozeti.
- Düğmeler: *SNMP araçları* (herkes), *Şimdi yokla*, *Arayüzleri keşfet*, *Düzenle* (Admin).
- IP, SNMP sürümü, son görülme ve polling aralığı bilgileri.
- **Arayüz trafiği grafiği** (bit/sn): Arayüz ve zaman aralığı (1 saat, 6 saat, 24 saat, 7 gün) açılır listelerinden seçilir. Sayaç farkından bit/sn hesaplanır.
- **Arayüzler tablosu:** Index, ad, hız, yönetimsel durum, operasyonel durum.
- Arayüz yoksa "Henüz arayüz keşfedilmemiş" yazar; önce **Arayüzleri keşfet** çalıştırılmalıdır, çünkü trafik metrikleri yalnızca keşfedilmiş arayüzler için toplanır.

**Şimdi yokla:** Otomatik döngüyü beklemeden cihazı hemen yoklar (Up/Down durumunu ve metrikleri günceller).

### 8.4 SNMP Araçları
Cihaz üzerinde elle SNMP işlemi yapılan sayfadır.

1. **Cihaz** seçin.
2. **OID** girin (ör. `1.3.6.1.2.1.1.6.0`).
3. **İşlem** seçin:
   - **GET:** Tek bir OID'in değerini okur.
   - **WALK:** OID'in altındaki tüm alt ağacı gezer (ör. `1.3.6.1.2.1.1`).
   - **SET** (yalnızca Admin): Değer yazar. SET seçilince **Değer tipi** ve **Değer** alanları belirir, düğme kırmızıya döner ve işlemden önce onay penceresi çıkar ("Bu SNMP SET işlemi cihaz yapılandırmasını değiştirir…").
4. **Çalıştır**'a basın. Sonuç tabloda **OID / Tip / Değer** olarak listelenir.

SET'te desteklenen tipler: `Integer`, `OctetString`, `IpAddress`, `ObjectIdentifier`, `Counter32`, `Gauge32`, `TimeTicks`. Her SET işlemi **denetim kaydına** yazılır.

Hata durumları: cihaza ulaşılamazsa API **502** döner ve ekranda hata mesajı görünür (zaman aşımı, yanlış community/parola vb.).

### 8.5 Syslog
Gelen syslog mesajlarının listesi.

Filtreler: **Cihaz**, **Seviye** ("N ve üzeri" = N ve daha kritik), **Arama** (mesaj veya ana makine adında). Sayfalama vardır (sayfa başına 50). Tablo: Zaman, Seviye (renkli rozet), Kaynak (kayıtlı cihaz adı, yoksa ham host), Facility, Mesaj.

Seviyeler: 0 Acil, 1 Alarm, 2 Kritik, 3 Hata, 4 Uyarı, 5 Bildirim, 6 Bilgi, 7 Hata ayıklama.

### 8.6 Alarmlar
Üretilmiş alarmların listesi. Üstteki filtre: **Tümü / Onaylanmamış / Onaylanmış**. Tablo: Zaman, Seviye, Cihaz, Kural, Mesaj, Durum. Admin, açık alarmda **Onayla** düğmesini görür; onaylayan kullanıcı ve zaman kaydedilir.

### 8.7 Alarm Kuralları
Kural listesi: Ad, Tür, Kapsam (cihaz veya "Tüm cihazlar"), Koşul, Durum (Etkin/Pasif). Admin: *Kural ekle*, *Düzenle*, *Sil* (kural silinirse ona ait alarmlar da silinir).

Kural formu için bkz. [11. Alarm sistemi](#11-alarm-sistemi).

### 8.8 Kullanıcılar (yalnızca Admin)
- Tabloda her kullanıcının rolünü (Yönetici/İzleyici), durumunu (Aktif/Pasif) değiştirebilir ve isteğe bağlı yeni parola verebilirsiniz → **Kaydet**.
- Altta **Yeni kullanıcı** formu: kullanıcı adı (en az 3), parola (en az 8), rol.
- Pasif kullanıcı giriş yapamaz. Son aktif yönetici pasifleştirilemez.

### 8.9 Denetim (yalnızca Admin)
Kimin, ne zaman, neyi yaptığı. Kaydedilen işlemler:

| İşlem | Anlamı |
|---|---|
| `DeviceCreate` / `DeviceUpdate` / `DeviceDelete` | Cihaz işlemleri |
| `SnmpSet` | SNMP SET (cihaz, OID, tip) |
| `InterfaceDiscovery` | Arayüz keşfi |
| `AlertRuleCreate` / `AlertRuleUpdate` / `AlertRuleDelete` | Alarm kuralı işlemleri |
| `AlertAcknowledge` | Alarm onayı |
| `UserCreate` / `UserUpdate` | Kullanıcı işlemleri |

---

## 9. SNMP ayrıntıları

### 9.1 İşlemler
| İşlem | Anlamı |
|---|---|
| GET | Bilinen bir OID'in değerini oku |
| WALK | Bir OID ağacının altındaki her şeyi sırayla oku (GETBULK ile) |
| SET | Bir OID'e değer yaz (cihaz ayarını değiştirir) |

Her çağrı **zaman aşımı + yeniden deneme** ile yapılır (`Snmp:TimeoutMs`, `Snmp:Retries`). Cevap gelmezse cihaz Down sayılır ve API 502 döner.

### 9.2 Sürümler
| Sürüm | Güvenlik modeli | Notlar |
|---|---|---|
| v1 | Community string (düz metin) | Eski cihazlar için |
| v2c | Community string (düz metin) | En yaygın, 64 bit sayaçlı |
| v3 | Kullanıcı tabanlı (USM): kimlik doğrulama + isteğe bağlı şifreleme | Önerilen |

SNMPv3 düzeyleri: **noAuthNoPriv** (yalnızca kullanıcı adı), **authNoPriv** (doğrulama), **authPriv** (doğrulama + şifreleme).
Protokoller: Kimlik doğrulama MD5 / SHA-1 / SHA-256 / SHA-384 / SHA-512; gizlilik DES / AES-128 / AES-192 / AES-256. MD5, SHA-1 ve DES güvensiz sayılır ancak eski cihazlar yalnızca bunları sunduğu için seçilebilir bırakılmıştır.

### 9.3 SNMP mimarisi (neden kolayca genişler?)
SNMP erişimi `ISnmpClient` arayüzünün arkasındadır. `SnmpClientFactory`, cihazın sürümüne bakıp doğru uygulamayı seçer. Yeni bir sürüm/protokol eklemek, yeni bir sınıf yazıp kaydetmekten ibarettir; çağıran kod değişmez.

### 9.4 Sık kullanılan OID'ler

| OID | Adı | Anlamı |
|---|---|---|
| `1.3.6.1.2.1.1.1.0` | sysDescr | Cihaz tanımı |
| `1.3.6.1.2.1.1.3.0` | sysUpTime | Açık kalma süresi (1/100 saniye) |
| `1.3.6.1.2.1.1.5.0` | sysName | Cihaz adı |
| `1.3.6.1.2.1.1.6.0` | sysLocation | Konum (SET ile değiştirilebilir) |
| `1.3.6.1.2.1.2.2.1.2` | ifDescr | Arayüz adı |
| `1.3.6.1.2.1.2.2.1.5` | ifSpeed | Arayüz hızı |
| `1.3.6.1.2.1.2.2.1.7` | ifAdminStatus | Yönetimsel durum |
| `1.3.6.1.2.1.2.2.1.8` | ifOperStatus | Operasyonel durum (1 = up) |
| `1.3.6.1.2.1.2.2.1.10` | ifInOctets | Gelen bayt sayacı |
| `1.3.6.1.2.1.2.2.1.16` | ifOutOctets | Giden bayt sayacı |
| `1.3.6.1.2.1.2.2.1.14` | ifInErrors | Gelen hata sayacı |
| `1.3.6.1.2.1.2.2.1.20` | ifOutErrors | Giden hata sayacı |

### 9.5 Arayüz keşfi
"Arayüzleri keşfet" `ifTable` ağacını gezer ve her arayüz için index, ad, hız, yönetimsel/operasyonel durumu kaydeder. Tekrar çalıştırmak listeyi günceller. Keşif sonrası poller bu arayüzlerin sayaçlarını toplar ve trafik grafiği çizilebilir.

---

## 10. Syslog ayrıntıları

### 10.1 Nasıl çalışır?
`SyslogReceiverService` UDP portunu (`Syslog:Port`, varsayılan 514) dinler. Desteklenen biçimler: **RFC 3164** (klasik BSD syslog) ve **RFC 5424** (yeni biçim). Mesajın başındaki `<PRI>` değerinden şunlar çıkar:

```
PRI = facility × 8 + severity
```

Örnek: `<34>` → 34 = 4×8 + 2 → facility 4 (auth), severity 2 (Kritik).

### 10.2 Cihaz eşleştirme
Mesajın geldiği kaynak IP, kayıtlı bir cihazın IP adresiyle eşleşirse mesaj o cihaza bağlanır (listede cihaz adı görünür). Eşleşmezse mesaj yine kaydedilir ama yalnızca ham `Host` bilgisiyle görünür.

> **Syslog kural alarmı yalnızca kayıtlı cihazlardan gelen mesajlar için üretilir**, çünkü bir alarm kaydı bir cihaza bağlıdır.

### 10.3 Test mesajı gönderme
Kendi bilgisayarınızdan (kaynak IP `127.0.0.1` olur; cihazı bu IP ile eklemiş olmalısınız):

```powershell
$u = New-Object Net.Sockets.UdpClient
$b = [Text.Encoding]::ASCII.GetBytes("<34>Dec 20 12:00:00 router1 su: 'su root' failed on /dev/pts/0")
$u.Send($b, $b.Length, "127.0.0.1", 514)
$u.Close()
```

Port 514 yerine başka port ayarladıysanız son parametreyi değiştirin.

---

## 11. Alarm sistemi

### 11.1 Kural türleri

**1) Metrik eşiği (SNMP):** Bir OID'in değeri eşiği aşarsa alarm üretir.

| Alan | Açıklama |
|---|---|
| Kural adı | Zorunlu |
| Cihaz | Belirli bir cihaz veya "Tüm cihazlar" |
| Metrik adı | İsteğe bağlı, mesajda görünür |
| OID | İzlenecek OID (ör. `1.3.6.1.2.1.1.3.0`) |
| Operatör | `>`, `≥`, `<`, `≤`, `=`, `≠` |
| Eşik değeri | Sayı |
| Seviye (0–7) | Üretilen alarmın seviyesi (boşsa 4 = Uyarı) |
| Etkin | Kuralı aç/kapat |

Kurala yazdığınız OID, poller tarafından otomatik olarak **yoklama listesine eklenir**; ayrıca bir şey yapmanız gerekmez. Değerlendirme, son 1 saat içindeki en yeni örnek üzerinden yapılır.

**2) Syslog anahtar kelime:** Gelen mesajda anahtar kelime geçerse alarm üretir.

| Alan | Açıklama |
|---|---|
| Anahtar kelime | Büyük/küçük harf duyarsız aranır |
| En düşük önem (0–7) | Yalnızca bu seviye **ve daha kritik** mesajlar eşleşir (ör. 3 → Hata ve daha ciddi). Boşsa tüm seviyeler |
| Cihaz | Belirli cihaz veya "Tüm cihazlar" |

### 11.2 Tekrar önleme
Aynı **kural + cihaz** için **onaylanmamış** bir alarm varsa ve `Alarm:DedupMinutes` (varsayılan 15 dk) dolmadıysa yeni alarm üretilmez. Böylece aynı sorun alarm yağmuruna dönüşmez. Alarmı onaylarsanız bir sonraki koşul gerçekleşmesinde yeni alarm üretilebilir.

### 11.3 Alarm yaşam döngüsü
`Üretildi (Açık)` → Admin **Onayla**'ya basar → `Onaylandı` (kim ve ne zaman kaydedilir). Onaylı alarmlar `Retention` süresi dolunca temizlenir.

### 11.4 Örnek kurallar

| Amaç | Tür | Ayarlar |
|---|---|---|
| Cihaz yeniden başlatıldı mı? | Metrik | OID `1.3.6.1.2.1.1.3.0`, operatör `<`, eşik `6000` (60 sn'den az uptime) |
| Hızlı demo | Metrik | OID `1.3.6.1.2.1.1.3.0`, operatör `>`, eşik `100` (kısa sürede tetiklenir) |
| Başarısız giriş denemesi | Syslog | Anahtar kelime `failed`, en düşük önem `4` |
| Ciddi hatalar | Syslog | Anahtar kelime `error` (syslog kuralında anahtar kelime zorunludur), en düşük önem `3` |

---

## 12. Eski veri temizliği

`DataRetentionService`, `Retention:RunIntervalHours` (varsayılan 6 saat) aralığıyla çalışır ve saklama süresini aşan kayıtları siler:

| Veri | Süre ayarı |
|---|---|
| Metrikler (`SnmpMetric`) | `MetricDays` (boşsa `Days`) |
| Syslog mesajları | `SyslogDays` (boşsa `Days`) |
| Alarmlar (yalnızca **onaylanmış** olanlar; onaysız alarmlar silinmez) | `AlertDays` (boşsa `Days`) |
| Denetim kayıtları | `AuditDays` (boşsa `Days`) |

Genel süre `Retention:Days` (varsayılan 30 gün). Bu servis veritabanının sonsuza kadar büyümesini engeller.

---

## 13. REST API başvurusu

Tüm uçlar `https://localhost:7141/api/v1/...` altındadır. Giriş hariç hepsi `Authorization: Bearer <token>` ister. Hatalar **ProblemDetails** (RFC 7807) biçiminde döner.

| Durum kodu | Anlamı |
|---|---|
| 200/201/204 | Başarılı |
| 400 | Geçersiz istek / doğrulama hatası |
| 401 | Token yok veya geçersiz |
| 403 | Rol yetersiz (ör. Viewer ile SET) |
| 404 | Kayıt bulunamadı |
| 409 | Çakışma (ör. aynı kullanıcı adı) |
| 502 | Cihaza SNMP ile ulaşılamadı |

### Uç noktalar

| Yöntem | Yol | Yetki | Açıklama |
|---|---|---|---|
| POST | `/auth/login` | herkes | Giriş; `{username, password}` → `{token, expiresAt, username, role}` |
| GET | `/devices` | Admin, Viewer | Cihaz listesi |
| GET | `/devices/{id}` | Admin, Viewer | Cihaz ayrıntısı |
| POST | `/devices` | Admin | Cihaz ekle |
| PUT | `/devices/{id}` | Admin | Cihaz güncelle |
| DELETE | `/devices/{id}` | Admin | Cihaz sil |
| GET | `/devices/{id}/interfaces` | Admin, Viewer | Arayüz listesi |
| GET | `/devices/{id}/metrics?name=&from=&to=` | Admin, Viewer | Metrik zaman serisi (varsayılan son 1 saat) |
| POST | `/devices/{id}/snmp/get` | Admin, Viewer | SNMP GET `{oid}` |
| POST | `/devices/{id}/snmp/walk` | Admin, Viewer | SNMP WALK `{oid}` |
| POST | `/devices/{id}/snmp/set` | **Admin** | SNMP SET `{oid, type, value}` |
| POST | `/devices/{id}/snmp/discover-interfaces` | **Admin** | Arayüz keşfi |
| POST | `/devices/{id}/snmp/poll` | **Admin** | Cihazı hemen yokla |
| GET | `/syslog?deviceId=&maxSeverity=&search=&from=&to=&page=&pageSize=` | Admin, Viewer | Syslog sorgusu (sayfalı) |
| GET | `/alert-rules`, `/alert-rules/{id}` | Admin, Viewer | Kural listesi/ayrıntı |
| POST/PUT/DELETE | `/alert-rules`, `/alert-rules/{id}` | **Admin** | Kural ekle/güncelle/sil |
| GET | `/alerts?acknowledged=&page=&pageSize=` | Admin, Viewer | Alarm listesi |
| POST | `/alerts/{id}/acknowledge` | **Admin** | Alarmı onayla |
| GET | `/dashboard` | Admin, Viewer | Panel verisi |
| GET | `/dashboard/audit?take=100` | **Admin** | Denetim kayıtları |
| GET/POST/PUT | `/users`, `/users/{id}` | **Admin** | Kullanıcı yönetimi |

### Örnek kullanım (PowerShell)

```powershell
# 1) Giriş — token al
$body = @{ username = "admin"; password = "<parolanız>" } | ConvertTo-Json
$r = Invoke-RestMethod -Method Post -Uri https://localhost:7141/api/v1/auth/login `
     -ContentType "application/json" -Body $body
$h = @{ Authorization = "Bearer $($r.token)" }

# 2) Cihazları listele
Invoke-RestMethod -Uri https://localhost:7141/api/v1/devices -Headers $h

# 3) SNMP GET (cihaz id = 1)
Invoke-RestMethod -Method Post -Uri https://localhost:7141/api/v1/devices/1/snmp/get `
  -Headers $h -ContentType "application/json" -Body (@{ oid = "1.3.6.1.2.1.1.6.0" } | ConvertTo-Json)
```

### Swagger ile kullanım
`https://localhost:7141/swagger` → `POST /api/v1/auth/login` ile token alın → sağ üstteki **Authorize** düğmesine yalnızca token'ı yapıştırın (`Bearer` öneki otomatik eklenir) → uçları deneyin. Swagger yalnızca Development ortamında açıktır.

---

## 14. Güvenlik

| Konu | Uygulama |
|---|---|
| Kimlik doğrulama | JWT (varsayılan 60 dk). Web'de JWT şifreli, HttpOnly çerezde saklanır. |
| Yetkilendirme | Rol bazlı (`Admin`, `Viewer`); yazma işlemleri yalnızca Admin. Hem arayüz hem API'de. |
| Parolalar | Hash'lenerek saklanır (ASP.NET `PasswordHasher`); düz metin tutulmaz. |
| Community / v3 parolaları | Veritabanında **AES-256-GCM** ile şifreli (`enc:v1:{anahtarId}:…`), EF Core değer dönüştürücüsüyle şeffaf. |
| Gizli değerler | API yanıtlarında asla dönmez (yalnızca "var/yok" bilgisi). Loglara yazılmaz. |
| Gizli ayarlar | `Jwt:Key`, `Encryption:Key`, `Seed:AdminPassword` kaynak kodda/`appsettings.json`'da değil, user-secrets veya ortam değişkenindedir. |
| CSRF | Web formları anti-forgery token ile korunur. |
| Denetim | SET, cihaz/kural/kullanıcı değişiklikleri ve alarm onayı kaydedilir. |
| Son yönetici koruması | Sistemde daima en az bir aktif Admin kalır. |

**Şifreleme anahtarını değiştirmek:** Yeni anahtarı `Encryption:Key` yapın, eskisini `Encryption:PreviousKeys` listesine ekleyin ve API'yi yeniden başlatın. Açılışta kayıtlar otomatik olarak yeni anahtarla yeniden şifrelenir. Tamamlanınca eski anahtar listeden çıkarılabilir.

---

## 15. Test

```powershell
dotnet build
dotnet test
```

Normal çalıştırmada birim testleri, sahte SNMP ajanıyla (gerçek UDP üzerinden) istemci testleri, şifreleme testleri ve API yetkilendirme entegrasyon testleri koşar. Gerçek ajan testleri ortam değişkeni olmadan **atlanır**.

**Gerçek net-snmp ajanıyla test** (v1/v2c/v3 GET/WALK/SET dahil 16 test):

```powershell
docker compose -f docker-compose.snmp-test.yml up -d --build
$env:NETMON_SNMP_TEST_HOST = "127.0.0.1"
dotnet test --filter RealAgentTests
```

Kapsam: v1 GET; v2c GET/WALK/SET, yanlış community reddi; v3 noAuth, authNoPriv, authPriv (SHA/MD5 + AES/DES, SHA-256/384/512 + AES-128/192/256), v3 SET, salt okunur kullanıcının SET'inin reddi, yanlış kullanıcı/parola hatası.

---

## 16. Sunum senaryosu (adım adım demo)

Toplam yaklaşık **10–12 dakika**. Kurulumu sunumdan **önce** yapın.

### 16.1 Hazırlık (sunumdan önce)
1. Docker Desktop'ı açın.
2. `docker compose up -d` ve `docker compose -f docker-compose.snmp-test.yml up -d --build`
3. Migration uygulanmış olsun (bkz. 4.2).
4. API'yi test ajanı portuyla başlatın: `$env:Snmp__Port = "1161"` sonra `dotnet run --project src/NetMon.Api --launch-profile https`
5. Web'i başlatın: `dotnet run --project src/NetMon.Web --launch-profile https`
6. `admin` ile giriş yapıp Kullanıcılar sayfasından bir **İzleyici** kullanıcı (ör. `izleyici`) oluşturun.
7. Tarayıcıda `https://localhost:7261` ve `https://localhost:7141/swagger` sekmeleri hazır olsun. Her şeyi bir kez deneyin.

### 16.2 Anlatım ve gösterim sırası

| # | Süre | Ne gösterilir / söylenir |
|---|---|---|
| 1 | 1–2 dk | **Mimari:** 2.1'deki şema. "İki uygulama var: API ve Web. Web, API'yi HTTP ile çağırır. Veriler PostgreSQL'de." |
| 2 | 1 dk | **Giriş ve roller:** `admin` ile giriş. Menüde Kullanıcılar ve Denetim görünür. Sonra çıkıp `izleyici` ile girin: yazma düğmeleri ve bu iki menü yok. |
| 3 | 1 dk | **Cihaz ekleme** (admin): Ad `Test-Ajan`, IP `127.0.0.1`, sürüm V2c, okuma community `nmtest-ro`, yazma community `nmtest-rw`. Kaydet. |
| 4 | 1 dk | **Şimdi yokla** → cihaz **Up** olur. "Cihaz sysUpTime sorgusuna cevap verdi." |
| 5 | 1 dk | **Arayüz keşfi:** *Arayüzleri keşfet* → arayüz tablosu dolar. Sonra trafik grafiği (biraz bekleyince noktalar oluşur). |
| 6 | 2 dk | **SNMP Araçları:** GET `1.3.6.1.2.1.1.6.0` → "NetMon test laboratuvari". WALK `1.3.6.1.2.1.1`. **SET** `1.3.6.1.2.1.1.6.0`, tip `OctetString`, değer `Sunum Odasi` → onay penceresi → GET ile değiştiğini gösterin. |
| 7 | 1 dk | **Denetim:** `SnmpSet` kaydını gösterin (kim, ne, ne zaman). İzleyici ile SET seçeneğinin hiç olmadığını söyleyin; Swagger'da Viewer token'ıyla SET denerseniz **403** alırsınız. |
| 8 | 1 dk | **SNMPv3:** İkinci cihaz: IP `127.0.0.1`, sürüm V3, kullanıcı `nm_priv`, auth `SHA1` / `authpass123`, priv `AES128` / `privpass123`. Aynı GET çalışır. "Bu parolalar veritabanında AES-GCM ile şifreli." |
| 9 | 2 dk | **Alarm kuralları** (önce kural, sonra mesaj): (a) Syslog kuralı: anahtar kelime `failed`, en düşük önem `4`, cihaz `Test-Ajan`. (b) İsterseniz metrik kuralı: OID `1.3.6.1.2.1.1.3.0`, `>`, eşik `100`. |
| 10 | 1–2 dk | **Syslog:** 10.3'teki komutu çalıştırın → Syslog sayfasında mesaj görünür (kaynak = `Test-Ajan`). 30 sn içinde **Alarmlar** sayfasında alarm çıkar → **Onayla**. Metrik kuralı için *Şimdi yokla* sonrası ≈30 sn bekleyin. |
| 11 | 1 dk | **Panel:** Up/Down kutuları, syslog grafiği, son alarmlar. "30 sn'de bir kendini yeniler." |
| 12 | 1 dk | **Test:** `dotnet test` (`NETMON_SNMP_TEST_HOST=127.0.0.1` ile 16 gerçek ajan testi dahil). "Gerçek net-snmp ajanına karşı v1/v2c/v3 doğrulandı." |

### 16.3 Demo ipuçları
- **Sıra önemli:** Alarm kuralını syslog mesajından **önce** oluşturun; kural sonradan gelen mesajlara uygulanır.
- Syslog eşleşmesi için cihaz IP'si `127.0.0.1` olmalı (komut yerel bilgisayardan gönderir).
- **Down gösterimi:** `docker stop netmon-snmpd-test` → cihaza *Şimdi yokla* → **Down**; panelde çevrimdışı listesine düşer. `docker start netmon-snmpd-test` ile geri getirin.
- Zaman aşımı beklemek (3 sn × 3 deneme) yavaş görünebilir; bu normaldir (timeout + retry).
- Sunum öncesi veritabanını temiz tutmak isterseniz test cihazlarını arayüzden silin.

---

## 17. Sunumda sorulabilecek sorular ve cevaplar

**Neden iki ayrı uygulama (Api + Web)?**
API tek başına herhangi bir istemciyle (mobil, script, başka web) kullanılabilir. Web yalnızca bir istemcidir. Sorumluluklar ayrılır, API ayrı test edilir.

**Neden `ISnmpClient` soyutlaması var?**
SNMP uygulamasını arayüzün arkasına aldık. v3'ü eklerken çağıran koda dokunmadan yeni `SharpSnmpV3Client` sınıfı yazıldı; fabrika sürüme göre doğru istemciyi seçer. Test için sahte istemci de aynı arayüzle yazılabilir.

**SNMP ile Syslog arasındaki fark nedir?**
SNMP *çekme* (poll) modelidir: yönetim sistemi cihaza sorar. Syslog *itme* (push) modelidir: cihaz olay olunca kendisi mesaj gönderir. Biri durumu, diğeri olayları izler; birbirini tamamlarlar.

**Cihazın Up/Down olduğunu nasıl anlıyorsunuz?**
Poller her yoklamada `sysUpTime` okur. Cevap gelirse Up; timeout + yeniden denemeden sonra cevap gelmezse Down.

**Trafik grafiği nasıl hesaplanıyor?**
`ifInOctets/ifOutOctets` sayaçlarının ardışık okumaları arasındaki fark, geçen süreye bölünüp bit/sn'ye çevrilir.

**Syslog'da UDP kullanılması güvenilir mi?**
UDP bağlantısızdır, paket kaybolabilir. Syslog'un standart taşıması budur (RFC 3164/5424). Kayıp kritikse TCP/TLS syslog gerekir; bu projenin kapsamı dışındadır.

**SET neden tehlikeli, nasıl korudunuz?**
SET cihazın yapılandırmasını değiştirir. Yalnızca Admin yapabilir (hem arayüz hem API), arayüzde onay penceresi ister, yazma community'si ayrıdır ve her SET denetim kaydına yazılır. SET'e izin veren v3 kullanıcısı da cihaz tarafında ayrıca yetkilendirilir.

**Parolalar nasıl saklanıyor?**
Kullanıcı parolaları hash'li. Cihaz community/v3 parolaları (geri çözülmesi gerektiği için hash değil) AES-256-GCM ile şifreli. Anahtar kodda değil, user-secrets/ortam değişkenindedir.

**Alarm yağmuru nasıl önleniyor?**
Aynı kural+cihaz için onaylanmamış alarm varken `DedupMinutes` içinde yenisi üretilmez.

**Veritabanı sonsuza kadar büyümez mi?**
`DataRetentionService` periyodik olarak saklama süresini aşan verileri siler (varsayılan 30 gün; tür bazında ayarlanabilir).

**Neden user-secrets / appsettings?**
Konfigürasyon koddan ayrıdır; gizli değerler sürüm kontrolüne girmez. Ortam değişkeniyle de geçersiz kılınabilir.

**Gerçek cihazla denendi mi?**
Gerçek bir `net-snmp` (snmpd 5.9) ajanına karşı v1/v2c/v3 GET/WALK/SET testleri geçti. Fiziksel bir switch/router ile ayrıca denenmedi; protokol aynı olduğundan beklenti uyumludur.

**Testler neyi kapsıyor?**
Birim testleri, UDP üzerinden sahte SNMP ajanıyla istemci testleri, şifreleme testleri, API rol yetkilendirme entegrasyon testleri ve gerçek ajan testleri.

---

## 18. Sorun giderme

| Belirti | Olası neden / çözüm |
|---|---|
| API başlamıyor, "Encryption" hatası | `Encryption:Key` verilmemiş. user-secrets ile Base64 32 bayt anahtar verin. |
| "relation ... does not exist" / tablo yok | Migration uygulanmamış: `dotnet ef database update -p src/NetMon.Infrastructure -s src/NetMon.Api` |
| Veritabanına bağlanamıyor | Docker çalışmıyor veya `docker compose up -d` yapılmadı. `docker ps` ile `netmon-db`'yi kontrol edin; bağlantı dizesi ve `.env` parolası uyumlu olmalı. |
| Web açılıyor ama veri gelmiyor / bağlantı hatası | API çalışmıyor ya da `Api:BaseUrl` yanlış; ya da dev sertifikası güvenilmiyor (`dotnet dev-certs https --trust`). |
| Girişte hata | Parola `Seed:AdminPassword` ile aynı olmalı. Seed yalnızca veritabanında hiç kullanıcı yokken çalışır; sonradan değiştirdiyseniz yeni parola geçerlidir. |
| Cihaz sürekli Down | IP/community/kullanıcı yanlış; port yanlış (test ajanı için `Snmp__Port=1161`); cihaz SNMP'ye kapalı; güvenlik duvarı UDP'yi engelliyor. |
| SNMP SET reddediliyor | Yazma community'si eksik/yanlış; cihazda yazma yetkisi yok; v3 kullanıcısı salt okunur. |
| Syslog gelmiyor | `Syslog:Enabled` kapalı; port çakışıyor veya yetki yok (514 yerine 5514 deneyin); güvenlik duvarı; mesaj yanlış porta gönderiliyor. |
| Syslog geliyor ama cihaz adı yerine IP görünüyor | Kaynak IP, kayıtlı cihazın IP'siyle eşleşmiyor. |
| Syslog var ama alarm yok | Kural etkin değil; anahtar kelime/önem filtresi uymuyor; mesaj kayıtlı bir cihazdan gelmiyor; aynı alarm onaysız ve `DedupMinutes` içinde. |
| Trafik grafiği boş | Arayüzler keşfedilmemiş veya yeterli ölçüm toplanmamış (en az iki yoklama gerekir). |
| Swagger açılmıyor | Yalnızca Development ortamında etkindir (`ASPNETCORE_ENVIRONMENT=Development`; `dotnet run` varsayılanı budur). |
| Gerçek ajan testleri "atlandı" | `NETMON_SNMP_TEST_HOST` tanımlanmamış veya snmpd konteyneri çalışmıyor. |

---

## 19. Bilinen sınırlar

- **Cihaz portu** cihaz bazında değil, genel `Snmp:Port` ayarıyla belirlenir; tüm cihazlar aynı SNMP portunu kullanır.
- **Syslog alarmları** yalnızca kayıtlı (IP'si eşleşen) cihazlardan gelen mesajlar için üretilir.
- **Gerçek fiziksel cihaz** (switch/router) ile ayrıca test edilmemiştir; testler sahte ajan ve gerçek net-snmp ajanıyla yapılmıştır.
- **Syslog taşıması** yalnızca UDP'dir (TCP/TLS syslog yok).
- **SNMP trap/inform** alımı yoktur; izleme yoklama (poll) ile yapılır.
- **Hız sınırlama (rate limiting)** ve sağlık kontrol (health check) uçları tanımlı değildir.

---

## 20. Sözlük

| Terim | Anlamı |
|---|---|
| SNMP | Ağ cihazlarını sorgulama/yönetme protokolü |
| OID | Bir SNMP değerinin ağaçtaki adresi (ör. `1.3.6.1.2.1.1.3.0`) |
| MIB | OID'lerin tanımlandığı hiyerarşi/şema |
| Community | v1/v2c'de parola gibi kullanılan metin (okuma ve yazma ayrı olabilir) |
| GET / WALK / SET | Tek değer oku / alt ağacı gez / değer yaz |
| USM | SNMPv3'ün kullanıcı tabanlı güvenlik modeli |
| Polling | Düzenli aralıkla cihaza sorma |
| Syslog | Cihazların olay mesajlarını ağdan gönderme standardı |
| Facility / Severity | Syslog mesajının kaynağı türü / önem derecesi (0–7) |
| JWT | İmzalı kimlik belirteci (token) |
| DTO | Veri aktarım nesnesi (entity'nin dışarıya açılan hali) |
| Migration | Veritabanı şemasındaki değişikliğin sürümlenmiş betiği |
| Dedup | Tekrar önleme |
| BackgroundService | .NET'te arka planda sürekli çalışan servis |
| AES-GCM | Hem şifreleyen hem bütünlüğü doğrulayan şifreleme yöntemi |
