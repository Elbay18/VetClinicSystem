# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci Numarası:** `B241210565`
* **Adı Soyadı:** Elbay Mammadov
* **Ders Grubu:** `1B`
* **GitHub Bağlantısı:** `https://github.com/Elbay18/VetClinicSystem`

---

## Rapor

### 1. Proje Tanıtımı

Veteriner Kliniği Randevu ve Hasta Takip Sistemi, ASP.NET Core MVC (.NET 10), Entity Framework Core ve ASP.NET Core Identity kullanılarak geliştirilmiş bir web uygulamasıdır. Sistem; veteriner kliniklerinin, hekimlerin, evcil hayvanların, aşı geçmişlerinin ve randevuların yönetimini tek bir iş mantığı katmanı (`ClinicDomainService`) üzerinden yürütür; aynı zamanda LINQ tabanlı REST API rapor/sorgu uçları ve kimlik doğrulamalı bir MCP (Model Context Protocol) sunucusu (`/mcp`) sunar.

Uygulamayı çalıştırmak için `.NET 10 SDK` kurulu bir ortamda `VetClinicSystem` klasörüne geçipcd C:\Users\user\Desktop\VetKlinikProje\VetClinicSystem dotnet run --urls "http://localhost:5055"
 komutunu çalıştırmak yeterlidir. Uygulama `http://localhost:5055` üzerinden açılır; veritabanı olarak SQLite (`vetclinic.db`) kullanılır ve gerekirse `dotnet ef database update` ile migration'lar uygulanabilir.

#### Örnek Test Kullanıcıları ve Roller
* **Yönetici (Admin): `B241210565@sakarya.edu.tr` — Tüm kayıtları, veterinerleri, hizmetleri ve randevuları yönetir.
* **Veterinerler:** Kendi randevularını onaylar veya reddeder ve muayene notu girer.
* **Üye (Hasta Sahibi):  Kayıt olup yalnızca kendi evcil hayvanlarını ve randevularını yönetir; başka kullanıcının kaydına ID değiştirerek erişmesi engellenmiştir.

Tüm temel varlıklarda CRUD işlemleri ile istemci ve sunucu taraflı doğrulamalar aktiftir. Evcil hayvan kayıtlarında fotoğraf yükleme, değiştirme ve silme işlemlerinde uzantı ve 5 MB boyut sınırı kontrol edilir, dosyalar `Guid` adıyla `wwwroot/uploads/pets/` altına kaydedilir ve kaldırıldığında/değiştirildiğinde diskten silinir.

MCP Sunucusu ve Araçları (/mcp)
Uygulama, /mcp uç noktasında yetkilendirmeli (.RequireAuthorization()) bir MCP sunucusu barındırır. Araçlar iş kurallarını ClinicDomainService üzerinden işletir ve oturum açan kullanıcının yetki/veri sınırlarına göre çalışır:

uygun_saatler: Seçilen hizmet ve tarih için uygun veteriner hekim ve boş randevu saatlerini listeler.

asi_takvimi: Yetkili olunan evcil hayvanın geçmiş ve yaklaşan aşı kayıtlarını döndürür.

randevu_olustur: Mesai saati ve çakışma kontrollerinden sonra uygun saatte Pending durumunda randevu oluşturur; uygunsuzluk durumunda sebebini açıklar.

---

### 2. Veritabanı Modeli ve ER Diyagramı

SQLite (`vetclinic.db`) ve Entity Framework Core üzerinde Identity kullanıcı/rol tablolarıyla birlikte klinik, veteriner hekim, hizmet, evcil hayvan, aşı kaydı ve randevu tabloları yer alır.

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahip olur"
    ApplicationUser ||--o{ Appointment : "olusturur"
    Pet ||--o{ VaccineRecord : "asi kayitlari"
    Pet ||--o{ Appointment : "muayene randevulari"
    Veterinarian ||--o{ Appointment : "randevulari yonetir"
    ServiceItem ||--o{ Appointment : "hizmet kapsami"
    Clinic ||--o{ Veterinarian : "calisir"
    Clinic ||--o{ ServiceItem : "sunar"

    ApplicationUser {
        string Id PK
        string UserName
        string Email
    }

    Clinic {
        int Id PK
        string Name
        string Address
    }

    Veterinarian {
        int Id PK
        int ClinicId FK
        string FullName
        string Specialization
        string LicenseNumber
        bool IsAvailable
    }

    ServiceItem {
        int Id PK
        int ClinicId FK
        string Name
        string Category
        int DurationMinutes
        decimal Price
    }

    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        double Weight
        string ChipNumber
        string PhotoPath
    }

    VaccineRecord {
        int Id PK
        int PetId FK
        string VaccineName
        datetime AppliedDate
        datetime NextDueDate
    }

    Appointment {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceItemId FK
        datetime AppointmentDate
        string Status
        string Notes
    }

<img width="1552" height="446" alt="Ekran şəkli 2026-12-16 193505" src="https://github.com/user-attachments/assets/99e32a1d-b205-415f-8573-ceb10422ea50" />
<img width="1917" height="1008" alt="Ekran şəkli 2026-12-17 173511" src="https://github.com/user-attachments/assets/ec3cbb44-e84b-4b3c-9c51-f0058e8c0743" />
<img width="1917" height="811" alt="Ekran şəkli 2026-12-17 173453" src="https://github.com/user-attachments/assets/8638f75a-bcd6-4dcc-983d-58e543178a12" />
<img width="1917" height="980" alt="Ekran şəkli 2026-12-17 173448" src="https://github.com/user-attachments/assets/f760cfe7-7e8e-4986-a5ca-d946c69051c2" />
<img width="1913" height="1012" alt="Ekran şəkli 2026-12-17 173436" src="https://github.com/user-attachments/assets/d6023336-c850-4b26-85d7-36b500a04863" />
<img width="1565" height="1051" alt="Ekran şəkli 2026-12-16 193619" src="https://github.com/user-attachments/assets/d030aff2-3649-4307-8576-89dcfbee362f" />
<img width="1546" height="561" alt="Ekran şəkli 2026-12-16 193521" src="https://github.com/user-attachments/assets/6ec7734c-07a8-4cd8-b9cd-d5d475be484f" />
