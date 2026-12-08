<<<<<<< HEAD
# YMH219-Translator
=======
# Çok Dilli Sözlük ve Çeviri Uygulaması (YMH219-Translator)

Kullanıcının girdiği metni seçilen kaynak dilden hedef dile internet üzerinden çeviren, nesne tabanlı mimariyle geliştirilmiş **C# Windows Forms (.NET 8)** masaüstü uygulamasıdır. Uygulama, `HttpClient` ile dış web servisine (`MyMemory Translation API`) `async/await` yapısını kullanarak arayüzü bloklamadan istek gönderir ve dönen JSON yanıtını `System.Text.Json` ile çözümler.

---

## Kullanılan Teknolojiler, NuGet Paketleri ve API Tercihi

- **Programlama Dili ve Çerçeve:** C# 12, `.NET 8.0` (`net8.0-windows`), Windows Forms (`WinForms`)
- **IDE:** Visual Studio 2022
- **NuGet Paketleri:** **Harici NuGet paketi kullanılmamıştır.** Yalnızca .NET çalışma zamanı ile yerleşik gelen aşağıdaki kütüphaneler kullanılmıştır:
  - `System.Net.Http` (`HttpClient`) — Web API'ye asenkron HTTP `GET` istekleri göndermek için
  - `System.Text.Json` (`JsonDocument`, `JsonElement`) — API'den dönen JSON yanıtını ayrıştırmak için
  - `System.Net.WebUtility` — Yanıt içindeki HTML karakter varlıklarını (`&#39;`, `&amp;` vb.) çözmek için
- **Kullanılan Çeviri API'si:** **MyMemory Translation API** (`https://api.mymemory.translated.net/get`)
  - **Anahtarsız (Ücretsiz) Kullanım:** Herhangi bir API anahtarı, e-posta adresi veya gizli kimlik bilgisi kullanılmamış ve kaynak koda gömülmemiştir.
  - İleride anahtar tabanlı yapılandırma eklenmesi ihtimaline karşı `.gitignore` dosyasına `appsettings.local.json`, `*.secrets` ve `.env` kuralları eklenmiştir.

---

## Kurulum ve Çalıştırma Adımları

### Ön Koşullar
- **.NET 8.0 SDK** (Windows masaüstü geliştirme iş yükü ile) ve/veya **Visual Studio 2022**
- Çeviri isteklerinin gerçekleştirilebilmesi için **aktif internet bağlantısı** gereklidir.

### 1. Depoyu Klonlama
```bash
git clone https://github.com/Mehmet-ali4/YMH219-Translator.git
cd YMH219-Translator
```

### 2. Komut Satırından Derleme ve Çalıştırma
```bash
dotnet build YMH219Translator.sln
dotnet run --project YMH219Translator.csproj
```

### 3. Visual Studio ile Çalıştırma
1. Repo kök dizinindeki `YMH219Translator.sln` çözüm dosyasını **Visual Studio 2022** ile açın.
2. Çözümü derlemek için `Ctrl + Shift + B`, uygulamayı başlatmak için `F5` (veya `Ctrl + F5`) tuşuna basın.

---

## Uygulamanın Temel Özellikleri

- **Hazır Dil Kataloğu ve Otomatik Dil Algılama:** Türkçe (`tr`), İngilizce (`en`), Almanca (`de`), Fransızca (`fr`), İspanyolca (`es`), İtalyanca (`it`), Portekizce (`pt`), Rusça (`ru`), Arapça (`ar`), Japonca (`ja`), Çince (`zh-CN`) ve Korece (`ko`) olmak üzere 12 dil; ayrıca kaynak dil için **Dili otomatik algıla (`Autodetect`)** seçeneği.
- **Hızlı Dil Değiştirme (`⇄`):** Kaynak ve hedef dilleri (varsa metinlerle birlikte) tek tıkla yer değiştirir; otomatik algılama seçiliyken otomatik olarak pasifleşir.
- **Arayüzü Dondurmayan Asenkron Çeviri (`async/await`):** İstek sürerken arayüz yanıt vermeye devam eder, `ProgressBar` (Marquee animasyonu) görünür olur ve giriş kontrolleri/butonlar `try/finally` bloğuyla güvenli biçimde kilitlenip işlem sonunda eski hâline döner.
- **Canlı UTF-8 Bayt Sayacı:** Giriş kutusunun altında metnin UTF-8 bayt uzunluğu (`Bayt: 123 / 500`) canlı olarak hesaplanır. 500 bayt sınırı aşıldığında sayaç kırmızıya döner, nedenini açıklar ve **Çevir** butonu pasif kalır.
- **Kapsamlı Hata Yönetimi ve Durum Göstergeleri:** İnternet bağlantı hatası, zaman aşımı (10 sn), servis hatası, günlük kota dolumu, geçersiz JSON ve hatalı girdi durumları `TranslationException` ile yakalanır; uygulama kapanmadan renkli durum etiketi, durum çubuğu (`StatusStrip`) ve Türkçe `MessageBox` ile kullanıcıya bildirilir.
- **Çeviri Geçmişi ve Geri Yükleme:** Başarılı çeviriler `ListView` tablosuna (`Saat | Yön | Metin | Çeviri`) eklenir. Herhangi bir satıra çift tıklandığında (veya `Enter` tuşuna basıldığında) ilgili metin ve diller forma geri yüklenir.
- **Geçmişi `.txt` Dosyasına Kaydetme:** `SaveFileDialog` üzerinden (`ceviri_gecmisi_yyyyMMdd_HHmmss.txt` varsayılan adıyla) tüm geçmiş UTF-8 kodlamasıyla dışa aktarılır.
- **Kullanılabilirlik ve Güvenli Kapanış:** `Ctrl + Enter` ile hızlı çeviri, panoya **Kopyala**, **Temizle**, onaylı **Geçmişi Temizle** ve form kapanırken devam eden isteğin `CancellationTokenSource` ile hata mesajı göstermeden iptal edilmesi.

