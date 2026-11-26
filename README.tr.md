# IntegrationHub

.NET 10, Angular 21, PostgreSQL ve RabbitMQ ile çalışan yerel B2B entegrasyon platformu. Görsel iş akışları, güvenli eşleme, kalıcı mesaj işleme ve sentetik protokol servisleri tek projede birlikte çalışır.

**Yayın hazırlığı: v0.1.0-beta — yayımlanmadı.** Tüm demo verileri sentetiktir. Public repository oluşturulmadı, push yapılmadı, ücretli servis kullanılmadı ve nihai proje lisansı seçilmedi.

Yerel doğrulama: **579 test/kontrol** başarılı: 313 backend unit, 23 integration, 19 frontend unit ve 23 gerçek Chrome testi dahil. Yedi güncel servis sağlıklı; 67 gerçek PNG mevcut. Kullanıcının beş kurallı mapping kaydı korundu. Çalışan yedi image için **kritik/yüksek bulgu yok**; 67 orta, 28 düşük ve bir sınıflandırılmamış bulgu sürüyor. Tam sonuçlar [test raporunda](docs/TEST_REPORT.md), sınırlar [yayın kapılarında](docs/RELEASE_READINESS.md). Gizlilik, lisans ve yayın onayları bekleniyor; üretim veya sıfır açık iddiası yoktur.

[English](README.md) · [Gerçek test sonuçları](docs/TEST_REPORT.md) · [API örnekleri](docs/API_EXAMPLES.md) · [Altı demo](docs/DEMO_WALKTHROUGH.md) · [Sorun giderme](docs/TROUBLESHOOTING.md)

## Uygulanan özellikler

| Çalışma alanı | Yetenekler |
|---|---|
| Workflow Designer | On altı düğüm türü, görsel bağlantılar, zoom/pan/minimap, undo/redo, sürümleme ve gerçek yürütme; ad/sürümle mapping seçimi, connection/schema katalogları, oturumda taslak koruma ve gerçek Message Monitor sonucuna bağlantı |
| Mapping Studio | On dört sınırlı işlem, iç içe ağaçlar, array/lookup, test/önizleme ve sürümleme; görünür yükleme bildirimi, editöre kaydırma/odak ve kopyalanabilir sürüm kimliği |
| Mesajlaşma | Transactional PostgreSQL outbox, RabbitMQ quorum kuyruklar, publisher confirm, kalıcı işlem sonrası ACK, artan retry gecikmesi, DLQ ve generation tabanlı tekrar koruması |
| Bağlantılar | Gerçek yerel HTTP GET/POST/PUT/PATCH/DELETE; SOAP 1.1/1.2 Echo/Fault ve bağımsız WSDL inceleme; FTP/SFTP dosya listeleme/yükleme/indirme ve ad filtreleme |
| EDI Editör | ORDERS/INVOIC/DESADV/ORDRSP D96A ve X12 850/810/856/997 004010 için sekiz sentetik profil; yapısal doğrulama, görsel alan düzenleme, JSON/XML, serileştirme ve eşleme |
| XML Infoset | Namespace URI/prefix, attribute, sıralı mixed content; desteklenen Unicode, boş eleman, declaration ve UTF-8/UTF-16 byte dönüşümü |
| Scheduler ve Şemalar | Interval/beş alanlı cron/timezone, açma-kapama, manuel tetikleme ve geçmiş; eşzamanlı çalışma koruması; sürümlenen JSON alt kümesi/XSD/CSV/EDI şemaları |
| Operasyon ve Yetki | Gerçek dashboard/mesaj/kuyruk verileri, audit arama, partner istatistikleri, yetkili yeniden işleme/veri gösterme, sınırlı toplu işlem, Admin önizlemesi ve varsayılan olarak kapalı onaylı içerik temizleme |
| Arayüz | Türkçe/İngilizce etiketler, kalıcı açık/koyu tema tercihi, responsive çalışma alanları ve gerçek uygulama görüntüleri |

[EDI/XML](docs/phase-iii/EDI_XML.md), [protokoller](docs/phase-iii/PROTOCOLS.md), [eşleme işlemleri](docs/product/MAPPING_RULES.md) ve [bilinen sınırlar](docs/KNOWN_ISSUES.md) uygulanan kapsamı açıklar. Güncel derleme/test/performans/tarayıcı sonuçlarının kaynağı [TEST_REPORT](docs/TEST_REPORT.md) dosyasıdır; kaynak kod varlığı tek başına başarılı kabul testi değildir.

## Yerel çalıştırma

