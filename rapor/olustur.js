// Rapor üretici: node olustur.js  -> rapor.html (sonra Edge ile PDF)
const fs = require('fs');

// ===== KAPAK BİLGİLERİ: buraya yazın =====
const uyeler = [
  { no: 'B221210557', ad: 'Elcan', soyad: 'Huseynzade', eposta: 'elcan.huseynzade@ogr.sakarya.edu.tr' },
  { no: 'B231210559', ad: 'Polad', soyad: 'Hatamov', eposta: 'polad.hatamov@ogr.sakarya.edu.tr' },
];
const ders = 'Ağ Programlama — 1A Grubu', tarih = '18.12.2026';
// =========================================

const esc = s => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');

function seq(actors, msgs) {
  const gap = 150, left = 20, top = 20, row = 34, w = left * 2 + gap * (actors.length - 1) + 110 + 130;
  const x = i => left + 55 + i * gap;
  const h = top + 40 + msgs.length * row + 30;
  let s = `<svg viewBox="0 0 ${w} ${h}" xmlns="http://www.w3.org/2000/svg" font-family="Segoe UI,Arial" font-size="10.5">`;
  s += `<defs><marker id="a" markerWidth="8" markerHeight="8" refX="7" refY="4" orient="auto"><path d="M0,0 L8,4 L0,8 z" fill="#222"/></marker></defs>`;
  actors.forEach((a, i) => {
    s += `<line x1="${x(i)}" y1="${top + 28}" x2="${x(i)}" y2="${h - 10}" stroke="#999" stroke-dasharray="4 3"/>`;
    s += `<rect x="${x(i) - 52}" y="${top}" width="104" height="28" rx="4" fill="#e8f0fe" stroke="#335"/>`;
    s += `<text x="${x(i)}" y="${top + 18}" text-anchor="middle" font-weight="600">${esc(a)}</text>`;
  });
  msgs.forEach(([f, t, txt, dashed], k) => {
    const y = top + 56 + k * row, a = actors.indexOf(f), b = actors.indexOf(t);
    if (a < 0 || b < 0) throw new Error('aktör yok: ' + f + '/' + t);
    const dash = dashed ? ' stroke-dasharray="5 3"' : '';
    if (a === b) {
      s += `<path d="M${x(a)},${y - 8} h38 v16 h-38" fill="none" stroke="#222"${dash} marker-end="url(#a)"/>`;
      s += `<text x="${x(a) + 44}" y="${y + 3}">${esc(txt)}</text>`;
    } else {
      s += `<line x1="${x(a)}" y1="${y}" x2="${x(b)}" y2="${y}" stroke="#222"${dash} marker-end="url(#a)"/>`;
      s += `<text x="${(x(a) + x(b)) / 2}" y="${y - 5}" text-anchor="middle">${esc(txt)}</text>`;
    }
  });
  return s + '</svg>';
}

