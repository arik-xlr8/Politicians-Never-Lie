# Phase 5D — Unified Windows & macOS Release Verification

> Depo kopyası: Aşağıdaki ham log, ekran görüntüsü, manifest ve paket yolları yerel doğrulama arşivine aittir; büyük çıktılar ve çalışma önbellekleri Git deposuna eklenmez. Kullanım kılavuzu: [PHASE5D_SETUP_TR.md](PHASE5D_SETUP_TR.md).


Tarih: 4 Aralık 2026. Sürüm: `Phase5D.Unified.1`, Unity bundle `5.0.1`.

**Sonuç:** Tek Windows ve tek macOS ZIP hazır. Windows Release'in birebir iki kopyasıyla gerçek Fusion bağlantısı, kullanıcı tarafından menü seçimi, servis sahipliği ve temiz kapanış doğrulandı. Kontrollü üç şehir kampanyası ve odaklı regresyonlar geçti. **macOS native çalıştırma ve Mac içeren çapraz platform eşleşmeleri PENDING / UNVERIFIED**; bu teslim için tam Mac tek-tık kabulü iddia edilmez. Bu fazda gerçek OpenAI inference, fiziksel mikrofon veya fiziksel iki-PC testi yapılmadı.

## Kesin kaynak ve koruma

- Doğrulanmış Phase5C kaynağı: `D:\PNL_Distribution\Phase5C_SecretaryCall\Source`.
- Temel commit: `70e474a8a4f67790c9ef1ea9099a59295f9d5918`.
- Yeni izole worktree: `D:\PNL_Distribution\Phase5D_Unified\Source`, branch `revision/phase5d-unified`.
- Doğrulama tamamlandığında Phase5D commit/push edilmemişti. Kullanıcı daha sonra bu Phase5D branch'inin commit ve normal push işlemini ayrıca yetkilendirdi; Phase5C ve main değiştirilmez.
- Başlangıç manifesti (`D:\PNL_Distribution\Phase5D_Unified\Verification\baseline.json`) ve son karşılaştırma (`D:\PNL_Distribution\Phase5D_Unified\Verification\baseline-preserved.json`): **4.879 kaynak + 3.258 Host + 2.902 Client dosyasının hash'i değişmedi**. Önceki paketler, akademik teslimler ve diğer branch'ler değiştirilmedi.
- Gameplay/AI/STT/voice/UI/formül kaynakları yeniden tasarlanmadı. Windows ve Mac Assembly-CSharp içindeki **1.412 metodun** canonical IL karşılaştırması yapıldı; yalnız **14 deployment/lifecycle metodu** farklı. İki OS arasında yalnız platforma özgü `LocalDeployment` farklılıklarına izin verildi. Derlenmiş koruma kanıtı (`D:\PNL_Distribution\Phase5D_Unified\Verification\compiled-preservation.json`), Windows farkları (`D:\PNL_Distribution\Phase5D_Unified\Verification\Windows-changed-methods.txt`), Mac farkları (`D:\PNL_Distribution\Phase5D_Unified\Verification\macOS-changed-methods.txt`).

## Teslim yolları

| Çıktı | Tam yol |
|---|---|
| Windows oyun | `D:\PNL_Distribution\Phase5D_Unified\Windows\Game\PoliticiansNeverLie.exe` |
| Windows ZIP | `D:\PNL_Distribution\Phase5D_Unified\Windows\Politicians_Never_Lie_Windows.zip` |
| Mac uygulama | `D:\PNL_Distribution\Phase5D_Unified\macOS\Game\PoliticiansNeverLie.app` |
| Mac ZIP | `D:\PNL_Distribution\Phase5D_Unified\macOS\Politicians_Never_Lie_macOS.zip` |
| Kullanım / anahtar / fiziksel kabul | [README_TR.md](PHASE5D_SETUP_TR.md) |
| Kaynak ve yeniden üretme araçları | `Tools/Deployment/`, `Tools/Verification/Run-Phase5D*.ps1` |

Windows ZIP: `Game/` + kılavuz. Mac ZIP: `.app` + kılavuz. Ayrı Host/Client indirmesi yok. `Staging`, `Verification` ve `Source` indirme ZIP'lerine girmez. Ara test build'leri dağıtılacak oyun değildir.