---

## Nesne Tabanlı Mimari Özeti

Her sınıf tek sorumluluk ilkesine uygun olarak ayrı bir `.cs` dosyasında yer alır; `Form1` doğrudan `HttpClient` kullanmaz:

| Dosya | Sorumluluk |
|---|---|
| `Program.cs` | Uygulama boyunca yaşayacak tek `HttpClient` ve `CeviriServisi` örneğini oluşturur, genel istisna yakalayıcılarını kurar. |
| `AppConstants.cs` | API adresi, zaman aşımı, 500 bayt sınırı, durum metinleri, renkler ve Türkçe hata mesajlarını tek merkezde toplar. |
| `Language.cs` | Bir dilin ISO/RFC3066 kodunu (`Code`) ve görünen adını (`DisplayName`) temsil eder. |
| `LanguageCatalog.cs` | Kaynak (`Autodetect` dahil) ve hedef dil listelerini statik olarak sağlar. |
| `TranslationResult.cs` | Kaynak metin, çeviri metni, kaynak/hedef dil ve zaman damgasını taşır. |
| `TranslationErrorKind.cs` | Hata kategorilerini (`NoInternet`, `Timeout`, `ServiceError`, `QuotaExceeded`, `InvalidResponse`, `InvalidInput`) tanımlar. |
| `TranslationException.cs` | Hata türünü (`Kind`) ve kullanıcıya gösterilecek Türkçe mesajı taşıyan özel istisna sınıfı. |
| `CeviriServisi.cs` | Girdi doğrulama, URL kodlama (`Uri.EscapeDataString`), `HttpClient` çağrısı, `JsonDocument` çözümleme, kota ve hata eşlemesini kapsüller. |
| `TranslationHistory.cs` | Oturum içi çeviri geçmişini kapsüllenmiş salt okunur liste olarak yönetir. |
| `HistoryFileWriter.cs` | Çeviri geçmişini `StreamWriter` (UTF-8) ile güvenli biçimde `.txt` dosyasına yazar. |
| `Form1.cs` / `Form1.Designer.cs` | Yalnızca arayüz kontrollerini, kullanıcı etkileşimini ve olay bağlamalarını yönetir. |

---

## Ekran Görüntüleri

### 1. Başarılı Çeviri ve Çeviri Geçmişi Listesi
![Başarılı çeviri ve çeviri geçmişi listesi](docs/screenshots/basarili-ceviri-ve-gecmis.png)

### 2. Çevrimdışı (İnternet Bağlantısı Yokken) Hata Mesajı
![Çevrimdışı hata mesajı](docs/screenshots/cevrimdisi-hata.png)

---

## Bilinen Sınırlamalar ve Geliştirme Notları

1. **İstek Başına 500 Bayt Sınırı:** MyMemory ücretsiz uç noktası tek istekte en fazla **500 UTF-8 bayt** kabul eder. Türkçe karakterler (`ç, ğ, ı, İ, ö, ş, ü`) UTF-8 kodlamasında 2 bayt yer kapladığı için uygulama karakter sayısı yerine gerçek UTF-8 bayt sayısını denetler.
2. **Anonim Günlük Kota:** Anahtarsız (anonim) kullanımda MyMemory IP bazlı günlük ücretsiz çeviri kotası uygular. Kota dolduğunda servis HTTP hatası yerine normal JSON cevabı içinde `quotaFinished: true` veya `"MYMEMORY WARNING..."` metni döndürebilir; uygulama bunu çeviri sonucu olarak göstermez, kota hatası olarak yakalar.
3. **İnternet Gereksinimi:** Çeviri işlemleri dış web servisi üzerinden yapıldığından aktif internet bağlantısı zorunludur. Çevrimdışı durumda uygulama çökmez ve kullanıcıya Türkçe bağlantı uyarısı gösterir.
4. **Çeviri ve Otomatik Algılama Kalitesi:** Çeviri sonuçları çeviri belleği ve makine çevirisine dayalı olduğundan bağlama göre kalite değişebilir. Otomatik dil algılamada çok kısa metinlerde veya kaynak metnin zaten hedef dilde olması durumunda servis hata döndürebilir.
5. **Üçüncü Taraf Servis ve Gizlilik:** Uygulamada API anahtarı kullanılmaz; ancak çevrilmek üzere girilen metinler internet üzerinden üçüncü taraf **MyMemory** servisine iletilir. Kişisel, kurumsal veya gizli bilgiler girilmemelidir.

---

## Öğrenci ve Ders Bilgileri

- **Ad Soyad:** Mehmet Ali KIRAÇÇAKALI
- **Öğrenci Numarası:** 250541069
- **Ders:** Nesne Tabanlı Programlama (YMH 219)
>>>>>>> 7603c28 (README dokümantasyonu ve ekran görüntüsü klasör yapısı)
