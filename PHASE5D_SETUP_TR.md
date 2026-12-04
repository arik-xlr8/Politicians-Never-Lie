# Politicians Never Lie — Phase 5D

Tek Windows paketi ve tek Apple Silicon macOS paketi. Aynı oyun menüsünden **Ev Sahibi / Katıl** seçilir; ayrı Host/Client indirmesi yoktur.

## Hızlı başlangıç

1. İşletim sistemine uygun ZIP'i tamamen çıkarın. Oyunu ZIP içinden çalıştırmayın.
2. Windows: `Game/PoliticiansNeverLie.exe`. Tüm `Game` klasörü birlikte kalmalıdır.
3. macOS: `PoliticiansNeverLie.app` dosyasını yazılabilir bir konuma veya Uygulamalar'a taşıyıp açın. Apple Silicon ve macOS 14+ hedeflenir. Intel Mac desteklenmez.
4. Oyuncu adınızı girin. Bir oyuncu **Ev Sahibi** olarak oda oluşturur, diğeri **Katıl** ile aynı oda adına bağlanır.
5. İlk servis hazırlığını bekleyin. Aynı sürümü kullanan iki oyuncu lobide birbirini gördükten sonra Hazır seçebilir.

Unity Editor, .NET SDK, Python, pip, Homebrew, Ollama veya terminal açılması gerekmez. Whisper Small ve yerel servisler pakettedir. İnternet Photon ve Host'un OpenAI çağrıları için gereklidir. STT yereldir; model başlangıçta tekrar indirilmez. Her fiziksel bilgisayar kendi mikrofonunu ve kendi STT servisini kullanır.

## Host anahtarı — bir kez güvenli kurulum

Client için OpenAI anahtarı gerekmez. Host kendi hesabının API kullanım ücretini öder. Anahtar oyun paketinde bulunmaz ve Client'a gönderilmez. Menüde boşta beklerken ücretli istek yapılmaz. Host olarak gerçek lobi başlatıldığında mevcut AI hazırlık/doğrulama akışı ücretli çağrı yapabilir.

**Windows:** mevcut kullanıcı `OPENAI_API_KEY` ortam değişkeni desteklenir. Değişiklikten sonra oyunu yeniden açın. Alternatif: Denetim Masası → Kimlik Bilgileri Yöneticisi → Windows Kimlik Bilgileri → Genel kimlik bilgisi ekle. Adres/hedef: `PoliticiansNeverLie.OpenAI`; kullanıcı adı: `OpenAI`; parola: kendi API anahtarınız. Güncelleme/silme aynı işletim sistemi ekranından yapılır. Anahtarı ekran görüntüsüne veya destek kaydına koymayın.

**macOS:** Anahtar Zinciri Erişimi / Keychain Access uygulamasında oturum açma anahtar zincirine yeni parola öğesi ekleyin. Öğe/hizmet adı: `PoliticiansNeverLie.OpenAI`; hesap: `OpenAI`; parola: kendi API anahtarınız. Backend erişim izni isterse yalnız güvendiğiniz bu uygulamaya izin verin. Güncelleme/silme aynı ekrandandır. Geliştirici process ortam değişkeni de desteklenir; Finder uygulamaları terminal ortamını otomatik devralmayabilir.

Öncelik: Windows kullanıcı ortam değişkeni → process ortam değişkeni → işletim sistemi kasası. Eski ortam değişkeni varsa yeni kasa kaydını gölgeleyebilir. Anahtar Unity tarafından okunmaz; yalnız Host backend'i okur. Oyun içinde yeni anahtar-giriş ekranı yapılmadı. İşletim sistemi kasası yolu Windows'ta geçici sahte kayıtla okuma/değiştirme/silme ve yok-kayıt testleriyle, Mac'te statik denetimle sınırlıdır; gerçek Mac anahtar/izin kabulü beklemektedir. İlk Host kurulumu tamamen doğrulanmış tek-tık deneyim olarak sunulmaz.

## macOS güvenlik ve izinler

