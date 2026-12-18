# VetClinic — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

**Öğrenci Numarası:** G191210033
**Adı Soyadı:** Mazhar Furkan Çelebi
**Ders Grubu:** 2. Öğretim A Grubu
**GitHub:** https://github.com/infectraus/VetClinic

---

## 1. Proje Tanıtımı

VetClinic, ASP.NET Core MVC (.NET 10) ile geliştirilmiş bir **Veteriner Kliniği
Randevu ve Hasta Takip Sistemi**dir. Sistem; kliniğin sunduğu hizmetleri,
veteriner hekimlerin uzmanlık alanlarını ve müsaitlik saatlerini, hayvan
sahiplerinin evcil hayvanlarını ve aşı geçmişlerini, ve randevu/muayene süreçlerini
tek bir uygulama üzerinden yönetir.

Üç ayrı erişim yolu aynı iş kuralı (servis) katmanını paylaşır:

- **MVC arayüzü** (Razor Views + Bootstrap 5 + jQuery) — insan kullanıcılar için,
- **REST API** (`/api/...`) — dış sistemler/raporlama için,
- **MCP sunucusu** (`/mcp`) — bir yapay zekâ asistanının (Claude Desktop, VS Code,
  MCP Inspector vb.) uygulamanın verilerini sorgulayıp randevu oluşturabilmesi için.

Üçü de `IAppointmentService` arayüzü üzerinden aynı çakışma kontrolü, yetkilendirme
ve iş kurallarını kullanır; mantık tek bir yerde yazılıdır.

### Roller

| Rol | Açıklama |
|---|---|
| **Admin** | Hizmet/Veteriner/Uzmanlık/Çalışma Saatleri yönetimi, tüm randevuları onaylar/reddeder. |
| **Vet** | Kendi randevularını onaylar/reddeder/tamamlar, muayene notu yazar. |
| **Member** | Üye olur, evcil hayvan ekler, aşı kaydı tutar, randevu alır/iptal eder. |

**Varsayılan admin hesabı** (appsettings.json → `AdminAccount`): `G191210033@sakarya.edu.tr` / `sau`

### Kurulum ve Çalıştırma

```bash
cd VetClinic
dotnet restore
dotnet run
```

Uygulama ilk açılışta veritabanını (SQLite, `VetClinic.db`) migration'larla oluşturur,
rolleri + admin hesabını + varsayılan çalışma saatlerini + birkaç örnek hizmet/veteriner
kaydını otomatik ekler (`Data/IdentitySeed.cs`, `Data/WorkingHoursSeed.cs`, `Data/DemoDataSeed.cs`).
Tarayıcıda `http://localhost:5163` adresinden erişilebilir.

---