| Paket | ZIP bayt (MiB) | Game boyutu / dosya | ZIP SHA256 |
|---|---:|---:|---|
| Windows | 675,708,714 (644.41 MiB) | 1,070,633,474 bayt / 3073 | `26b3034ea5e889b09395e1da22488e45f59f089b26e0ea84f83a5caba21994f6` |
| macOS | 658,569,404 (628.06 MiB) | 1,051,567,796 bayt / 3754 | `dbce8df6d66fe7aefb6436725f48c1d5c33650cd08622eee7180a3005707ff47` |


Kesin dosya listeleri: Windows (`D:\PNL_Distribution\Phase5D_Unified\Verification\Windows-manifest.json`), macOS (`D:\PNL_Distribution\Phase5D_Unified\Verification\macOS-manifest.json`). Her ZIP girdisi CRC, SHA256 ve izin bayraklarıyla doğrulandı. Windows manuel test kopyalarının **tüm 3.073 dosyası** final `Game` klasörüyle birebir. ZIP'lerde Unity Editor/cache, test sürücüsü, PDB, oyun kaynak deposu, Ollama veya Llama yok. FFmpeg kaynak arşivi lisans malzemesi olarak korunur. Ortak .NET dosyalarından **184'ü** backend/supervisor için tek `Runtime/Services` konumunda tutulur.

## Yapılan sınırlı değişiklikler

| Dosya / grup | Amaç |
|---|---|
| `Assets/Game/Scripts/Networking/LocalDeployment.cs` | Windows/Mac paket kökü, revision'lı Host/Client/Idle istekleri, yazılabilir oturum dizini, Mac mikrofon izni, Türkçe durumlar; anahtar Unity'de okunmaz. |
| `FusionLauncher.cs`, `FusionLauncher.Warehouse.cs` | Mevcut menüye dönüş / disconnect / kapatma yollarından yerel servislerin Idle/cleanup çağrısı. Fusion kuralları değişmedi. |
| `Tools/Deployment/Supervisor/{Program,ServiceSupervisor,OwnedJob}.cs` | Role göre sahip olunan servisler, uyumlu STT yeniden kullanımı, Host backend sahipliği, port/kimlik doğrulama, parent ölümüne bağlı kapanış, platforma uygun process başlatma. |
| `PNL.ServiceHost.csproj` | Windows GUI exe / Mac ARM exe; backend'de zaten bulunan dört .NET 10.0.14 kitaplığıyla sürüm uyumu. Tek runtime klasöründe çatışma engellendi. |
| `Tools/Deployment/stt_entry.py` | Değişmeyen STT server'ı için process-ömür adaptörü; Mac'te parent kaybında çıkış. |
| `Backend/PoliticalAI/OpenAI/HostCredentialStore.cs`, `OpenAiResponses.cs` | Env fallback korunarak Windows Credential Manager / macOS Keychain okuması. Model, prompt, API ve skor davranışı aynı. |
| `Backend/PoliticalAI/ServiceLifetime.cs`, `Program.cs` | Oyun tarafından sahiplenilen backend'in supervisor öldüğünde kapanması; bağımsız geliştirici çalıştırması korunur. |
| `Live/LiveEndpoints.cs`, ilgili test | Sağlık sözleşmesi `Phase5D.Unified.1`. Eski/başka servisle yanlış eşleşme reddi. |
| `Assets/Game/Editor/Phase5DBuild.cs`, ProjectSettings | Ayrı Release çıktı yolları, Mono/platform seçimi, bundle kimliği/sürümü, Türkçe mikrofon açıklaması; geçici sürücü build engeli. |
| `Tools/Deployment/Phase5DTests`, Verify/Package/Crash/Assemble araçları | Gerçek servis, güvenlik, native bundle, arşiv ve koruma kanıtları. |

Değişen tracked dosyalar (`D:\PNL_Distribution\Phase5D_Unified\Verification\changed-tracked-files.json`). Yeni dosyalar yukarıdaki gruplardadır. Unity import'unun ilgisiz metadata değişiklikleri korunmuş baseline'dan geri alındı. Son `Assets/Game` içinde geçici SmokeProbe bulunmaz.

## Servis mimarisi ve anahtar güvenliği

Menüde boşta kalmak servis veya ücretli inference başlatmaz. Host seçimi yerel STT ve PoliticalAI açar; Client seçimi yalnız STT açar. Aynı pakette backend dosyası bulunması oyuncuya Fusion yetkisi vermez. Yetki hâlâ authenticated PlayerRef ve Host doğrulamasındadır. Client localhost'u Host backend'i sanılmaz; mevcut yetkili Fusion geçidi korunur.