Docker Desktop Linux containers ve Compose gerekir. Host backend geliştirmesi .NET SDK 10.0.402 kullanır. Angular sabit Docker Node 22.22.0 ile derlenir; global Node değiştirilmez.

```powershell
cd C:\Projects\integration-hub
.\scripts\Start.cmd
.\scripts\Status.cmd
```

Eşdeğer Compose başlangıcı:

```powershell
docker compose up --build -d
```

Arayüz: http://localhost:4280 · API sağlık: http://localhost:5180/health · Development OpenAPI: http://localhost:5180/openapi/v1.json

Windows başlatıcıları Docker PATH eksikliğini yalnızca kendi süreçlerinde çözer; PowerShell ilkesi korunur. API, worker, web, PostgreSQL, RabbitMQ, ERP mock ve protokol mock Compose içindedir. Yalnızca API/web loopback portu yayımlar.

Development kullanıcıları admin, developer, operator ve viewer; herkese açık sentetik başlangıç parolası **IntegrationHub!2026_Local**. Bu varsayılanlar Git geçmişinde vardır. İlk kurulumdan önce isteğe bağlı .env ayarları kullanılabilir. DEMO_PASSWORD değişikliği mevcut hash'leri değiştirmez; Admin parola sıfırlamasını kullanın. Production demo hesaplarını ve herkese açık signing-key önekini reddeder; varsayılan production yöneticisi oluşturmaz.

Protokol mock ilk başlangıçta rastgele yerel kimlik bilgileri üretir. AES-256-GCM şifreli dosyalar ve ayrı master-key volume kullanılır; SFTP sağlanan host fingerprint olmadan bağlanmaz. Üretilen anahtar/parolalar Git'e yazılmaz. Protokol veri/secret/key/trust volume'lerini koruyun. Yerel şifreli depo bir KMS/HSM veya genel enterprise credential vault değildir.

```powershell
.\scripts\Stop.cmd
```

Stop kalıcı verileri korur. Production override yalnızca yapılandırma başlangıcıdır; özel sırlar, demo olmayan kullanıcılar, TLS, yedekleme ve operasyon denetimi ayrıca gerekir. Development ortamını internete açmayın.

## Demolar ve doğrulama

[A–F demo rehberi](docs/DEMO_WALKTHROUGH.md): XML sipariş teslimi, EDI eşleme/ERP, SFTP CSV dönüşümü, retry/DLQ kurtarma, gerçek zamanlanmış iş akışı ve SOAP yanıt eşleme.

```powershell
.\scripts\Test.cmd
.\scripts\E2E.cmd
node scripts/phase3-smoke.mjs
node scripts/production-security-check.mjs
```

Yoğun giriş yapan test paketlerini sırayla çalıştırın. Testler sunucunun hız sınırını korur. Container testleri izole yerel kaynaklar kullanır; normal başlangıç/test işlemi proje verilerini sıfırlamaz. GitHub Actions tanımlıdır; gözlemlenmiş uzak CI sonucu olmadan başarılı CI iddiası yoktur.

Küçük yerel ölçüm: izole güncel ortamda 20 istekte API p95 **13,89 ms**; dört eşzamanlı gönderimle sekiz gerçek broker işi **2,193 sn** içinde tamamlandı. Üretim kapasitesi/SLO kanıtı değildir; [ortam ve sonuçlar](docs/phase-v/PERFORMANCE.md).

## Mimari ve sınırlar

```mermaid
flowchart LR
  Browser[Angular] --> Web[Nonroot Nginx]
  Web --> API[API / workflow / scheduler / schema]
  API --> DB[(PostgreSQL ve outbox)]
  Worker[Background worker] --> DB
  Worker --> Broker[RabbitMQ quorum]
  Broker --> Worker
  API --> Mock[Yerel HTTP / SOAP / FTP / SFTP]
  API --> ERP[Sentetik ERP]
  Worker --> ERP
```

Modüler monolit ayrı API/worker süreçleri ve eklemeli migration geçmişleri kullanır. İş akışı 20 saniye, 128 token adımı ve dört eşzamanlı API çalışmasıyla sınırlıdır. Scheduler 90 saniyelik lease, eski lease'in yenisini silmesini engelleyen kontrol ve kaçırılan periyotları birleştirme kullanır; dağıtık uzun süreli orchestration değildir. Broker retry gecikmeleri 10/20 saniye, toplam deneme sayısı üçtür. Tarihsel broker DLQ ve güncel DB dead-letter sayıları farklıdır.