const D = true;
const diagrams = [
  ['Şekil 1 — Giriş (JWT ile kimlik doğrulama)',
    seq(['Kullanıcı', 'NetMon.Web', 'NetMon.Api', 'AuthService', 'PostgreSQL'], [
      ['Kullanıcı', 'NetMon.Web', '1: Kullanıcı adı + parola (form)'],
      ['NetMon.Web', 'NetMon.Api', '2: POST /api/v1/auth/login'],
      ['NetMon.Api', 'AuthService', '3: LoginAsync()'],
      ['AuthService', 'PostgreSQL', '4: Kullanıcıyı getir'],
      ['PostgreSQL', 'AuthService', '5: Kullanıcı + parola özeti', D],
      ['AuthService', 'AuthService', '6: PasswordHasher doğrula, JWT üret'],
      ['AuthService', 'NetMon.Api', '7: JWT + rol', D],
      ['NetMon.Api', 'NetMon.Web', '8: 200 OK {token}  (hata: 401 ProblemDetails)', D],
      ['NetMon.Web', 'NetMon.Web', '9: JWT şifreli çerezde saklanır'],
      ['NetMon.Web', 'Kullanıcı', '10: Panele yönlendirme', D],
    ])],
  ['Şekil 2 — SNMP SET (yalnızca Admin)',
    seq(['Admin', 'NetMon.Web', 'NetMon.Api', 'SnmpManagement', 'PostgreSQL', 'SnmpClient', 'Cihaz'], [
      ['Admin', 'NetMon.Web', '1: OID, tip, değer'],
      ['NetMon.Web', 'NetMon.Api', '2: POST .../snmp/set (Bearer JWT)'],
      ['NetMon.Api', 'NetMon.Api', '3: [Authorize(Roles=Admin)] (Viewer→403)'],
      ['NetMon.Api', 'SnmpManagement', '4: SetAsync()'],
      ['SnmpManagement', 'PostgreSQL', '5: Cihazı getir (sırlar çözülür)'],
      ['PostgreSQL', 'SnmpManagement', '6: Cihaz', D],
      ['SnmpManagement', 'SnmpClient', '7: Factory sürüme göre v1/v2c/v3 seçer'],
      ['SnmpClient', 'Cihaz', '8: SET-Request (timeout + retry)'],
      ['Cihaz', 'SnmpClient', '9: Response / hata', D],
      ['SnmpManagement', 'PostgreSQL', '10: Denetim kaydı (değer yazılmaz)'],
      ['NetMon.Api', 'NetMon.Web', '11: 204 / 502 ProblemDetails', D],
    ])],
  ['Şekil 3 — Periyodik SNMP izleme ve alarm değerlendirme',
    seq(['PollingService', 'DevicePoller', 'SnmpClient', 'Cihaz', 'PostgreSQL', 'AlarmService'], [
      ['PollingService', 'PostgreSQL', '1: Her aralıkta cihazları listele'],
      ['PollingService', 'DevicePoller', '2: PollAsync(cihaz) (paralel, sınırlı)'],
      ['DevicePoller', 'SnmpClient', '3: GET sysUpTime + arayüz sayaçları'],
      ['SnmpClient', 'Cihaz', '4: GET-Request'],
      ['Cihaz', 'SnmpClient', '5: Değerler / zaman aşımı', D],
      ['DevicePoller', 'PostgreSQL', '6: Metrikleri yaz, Up/Down + LastSeen'],
      ['AlarmService', 'PostgreSQL', '7: Etkin kuralları + son metrikleri oku'],
      ['AlarmService', 'AlarmService', '8: Eşik karşılaştır, tekrarı ele'],
      ['AlarmService', 'PostgreSQL', '9: Alarm kaydı oluştur'],
    ])],
  ['Şekil 4 — Syslog alımı',
    seq(['Cihaz', 'SyslogReceiver', 'SyslogParser', 'SyslogService', 'PostgreSQL'], [
      ['Cihaz', 'SyslogReceiver', '1: UDP syslog paketi (514)'],
      ['SyslogReceiver', 'SyslogParser', '2: Parse (RFC 3164 / 5424)'],
      ['SyslogParser', 'SyslogReceiver', '3: Facility, severity, mesaj', D],
      ['SyslogReceiver', 'SyslogService', '4: Kaydet'],
      ['SyslogService', 'PostgreSQL', '5: Kaynak IP → cihaz eşle, mesajı yaz'],
      ['SyslogService', 'PostgreSQL', '6: Anahtar kelime kuralı eşleşirse alarm'],
    ])],
];

const p = (t) => `<p>${t}</p>`;
const ul = (a) => `<ul>${a.map(x => `<li>${x}</li>`).join('')}</ul>`;
const kapak = `
<section class="kapak">
  <h3>SAKARYA ÜNİVERSİTESİ</h3>
  <h1>NetMon<br><small>SNMP ve Syslog Tabanlı Ağ Yönetim ve İzleme Sistemi</small></h1>
  <h2>Proje Raporu</h2>
  <p>${esc(ders)} — ${tarih}</p>
  <table class="uye"><tr><th>Numara</th><th>Ad</th><th>Soyad</th><th>E-posta</th></tr>
  ${uyeler.map(u => `<tr><td>${esc(u.no)}</td><td>${esc(u.ad)}</td><td>${esc(u.soyad)}</td><td>${esc(u.eposta)}</td></tr>`).join('')}
  </table>
</section>`;