Paket yerel ad-hoc imzalıdır; Apple Developer ID imzası ve notarization yoktur. İndirilen uygulamaya macOS normal ilk-açılış onayı isteyebilir: açmayı deneyin, ardından Sistem Ayarları → Gizlilik ve Güvenlik altında bu uygulama için sunulan **Yine de Aç** yolunu kullanın. Gatekeeper'ı genel olarak kapatmayın. Yönetilen cihaz politikası veya uygulama doğrulama hatası bu yolu engellerse hata metnini bildirin; native Mac kabulü hâlâ beklemektedir.

Mikrofon izni verin. Reddedilmişse Sistem Ayarları → Gizlilik ve Güvenlik → Mikrofon'dan izin verip tekrar deneyin. Mac STT, Host backend'i, Keychain erişimi ve Windows–Mac çapraz oyun gerçek Mac üzerinde henüz çalıştırılmadı.

## Servisler ve hata giderme

- Menüde seçim yapılmadan servis başlamaz. Ev Sahibi: yerel STT + PoliticalAI. Katıl: yalnız STT.
- STT `127.0.0.1:8765`, backend `127.0.0.1:5166`. Bu portları internete açmayın; Client AI istekleri mevcut Fusion Host yolu üzerinden geçer.
- Menüye dönüş, rol değişimi ve çıkışta yalnız oturuma ait servisler kapatılır. Aynı PC'deki ikinci test penceresi uyumlu STT'yi paylaşabilir; iki gerçek PC bağımsızdır.
- Port başka uygulamadaysa oyun onu öldürmez. Diğer uygulamayı kendiniz kontrol edip tekrar deneyin.
- Anahtar, kota veya internet hatasında geçerli değerlendirme uydurulmaz; mevcut hata/120 saniyelik geçersiz-tur kuralları korunur. Ollama geri dönüşü yoktur.
- Servis kapanırsa açık hata ve yeniden deneme yolu kullanılır. Oyun kapanınca kendi supervisor/servisleri çalışmaya devam etmemelidir.

## Bu teslimde doğrulanmış olanlar

Windows'ta aynı temiz Release'in iki birebir kopyasıyla kullanıcı menüden Host/Client seçip `PoliticalRoom01` odasına bağlandı. Yalnız Host backend başlattı; iki pencerenin menüye dönüşü ve kapanışı temizlendi. Kontrollü iki-process kampanya ve otomatik testlerin ayrıntısı `PHASE5D_UNIFIED_RELEASE_VERIFICATION.md` dosyasındadır. Bu fazda ücretli OpenAI çağrısı ve fiziksel mikrofon testi yapılmadı.

Mac native çalışma ve dört platform eşleşmesinin Mac içeren üçü **PENDING / UNVERIFIED**. Statik ARM64, bağımlılık, protokol ve imza hash denetimi gerçek cihaz testi yerine geçmez.

## Son fiziksel kabul kontrolü

Windows→Windows, Windows→Mac, Mac→Windows, Mac→Mac için ayrı ayrı: temiz açılış; Host anahtarı/Client anahtarsız; mikrofon izni; lobi/adlar; iki yönlü yakın/uzak ses ve mute; aynı anda STT; 3 şehir/6 adet 40 saniyelik konuşma/5 saniye hazırlık/Ready; gerçek API değerlendirme ve Sekreter; özel telefon önerisini onay/ret; oy sayımı/runoff; balkon/tek atış/düşüş/WIN; menüye dönüş/yeni maç; uygulama kapanınca servis temizliği. Gerçek API testleri Host hesabına ücret yazar.

## İçerik ve lisans

Önceki doğrulanmış oyun görselleri/sesleri korunur. `Licenses` ve bağımlılık `*.dist-info` bildirimlerini koruyun. Bazı yerel geliştirme seslerinin kökeni UNVERIFIED olarak kayıtlıdır. Bu teslim, kamuya/Steam'e dağıtım için lisans temizliği veya Apple onayı beyanı değildir. FFmpeg kaynak arşivi gerekli lisans malzemesi olarak korunur; oyun kaynak deposu ZIP'e eklenmez.