Backend yalnız `127.0.0.1:5166`, STT yalnız `127.0.0.1:8765` dinler. `PNL_MCP_HOST_KEY` yerel rastgele bootstrap yetkisidir; model veya Client RPC'sine verilmez. Anahtar, isim veya OS seçimi gameplay kimliği olarak kullanılmaz.

Supervisor sağlık kontrolü inference yapmaz. Kullanıcının gerçek Host lobisini açması, mevcut AI hazırlık yolunu çalıştırabilir. Bu fazdaki Unity testlerinde `PNL_AI_URL` kontrollü loopback fixture'a yönlendirildi. Fixture skoru/sentetik transkript gerçek API sonucu olarak sayılmadı. Servis testleri gerçek bundled Python/Whisper ve self-contained PoliticalAI çalıştırdı, yalnız health/malformed-WAV ve kontrollü hata kontrolleri yaptı.

Anahtar önceliği: Windows kullanıcı env → process env → OS kasası. Kasa hedefi `PoliticiansNeverLie.OpenAI`; Mac hesabı `OpenAI`. Normal dosyaya kaydetme, komut satırına koyma veya tam anahtarı gösterme yok. Host anahtarı backend'de okunur; STT child ortamından çıkarılır. Windows kasa okuma/değiştirme/silme testi **benzersiz sahte kayıtla** yapıldı ve kayıt silindi; gerçek kullanıcı anahtarı değiştirilmedi. Mac kasa ABI'si statik incelendi; gerçek Keychain izin akışı beklemektedir.

Yeni in-game anahtar formu yapılmadı; işletim sistemi GUI kurulumu [kılavuzda](PHASE5D_SETUP_TR.md). Bu nedenle ilk Host onboarding'i bütünüyle tek-tık doğrulanmış değildir. Mac'te Finder env aktarımına güvenmek yerine Keychain kurulumu belgelenir.

Gerçek yerel kullanıcı anahtarının UTF-8/UTF-16 byte dizileri paketlerin tamamında tarandı; eşleşme yok. Credential regex taraması da temiz. Tek false-positive: `.NET System.Private.CoreLib.dll` içindeki 746 baytlık locale tablosu. Hem orijinal Microsoft .NET 9.0.6 NuGet runtime hash'i, hem Windows için önceki Phase5C binary hash'i eşitliğiyle açıklanıp yalnız bu kesin dosya/örüntü sınırında ayrıştırıldı; genel bir secret istisnası eklenmedi. Arşiv denetimi (`D:\PNL_Distribution\Phase5D_Unified\Verification\packages.json`).

## Gerçek ölçülmüş testler

