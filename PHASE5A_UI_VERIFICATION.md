# Phase 5A — Türkçe UI, HUD, elde silah ve sonuç ekranı doğrulaması

4 Aralık 2026. **Otomatik ve tek bilgisayarda iki süreçli doğrulama tamamlandı.** Fiziksel iki-PC mikrofon/hoparlör ve gerçek fare/klavye kabul testi yapılmadı. Phase 5B/5C/5D uygulanmadı; commit, merge veya push yapılmadı.

## Teslim edilen sürüm

| Çıktı | Yol |
|---|---|
| Taşınabilir Host | `D:\PNL_Distribution\Phase5A_UI\Host\PoliticiansNeverLie.exe` |
| Taşınabilir Client | `D:\PNL_Distribution\Phase5A_UI\Client\PoliticiansNeverLie.exe` |
| Temiz Development | `D:\PNL_Distribution\Phase5A_UI\Deliverables\Development` |
| Temiz Release | `D:\PNL_Distribution\Phase5A_UI\Deliverables\Release` |
| İzole kaynak | `D:\PNL_Distribution\Phase5A_UI\Source` — `revision/phase5a-ui` |

Oyun etiketi `Phase5A.UI.1`; korunan backend sözleşmesi `Phase4A.Overall.1`. Release, Host ve Client oyun DLL SHA256: `70fc0ff5143b4b0b9b6d79749d4b80ca46688e79820edd115a5f61df44ea768e`. Host 3257 dosya / 1,147,710,315 bayt; Client 2901 dosya / 1,039,688,471 bayt.

**Kullanılacak build’ler yukarıdaki Deliverables ve Host/Client dizinleridir.** Kök altındaki eski Development/Release, Builds ve Probe* klasörleri bu fazın ara doğrulama adaylarıdır; son teslim değildir.

## Doğru bazın korunması

Phase4B_MicMute kaynağı ve `PHASE4B_MIC_MUTE_VERIFICATION.md` incelendi; gerçek ortak mikrofon/STT susturma sistemi korundu. Baz: Git `32f670678e2cc277e714c5ce43338410faf38396` **ve doğrulanmış Phase4B’nin bütün uncommitted değişiklikleri**. Yalnızca bu commit’e dönmek doğru baz değildir. Başlangıçtaki 4.820 kaynak dosyası eşleştirildi; 161 overlay girdisi kaydedildi. Eski Host/Client DLL: `cf2035df4ca87abbf37d49091d3e7f2171b07354f0dd5c8a36c74e7f859ea0ed`.

Son denetimde **4.782 mevcut dosya byte-identical**, **38 mevcut dosyada kapsam içi değişiklik** var. Backend, puanlama, mikrofon/STT, VoiceFix/mesafe karışımı, seçim ve ekonomi dahil denetlenen 107 kritik dosya değişmedi. Altı orphan PDB meta dosyası ile ShaderGraphSettings’in importer-only değişiklikleri baz baytlarına geri getirildi. Eski Phase4B paketlerinin tam manifestleri değişmedi; önceki fazlar/akademik paketler/C: çalışma ağacı değiştirilmedi. [Kaynak kapsam kanıtı](../evidence/source-scope-audit.json), [başlangıç manifesti](../evidence/phase4b-baseline.json).

## Uygulanan değişiklikler

