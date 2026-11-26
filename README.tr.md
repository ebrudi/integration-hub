# IntegrationHub

.NET 10, Angular 21, PostgreSQL, RabbitMQ ve ayrı worker ile çalışan yerel B2B entegrasyon çalışma alanı. Yalnızca sentetik veri kullanılır. Ücretli servis etkinleştirilmedi; public push veya yayın yapılmadı. Proje lisansı sahibinin kararını bekliyor.

[English](README.md) · [Gerçek test sonuçları](docs/TEST_REPORT.md) · [API örnekleri](docs/API_EXAMPLES.md) · [Demo](docs/DEMO_WALKTHROUGH.md) · [Sorun giderme](docs/TROUBLESHOOTING.md)

## Uygulanan kapsam

- Dört rol için JWT ve sunucu yetkilendirmesi. Admin kullanıcı oluşturabilir, rol/aktiflik değiştirebilir ve parola sıfırlayabilir. İlgili değişiklikler eski token'ları geçersiz kılar. Development demo hesapları Development dışında oturum açamaz.
- XML/JSON/CSV dönüşümü ve on dört sınırlı eşleme işlemi. array her öğeye göreli kurallar uygular; lookup tam anahtar eşleşmesi yapar. Önizleme ve değiştirilemez sürümler vardır.
- On altı düğüm türü, DAG doğrulaması, sınırlı yürütme ve maskelenmiş inceleme kayıtları.
- Transactional PostgreSQL outbox, RabbitMQ publisher confirm, kalıcı işlemden sonra manual ACK, quorum kuyruklar ve DLQ. Senkron gönderim korunur.
- İki sentetik EDI sipariş profili: ORDERS D96A ve X12 850 004010. Yapısal JSON/XML çıktısı ve modelden serileştirme vardır; tam standart uyumluluğu iddiası yoktur.
- İş ortağı oluşturma/düzenleme/pasifleştirme, eşleme/iş akışı bağlantıları, gerçek mesaj geçmişi ve istatistikler. İki yerel HTTP profilinin bilgileri ve bağlantı testi sunulur.
- Dashboard, mesaj izleme, yetkili tekrar oynatma/veri erişimi, denetim kayıtları ve kısmi Türkçe/İngilizce arayüz.

[Kapsam tablosu](docs/phase-ii/FEATURE_MATRIX.md) uygulanan sınırları açıklar. Son kabul durumu [TEST_REPORT](docs/TEST_REPORT.md) içindedir. Kaynak/hedef ağaç düzenleme ve eşleme içe/dışa aktarma arayüzünün son tarayıcı doğrulaması sürüyor; kaynak kod varlığı başarılı tarayıcı testi anlamına gelmez.

## Yerel çalıştırma

Docker Desktop Linux containers ve Compose gerekir. Host testleri .NET SDK 10 kullanır. Angular sabit Docker Node 22.22.0 ile derlenir; global Node değiştirilmez.

```powershell
cd C:\Projects\integration-hub
.\scripts\Start.cmd
.\scripts\Status.cmd
```

Arayüz: http://localhost:4280 · API sağlık: http://localhost:5180/health

.cmd başlatıcıları Docker PATH eksikliğini yalnızca kendi süreçlerinde çözer. PowerShell ilkesi değiştirilmez veya aşılmaz. Web/API loopback'e bağlıdır; diğer servisler Compose ağı içindedir.

Development kullanıcıları: admin, developer, operator, viewer. Herkese açık sentetik başlangıç parolası: `IntegrationHub!2026_Local`. Bu varsayılanlar Git geçmişinde vardır; özel üretim kimlik bilgileri değildir. İlk kurulumdan önce .env.example dosyasını .env olarak kopyalamak mümkündür. DEMO_PASSWORD değişikliği kayıtlı hash'leri değiştirmez; Admin parola sıfırlamasını kullanın. Development dışında herkese açık signing-key öneki ve demo hesapları reddedilir. Üretim dağıtımı ayrıca hazırlanmalıdır.

```powershell
.\scripts\Stop.cmd
```

Stop kalıcı volume'leri korur. Sorun çözmek için veritabanı/broker verisini silmeyin.

## Demo ve doğrulama

[Demo rehberi](docs/DEMO_WALKTHROUGH.md), [eşleme işlemleri](docs/product/MAPPING_RULES.md), [EDI sınırları](docs/edi/PROFILES.md) ve [API örnekleri](docs/API_EXAMPLES.md) ile ilerleyin.

```powershell
.\scripts\Test.cmd
.\scripts\E2E.cmd
node scripts/smoke.mjs
```

Yerel regresyon: 199 backend birim, 7 gerçek container entegrasyon, 11 frontend birim ve 13 Chrome E2E testi başarılıdır. API/güvenlik/runtime kontrolleri ve açık sınırlar [TEST_REPORT](docs/TEST_REPORT.md) içindedir. Uzak CI/public release sonucu iddia edilmez.

![İş akışı tasarımcısı](screenshots/workflow-designer.png)
![EDI inceleme](screenshots/edi-inspector.png)

## Açık sınırlar

İş akışı in-process DAG'dır: 20 saniye, 128 adım ve süreç başına dört eşzamanlı çalıştırma. Dağıtık uzun süreli orchestration değildir. Broker retry gecikmeleri 10/20 saniye ve toplam üç denemedir. Güncel DB DLQ ile tarihsel broker DLQ ayrı sayılır. BasicGet polling nedeniyle worker çalışırken consumer sayısı sıfır olabilir.

ERP mock tekrar önleme kayıtları bellektedir; restart ile kaybolur. Dış sisteme tam bir kez etki garantisi yoktur. XML namespace URI/prefix sadakati, mixed content ve genel empty-array round trip sınırlıdır. SOAP, FTP/SFTP, altı ek EDI ailesi, genel düzenlenebilir connector/secret registry, tam yerelleştirme, SSO ve üretim operasyonları ertelenmiştir.

[Bilinen sınırlar](docs/KNOWN_ISSUES.md) · [Güvenlik incelemesi](docs/security/PHASE_II_REVIEW.md) · [Mimari](docs/ARCHITECTURE.md)

## Lisans

Son proje lisansı sahibinin onayını bekler; açık kaynak lisans hakkı verilmiş sayılmaz. [Üçüncü taraf bildirimleri](THIRD_PARTY_NOTICES.md) bağımlılık yükümlülüklerini korur. Public push/yayın veya lisans seçimi yapılmadı.
