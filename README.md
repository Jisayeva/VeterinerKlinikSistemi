# Veteriner Klinik Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | b241210563 |
| **Ad Soyad** | Zhala Isayeva |
| **Ders Grubu** | 1. Öğretim B Grubu |
| **GitHub** | https://github.com/Jisayeva/VeterinerKlinikSistemi |

Web Programlama dersi 2026-2027 Güz dönemi proje ödevi.

---

## 1. Projenin Tanıtımı

Bu proje, veteriner kliniklerinin hizmetlerini, hekimlerini, hayvan sahiplerinin evcil hayvanlarını, aşı geçmişini ve randevularını yönetmek için geliştirilmiş bir **ASP.NET Core MVC** web uygulamasıdır. Uygulama ayrıca işlevlerini bir yapay zekâ asistanının çağırabileceği araçlar olarak sunan bir **MCP (Model Context Protocol) sunucusu** içerir.

### Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- PostgreSQL (Npgsql), Entity Framework Core (Code First, Migration), LINQ
- ASP.NET Core Identity (rol bazlı yetkilendirme)
- ModelContextProtocol.AspNetCore 2.4.1 (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery, jQuery Validation

### Roller ve Yetkiler

| Rol | Yapabildikleri |
|---|---|
| **SuperAdmin / ClinicAdmin** (Admin) | Hizmet ve veteriner yönetimi (ekleme, düzenleme, silme/pasife alma), tüm randevuları görme, randevu onaylama/reddetme, aşı kaydı yönetimi, muayene kaydı |
| **Veterinarian** | Yalnızca kendi randevularını görme, onaylama/reddetme, tamamlama, muayene notu girme, aşı kaydı girme |
| **Member** (Hayvan sahibi) | Kayıt olma, evcil hayvan ekleme/düzenleme/silme, randevu alma ve iptal etme, kendi hayvanlarının aşı ve muayene kayıtlarını görme |

Yeni kayıt olan her kullanıcı varsayılan olarak **Member** rolünü alır.

### Özellikler

- **Hizmet yönetimi:** Ad, açıklama, süre (dakika) ve ücret tanımlanır. Randevusu olan bir hizmet silinmez, pasife alınır.
- **Veteriner yönetimi:** Admin, veteriner hesabı oluşturur; uzmanlık alanı, sicil no ve mesai saatleri tanımlanır. Silme işlemi ilgili klinikte pasife alma olarak çalışır.
- **Evcil hayvan:** Tür, ırk, doğum tarihi ve kilo tutulur. Randevusu veya aşısı olan hayvan silinemez.
- **Aşı takibi:** Aşı adı, yapıldığı tarih, sonraki doz tarihi ve not.
- **Randevu sistemi:** Üye; hayvanını, hizmeti ve hekimi seçerek randevu alır. Sistem şunları kontrol eder:
  - Hayvanın giriş yapan üyeye ait olması
  - Hekimin mesai saatleri (başlangıç ve **hizmet süresi dahil bitiş** saati)
  - Geçmiş tarihe randevu alınamaması
  - Hekimin diğer randevularıyla **süre dahil çakışma** olmaması
- **Onay mekanizması:** Randevu **Bekliyor** durumunda oluşur. Admin veya ilgili veteriner onaylar ya da reddeder.
- **Muayene notu:** Tamamlanan her randevu için hekim tanı, tedavi, reçete ve kontrol tarihi girer.
- **Doğrulama:** Hem istemci tarafında (jQuery Validation) hem sunucu tarafında (DataAnnotations ve özel kurallar).

### Randevu Durum Akışı

```
Bekliyor ──► Onaylandı ──► Tamamlandı ──► (Muayene kaydı)
   │             │
   ▼             ▼
Reddedildi    İptal Edildi
```

Üye, **Bekliyor** veya **Onaylandı** durumundaki kendi randevusunu iptal edebilir. Diğer geçişleri admin veya ilgili veteriner yapar.

### Yetkilendirme (Başka Üyenin Verisine Erişim Engeli)

- Evcil hayvan düzenleme/silme işlemlerinde kayıt sahibi kontrol edilir, değilse `403 Forbid` döner.
- Randevu listesi role göre filtrelenir. Üye yalnızca kendi hayvanlarının randevularını görür, veteriner yalnızca kendi randevularını görür.
- Randevu iptali ve muayene kaydı görüntüleme işlemlerinde sahiplik kontrol edilir.
- Randevu oluştururken hayvanın giriş yapan kullanıcıya ait olduğu serviste doğrulanır.
- REST API ve MCP araçları yalnızca giriş yapmış üyenin kendi verisini döndürür.

### Hazır Hesaplar (Demo)

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | b241210563@sakarya.edu.tr | sau |
| Veteriner | vet@veteriner.com | Vet123 |
| Üye | uye@veteriner.com | Member123 |

Şifreler `appsettings` / user-secrets içindeki `SeedSettings` anahtarlarıyla değiştirilebilir.

---

## 2. Kurulum

**Gereksinimler:** .NET 10 SDK, PostgreSQL

```bash
git clone https://github.com/Jisayeva/VeterinerKlinikSistemi.git
cd VeterinerKlinikSistemi

# Bağlantı dizesi depoda tutulmaz, user-secrets ile verilir
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=VeterinerKlinik;Username=postgres;Password=<PAROLA>"

# Veritabanını oluştur (Development ortamında uygulama açılışında da otomatik uygulanır)
dotnet ef database update

dotnet run
```

Uygulama açılışında roller, örnek klinik, örnek hizmetler ve demo kullanıcılar otomatik oluşturulur (`DbInitializer`).

---

## 3. Veritabanı Modeli (ER Diyagramı)

Veritabanı **Code First** yaklaşımıyla EF Core Migration ile oluşturulur. Identity tabloları (`AspNetUsers`, `AspNetRoles` vb.) ek olarak bulunur. Aşağıdaki diyagramda kullanıcı varlığı `ApplicationUser` olarak gösterilmiştir.

```mermaid
erDiagram
    ApplicationUser ||--o{ ClinicMembership : "klinik üyelikleri"
    Clinic ||--o{ ClinicMembership : "personel"
    ApplicationUser ||--o| Veterinarian : "veteriner profili"
    ApplicationUser ||--o{ Pet : "sahibi"
    Clinic ||--o{ Service : "sunar"
    Pet ||--o{ Vaccination : "aşı kayıtları"
    Clinic |o--o{ Vaccination : "uygulandığı klinik"
    Clinic ||--o{ Appointment : "randevular"
    Pet ||--o{ Appointment : "hayvan"
    Veterinarian ||--o{ Appointment : "hekim"
    Service ||--o{ Appointment : "hizmet"
    Appointment ||--o| ExaminationRecord : "muayene notu"
    Clinic ||--o{ ExaminationRecord : "klinik"

    ApplicationUser {
        string Id PK
        string FirstName
        string LastName
        string Email
        string PhoneNumber
        datetime CreatedAt
    }
    Clinic {
        int Id PK
        string Name
        string Address
        string PhoneNumber
        string WorkingHours
        bool IsActive
        datetime CreatedAt
    }
    ClinicMembership {
        int Id PK
        string UserId FK
        int ClinicId FK
        int Role "ClinicAdmin=1, Veterinarian=2"
        bool IsActive
        timespan WorkStartTime
        timespan WorkEndTime
        datetime AssignedAt
    }
    Veterinarian {
        int Id PK
        string UserId FK "benzersiz"
        string Specialization
        string LicenseNumber
        string Biography
        bool IsActive
    }
    Service {
        int Id PK
        int ClinicId FK
        string Name
        string Description
        decimal Price
        int DurationMinutes
        bool IsActive
    }
    Pet {
        int Id PK
        string OwnerUserId FK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal WeightKg
        string PhotoUrl
        datetime CreatedAt
    }
    Vaccination {
        int Id PK
        int PetId FK
        int ClinicId FK "boş olabilir"
        string VaccineName
        datetime AdministeredDate
        datetime NextDueDate
        string Notes
    }
    Appointment {
        int Id PK
        int ClinicId FK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        datetime AppointmentDate "UTC"
        datetime EndDate "UTC"
        int Status "1-5"
        string OwnerNotes
        datetime CreatedAt
    }
    ExaminationRecord {
        int Id PK
        int ClinicId FK
        int AppointmentId FK "benzersiz"
        string Diagnosis
        string Treatment
        string Prescription
        datetime FollowUpDate
        datetime CreatedAt
    }
```

### Önemli Tasarım Kararları

- **`ClinicMembership`:** Bir kullanıcının bir klinikteki rolünü (ClinicAdmin/Veterinarian), aktiflik durumunu ve mesai saatlerini tutar. (UserId, ClinicId) çifti benzersizdir.
- **`Appointment.EndDate`:** Başlangıç saati ile hizmet süresinden hesaplanıp saklanır. Çakışma kontrolü `AppointmentDate < yeniBitiş && EndDate > yeniBaşlangıç` koşuluyla yapılır.
- **Saat dilimi:** Tüm tarih/saatler veritabanında **UTC** tutulur, ekranda **Europe/Istanbul** saatine çevrilir.
- **Silme davranışı:** İlişkilerin çoğu `Restrict`'tir, zincirleme veri kaybı olmaz. Klinik silinirse aşı kaydındaki klinik alanı boşalır (`SetNull`).
- **`ExaminationRecord.AppointmentId`:** Benzersiz indeks vardır, her randevuya en fazla bir muayene kaydı girilir (1-1).
- **Mimari:** İş kuralları servis katmanındadır. `AppointmentService` randevu oluşturma kurallarını, `ClinicQueryService` listeleme ve sorgu işlemlerini içerir. MVC, REST API ve MCP aynı servisleri kullanır.

---

## 4. Ekran Görüntüleri

### Genel

**Ana sayfa (üye girişi)**

![Ana sayfa](docs/screenshots/01-anasayfa.png)

**Hizmetler ve veteriner hekimler**

![Hizmetler ve hekimler](docs/screenshots/02-hizmetler-ve-hekimler.png)

**Kayıt ve giriş**

![Kayıt ve giriş](docs/screenshots/03-kayit-giris.png)

### Üye (Hayvan Sahibi)

**Evcil hayvanlarım**

![Evcil hayvanlar](docs/screenshots/04-evcil-hayvanlar.png)

**Randevu alma**

![Randevu al](docs/screenshots/05-randevu-al.png)

**Aşı takibi**

![Aşı takibi](docs/screenshots/08-asi-takibi.png)

### Veteriner

**Randevu listesi**

![Randevu listesi](docs/screenshots/06-randevu-listesi.png)

**Muayene kaydı**

![Muayene kaydı](docs/screenshots/07-muayene-kaydi.png)

### Admin Paneli

**Hizmet yönetimi**

![Hizmet yönetimi](docs/screenshots/09-admin-hizmetler.png)

**Veteriner yönetimi**

![Veteriner yönetimi](docs/screenshots/10-admin-veterinerler.png)

---

## 5. REST API

Temel adres: `/api/clinic`. Tüm uçlar **DTO** döndürür, entity döndürmez. Sorgular **LINQ** ile veritabanında filtrelenir. Kimlik doğrulama uygulamanın oturum çerezidir.

| Metot | Uç | Yetki | Açıklama | Durum Kodları |
|---|---|---|---|---|
| GET | `/api/clinic/services?clinicId=1` | Herkes | Aktif hizmetler (isteğe bağlı klinik filtresi) | 200 |
| GET | `/api/clinic/veterinarians?clinicId=1` | Herkes | Aktif veterinerler, uzmanlık ve mesai saatleri | 200 |
| GET | `/api/clinic/vaccinations/upcoming?days=30` | Member | Giriş yapan üyenin hayvanlarının yaklaşan aşıları | 200, 400 (`days` 1-365 dışında), 401, 403 |
| GET | `/api/clinic/appointments/my` | Member | Giriş yapan üyenin randevuları | 200, 401, 403 |

### Örnek 1: Hizmetler

```http
GET https://localhost:7053/api/clinic/services
```

```json
[
  {
    "id": 3,
    "clinicId": 1,
    "clinicName": "Merkez Veteriner Kliniği",
    "name": "Diş Bakımı ve Temizliği",
    "description": null,
    "durationMinutes": 50,
    "price": 1250.00
  },
  {
    "id": 1,
    "clinicId": 1,
    "clinicName": "Merkez Veteriner Kliniği",
    "name": "Genel Muayene",
    "description": null,
    "durationMinutes": 30,
    "price": 500.00
  },
  {
    "id": 2,
    "clinicId": 1,
    "clinicName": "Merkez Veteriner Kliniği",
    "name": "Karma Aşı Uygulaması",
    "description": null,
    "durationMinutes": 20,
    "price": 750.00
  }
]
```

### Örnek 2: Veterinerler

```http
GET https://localhost:7053/api/clinic/veterinarians
```

```json
[
  {
    "id": 3,
    "clinicId": 1,
    "clinicName": "Merkez Veteriner Kliniği",
    "fullName": "Dr. Aylin Demir",
    "specialization": "Cerrahi",
    "workStartTime": "09:00",
    "workEndTime": "18:00"
  },
  {
    "id": 2,
    "clinicId": 1,
    "clinicName": "Merkez Veteriner Kliniği",
    "fullName": "Dr. Deniz Kaya",
    "specialization": "Genel Veteriner Hekim",
    "workStartTime": "09:00",
    "workEndTime": "17:00"
  },
  {
    "id": 1,
    "clinicId": 1,
    "clinicName": "Merkez Veteriner Kliniği",
    "fullName": "Dr. Hasan Ali",
    "specialization": "Cerrahi ve İç Hastalıkları",
    "workStartTime": "09:00",
    "workEndTime": "18:00"
  }
]
```

### Örnek 3: Yaklaşan aşılar (üye girişi gerekir)

```http
GET https://localhost:7053/api/clinic/vaccinations/upcoming?days=30
```

```json
[
  {
    "id": 2,
    "petId": 2,
    "petName": "Lili",
    "vaccineName": "Kuduz",
    "administeredDate": "2026-12-18T00:00:00Z",
    "nextDueDate": "2026-12-20T00:00:00Z",
    "clinicName": "Merkez Veteriner Kliniği"
  }
]
```

Geçersiz gün sayısı (`?days=999`) için `400 Bad Request` ve "Gün sayısı 1 ile 365 arasında olmalıdır." mesajı döner.

---

## 6. MCP (Model Context Protocol) Sunucusu

Uygulama, `ModelContextProtocol.AspNetCore` paketiyle **`/mcp`** adresinde bir MCP sunucusu sunar (Streamable HTTP, stateless).

- Uç `RequireAuthorization()` ile **yetkilendirmeye tabidir**. Giriş yapmamış istekler reddedilir.
- Üyeye özel araçlar (`create_appointment`, `get_upcoming_vaccinations`) kullanıcıyı oturumdan alır ve **yalnızca o üyenin verisiyle** çalışır.
- Randevu oluşturma, MVC sayfasıyla **aynı `AppointmentService`** üzerinden yapılır. Çakışma veya mesai dışı durumda neden açıklanır.

### Araçlar

| Araç | Parametreler | Tür | Açıklama |
|---|---|---|---|
| `get_active_services` | `clinicId?` | Okuma | Aktif hizmetleri, sürelerini ve ücretlerini listeler |
| `get_active_veterinarians` | `clinicId?` | Okuma | Aktif hekimleri, uzmanlıklarını ve çalışma saatlerini listeler |
| `get_available_slots` | `serviceId`, `date` (YYYY-MM-DD), `clinicId?` | Okuma | O gün hizmet için hekimlerin boş saatlerini listeler (hizmet süresi dahil) |
| `create_appointment` | `petId`, `serviceId`, `veterinarianId`, `appointmentDate` (yyyy-MM-ddTHH:mm), `ownerNotes?` | **Yazma** | Giriş yapmış üye için **Bekliyor** durumunda randevu oluşturur |
| `get_upcoming_vaccinations` | `petName?`, `days` (varsayılan 365) | Okuma | Üyenin hayvanlarının yaklaşan aşılarını döner |

Ödev yönergesindeki örnek araçlarla karşılığı: `uygun_saatler` → `get_available_slots`, `randevu_olustur` → `create_appointment`, `asi_takvimi` → `get_upcoming_vaccinations`.

### MCP İstemcisinden Çağrılar (MCP Inspector)

**`get_active_services`**

![get_active_services](docs/screenshots/11-mcp-get-active-services.png)

**`get_active_veterinarians`**

![get_active_veterinarians](docs/screenshots/12-mcp-get-active-veterinarians.png)

**`get_available_slots`**

![get_available_slots](docs/screenshots/13-mcp-get-available-slots.png)

**`create_appointment`** (yazan araç)

![create_appointment](docs/screenshots/14-mcp-create-appointment.png)

Örnek sonuç:

```json
{
  "succeeded": true,
  "message": "Randevu talebiniz Bekliyor durumunda oluşturuldu.",
  "appointmentId": 10
}
```

**`get_upcoming_vaccinations`**

![get_upcoming_vaccinations](docs/screenshots/15-mcp-get-upcoming-vaccinations.png)

---

## 7. Bilinen Sınırlamalar

- **MCP kimlik doğrulaması:** MCP ucu uygulamanın Identity oturum çerezi ile korunur. Claude Desktop gibi harici istemciler için kullanıcı başına Bearer token (API anahtarı) ayrı bir kimlik doğrulama şemasıyla eklenebilir, mevcut sürümde yoktur.
- **Hekim ve hizmet ilişkisi:** Hekimin uzmanlık alanı tek bir metin alanıdır. Hekimin hangi hizmetleri verebildiği ayrıca modellenmemiştir.
- **Randevu ücreti:** Randevuda ücret kopyalanmaz, hizmet kaydından okunur. Süre `EndDate` ile saklanır.
- **Randevu düzenleme:** Randevu oluşturma, listeleme, iptal ve durum güncelleme vardır. Tarih, hekim veya hizmeti sonradan değiştirme yoktur.
- **Mesai saatleri:** Hekim mesaisi günlük tek aralıktır, haftanın günlerine göre ayrım yoktur. `Clinic.WorkingHours` alanı için düzenleme ekranı bulunmaz.
- **Evcil hayvan fotoğrafı:** Modelde `PhotoUrl` alanı vardır, yükleme arayüzü yoktur.
- **Çoklu klinik:** Veri modeli çoklu klinikleri destekler, arayüz ilk aktif kliniği kullanır.
- **REST API:** Uçlar okuma (GET) amaçlıdır. Yazma işlemleri MVC ve MCP üzerinden yapılır.