- Menü, lobi, hazırlık/Ready, roller, değerlendirme, defter/pop-up, şehir özeti, seçim TV’si, telefon, balkon/depo, sonuçlar, ses ayarları ve oyuncuya gösterilen hatalar Türkçeleştirildi. Marka, gerçek cihaz adları, oyuncu girdileri ve teknik API/enum/RPC/JSON kimlikleri korunur. Ayrıntılı geliştirici tanıları Development’ta isteğe bağlıdır.
- Danışman adı **Sekreter**. Mevcut kişisel/şehir bağlamı, MCP araçları, kaynaklar, owner-only cevaplar ve manuel onay davranışı korunur. Yeni telefon araması veya satın alma mekaniği eklenmedi. Genel Profil/oyun doları terimleri yalnızca cevap sunumunda yerelleştirilir; ham API cevabı ve kayıtlar değişmez.
- Gereksiz konuşma sıra/seçim satırı, isimlerdeki `[1]`/`[2]`, Total 100%, Not Established ve iki gereksiz açıklama butonu kaldırıldı. Kurulmamış profil `—` gösterir; sıfır puan uydurulmaz. Geçerli konuşma geri bildirimi, kalite alt ölçütleri ve **birebir STT transkripti** defterde kalır; kaynak veri silinmedi.
- Üst kartlar: şehir **238×70**, rol **328×70**, sayaç ve kasa **132×80** mantıksal piksel. Eski kartlara göre alan yaklaşık %30–35 azaldı; saat ve şehir tipografisi, padding ve satır yükseklikleri 1080p/768p görüntülerinde kontrol edildi. Sol demografi/Genel Profil ve defter düzeni korundu.
- Oyuncuya gösterilen para `Dollars(long)` ile `$0`, `$1,200` biçiminde sunulur. Kasa, bağış, telefon fiyatları/önerileri ve final istatistikleri aynı sayıları kullanır. Kur dönüşümü veya ekonomi değişikliği yok.
- Ses ayarı ikonu sağ altta mikrofon ikonunun yanında, ayrılma düğmesinin üstündedir. Altı kanalın kaydırıcıları daha belirgin tutamaçlara sahip; **Varsayılana Döndür** yalnızca kullanıcı tıklarsa eski varsayılanları uygular.

### Ses sorununun gerçek nedeni ve doğrulaması

Mevcut playback kodu, bir klibin başlangıçtaki kuru şiddetini `gain > 0 ? volume/gain : 0` ile saklıyordu. Master veya kanal sıfırken başlayan klibin saklanan şiddeti sıfır oluyordu; daha sonra kaydırıcıyı açmak o çalan klibi geri getiremiyordu. Şimdi kuru şiddet bağımsız saklanıyor, mevcut gain çarpanı çıkışa uygulanıyor. Sıfır dışı normal düzeyler, ducking, clip seçimi ve orijinal ses dosyaları korunur.

İki runtime süreçte: master=0 iken başlayan mevcut `step0` sesi sıfır; master=1 sonrası yeniden pozitif. Altı gain/persistence, varsayılanları geri yükleme, Voice mixer grubu ve mikrofon durumunun değişmemesi geçti. Test geçici düzeyleri sonunda geri koyar. İlk gerçek görüntüde yerel kaydedilmiş master/voice/efekt değerleri de sıfıra çok yakındı; bu gözlem kullanıcıdaki tek neden olarak varsayılmadı ve üretim kodu tercihleri sessizce sıfırlamaz. Fiziksel slider sürükleme/hoparlör dinleme aşağıdaki manuel listededir.

### Depo: elde silah ve sol tık

Mevcut Low Poly People `Assets/DavidJalbert/LowPolyPeople/Prefabs/normal man c.prefab` ve `Prefabs/Animations/normal idle.anim` rig’i kullanıldı. `Phase5AAssets` sağ UpperArm.R / LowerArm.R / Hand.R / Fingers.R pozunu mevcut iki takım elbiseli meshe bake eder. Yerel `FinaleHandPose.asset` iki tam gövde pozu, iki rig-weighted kol/el görünümü ve avuç socket’lerini taşır; üçüncü parti kaynak düzenlenmez. Runtime yeni Animator, network object, IK/ragdoll veya paket eklemez.

`HeldFinalePistol` mevcut pistol/grip’i kazananın sağ el socket’ine bağlar. Kendi tam gövdesi FPS’te gizli kalır; yalnızca kendi sağ kolu/eli görünür. Kamera yakın kesimi/HUD için küçük yerel view-model offset vardır; uzak oyuncunun pozu, ağ kökü ve kamera değişmez. Poz çakışmasını önlemek için kazananın mevcut görsel hareket bileşeni yalnızca bu kısa depo sunumunda durur; cleanup eski mesh/durumu geri getirir.