## 2. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    APPLICATIONUSER ||--o{ PET : owns
    APPLICATIONUSER ||--o| VET : "linked account (optional)"
    PET ||--o{ VACCINATION : has
    PET ||--o{ APPOINTMENT : "booked for"
    SERVICE ||--o{ APPOINTMENT : "performed in"
    VET ||--o{ APPOINTMENT : handles
    VET }o--o{ SERVICE : provides
    VET }o--o{ SPECIALTY : has
    VET ||--o{ AVAILABILITY : "weekly schedule"
    APPOINTMENT ||--o| EXAMINATIONNOTE : "has note"

    APPLICATIONUSER {
        string Id PK
        string Email
        string FirstName
        string LastName
    }
    PET {
        int Id PK
        string Name
        int Species
        string Breed
        int Gender
        date DateOfBirth
        decimal Weight
        string PhotoPath
        string OwnerId FK
    }
    VACCINATION {
        int Id PK
        int PetId FK
        string VaccineName
        date DateGiven
        date NextDoseDate
    }
    SERVICE {
        int Id PK
        string Name
        int DurationMinutes
        decimal Price
        bool IsActive
    }
    VET {
        int Id PK
        string FirstName
        string LastName
        string Title
        bool IsActive
        string UserId FK
    }
    SPECIALTY {
        int Id PK
        string Name
    }
    AVAILABILITY {
        int Id PK
        int VetId FK
        int Day
        time StartTime
        time EndTime
    }
    APPOINTMENT {
        int Id PK
        int PetId FK
        int ServiceId FK
        int VetId FK
        datetime StartTime
        datetime EndTime
        int Status
    }
    EXAMINATIONNOTE {
        int Id PK
        int AppointmentId FK
        string Diagnosis
        string Treatment
    }
```

`WorkingHours` tablosu (klinik çalışma saatleri, günlük tek kayıt) herhangi bir
foreign key ile ilişkili değildir, bu yüzden diyagrama dahil edilmedi.

---

## 3. Ekran Görüntüleri

| Ana Sayfa | Giriş |
|---|---|
| ![Home](docs/screenshots/home.png) | ![Login](docs/screenshots/login.png) |

| Admin Paneli | Veteriner Listesi |
|---|---|
| ![Admin Panel](docs/screenshots/admin_panel.png) | ![Vets](docs/screenshots/admin_vet.png) |

---

## 4. REST API

Tüm uçlar DTO döner (entity değil) ve HTTP durum kodlarını doğru kullanır
(200/201/204/400/401/403/404/409). Kimlik doğrulama: MVC çerezi ya da
`POST /api/auth/login` ile alınan Bearer token.

| Uç | Açıklama |
|---|---|
| `GET /api/services` | Aktif hizmetleri listeler (filtre: search, minPrice, maxPrice, maxDuration) |
| `GET /api/vets` | Aktif veterinerleri listeler (filtre: search, serviceId, specialty) |
| `GET /api/vets/{id}/available-slots?serviceId=&date=` | Tek bir veterinerin o günkü boş saatleri |
| `GET /api/services/{id}/available-vets?date=` | **(LINQ filtreleme örneği)** Bir hizmet için o gün uygun olan tüm veterinerler + saatleri |
| `GET/POST /api/appointments` | Randevu listeleme/oluşturma; `/approve`, `/reject`, `/complete`, `/cancel`, `/examination-note` alt uçları |
| `GET /api/vaccinations?petId=` veya `?days=` | Bir evcil hayvanın tam aşı geçmişi, ya da yaklaşan/geciken aşılar |
| `GET /api/reports/revenue-by-service` | **(LINQ GroupBy örneği)** Hizmet türüne göre randevu sayısı ve ciro (Admin) |

### Örnek istek/cevap

**`GET /api/services/1/available-vets?date=2026-12-21`**

```json
[
  {
    "vetId": 1,
    "vetName": "DVM Ayse Yilmaz",
    "availableTimes": ["09:00", "09:15", "09:30", "10:00", "13:00", "13:15"]
  },
  {
    "vetId": 2,
    "vetName": "DVM Mehmet Demir",
    "availableTimes": ["09:00", "09:30", "10:00", "13:00"]
  }
]
```

**`GET /api/reports/revenue-by-service`** (Admin, Bearer token ile)

```json
[
  { "serviceId": 1, "serviceName": "General Checkup", "appointmentCount": 12, "totalRevenue": 4200.0 },
  { "serviceId": 4, "serviceName": "Dental Care", "appointmentCount": 3, "totalRevenue": 2400.0 }
]
```

**`POST /api/appointments`** (Member, Bearer token ile)

İstek gövdesi:
```json
{ "petId": 2, "serviceId": 1, "vetId": 1, "start": "2026-12-21T09:00:00", "memberNote": "Annual checkup" }
```

Cevap (`201 Created`):
```json
{
  "id": 7, "petId": 2, "petName": "Pamuk", "serviceId": 1, "serviceName": "General Checkup",
  "vetId": 1, "vetName": "DVM Ayse Yilmaz", "start": "2026-12-21T09:00:00", "end": "2026-12-21T09:30:00",
  "status": "Pending", "memberNote": "Annual checkup", "rejectionReason": null
}
```

---

## 5. MCP Sunucusu

`/mcp` ucu Bearer token ile korunur (aynı `POST /api/auth/login` ile alınan token).
Tüm araçlar `IAppointmentService` üzerinden çalışır ve yalnızca giriş yapan
kullanıcının kendi verisini döner.

| Araç | Tür | Açıklama |
|---|---|---|
| `available_slots(vetId, serviceId, date)` | okuma | Belirli bir veterinerin o günkü boş saatleri |
| `available_vets(serviceId, date)` | okuma | Bir hizmet için o gün uygun olan tüm veterinerler + saatleri |
| `my_appointments(status?)` | okuma | Üyenin kendi randevuları |
| `vaccination_schedule(days?)` | okuma | Üyenin tüm hayvanlarının yaklaşan/geciken aşıları |
| `pet_vaccination_history(petName)` | okuma | **"Pamuk'un bir sonraki aşısı ne zaman?"** — belirli bir hayvanın adına göre tam aşı geçmişi |
| `create_appointment(petId, serviceId, vetId, start, memberNote?)` | **yazma** | "Bekliyor" durumunda randevu oluşturur |
| `cancel_appointment(appointmentId)` | **yazma** | Üyenin kendi randevusunu iptal eder |

### MCP Inspector ile test

```bash
npx @modelcontextprotocol/inspector
```

Inspector açıldığında "Add Servers" ile yeni bir sunucu eklenir: Transport
**Streamable HTTP**, URL `http://localhost:5163/mcp`; Custom Headers kısmına
`Authorization: Bearer <token>` eklenir (`POST /api/auth/login` ile alınan
`accessToken`). Bağlandıktan sonra **Tools** sekmesinde 7 aracın tümü listelenir
ve her biri doğrudan Inspector üzerinden çalıştırılıp test edilebilir — bu proje
geliştirilirken `pet_vaccination_history`, `my_appointments`, `available_vets`
dahil tüm araçlar bu şekilde MCP Inspector ile manuel olarak doğrulanmıştır.

---

## 6. Yetkilendirme Notları

- Her sorgu oturumdaki kullanıcının Id'si ile filtrelenir (`Pet.OwnerId == userId`,
  `Vet.UserId == userId` vb.); adres çubuğunda id değiştirmek başka bir üyenin
  verisine erişim sağlamaz — bulunamadı (404) döner.
- `[Authorize(Roles = ...)]` ile MVC, Area ve API uçlarında rol bazlı erişim kısıtlaması vardır.
- Randevu geçmişi korunur: ilişkili randevusu olan Pet/Service/Vet silinemez, yalnızca pasife alınabilir.

---

## 7. Kullanılan Teknolojiler

ASP.NET Core MVC (.NET 10), C#, Entity Framework Core (Code-First + Migrations) + SQLite,
LINQ, ASP.NET Core Identity, ModelContextProtocol.AspNetCore, Bootstrap 5, HTML5/CSS3/JavaScript/jQuery.