| Kontrol | Sonuç ve kanıt |
|---|---|
| Backend | **192/192 PASS, 0 skipped**, yaklaşık 2 sn test süresi. Önceki gameplay/MCP/OpenAI-adapter/privacy testleri + OS kasa testi. TRX (`D:\PNL_Distribution\Phase5D_Unified\Verification\Backend\backend-vault-final.trx`), log (`D:\PNL_Distribution\Phase5D_Unified\Verification\backend-vault-final.log`). |
| Yerel STT | **11/11 PASS**, 2,254 sn. Bundled Python 3.12 / Whisper Small CPU INT8; iki sentetik sessizlik isteği 0,003 ve 0,004 sn; gerçek fiziksel konuşma iddiası yok. log (`D:\PNL_Distribution\Phase5D_Unified\Verification\stt-tests.log`). |
| Unity Release Windows/Mac | İki temiz build PASS, exit 0; mevcut tüm deterministic kontrol zinciri. Windows (`D:\PNL_Distribution\Phase5D_Unified\Verification\unity-windows-final.log`), Mac (`D:\PNL_Distribution\Phase5D_Unified\Verification\unity-mac-final.log`). |
| Kalıtılan kritik sınırlar | 3 şehir/345.000, 2×40 sn/şehir, 5 sn hazırlık, 120 sn atomic invalidation, 30 sn sayım/15 sn telefon, 60 FPS, equal-weight Overall/3 puan specialization, voice/mute/özel finans/gizli oy korunur. Zincirde 12.096 Secretary fırsat, 6.003 yuvarlama, 1.392.088 mute sample-frame ve 103.734 specialization/count örneği geçti. |
| Temiz Release manuel iki-process | Kullanıcı iki özdeş paketten Host/Client seçti, `PoliticalRoom01` odasına bağlandı ve iki oyuncuyu gördüğünü bildirdi. Fusion logları iki oyuncu ve doğrudan bağlantıyı doğruladı. Tek PoliticalAI, Host süreç ağacında; Client ayrı backend açmadı. Sonuç (`D:\PNL_Distribution\Phase5D_Unified\Verification\ManualWindows\manual-result.json`), süreç sahipliği (`D:\PNL_Distribution\Phase5D_Unified\Verification\ManualWindows\final-lobby-processes.json`). |
| Menü / tekrar açılış | İlk iki pencere menüye dönünce 8765/5166 boşaldı; son Release ile yeniden bağlanıldı, normal kapatma sonrası süreç kalmadı. Kullanıcı rolleri ters seçtiğini bildirdi; loglarda final PeerA Host/PeerB Client olduğu için aynı process içinde UI rol-swap iddiası yapılmaz. Gerçek servis Host→Client→Host geçişi ayrıca otomatik test edildi. |
| Gerçek servis yaşam döngüsü | Idle, Client STT-only, Host backend+STT, yetkisiz health, uyumlu STT paylaşımı, başka Host anahtarını reddetme, eski sözleşmeyi reddetme, port çatışmasında yabancı süreci koruma, stale/duplicate revision, malformed WAV, servis kaybı, retry, stop/menu PASS. Servis logu (`D:\PNL_Distribution\Phase5D_Unified\Verification\ServicesFinal\results.txt`). Eksik anahtar testi `configured=false` kontrollü health cevabıdır. |
| Gerçek process çökmesi | Parent öldürme ve supervisor öldürme → sahip olunan servisler/portlar temiz. Backend öldürme → `service-lost` → açık retry ile yeniden Host hazır. Kanıt (`D:\PNL_Distribution\Phase5D_Unified\Verification\crash-lifecycle.log`). Mac'te aynı native crash testi çalıştırılmadı. |
| Tam kampanya, gerçek Fusion iki-process | **3 şehir, 6 stage, 6 hazırlık, 9 Ready; 3 seçim/harcama; majority, balkon, warehouse ve MatchComplete PASS**. Kontrollü AI/transkript ve hızlandırılmış seçim/finale; gerçek API/voice yok. Özet (`D:\PNL_Distribution\Phase5D_Unified\Verification\campaign-validated.json`), Host kayıt (`D:\PNL_Distribution\Phase5D_Unified\Verification\campaign-campaign-02810c3732aa441f8ee28863b5d1c113\host-result.txt`), Client kayıt (`D:\PNL_Distribution\Phase5D_Unified\Verification\campaign-campaign-02810c3732aa441f8ee28863b5d1c113\client-result.txt`). |
| Secretary odaklı multiplayer | **7/7 PASS:** accept, reject, expired, desk/mobile race, disconnect, large gap, insufficient funds. Forge/replay/özel veri kontrolleri, gerçek Unity UI ses kaynağı/ring durumları ve desk etkileşimi. Senaryo özeti (`D:\PNL_Distribution\Phase5D_Unified\Verification\secretary-summary.json`). |
| Geçici kod / cleanup | Final Release managed assembly'lerinde 0 SmokeProbe/DiagnosticBuild. Kaynak Assets'ten geçici sürücüler kaldırıldı; son durumda 0 test oyunu/servisi. Cleanup (`D:\PNL_Distribution\Phase5D_Unified\Verification\final-cleanup.json`). |

Çalışma sırasında bulunan ve çözülen test/dağıtım sorunları:

1. Backend health testi önce eski Phase5B sözleşmesini bekliyordu; sadece deployment contract beklentisi güncellendi. Nihai 192 test temiz.
2. Ortak runtime'da backend ile supervisor'ın dört shared kitaplık sürümü farklıydı; mevcut backend sürümlerine hizalandı, 184 dosya aynı hash ile tek kopyaya düştü.
3. Yeni platform mesajlarında Türkçe encoding hataları düzeltildi; her iki final Release yeniden alındı. Manuel son Windows testi bu son build'dendir.
4. UI-capture kapalı kampanya wrapper'ı yalnız UI modunda yazılan `RETURN_MENU_CLEANUP` satırını bekliyordu. Her iki peer zaten tam maçı bitirmişti; wrapper doğru PASS marker'ına düzeltildi, başarılı pahalı kampanya tekrarlanmadı. Post-WIN yolu bu kampanya koşusunda çalıştırılmadı; ek terminal fixture'ında WIN → menü → yeni iki oyunculu lobi ayrıca doğrulandı (aşağıdaki ek kanıt).
5. Gizli Unity pencerelerinde `OnGUI` çizilmediğinden ilk Secretary görsel kontrolü başarısız oldu. Kullanıcının izin verdiği görünür pencerelerde **yedi senaryo yeniden çalıştırılıp geçti**. Production UI kodu değiştirilmedi.
6. Unity Editor lisans istemcisi token yenileme mesajı verdi; iki build de exit 0 / PASS ile bitti. Menüde servis seçilmeden önce görülen localhost STT health timeout logları ücretli AI çağrısı değildir. Bu uyarılar başarılı runtime bağlantısını engellemedi.