Sol tık mevcut **Host doğrulamalı** finale RPC’sine gider. Kazanan, doğru aşama ve mevcut yaklaşma mesafesi şartları aynıdır. UI/FPS, Tab geçiş karesi, aynı karede Tab/Esc, pop-up/Sekreter/telefon/debug ve cursor kontrolleri tıklamanın UI içinden atışa dönüşmesini engeller. E telefonda kalır. Tek action epoch, 6 saniyelik final, muzzle flash, mevcut ses, kısa non-graphic impact, kaybedenin düşüşü ve WIN geçişi korunur. Yeni savaş/hasar/puan sistemi yok.

### WIN ve seçim gecesi görünümü

WIN ekranı koyu, hafif karartılmış sahne üzerinde aydınlık sonuç kartı, kazanan/kaybeden vurgusu, iki isim, şehir galibiyet sayıları, üç gerçek kesin şehir satırı ve yalnızca kendi kalite/bağış özetiyle yeniden düzenlendi. Ana Menüye Dön mevcut güvenli kapanışı kullanır. Sonuç hesaplama ve istatistik kaynakları değişmedi.

Seçim odasına ilk girişte `electionUiHidden=true`; büyük HUD kapanır ve TV görünür. Sonraki sayım/telefon fazları Tab seçimini ezmez. Tab açıp kapatır; E fiziksel telefon etkileşimini ve gizli menüyü açar. Odadan/oturumdan çıkış bu yerel bayrakları temizler. Odak kaybı, başlangıçtaki TV görünümünün üstüne büyük panel açmaz; hareket için mevcut güvenli focus/cursor kuralları kalır.

## Testler ve kanıt

| Kontrol | Gerçek sonuç / kanıt |
|---|---|
| Backend/OpenAI adapter/MCP/ActionPlan/gizlilik/formüller | **186/186**, 0 başarısız; [log](../evidence/backend-tests.txt) |
| Local STT | **11/11**; gerçek Whisper Small CPU INT8 ile sentetik sessizlik, bozuk WAV, sıralama/toparlanma; fiziksel mikrofon değil. [log](../evidence/stt-tests.txt) |
| Unity compile ve kalıtılan Task1–9B/M1–M5/Ready/4A/4B zinciri | Son temiz Dev ve Release **exit 0**; [log](../evidence/unity-deliverables-accepted.log) |
| Üç şehirli gerçek Fusion iki-süreç maç | **6 sahne, 9 Ready geçişi, üç kilitli şehir, 345.000 seçmen, üç seçim/telefon, finale ve temiz menü dönüşü**; puanlar açıkça SIMULATED fixture. [Host](../evidence/campaign-campaign-7051ff446a584c6894bf89a8ef4744a8/host-result.txt), [Client](../evidence/campaign-campaign-7051ff446a584c6894bf89a8ef4744a8/client-result.txt) |
| Ready/evaluation bariyeri, duplicate/stale, Overall/bağış | İki rol tamamlanmadan geçiş yok; eski yanıt/Ready reddi ve şehir başına tek kendi bağış makbuzu; eşit ortalama ve specialization denetimleri geçti. Full campaign logları ve deterministik zincir |
| 4B mute/STT | Her iki rol, çift yön, mute/unmute/yeniden açılış, tamamen sessiz erken bitişte değerlendirme/bağış eklenmemesi, yeni oturum temizliği geçti. [log](../evidence/mute-run.txt) |
| VoiceFix/Phase3 | Host→Client, Client→Host, yakın/orta/uzak attenuation, sahne PA, bant filtresi, duplicate/self/stale reddi, ortak STT ve hata sonrası ses, disconnect/yeni oturum geçti. [log](../evidence/voice-run.txt) |
| Host kazanan / Client kazanan finale | Son mesh ile iki ayrı test geçti; doğru kimlik/poz, loser/stale/UI isteği reddi, tek shot/fall, aynı epoch, yerde kalma, WIN, menü, yeni lobi. [Host kazanır](../evidence/finale-host-accepted.txt), [Client kazanır](../evidence/finale-client-accepted.txt) |
| Finale korunumu | İki peer aynı kazanan/sonuçlar; finans/Overall/NPC/oy parmak izleri değişmedi. Düşüş tabanı ~0,035 m; iki peer poz farkı <0,00001 m. [kanıt](../evidence/final-evidence-validation.json) |
| Derlenmiş güvence | **1.396 üretim metodu** temiz Dev ile son ProbeAccepted arasında aynı; yalnızca test metotları/Unity registry farkı. Deliverables ve Host/Client’ta test sürücüsü **0**; 3 şehir/30 s/2 slot/2 segment/6 kayıt/120 s/60 FPS doğrulandı. [IL](../evidence/packaging/compiled-verification.txt), [izolasyon](../evidence/packaging/probe-isolation.json) |
| Taşınabilir servisler | Yerel self-contained backend+offline STT, yetkisiz/uyumsuz servis reddi, port çakışması, Retry, sahip olunan süreç temizliği geçti. [log](../evidence/deployment-tests-final.txt) |
| Son temiz paket açılışı | Host ve Client sınırlı PATH ile; Client Türkçe/boşluklu yol üzerinden; STT ready ve kapatmada helper temizliği geçti. [log](../evidence/packaging/startup-final.txt) |
| Paket/gizli anahtar denetimi | 6158 dosya; beklenmeyen credential deseni/test/kaynak/PDB/Ollama **0**; Client backend içermez; açılış sonrası hash’ler sabit; önceki paketler korunur. [kanıt](../evidence/package-safety.json) |