- Sabit yerel profiller vardır; genel harici URL/host veya credential CRUD, WS-Security, FTPS ve binary dosya aktarımı yoktur. FTP şifrelenmemiştir; SFTP host doğrulaması zorunludur.
- XML infoset ayrı bir modeldir; mevcut iş eşleme modeli local-name projeksiyonu kullanmaya devam eder. Kaynak yazımının tüm ayrıntıları, her encoding ve DTD kayıpsız korunmaz.
- Sekiz EDI grameri sentetik alt kümedir; tam standart veya partner sertifikasyonu iddiası yoktur.
- Cron sayısal beş alanlıdır ve 366 günlük arama sınırı vardır. Interval 60–86400 saniyedir. Şema doğrulama tam JSON Schema/XSD uygulaması değildir.
- Retention önizlemesi içerik silmez. Ayrı açılan Admin işlemi en fazla50 onaylı kaydın içeriğini temizler; kimlik/idempotency/audit korunur. Zamanlanmış dosya okuma, arşivleyen ve yeni dosyaları tekilleştiren watcher değildir.
- Maskeleme genel PII/DLP çözümü değildir. ERP mock tekrar önleme kaydı bellektedir; restart boyunca dış sisteme tam bir kez etki garantisi yoktur.
- Bazı sunucu hata mesajları ve veri tanımları İngilizcedir. Üretim yük/erişilebilirlik, OS image CVE, hesap kurtarma/secret rotasyonu ve hosted CI ayrı yayın kapılarıdır.

[Güvenlik incelemesi](docs/phase-iii/SECURITY_REVIEW.md) · [Mimari](docs/ARCHITECTURE.md) · [Yol haritası](docs/ROADMAP.md) · [Yayın hazırlığı](docs/RELEASE_PREPARATION.md)

## Gerçek uygulama görüntüleri

![Eşleme tasarımcısı](screenshots/phase4-mapping-studio.png)
![İş akışı tasarımcısı](screenshots/phase4-workflow-focus.png)
![EDI inceleme](screenshots/phase4-edi-inspector.png)

Görüntüler yerel sentetik uygulamadan alınmıştır. [Phase IV UI raporu](docs/phase-iv/UI_AUDIT.md) incelenen görüntüleri ve gerçek kabul kapsamını açıklar.

## Lisans ve yayın

Apache-2.0 öneridir; nihai karar verilmemiştir ve kaynak kod için lisans hakkı verilmiş sayılmaz. [Lisans önerisini](docs/product/LICENSE_PROPOSAL.md), [bağımlılık yükümlülüklerini](docs/product/DEPENDENCY_LICENSES.md) ve [üçüncü taraf bildirimlerini](THIRD_PARTY_NOTICES.md) inceleyin. ebrudi/integration-hub repository oluşturma, push, görünürlük ve v0.1.0-beta yayını kullanıcı onayına bağlıdır.

## Phase IV kalite ve yayın denetimi

Güncel sonuçların kaynağı [test raporu](docs/TEST_REPORT.md) ve [yayın kapılarıdır](docs/RELEASE_READINESS.md). Önceki473 kontrol/28 ekran görüntüsü Phase III tarihsel sonucudur. Yedi güncel image için kritik/yüksek bulgu yok; kalan riskler SECURITY_AUDIT dosyasında. Python advisory yenilemesi resmi PyPI kaynağından tamamlandı. Sıfır açık veya üretime hazırlık iddiası yoktur.

[Şifreli yedekleme ve izole geri yükleme](docs/phase-iv/BACKUP_RESTORE.md), [yerel TLS/DR örnekleri](docs/phase-iv/PRODUCTION_OPERATIONS.md), [temiz kurulum doğrulaması](docs/phase-iv/CLEAN_INSTALL.md) ve [retention rehberi](docs/phase-iv/RETENTION.md) gerçek kapsamı açıklar. Retention varsayılan olarak kapalıdır; Admin önizlemesi ve süreli açık onayla en fazla50 kaydın içeriği temizlenebilir. Kimlik/idempotency/audit korunur; ana ortamda temizlik testi yapılmaz.

Asenkron credential key-provider için yerel dosya uygulaması vardır; bulut KMS veya otomatik rotasyon kurulmadı. MIT ve Apache-2.0 [karşılaştırıldı](docs/phase-iv/LICENSE_REVIEW.md); öneri Apache-2.0, nihai seçim kullanıcıya aittir. Git author gizliliği, tarama engelleri ve yayın izinleri [kontrol listesinde](docs/GITHUB_PUBLISH_CHECKLIST.md) açıktır. GitHub push/public yayın yapılmadı.