const body = `
<h2>1. Uygulamanın Tanıtımı</h2>
${p('<b>NetMon</b>, ağ cihazlarını SNMP (GET / WALK / SET) ve Syslog (UDP) ile izleyen ve yöneten bir web uygulamasıdır. Sistem; RESTful bir Web API sunucusu ile bu API\'yi kullanan bir ASP.NET Core MVC istemcisinden oluşur. Tüm veriler PostgreSQL\'de tutulur. Arayüz Türkçedir.')}
${ul([
  '<b>Cihaz yönetimi:</b> cihaz ekleme, düzenleme, silme; SNMP sürümü v1, v2c veya v3 seçimi.',
  '<b>SNMP izleme:</b> periyodik polling ile cihazın Up/Down durumu ve arayüz trafiği (bayt, hata sayaçları) toplanır; sayaçlar saniyelik orana çevrilerek Chart.js ile grafiklenir.',
  '<b>SNMP yönetimi:</b> SNMP GET, WALK ve SET işlemleri arayüzden yapılır. SET yalnızca Admin rolüne açıktır.',
  '<b>Arayüz keşfi:</b> cihazın ağ arayüzleri (ifTable) otomatik bulunur.',
  '<b>Syslog alıcı:</b> UDP üzerinden RFC 3164 ve RFC 5424 mesajları alınır, ayrıştırılır, kaynak IP\'ye göre cihazla eşleştirilir; arama ve filtreleme sunulur.',
  '<b>Alarm kuralları:</b> metrik eşik kuralları ve syslog anahtar kelime kuralları; tekrar eden alarmlar ayarlanabilir süre içinde birleştirilir; alarmlar onaylanabilir.',
  '<b>Veri temizliği:</b> arka plan servisi eski metrik, syslog, alarm ve denetim kayıtlarını saklama sürelerine göre siler.',
  '<b>Panel:</b> cihaz durumu, syslog dağılımı ve son alarmlar.',
  '<b>Kullanıcı ve denetim:</b> Admin / Viewer rolleri, kullanıcı yönetimi ve işlem denetim kayıtları.',
  '<b>SNMPv3:</b> noAuthNoPriv, authNoPriv ve authPriv; MD5, SHA-1, SHA-256/384/512 ve DES, AES-128/192/256 desteklenir.',
])}

<h2>2. Mimari ve Teknolojiler</h2>
${p('Çözüm .NET 10 / C# 14 ile katmanlı olarak geliştirilmiştir. Controller\'lar ince tutulmuş, iş mantığı servislerde toplanmıştır; varlıklar (entity) dışarı verilmez, DTO kullanılır.')}
<table class="t"><tr><th>Proje</th><th>Sorumluluk</th></tr>
<tr><td>NetMon.Core</td><td>Entity\'ler, arayüzler (ISnmpClient, IDeviceService…), DTO\'lar, Options sınıfları. Dış bağımlılığı yoktur.</td></tr>
<tr><td>NetMon.Infrastructure</td><td>EF Core (Npgsql) DbContext ve migration\'lar, SNMP istemcileri (SharpSnmpLib), servisler, arka plan servisleri (SnmpPollingService, SyslogReceiverService, AlarmEvaluationService, DataRetentionService).</td></tr>
<tr><td>NetMon.Api</td><td>ASP.NET Core Web API, JWT kimlik doğrulama, rol yetkilendirme, Swagger, ProblemDetails hata yanıtları.</td></tr>
<tr><td>NetMon.Web</td><td>ASP.NET Core MVC istemcisi, çerez kimlik doğrulama, Chart.js; API\'yi HttpClient ile çağırır.</td></tr>
<tr><td>NetMon.Tests</td><td>xUnit birim ve entegrasyon testleri.</td></tr></table>
${ul([
  '<b>SNMP soyutlaması:</b> <code>ISnmpClient</code> arkasında v1/v2c (<code>SharpSnmpClient</code>) ve v3 (<code>SharpSnmpV3Client</code>) ayrı uygulamalardır; <code>SnmpClientFactory</code> cihazın sürümüne göre seçer. Her çağrı zaman aşımı ve yeniden deneme ile yapılır.',
  '<b>Ayarlar:</b> tüm ayarlar (JWT, SNMP zaman aşımı/community, syslog portu, saklama süreleri, polling aralığı, alarm) <code>appsettings.json</code> üzerinden Options deseniyle okunur.',
  '<b>Veritabanı:</b> PostgreSQL (docker-compose); şema yalnızca EF Core migration ile değişir.',
])}

<h2>3. Güvenlik</h2>
${ul([
  '<b>Yetkilendirme:</b> yazma işlemleri (SNMP SET, cihaz ekle/düzenle/sil, alarm kuralı değişikliği, kullanıcı yönetimi) yalnızca <code>Admin</code>; okuma uçları Admin ve Viewer.',
  '<b>Parolalar:</b> kullanıcı parolaları PasswordHasher ile özetlenir.',
  '<b>Gizli alanlar:</b> community string\'ler ve SNMPv3 parolaları veritabanında AES-256-GCM ile şifreli saklanır, API yanıtlarında hiç dönmez ve loglanmaz. Şifreleme anahtarı değiştirilebilir (anahtar rotasyonu).',
  '<b>Sırlar:</b> JWT anahtarı, şifreleme anahtarı ve ilk yönetici parolası depoda tutulmaz; user-secrets veya ortam değişkeniyle verilir.',
])}

<h2>4. UML Sıralama (Sequence) Şemaları</h2>
${diagrams.map(([t, svg]) => `<figure><figcaption>${t}</figcaption>${svg}</figure>`).join('')}

<h2>5. Uygulamanın Çalıştırılması</h2>
<pre>docker compose up -d
dotnet ef database update -p src/NetMon.Infrastructure -s src/NetMon.Api
cd src/NetMon.Api
dotnet user-secrets set "Jwt:Key" "&lt;en az 32 karakter&gt;"
dotnet user-secrets set "Encryption:Key" "&lt;Base64, 32 bayt&gt;"
dotnet user-secrets set "Seed:AdminPassword" "&lt;ilk yönetici parolası&gt;"
cd ../..
dotnet run --project src/NetMon.Api
dotnet run --project src/NetMon.Web</pre>
${p('İlk yönetici kullanıcı adı <code>admin</code>\'dir. Ayrıntılar proje kökündeki <code>README.md</code> dosyasındadır.')}

<h2>6. Test ve Doğrulama</h2>
${ul([
  '<code>dotnet build</code>: 0 uyarı, 0 hata (uyarılar hata olarak ele alınır).',
  '<code>dotnet test</code>: 83 test geçer; 16 gerçek-ajan testi varsayılan olarak atlanır. Gerçek ajan açıkken toplam 99 testin tamamı geçer.',
  'Kapsam: syslog ayrıştırıcı, alarm değerlendirme, poller, servisler, şifreleme ve anahtar rotasyonu, API yetkilendirme (401/403/409/400/502).',
  '<b>Gerçek ajan doğrulaması:</b> Docker üzerinde çalışan net-snmp (snmpd 5.9) ajanına karşı SNMP v1, v2c ve v3\'ün (noAuth, SHA, SHA-256/384/512, MD5+DES, AES-128/192/256) GET, WALK ve SET işlemleri doğrulanmıştır.',
  'Uygulama gerçek PostgreSQL üzerinde uçtan uca denenmiştir: giriş, cihaz ekleme, SNMP işlemleri, metrik toplama, syslog alımı ve eski verinin silinmesi.',
])}

<h2>7. Bilinen Sınırlamalar</h2>
${ul([
  'SNMP, fiziksel bir ağ cihazıyla değil, gerçek bir snmpd ajanıyla doğrulanmıştır.',
  'Syslog tabanlı alarmlar yalnızca kayıtlı cihazlardan gelen mesajlar için üretilir (alarm kaydı cihaza bağlıdır).',
  'SNMP portu cihaz bazında değil, genel <code>Snmp:Port</code> ayarındadır.',
  'Yeni eklenen cihaz ilk polling\'e kadar Down görünür.',
])}
`;