### Bir gerçek Sekreter sorusu

Kullanıcının ayrıca verdiği onayla **bir mantıksal soru** gönderildi; kampanya puanlaması için yeni ücretli test yapılmadı. Gerçek Client → Fusion → Host → MCP/OpenAI → owner-only Client cevabı **5,950 s**, `partial=false`. Araçlar: `get_current_city_public`, `get_public_overall_profiles`, `search_game_knowledge`. Her iki peer ayrıca beş canlı MCP aracını okudu. Cevap gerçek Erzincan dağılımını (%40 komünist, %35 sosyalist), henüz oluşmamış kendi profili ve eşit ağırlıklı ortalama kuralını doğru kullandı. Host özel cevabı almadı; tavsiye oyun durumunu değiştirmedi.

Bu tek soru dinamik planlama/sentez nedeniyle **5 provider isteği**, toplam 7.073 input token (3.341 cached) ve 300 output token kullandı; model mevcut `gpt-6-luna`. Yeni model veya puanlama değişikliği yok. Gerçek mikrofon konuşması ve yeni canlı speech-scoring çağrısı yapılmadı; speech regresyonu 186 test ve değişmeyen backend/üretim IL ile doğrulandı. [Ham cevap/latency logu](../evidence/sekreter-98387c7bd03247f98baa9a4163c6dbc3/client-result.txt), [usage](../evidence/sekreter-98387c7bd03247f98baa9a4163c6dbc3/api-usage.jsonl).

### Doğrulama sırasında giderilen sorunlar

İlk görüntülerde üst rol/şehir satırı kesiliyor, bir Genel Profil yolunda numaralı isim kalıyordu; giderildi. İlk finale görselleri silahın kameraya fazla yakınlığını ve koordinatla ayrılan kolun saç/yüz parçalarını kapsadığını gösterdi; uygun ölçek/view-model offset ve rig ağırlıklarından kol/el bake’i ile giderildi. Bu ara adaylar teslim build’i değildir.

İlk kampanya sürücüsü telefon sayacını kısaltıp özel ledger saatini kısaltmadığı için `Spending deadline has not elapsed` üretti. **Test sürücüsü düzeltildi**, üretim telefon kodu değişmedi; başarılı tekrar gerçek 15 saniyeyi kullandı. İlk menü kontrolü async kapanışın `finally` bloğundan önce çalışıyordu; artık `stopping=false` beklenir. Son seçilen maç/finale loglarında runtime exception yok. İlk deployment-test çağrısı eksik klasör argümanı nedeniyle başarısız oldu; doğru argümanla tüm testler geçti. Paketleyicinin eski aday Release yoluna bakan kontrolü nihai Deliverables yoluna düzeltildi; son manifest/IL/startup denetimleri geçti.

## Görsel kanıt — gerçek Unity render’ları

