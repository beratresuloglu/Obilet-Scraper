# 🎫 Bilet Radarı (Ticket Radar Architecture)

Modern web otomasyonu ve asenkron mesajlaşma kuyrukları kullanılarak geliştirilmiş, belirtilen tarih aralığındaki otobüs seferlerini otomatik tarayan ve bilet bulunduğunda bildiren mikroservis tabanlı bir takip sistemidir.

## 🚀 Kullanılan Teknolojiler (Tech Stack)

* **Backend & Servisler:** C#, .NET 8.0, ASP.NET Core Web API
* **Message Broker:** RabbitMQ (Asenkron kuyruk yönetimi için)
* **Web Scraping & Otomasyon:** Microsoft Playwright (Headless Browser)
* **Veritabanı:** PostgreSQL / Entity Framework Core (Loglama ve geçmiş sonuçlar için)
* **Frontend:** HTML5, CSS3, Vanilla JS (Dinamik UI ve Custom Dropdown)

## ⚙️ Mimari İşleyiş (How It Works)

1. **Web UI:** Kullanıcı başlangıç ve varış şehirlerini, tarih aralığını seçerek tarama isteği gönderir. (Güvenlik kontrolleri: Gemiş tarih engeli, aynı şehir seçimi engeli).
2. **Tracking Service (API):** Arayüzden gelen isteği karşılar ve doğrudan `ticket_queue` adlı RabbitMQ kuyruğuna fırlatır.
3. **Scraper Service (Worker):** Kuyruğu dinleyen arka plan servisidir. Yeni bir mesaj geldiğinde Playwright motorunu başlatır. Sitenin masaüstü versiyonunu simüle ederek reklam duvarlarını (pop-up) asenkron olarak aşar ve hedef seferlerdeki "Koltuk Seç" butonlarının renk statülerini (Kırmızı = Aktif) kontrol eder.
4. **Veri Toplama:** Çekilen sonuçlar eş zamanlı olarak veritabanına kaydedilir ve UI ekranında canlı olarak listelenir.

## 🛠️ Kurulum ve Çalıştırma

1. Projeyi bilgisayarınıza klonlayın:
   ```bash
   git clone [https://github.com/beratresuloglu/Obilet-Scraper.git](https://github.com/beratresuloglu/Obilet-Scraper.git)
2. RabbitMQ sunucunuzun lokalde (localhost) çalıştığından emin olun.

3. Gerekli Playwright sürücülerini yükleyin:
   ```bash
   cd TicketScraper.ScraperService
   dotnet build
   dotnet tool run playwright install

4. Visual Studio üzerinden "Multiple Startup Projects" ayarını yaparak TrackingService ve ScraperService projelerini aynı anda başlatın.
5. Frontend/index.html dosyasını tarayıcınızda açarak sistemi kullanmaya başlayın.
📝 Notlar: 
Bu proje eğitim ve portfolyo amacıyla geliştirilmiştir. Ticari bir veri çekme amacı gütmemektedir. Bot istekleri insani düzeyde tutulmuştur.
