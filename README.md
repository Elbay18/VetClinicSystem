# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

Bu projede ASP.NET Core MVC (.NET 10), Entity Framework Core ve ASP.NET Core Identity kullanarak veteriner kliniklerinin, hekimlerin, evcil hayvanların, aşı geçmişlerinin ve randevuların yönetileceği bir web uygulaması geliştireceğiz. Sistemde ayrıca LINQ tabanlı REST API rapor/sorgu uçları ve yapay zekâ asistanlarının çağırabileceği yetkili bir MCP (Model Context Protocol) sunucusu yer alacaktır.
## Örnek Test Kullanıcıları
* **Yönetici (Admin):** `admin@vetclinic.local` / `Admin123!`
* **Hasta Sahibi (Owner):** `sahip@vetclinic.local` / `Owner123!`

## Temel Kullanım Senaryoları
1. Uygulamayı `http://localhost:5055` adresinde başlatıp giriş yapma.
2. Hasta (evcil hayvan) kaydı oluşturma ve aşı geçmişini görüntüleme.
3. Randevu planlama, durum güncelleme ve klinik rapor/API/MCP akışlarını kontrol etme.