Host 1920×1080, Client 1366×768, aynı RTX3070/Ryzen5600X bilgisayarda ayrı süreçler. Başlangıç/bağlantı/lobi, hazırlık, her rol, ses, tam transkript pop-up, özet, Sekreter, seçim TV/Tab/üç telefon, elde silah/flash/fall, WIN ve menü dönüşü yakalandı. Yerel iki pencere aynı anda OS focus sahibi olamaz: finale sürücüsü yalnızca görüntü almak için FPS sunumunu ayarlar; bu **fiziksel tıklama testi değildir**. Ekranlar gerçek Render/ScreenCapture çıktısıdır, mockup değildir.

| Önce / sonra | Kanıt |
|---|---|
| Önce — Phase4B 1080p / 768p | [Host](../../Phase4B_MicMute/evidence/multiplayer-cd235b6c28824b5f87108ae7fe881997/host-resumed.png), [Client](../../Phase4B_MicMute/evidence/multiplayer-cd235b6c28824b5f87108ae7fe881997/client-resumed.png) |
| Türkçe menü/lobi | [1080p menü](../evidence/campaign-campaign-7051ff446a584c6894bf89a8ef4744a8/host-initial-menu.png), [768p lobi](../evidence/campaign-campaign-7051ff446a584c6894bf89a8ef4744a8/client-lobby-ready.png) |
| HUD ve ses | [1080p ses](../evidence/campaign-campaign-7051ff446a584c6894bf89a8ef4744a8/host-audio-settings.png), [768p son başlık/Sekreter](../evidence/sekreter-98387c7bd03247f98baa9a4163c6dbc3/client-sekreter-real.png) |
| Birebir transkript | [1080p](../evidence/campaign-campaign-7051ff446a584c6894bf89a8ef4744a8/host-exact-transcript.png), [768p](../evidence/campaign-campaign-7051ff446a584c6894bf89a8ef4744a8/client-exact-transcript.png) |
| Seçim gecesi temiz TV | [1080p](../evidence/campaign-campaign-7051ff446a584c6894bf89a8ef4744a8/host-election-default-tv.png), [768p](../evidence/campaign-campaign-7051ff446a584c6894bf89a8ef4744a8/client-election-default-tv.png) |
| Tab ve telefon | [Tab açık](../evidence/campaign-campaign-7051ff446a584c6894bf89a8ef4744a8/host-election-tab-open.png), [telefon 768p](../evidence/campaign-campaign-7051ff446a584c6894bf89a8ef4744a8/client-phone-0.png) |
| Elde silah — son mesh | [Host kazanan 1080p](../evidence/finale/integrated-manual-702096db59c94bc1992a4f0b7c560fe6/host-pistol-in-hand.png), [Client kazanan 768p](../evidence/finale/integrated-client-6677a5c48b7145248b95695cc0f9a1e1/client-pistol-in-hand.png) |
| Tek flash / kalıcı düşüş | [flash](../evidence/finale/integrated-manual-702096db59c94bc1992a4f0b7c560fe6/host-muzzle-flash.png), [fallen](../evidence/finale/integrated-client-6677a5c48b7145248b95695cc0f9a1e1/client-fallen-held.png) |
| WIN ve gerçek fixture istatistikleri | [1080p](../evidence/campaign-campaign-7051ff446a584c6894bf89a8ef4744a8/host-final-results.png), [768p](../evidence/campaign-campaign-7051ff446a584c6894bf89a8ef4744a8/client-final-results.png) |

![Elde silah — 1080p](../evidence/finale/integrated-manual-702096db59c94bc1992a4f0b7c560fe6/host-pistol-in-hand.png)

![Yeni WIN — 768p](../evidence/campaign-campaign-7051ff446a584c6894bf89a8ef4744a8/client-final-results.png)

![Seçim gecesi başlangıcı — 1080p](../evidence/campaign-campaign-7051ff446a584c6894bf89a8ef4744a8/host-election-default-tv.png)

Bu faz performans/headroom benchmark’ı değildir. Son Host-kazanan fixture’ının 8 saniyelik depo penceresinde Host 58,85 FPS / ortalama 16,99 ms / p95 17,04 ms; Client 59,51 FPS / 16,80 ms / p95 17,00 ms ölçüldü. İki süreç, 60 FPS cap, ekran görüntüleri ve arka plandaki build/paketleme koşulları vardır; temiz iki-PC/GPU headroom iddiası değildir. Testlerde gözlenen tek kare sıçramaları manuel Final QA’da tekrar ölçülmelidir.