## Görsel kanıt

Aşağıdakiler gerçek Development probe Unity render'ıdır; Release içine probe veya watermark konmadı. 1920×1080 Host ve 1366×768 Client arama kartları incelendi; metin ve ONAYLA/REDDET kontrolleri görünür, ekran içine sığıyor. Fiziksel donanım, ses duyumu ve final kullanıcı deneyimi kabulünün yerine geçmez.

- Host 1080p (`D:\PNL_Distribution\Phase5D_Unified\Verification\secretary-accept-a74326c32ae24546ab482b10203edb37\host-incoming-accept.png`)
- Client 768p (`D:\PNL_Distribution\Phase5D_Unified\Verification\secretary-accept-a74326c32ae24546ab482b10203edb37\client-incoming-accept.png`)
- TV varsayılan görünüm (`D:\PNL_Distribution\Phase5D_Unified\Verification\secretary-accept-a74326c32ae24546ab482b10203edb37\host-default-tv.png`)

## macOS ve çapraz platform

- Unity 6000.3.9f1 Mono macOS Build Support ile gerçek `.app` üretildi. ARM64 native .NET supervisor/backend + Python 3.12.16 + mevcut 24 ARM wheel + aynı Small model/server paketlendi. Windows EXE/native DLL hizmet olarak kullanılmadı.
- **129 native Mach-O**, ARM64 dilimleri var. **463 PE/CLR managed DLL** platformdan bağımsız managed kod olarak ayrıştırıldı; Windows-native PE sayısı **0**. **403** sistem dışı native load command bağımlılığı çözüldü, eksik **0**. Native envanter (`D:\PNL_Distribution\Phase5D_Unified\Verification\mac-native.json`).
- Minimum macOS **14.0**, Apple Silicon M1–M4 hedefi; Intel kabulü yok. Mikrofon usage description mevcut. Runtime çalışma/temp verisi uygulama bundle'ına değil kullanıcının yazılabilir oturum alanına gider. Boşluklu yol ve Unicode açıklamalar korunur; gerçek Mac dosya/izin davranışı yine manual kabul gerektirir.
- Yerel ad-hoc recursive imza. **137 native slice, 70.252 kod sayfası, 7.472 resource hash** doğrulandı. Offline imza denetimi (`D:\PNL_Distribution\Phase5D_Unified\Verification\mac-adhoc-hashes.json`). Bu Apple `codesign --verify` / Gatekeeper / notarization kabulü değildir. Developer ID ve noter onayı yok; genel Gatekeeper kapatma önerilmez.
- ZIP'teki tüm **129 native dosya 0755**, data 0644, dizinler 0755. Normal ilk açılış güvenlik/mikrofon/Keychain izinleri ve olası yönetilen cihaz engelleri kılavuzdadır.
- Unity gameplay IL, Fusion AppSettings kaynağı, ağ kimlikleri/RPC sözleşmeleri, oyun verisi ve sürüm iki platformda uyumluluk için karşılaştırıldı. Gerçek ağ çalışması bu statik kanıttan ayrı değerlendirilir.

| Host → Client | Durum |
|---|---|
| Windows → Windows | PASS, aynı fiziksel PC'de iki gerçek process; ayrı fiziksel iki-PC ses kabulü yapılmadı. |
| Windows → macOS | PENDING / UNVERIFIED; build ve statik protokol kontrolü var. |
| macOS → Windows | PENDING / UNVERIFIED; Mac Host backend/STT/Keychain henüz çalıştırılmadı. |
| macOS → macOS | PENDING / UNVERIFIED; gerçek Mac yok. |

## Kalan sınırlar ve manuel kabul

