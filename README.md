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

# Ekran Görüntüleri

<p align="center">
  <img src="https://github.com/user-attachments/assets/78ad0e9a-7d4f-48e2-8d94-995dde80f52b" width="48%" alt="Bilet Radarı Arayüz 1" />
  <img src="https://github.com/user-attachments/assets/0834e9b8-b529-4f6c-9994-66e02342293d" width="48%" alt="Bilet Radarı Arayüz 2" />
</p>

<p align="center">
  <img src="https://github.com/user-attachments/assets/2d1dab46-3bd6-48e8-9e00-3e4c1afe0840" width="48%" alt="Bilet Radarı Sonuçlar 1" />
  <img src="https://github.com/user-attachments/assets/e779ef58-9511-440c-b0aa-d16c1c61faad" width="48%" alt="Bilet Radarı Sonuçlar 2" />
</p>