const css = `
@page{size:A4;margin:18mm 16mm}
body{font-family:'Segoe UI',Arial,sans-serif;font-size:11pt;line-height:1.45;color:#111}
h2{border-bottom:2px solid #335;padding-bottom:3px;margin-top:22px;color:#223}
code,pre{font-family:Consolas,monospace;font-size:9.5pt;background:#f3f4f6}
pre{padding:8px;border-radius:4px;white-space:pre-wrap}
table.t,table.uye{border-collapse:collapse;width:100%}
.t th,.t td,.uye th,.uye td{border:1px solid #889;padding:5px 8px;text-align:left;vertical-align:top}
.t th,.uye th{background:#e8f0fe}
figure{margin:14px 0;page-break-inside:avoid}
figcaption{font-weight:600;margin-bottom:4px}
svg{width:100%;height:auto;border:1px solid #ccd}
.kapak{text-align:center;height:250mm;page-break-after:always;display:flex;flex-direction:column;justify-content:center}
.kapak h1{font-size:34pt;margin:30px 0}.kapak h1 small{font-size:15pt;font-weight:400;color:#445}
.kapak h2{border:0;margin:10px 0}.uye{margin-top:40px;font-size:11pt}
`;
fs.writeFileSync('rapor.html', `<!DOCTYPE html><html lang="tr"><head><meta charset="utf-8"><title>NetMon Proje Raporu</title><style>${css}</style></head><body>${kapak}${body}</body></html>`);
console.log('rapor.html üretildi');