- Gerçek Mac'te açılış, Gatekeeper, mikrofon, native STT, Keychain, backend, shutdown ve üç Mac eşleşmesi yapılmalı. M4/macOS 27.2.1 için native başarı beyanı yok.
- İki fiziksel PC'de yakın/uzak iki yönlü ses, mute, aynı mikrofonla voice+STT, 40 sn/15+15+10 sn transkript ve gerçek API/Secretary doğrulanmalı. Bu fazda ücretli çağrı yapılmadı; API/provider davranışı önceki Phase5C ve kontrollü adapter regresyonlarıyla korunuyor.
- Gerçek API projesi kota/anahtar/internet durumu paketten bağımsızdır. Eksik anahtar başlangıcı engeller; uydurma değerlendirme veya Ollama fallback yok.
- Manuel aynı-process UI rol değişimi tam uçtan uca ayrıca denenebilir. Otomatik supervisor Host→Client→Host, iki bağımsız temiz Release seçimi ve tekrar bağlantı geçti.
- Fiziksel iki-PC finale/menü kabulü hâlâ manuel listede. Yerel iki-process WIN → menü → rematch ek fixture'ı geçti; tam kampanya başarıyla MatchComplete'de sonlanır.
- Ad-hoc imza public/Steam dağıtım onayı değildir. Bazı eski audio provenance kayıtları UNVERIFIED; üçüncü taraf kamuya dağıtım lisans incelemesi hâlâ gerekli. Yeni ses/görsel/dependency ailesi eklenmedi.

Normal kullanıcı adımları ve tam fiziksel kabul listesi [README_TR.md](PHASE5D_SETUP_TR.md) içinde. Temel resmi başvurular: [OpenAI API anahtarı güvenliği](https://developers.openai.com/api/reference/overview), [Windows Credential Manager okuma API'si](https://learn.microsoft.com/en-us/windows/win32/api/wincred/nf-wincred-credreadw), [.NET macOS deployment](https://learn.microsoft.com/en-us/dotnet/core/deploying/macos), [Apple uygulama güvenli açılış kuralları](https://support.apple.com/en-us/102445).

**Phase 5D paketleme/otomatik Windows doğrulaması tamamlandı. Mac native kabulü açıkça bekliyor. Doğrulama sırasında gameplay değişikliği veya yeni API inference yapılmadı; sonraki commit/push izni yukarıda belirtilmiştir.**

## Ek son lifecycle kanıtı

Terminal fixture logu (`D:\PNL_Distribution\Phase5D_Unified\Verification\terminal-lifecycle-final.log`): **iki peer de `PASS WIN_RETURN_MENU_CLEANUP` ve `PASS FRESH_TWO_PLAYER_SESSION_NAMES_NO_OLD_RESULTS`** verdi. Üç şehirlik sentetik yetkili final sonuçları yalnız geçici test sürücüsünde oluşturuldu; yeni oyuna ait winner, finalized-city sayısı ve warehouse tick sıfırlandı. Adlar korundu; eski avatar/arena/warehouse/completed-view ve Runner temizlendi; yeni lobide tek Runner ve iki oyuncu doğrulandı. Final paketlerde bu fixture yoktur; gerçek maç sonucunu değiştiren production kod eklenmedi. Gerçek paket servisleri, Fusion ve mevcut ReturnToMainMenu yolu kullanıldı; inference ve mikrofon kullanılmadı.

İlk kısa fixture şehir Ready kapısını geçmeden avatar bekliyordu; yalnız fixture düzeltildi, ayrı probe build'inde tekrarlandı ve geçti. Başarılı tam kampanya yeniden çalıştırılmadı. Host (`D:\PNL_Distribution\Phase5D_Unified\Verification\TerminalLifecycle2\host-result.txt`), Client (`D:\PNL_Distribution\Phase5D_Unified\Verification\TerminalLifecycle2\client-result.txt`), probe build (`D:\PNL_Distribution\Phase5D_Unified\Verification\unity-lifecycle-probe2.log`).

Ortak STT/RAG kontrolü (`D:\PNL_Distribution\Phase5D_Unified\Verification\shared-stt-rag-contracts.json`): iki platformun server.py ve dört Whisper Small model dosyası Phase5C ile aynı SHA256; yedi kritik Python/STT paket sürümü eşit, 16 approved RAG dosyası birebir. Mac native runtime kabulü yine bu statik eşitlikten ayrı ve PENDING'dir.
