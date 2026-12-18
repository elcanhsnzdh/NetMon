# NetMon — SNMP ve Syslog Temelli Ağ Yönetim ve İzleme

## Proje amacı
Ağ cihazlarını SNMP (GET/WALK/SET) ve Syslog (UDP) ile izleyen/yöneten web uygulaması.
RESTful Web API sunucusu + MVC istemci modülü. Veriler PostgreSQL'de tutulur.
Modüller: cihaz yönetimi, SNMP izleme, SNMP yönetimi (SET), arayüz keşfi, Syslog receiver,
alarm kuralları, eski veri temizliği, dashboard. Gelecekte SNMPv3 eklenecek (mimari buna hazır olmalı).

## Çalışma kuralları (ÖNEMLİ)
- Her seferinde SADECE istenen adımı yap; başka adıma geçme.
- Kod yazmadan önce kısa bir plan sun, onay al.
- Her adımın sonunda `dotnet build` çalıştır; hata varsa düzelt ve sonucu raporla.
- Tüm ayarlar `appsettings.json`'da olsun (bağlantı dizesi, JWT, SNMP timeout/community, Syslog portu,
  saklama süreleri, polling aralığı). Koda gömülü sabit yok; Options pattern kullan.
- Kod yorumları ve arayüz metinleri TÜRKÇE. Tanımlayıcılar (sınıf/metot/değişken) İngilizce.
- Yazma işlemleri (özellikle SNMP SET, cihaz ekleme/silme/düzenleme, alarm kuralı değişikliği)
  yalnızca `Admin` rolüne açık: `[Authorize(Roles = "Admin")]`. Okuma uçları `Admin` ve `Viewer`.

## Mimari
- NetMon.Api: ASP.NET Core 8 Web API, JWT auth, Swagger, controller'lar ince; iş mantığı servislerde.
- NetMon.Core: Entity'ler, arayüzler (ISnmpClient, IDeviceService...), DTO'lar. Bağımlılık yok.
- NetMon.Infrastructure: EF Core (Npgsql) DbContext + migration'lar, SNMP uygulaması
  (Lextm.SharpSnmpLib), BackgroundService'ler.
- NetMon.Web: ASP.NET Core MVC istemci + Chart.js; API'yi HttpClient ile çağırır, JWT'yi saklar.
- NetMon.Tests: xUnit birim/entegrasyon testleri.
- SNMP erişimi `ISnmpClient` arkasında soyutlanır; v1/v2c şimdi, v3 (kullanıcı/auth/priv) sonra
  yeni uygulama olarak eklenir. Cihaz entity'sinde SnmpVersion alanı baştan bulunur.
- Arka plan servisleri: SnmpPollingService, SyslogReceiverService (UdpClient, 514/ayarlanabilir port),
  AlarmEvaluationService, DataRetentionService (eski veri temizliği).
- Veritabanı: PostgreSQL (docker-compose). Şema yalnızca EF Core migration ile değişir.

## Klasör yapısı
```
NetMon/
├─ CLAUDE.md
├─ NetMon.sln
├─ docker-compose.yml
├─ src/
│  ├─ NetMon.Api/             (Controllers, Auth, Program.cs, appsettings.json)
│  ├─ NetMon.Core/            (Entities, Interfaces, Dtos, Enums)
│  ├─ NetMon.Infrastructure/  (Data, Migrations, Snmp, Syslog, BackgroundServices, Services)
│  └─ NetMon.Web/             (Controllers, Views, wwwroot/js, wwwroot/lib)
└─ tests/NetMon.Tests/
```

## Kodlama kuralları
- C# 12 / .NET 8, nullable enabled, async/await + CancellationToken her yerde.
- Katmanlar: Controller → Service → DbContext; controller'da iş mantığı yok. DTO kullan, entity dışarı verme.
- Bağımlılık enjeksiyonu; `HttpClient` için IHttpClientFactory.
- Parola hash'li (PasswordHasher), community string/SNMPv3 sırları loglanmaz; gizli değerler
  user-secrets / ortam değişkeni ile geçersiz kılınabilir.
- SNMP çağrıları timeout + retry ile; hata durumları cihaz durumuna (Up/Down) yansır.
- Hatalar ProblemDetails ile döner; yapılandırılmış loglama (ILogger).
- Dosya/sınıf adları PascalCase, API rotaları `api/v1/...` kebab-case.

## Build / test komutları
- Veritabanı:       `docker compose up -d`
- Derleme:          `dotnet build`
- Test:             `dotnet test`
- API çalıştır:     `dotnet run --project src/NetMon.Api`
- Web çalıştır:     `dotnet run --project src/NetMon.Web`
- Migration ekle:   `dotnet ef migrations add <Ad> -p src/NetMon.Infrastructure -s src/NetMon.Api`
- Migration uygula: `dotnet ef database update -p src/NetMon.Infrastructure -s src/NetMon.Api`
