# IntegrationHub

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Angular 21](https://img.shields.io/badge/Angular-21-DD0031) ![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-4169E1) ![Docker Compose](https://img.shields.io/badge/Docker-Compose-2496ED)

Mesaj dönüşümü, görsel alan eşleme ve yerel ERP teslimat takibi için geliştirilen B2B entegrasyon çalışma alanı. Modüler .NET monolit, Angular yönetim arayüzü ve ayrı yeniden deneme worker'ından oluşur.

[English](README.md) · [Mimari](docs/ARCHITECTURE.md) · [Gerçek test sonuçları](docs/TEST_REPORT.md) · [API örnekleri](docs/API_EXAMPLES.md) · [Proje durumu](docs/PROJECT_STATUS.md)

## Mevcut kapsam

- JWT giriş ve backend üzerinde Admin, Integration Developer, Operator, Viewer yetkilendirmesi.
- Kayıtlı mesajlardan hesaplanan sayaçlar, başarı oranı, işlem süresi ve yedi günlük grafik.
- XML, JSON ve CSV dönüşümü; kalıcı payload, çıktı, correlation ID ve işlem geçmişi.
- Mesaj arama, durum filtresi, sayfalama, inceleme ve yetki kontrollü yeniden deneme.
- Sürükle-bırak alan eşleme, önizleme ve kayıtlı versiyonlar. Güvenli kurallar: kopyalama, sabit değer, büyük/küçük harf, birleştirme, varsayılan değer, decimal/boolean dönüşümü, taşma kontrollü toplama/çarpma, tarih formatlama ve koşullu metin seçimi.
- PostgreSQL, EF Core migration ve veritabanını tarayan bağımsız retry worker.
- Idempotency anahtarlı yerel ERP mock; partner listesi, oluşturma formu/API'si ve yönetici audit akışı.
- Lacivert/teal arayüz, açık/koyu tema, responsive düzen ve kısmi Türkçe/İngilizce metinler.

Çalışan MVP; Docker Compose, backend/frontend derlemeleri, otomatik testler ve gerçek tarayıcı senaryolarıyla yerel ortamda doğrulandı. Komutlar, test sayıları, ara doğrulamalar ve kalan sınırlar [test raporundadır](docs/TEST_REPORT.md). Aşağıdaki ertelenen özellikler doğrulanmış MVP kapsamına dahil değildir.

## Yerel çalıştırma

Gereksinimler: Linux container kullanan Docker Desktop ve Docker Compose. Host üzerinde derleme/test için .NET SDK 10 gerekir. Frontend Node 22.22.0 container'ında derlenir; global Node kurulumu değiştirilmez.

```powershell
cd C:\Projects\integration-hub
docker compose up --build -d
```

Windows üzerinde aşağıdaki `.cmd` dosyalarını kullanın. Docker PATH içinde bulunmuyorsa standart kurulum yolu mevcut süreç için çözülür; global ayarlar değiştirilmez:

```powershell
.\scripts\Start.cmd
.\scripts\Status.cmd
```

| Servis | Yerel adres |
|---|---|
| Angular arayüz | http://localhost:4280 |
| API sağlık kontrolü | http://localhost:5180/health |
| Development OpenAPI JSON | http://localhost:5180/openapi/v1.json |

Geliştirme ortamında PowerShell execution policy, `.ps1` dosyalarını engelledi. `.cmd` dosyaları bu politikayı değiştirmez veya atlatmaz. Mevcut politikanın izin verdiği ortamlarda `.ps1` dosyaları da kullanılabilir.

Yalnızca web/API portları `127.0.0.1` adresine açılır. PostgreSQL, RabbitMQ ve ERP mock Compose ağında kalır. 4280 veya 5180 başka bir uygulama tarafından kullanılıyorsa önce çakışmayı çözün; başka projeler otomatik durdurulmaz.

Development kullanıcıları: `admin`, `developer`, `operator`, `viewer`. Dördünün varsayılan şifresi: `IntegrationHub!2026_Local`. Bu herkese açık sentetik demo hesapları yalnızca Development ortamında oluşturulur. Compose yerel Development ortamını başlatır; bu yapılandırmayı internete açmayın.

İlk başlangıçtan önce `.env.example` dosyasını `.env` olarak kopyalayarak yerel değerleri değiştirebilirsiniz. `.env` Git tarafından yok sayılır. Kullanıcı hash'leri PostgreSQL volume'ünde saklanır; sonradan `DEMO_PASSWORD` değiştirmek mevcut hesapları güncellemez. Üretim ortamı kullanıcı oluşturma süreci henüz uygulanmamıştır.

```powershell
.\scripts\Stop.cmd
```

Durdurma işlemi veritabanı/broker volume'lerini korur. Gereken yerel verileri silmeyin.

## Demo senaryoları

1. `admin` hesabıyla giriş yapın ve **Message monitor** ekranını açın.
2. XML örneğini JSON çıktısıyla, yerel ERP gönderimi açıkken gönderin. Durum, çıktı ve geçmişi inceleyin.
3. `samples/csv/customers.csv` dosyasını CSV -> JSON, ERP gönderimi kapalı olarak deneyin.
4. `samples/json/products.json` dosyasını JSON -> XML, ERP gönderimi kapalı olarak deneyin.
5. **Mapping studio** ekranında alanları bağlayın, örnek veriyi önizleyin ve versiyon kaydedin. Message monitor ekranından kaydedilen mapping seçilebilir; aynı versiyon ID ile mesaj API'sine de uygulanabilir.
6. Hatalı XML gönderip hata kaydı oluşturun. Yetkili roller yeniden deneyebilir; API düzeltilmiş payload kabul eder. Aynı hatalı içerik yeniden gönderilirse yine başarısız olur. Toplam deneme sınırı üçtür.

[Mapping kural rehberi](docs/product/MAPPING_RULES.md), 12 işlemi, kabul edilen tarih formatlarını, koşul yapılandırmasını ve sınırları açıklar. [Örnek veriler](samples/README.md) Unicode, namespace, tırnaklı CSV, null ve dizi durumlarını içerir. EDI dosyaları gelecekteki parser için test girdileridir; mevcut motor EDI formatlarını reddeder.

## Uygulama ekran görüntüleri

Çalışan uygulamadan sentetik yerel verilerle alınan gerçek ekran görüntüleri. Dashboard ve mapping ekranları tarayıcı doğrulaması sırasında kaydedildi ve görsel olarak incelendi.

![Kalıcı sentetik mesaj verilerini gösteren IntegrationHub dashboard](screenshots/dashboard.png)

![Kaynak alanları, güvenli kuralları ve dönüşüm önizlemesini gösteren IntegrationHub mapping studio](screenshots/mapping-studio.png)

## Mimari

```mermaid
flowchart LR
  Web[Angular ve Nginx] --> API[ASP.NET Core API]
  API --> Engine[Application dönüşüm motoru]
  Engine --> DB[(PostgreSQL)]
  Worker[Retry worker] --> DB
  API --> ERP[Yerel ERP mock]
  Worker --> ERP
  Rabbit[RabbitMQ - sonraki aşama için hazır]
```

```mermaid
flowchart LR
  Receive[Mesajı kaydet] --> Transform[Dönüştür]
  Transform -->|Geçerli| Send[İsteğe bağlı ERP teslimatı]
  Transform -->|Hatalı| Error[Hata ve işlem geçmişi]
  Send -->|Başarılı| Done[Tamamlandı]
  Send -->|Bağlantı hatası| Retry[Sınırlı retry ve backoff]
  Retry --> Transform
```

Domain, Application, Infrastructure, API ve Worker katmanları sorumlulukları ayırır. Diyagram mevcut mesaj işleme akışıdır; yapılandırılabilir görsel workflow motoru sonraki aşamadadır. Kararlar için [mimari dokümanına](docs/ARCHITECTURE.md) ve ADR dosyalarına bakın.

## Derleme ve test

```powershell
dotnet build IntegrationHub.slnx --configuration Release
dotnet test IntegrationHub.slnx --configuration Release
node scripts/smoke.mjs
.\scripts\Test.cmd
.\scripts\E2E.cmd
node scripts/performance.mjs
```

Taşınabilir smoke runner host Node 20.18.0 ile çalışır; Angular derlemesi Docker Node 22.22.0 kullanmaya devam eder. Smoke kontrolleri çalışan Compose ortamı gerektirir. `Test.cmd` backend testlerini, uyumlu Node container'ında frontend derleme/testlerini ve ardından API smoke kontrolleri ile yerel ERP HTTP testlerini çalıştırır. Gerçek sonuçlar ve tarayıcı E2E durumu [test raporundadır](docs/TEST_REPORT.md). `E2E.cmd`, kurulu Chrome veya Edge ile proje Playwright paketini kullanarak çalışan uygulamayı test eder. Performans scripti ardışık 20 dashboard isteğini ölçer; yerel smoke ölçümüdür, kapasite testi değildir. Harici CI sonucu varsayılmamıştır.

## Bilinen sınırlar ve sonraki işler

- RabbitMQ hazırdır; henüz mesaj taşıma katmanı değildir. Worker PostgreSQL'i tarar. Outbox, broker acknowledgement ve DLQ sonraki aşamadadır.
- Görsel workflow, bağlantı yönetimi, SOAP/FTP/SFTP, EDI parser, kullanıcı yönetimi ve tam lokalizasyon henüz tamamlanmamıştır.
- XML yerel alan adlarına normalize edilir; namespace URI/prefix korunmaz. Mixed content ve boş diziler kayıpsız round-trip sağlamaz. XML/CSV değerleri açık mapping dönüşümü yapılmadıkça metindir. CSV çıktısı düz nesne dizisi gerektirir.
- ERP receipt ve deduplikasyon verileri bellektedir; container yeniden başladığında silinir. Yeniden başlatmalar arasında exactly-once teslimat garantisi yoktur.
- Dashboard sorguları, mesaj listesi payload'ları ve veri saklama politikası büyük hacimler için geliştirilmelidir. [Güvenlik incelemesi](docs/security/REVIEW.md) ve [açık konular](docs/KNOWN_ISSUES.md) izlenmelidir.
- Gerçek müşteri verisi, harici şirket sistemi veya ücretli API gerekmez. Bu kurulum GitHub yayını gerçekleştirmez.

[Yol haritası](docs/ROADMAP.md) · [Kabul kriterleri](docs/product/ACCEPTANCE.md) · [Güvenlik politikası](SECURITY.md) · [Katkı rehberi](CONTRIBUTING.md)

## Lisans

Nihai proje lisansı kullanıcı onayını beklemektedir. [Lisans değerlendirmesinde](docs/product/LICENSE_PROPOSAL.md) Apache-2.0 önerilmiştir; bu öneri tek başına açık kaynak lisans hakkı vermez. Bağımlılıkların kendi lisansları ayrıca geçerlidir. [Üçüncü taraf bildirimleri](THIRD_PARTY_NOTICES.md), kurulu tarayıcı bağımlılıklarının lisans metinlerini korur.