## Değişen dosyaların özeti

`FusionLauncher` UI partial’ları: Türkçe metinler, HUD/para/ses sunumu, Sekreter ve WIN, seçim varsayılanı, sol-tık korumaları. `RallyDisplayName`, `MatchController.Names.DisplayLabelFor`, `RallySpeechHistory.Status`, `PlayerStatusText`, `LocalDeployment.Friendly`: yalnızca sunum/mesaj. `ElectionTelevisionState`, `ElectionRoomPresentation`, `RallyElectionRoom` ve iki yerel art wrapper: Türkçe dünya yazıları. `PresentationAudio.cs`/`.Events.cs`: kanıtlanan sıfır-gain toparlanması. `RallyWarehouse`, `FinaleShotPresentation`: elde prop/muzzle konumu. Yeni `HeldFinalePistol`, `FinaleHandPoseData`, `FinaleHandPose.asset`, `FusionLauncher.Phase5A`, `Phase5AAssets`/`Phase5AChecks`; mevcut sunum testleri güncellendi. Test/assembly/startup/audit araçları `Tools` altında, teslim build’lerinin dışında. Tam 38 dosya listesi [kaynak audit JSON’unda](../evidence/source-scope-audit.json).

## Manuel iki-PC kabul listesi ve kalan sınırlar

1. Host ve Client klasörlerini **tamamıyla** aktarın; her PC kendi exe’sini çalıştırsın. Host’ta Windows kullanıcı ortamındaki `OPENAI_API_KEY` korunur; Client anahtar/Unity Hub/Ollama gerektirmez. Her PC kendi localhost:8765 Whisper servisini; Host ek olarak localhost:5166 backend’i çalıştırır. Portları internete açmayın. Oda oluştur/katıl ile aynı odaya bağlanın.
2. 1920×1080 ve 1366×768’de uzun Türkçe oyuncu isimlerini, bütün Ready ekranlarını, rol değişimini, dolar tutarlarını, defter/tam transkript ve Sekreter girişini kontrol edin. Dar Genel Profil sütununda uzun isimler mevcut tooltip ile kısalabilir; kimlikler değişmez.
3. Tab ile cursor açın; altı ses kaydırıcısını fiziksel fareyle sürükleyin. Master/kanal sıfırken başlayan sesi geri açın. Gerekirse **Varsayılana Döndür** kullanın. Mute’un STT ve giden sesi keserken gelen rakip sesini kesmediğini gerçek mikrofon/hoparlörle deneyin. Ses asset’leri aynı; lisans/provenance sınırları eski raporlardaki gibi yerel test içindir.
4. Seçim odasına girince büyük UI kapalı, TV açık olmalı. Tab→aç, Tab→kapat; E ile kendi telefonunu aç/kapat, mevcut gizli seçenekler/Ready akışı çalışmalı. Rakibin bakiyesi/alımları ve gelecekteki oylar görünmemeli.
5. Depoda kazananın elindeki prop’u her iki taraftan görün. Mevcut işaretli alana yaklaşın; FPS modunda sol tık **bir kere** finali başlatmalı. E silahı ateşlememeli. UI/slider/defter/telefon açıkken, Tab/Esc ile aynı anda veya kaybeden olarak tıklamak ateşlememeli. Tek flash/ses/impact/düşüş, yerde kalan beden, sonra doğru WIN; Ana Menüye Dön ve yeni maç.

Native Windows input otomasyonu bu oturumda kullanılamadı; UI yöntemleri, Host RPC doğrulaması, gerçek render ve programatik callback’ler test edildi. Gerçek donanım input/voice kabulü manuel kalır. Pistol mevcut basit low-poly prop’tur; yeni yüksek detay silah veya yürürken tam-body IK eklenmedi. Kısa depo tutuşu mevcut rig’den bake edilmiş sabit üst-gövde pozudur. Tam fiziksel iki-PC oynanışı/çevrimdışı internet kesintisi/API faturalandırma sürekliliği bu UI fazında iddia edilmez. **Otomatik kontrollerde açık kalan engelleyici hata yoktur.**
