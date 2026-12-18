# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| Bilgi | Değer |
|---|---|
| Öğrenci numarası | G231210014 |
| Ad soyad | Zeynep Yılmaz |
| Ders grubu | 2-A |
| GitHub | [VeterinerKlinikTakip](https://github.com/ylmzeynep/VeterinerKlinikTakip) |

Sakarya Üniversitesi, Web Programlama, 2026–2027 Güz dönemi.

## Proje tanıtımı

Sistem, veteriner kliniğinin hizmetlerini, hekimlerini, çalışma saatlerini, evcil hayvanlarını, aşı kayıtlarını ve randevularını yönetmek için geliştirilmiştir. Hayvan sahibi uygun bir saat seçerek randevu oluşturabilir. İlgili hekim randevuyu onaylayabilir, reddedebilir ve muayene notuyla tamamlayabilir.

MVC arayüzüne ek olarak REST API ve MCP araçları sunulur. Randevu oluşturma işlemleri ortak `AppointmentBookingService` üzerinden yürütülür. Müsaitlik kontrolü `BookingSlotService` içinde yapılır.

## Teknolojiler

- ASP.NET Core MVC, .NET 10, C#
- PostgreSQL, Entity Framework Core, Npgsql, LINQ
- ASP.NET Core Identity
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery
- ModelContextProtocol.AspNetCore

## Roller ve yetkilendirme

| Rol | İşlemler |
|---|---|
| Admin | Klinik, hizmet, veteriner, hayvan, aşı ve randevu yönetimi |
| Veterinarian | Kendisine bağlı randevuları görme, onaylama, reddetme ve muayene notuyla tamamlama |
| Member | Kendi hayvanlarını ve bunlara ait kayıtları görme, randevu alma |

Üyelerin hayvan ve randevu sorguları sahiplik bilgisiyle sınırlandırılır. Veteriner hesabı, ilgili veteriner kaydına `ApplicationUserId` üzerinden bağlanır.

## Randevu iş kuralları

- Hekim, seçilen hizmeti verebilmeli ve hizmet aktif olmalıdır.
- Randevu, klinik çalışma saatleri ve hekimin müsaitlik aralığına hizmet süresiyle birlikte sığmalıdır.
- Aynı hekimin çakışan randevuları kontrol edilir. Reddedilen randevular saati bloke etmez.
- Kayıt sırasında PostgreSQL işlem kilidiyle aynı hekim için eşzamanlı rezervasyonlar koordine edilir.
- Yeni randevu `Bekliyor` durumunda oluşturulur. Onay veya ret sonrasında onaylı randevu muayene notuyla tamamlanabilir.

## Kurulum

Gereksinimler .NET 10 SDK, PostgreSQL ve uyumlu EF Core CLI aracıdır.

```powershell
git clone https://github.com/ylmzeynep/VeterinerKlinikTakip.git
cd VeterinerKlinikTakip
dotnet tool install --global dotnet-ef
```

EF aracı zaten kuruluysa kurulum komutunu atlayın. Yerel bağlantı bilgilerini kendi ortamınıza göre girin. Parolaları depoya eklemeyin.

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=vetklinik;Username=postgres;Password=PAROLANIZ"
dotnet user-secrets set "AdminAccount:Email" "G231210014@sakarya.edu.tr"
dotnet user-secrets set "AdminAccount:Password" "sau"
dotnet user-secrets set "Mcp:TestKey" "KENDI_YEREL_TEST_ANAHTARINIZ"
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update
dotnet run --no-launch-profile --urls http://127.0.0.1:5112
```

Yerel adres http://127.0.0.1:5112 olur. Admin hesabı yapılandırmadan oluşturulur. Üye hesabı kayıt sayfasından açılabilir. `sau` ödev için verilen yerel test parolasıdır. Gerçek ortamda güçlü parola ve güvenli yapılandırma kullanın.

Geliştirme ortamında mevcut bir veteriner kaydına test hesabı bağlamak için aşağıdaki ayarları kendi kayıt ve parolanızla doldurun. Önce admin panelinde ilgili veterineri oluşturun.

```powershell
dotnet user-secrets set "VeterinarianSeed:Id" "1"
dotnet user-secrets set "VeterinarianSeed:Email" "veteriner@ornek.com"
dotnet user-secrets set "VeterinarianSeed:Password" "GUCLU_YEREL_TEST_PAROLASI"
```

Uygulamayı yeniden başlatın. Kimlik bilgileri yalnızca yerel geliştirme için kullanılmalıdır.

## Veritabanı modeli

Aşağıdaki ER diyagramı temel ilişkileri ve seçilmiş alanları gösterir. Identity'nin yardımcı tabloları gösterilmemiştir. Veteriner ve hizmet arasındaki çoktan çoğa ilişki EF Core tarafından bir ara tabloyla yönetilir.

```mermaid
erDiagram
    ApplicationUser {
        string Id PK
        string Email
        string FirstName
        string LastName
    }
    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        date DateOfBirth
        decimal WeightKg
    }
    Clinic {
        int Id PK
        string Name
        string Address
    }
    Veterinarian {
        int Id PK
        string ApplicationUserId FK
        int ClinicId FK
        string FirstName
        string LastName
        string Specialty
    }
    Service {
        int Id PK
        int ClinicId FK
        string Name
        int DurationMinutes
        decimal Price
    }
    Appointment {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        int ClinicId FK
        datetime AppointmentDate
        string Status
        string Notes
    }
    VaccinationRecord {
        int Id PK
        int PetId FK
        string VaccineName
        date NextDueDate
    }
    ClinicWorkingHour {
        int Id PK
        int ClinicId FK
        int DayOfWeek
    }
    VeterinarianWorkingHour {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
    }
    ApplicationUser ||--o{ Pet : owns
    ApplicationUser o|--o| Veterinarian : linked_to
    Clinic o|--o{ Veterinarian : employs
    Clinic o|--o{ Service : provides
    Clinic ||--o{ ClinicWorkingHour : defines
    Veterinarian ||--o{ VeterinarianWorkingHour : defines
    Veterinarian }o--o{ Service : performs
    Pet ||--o{ VaccinationRecord : has
    Pet ||--o{ Appointment : receives
    Veterinarian ||--o{ Appointment : handles
    Service ||--o{ Appointment : includes
    Clinic o|--o{ Appointment : hosts
```

PK birincil anahtarı, FK yabancı anahtarı gösterir. Randevunun hizmet süresi ve ücreti ilgili hizmet kaydından okunur.

## REST API

| Metot | Uç | Açıklama |
|---|---|---|
| GET | `/api/services` | Aktif hizmetleri DTO olarak listeler |
| GET | `/api/services/{id}` | Hizmeti getirir, geçersiz ID için 400, bulunamazsa 404 |
| GET | `/api/appointments/antiforgery-token` | Yetkili oturum için CSRF belirteci verir |
| POST | `/api/appointments` | Admin veya üye adına randevu oluşturur, başarıda 201 döner |

Hizmet sorguları EF Core LINQ ile filtrelenir ve DTO'ya dönüştürülür.

### Hizmet listesi örneği

```http
GET /api/services
```

```json
[
  { "id": 2, "name": "Kısırlaştırma", "durationMinutes": 30, "price": 9000 },
  { "id": 1, "name": "rutin kontrol", "durationMinutes": 12, "price": 1000 }
]
```

### Randevu oluşturma örneği

Oturum çerezi ve antiforgery belirteci gereklidir. Aşağıdaki gövde örnektir. ID'leri kendi kayıtlarınıza, tarihi müsait bir saate göre değiştirin.

```http
POST /api/appointments
Content-Type: application/json
RequestVerificationToken: <oturum-icin-alinan-belirtec>
```

```json
{
  "petId": 2,
  "veterinarianId": 2,
  "serviceId": 1,
  "appointmentDate": "2026-12-25T10:30:00"
}
```

Yerel testte alınan başarılı yanıt

```json
{ "appointmentId": 9, "status": "Bekliyor" }
```

Geçersiz ID testi 400 ve `Hayvan, hekim ve hizmet seçiniz.` mesajını döndürdü. Oturumsuz token isteği 401 döndürdü. Token başlığı kaldırıldığında POST isteği 400 ile reddedildi.

## MCP sunucusu

MCP araçları klinik bilgilerini, hizmetleri ve hekimleri sorgular. Kullanıcıya özel araçlar kendi hayvanının yaklaşan aşısını getirir veya randevu oluşturur.

| Araç | Tür |
|---|---|
| `get_clinic_info` | Klinik bilgisi |
| `get_services` | Hizmet listesi |
| `get_veterinarians` | Hekim listesi |
| `get_next_vaccination` | Kullanıcının kendi hayvanı için yaklaşan aşı |
| `create_appointment` | Randevu oluşturma, veri yazma |

Randevu oluşturma ve aşı sorgulama araçları oturum ve hayvan sahipliğini kontrol eder. Randevu tarihi `yyyy-MM-ddTHH:mm` biçimindedir.

### Yerel MCP testi

Development ortamında `/mcp-test` yalnızca loopback bağlantılarından ve `X-MCP-Key` başlığında yapılandırılan test anahtarıyla erişilebilir. Kullanıcıya özel araçlar ayrıca giriş oturumu gerektirir. Production yapılandırmasında `/mcp` için Admin rolü gerekir.

MCP istemcisinde Streamable HTTP ile yerel uç adresini kullanın. Test anahtarını ilgili başlığa ekleyin. Araç listesini alın ve `get_services` aracını çağırın. Özel araçları test ederken kimliği doğrulanmış oturumu da iletin.

Araç çağrısının JSON-RPC gövdesi örneği

```json
{
  "jsonrpc": "2.0",
  "id": 10,
  "method": "tools/call",
  "params": { "name": "get_services", "arguments": {} }
}
```

Randevu oluşturma aracı yerel testte kullanılmış ve `Bekliyor` durumunda kayıt oluşturmuştur. Tekrar çağırmadan önce seçilen saatin müsaitliğini kontrol edin.

## Ekran görüntüleri

Aşağıdaki görüntüler yerel test ortamından alınmıştır. Tarayıcı ve terminal görüntülerindeki kişisel bilgiler kırpılmış veya gizlenmiştir.

### Ana sayfa

![Ana sayfa](docs/screenshots/ana-sayfa.png)

### Giriş

![Giriş](docs/screenshots/giris.png)

### Klinik yönetimi

![Klinik düzenleme](docs/screenshots/klinik.png)

### Hizmet yönetimi

![Hizmetler](docs/screenshots/hizmetler.png)

### Veteriner kaydı

![Veteriner ekleme](docs/screenshots/veteriner.png)

### Hayvanlar

![Hayvanlar](docs/screenshots/hayvanlar.png)

### Aşı kayıtları

![Aşı kayıtları](docs/screenshots/asi-kayitlari.png)

### Randevu oluşturma

![Randevu oluşturma](docs/screenshots/randevu.png)

### Veteriner randevu paneli

![Veteriner paneli](docs/screenshots/veteriner-paneli.png)

### Randevu yönetimi

![Randevu listesi](docs/screenshots/randevu-listesi.png)

### REST randevu testi

PowerShell ile gönderilen POST isteğinin başarılı sonucu aşağıda görülür.

![REST randevu testi](docs/screenshots/rest-randevu.png)

### MCP hizmet çağrısı

Yerel MCP uç noktasına JSON-RPC araç çağrısı PowerShell istemcisiyle gönderilmiş ve hizmet listesi alınmıştır.

![MCP get_services yanıtı](docs/screenshots/mcp-hizmetler.png)

## Proje yapısı

```text
Areas/Identity/  Kayıt ve giriş sayfaları
Controllers/     MVC ve REST denetleyicileri
Data/            DbContext ve başlangıç verileri
Dtos/            API veri aktarım nesneleri
Mcp/             MCP araçları
Migrations/      EF Core migration dosyaları
Models/          Varlık modelleri
Services/        Ortak sorgu ve randevu kuralları
ViewModels/      Form modelleri
Views/           Razor görünümleri
wwwroot/         Statik dosyalar
```
