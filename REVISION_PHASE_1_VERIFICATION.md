# Revision Phase 1 — Üç şehir / 30 saniye doğrulaması

**Sonuç: PASS (otomatik ve yerel iki süreçli kontroller).** 4 Aralık 2026. Fiziksel iki-PC mikrofon/hoparlör kabulü yapılmadı. Yalnızca Phase 1 uygulandı; commit, push veya branch merge yapılmadı.

## Kaynak ve izolasyon

- Doğrulanan oynanabilir temel: `D:/PNL_Distribution/M6AIStabilityFix/Source`, `fix/m6-ai-render-pacing`, commit **32f670678e2cc277e714c5ce43338410faf38396**.
- Mevcut M6AIStabilityFix Release / Host / Client `Assembly-CSharp.dll` aynıydı: `f68bb228db4e172a035fbe20f9a1b5a188e609bc95f34cff4a8ee05c739d64d9`. Eski BUILD_INFO'daki önceki taban etiketi yerine gerçek kaynak commit'i ve doğrulanmış paket eşleşmesi esas alındı.
- Bu gerçek temel **90 saniye, iki slot, beş şehir** içeriyordu; istekteki 30 saniye ek onayı uygulanmıştır. Classic60 kodu alınmadı.
- İzole branch: **revision/phase1-three-cities-30s**; worktree: `D:/PNL_Distribution/RevisionPhase1_3Cities30s_v1/Source`.
- Önceki M6 Host/Client tüm dosya hash'leri paketleme öncesi/sonrası eşleştirildi; kaynak worktree temiz kaldı. C: ana proje, Classic60, Mac hazırlığı ve akademik dağıtım değiştirilmedi. Önceki build'ler silinmedi/üzerine yazılmadı. Yeni değişiklikler commit edilmemiştir.

## Uygulanan sözleşme

| Alan | Sonuç |
|---|---|
| Aktif şehirler | İzmir 150.000, Konya 120.000, Erzincan 75.000; toplam **345.000** |
| Kimlik/sıra | Eski şehir kimlikleri 0, 1, 3 korunur; sıra indeksi 0–2. Tekrarsız rastgele sıra ve aynı altı eksenli dağılım algoritması |
| Konuşmalar | Her şehir iki slot, oyuncu başına bir sahne konuşması; **30 saniye** azami; maçta **6** sahne konuşması |
| Karşı propaganda | Eşzamanlı, aynı pencere; ilk konuşmacı rastgele, erken End Speech korunur |
| STT / AI kapasitesi | Rol başına en çok **2 × 15 saniye**; kısmi erken kuyruk sonu; slot başına 4 segment + 2 final = **6 kayıt** |
| Ready / seçim | Yalnızca 1→2 ve 2→3 kapıları; üçüncü özetten doğrudan seçim gecesine; üç kilitli sonuç |
| Kazanan | **En az 2/3 şehir**; toplam popüler oy üstünlüğü bu kuralı geçersiz kılamaz |
| Korunan zamanlar | Hazırlık15, özet10, Ready geri sayım3, inceleme30, AI120 (kuyruk dâhil), sayım30, telefon15, balkon60, depo eylemi6 saniye; FPS60 |

Mikrofon süresi, segment sınırları ve AI kuyruk kapasitesi zaten SpeechSeconds'ten türetiliyordu; mikrofon/voice/STT uygulaması yeniden yazılmadı. Yeni 30s sabiti bunları 30.000ms / iki segment / altı değerlendirmeye indirir. Backend yalnızca kimlik ve metin sınırlarını günceller (city0–2, segment0–1, final4097 karakter). Orijinal Llama prompt'u, altı ideoloji, beş kalite kriteri ve model ayarları değişmedi.

Backend health uyumluluk etiketi ile Supervisor eşlemesi `RevisionPhase1.1` oldu. Bu dar değişiklik, çalışır durumdaki eski M6 backend'inin eski beş şehir/90s RAG bilgisiyle yeniden kullanılmasını engeller. Endpoint/API göçü yoktur. Uygun mevcut Ollama/STT yeniden kullanılabilir; yabancı/eski backend kapatılmaz, kullanıcıya kapatıp Retry yapması söylenir.

## Değişen dosyalar ve nedenleri

- `Assets/Game/Scripts/Networking/MatchCityData.cs`, `MatchController.cs`: aktif şehir kümesi, süre, türetilmiş kapasiteler.
- `MatchController.AI.cs`, `.Election.cs`, `.Phone.cs`, `.Runoff.cs`, `.Victory.cs`: şehir indeksleri, kilitli kayıt/election sınırları, 2/3 galibiyet.
- `AI/RallySpeechHistory.cs`, `Networking/PhoneActionPlan.cs`, `LiveMcpBridge.cs`: geçmiş ve yetkili istek/projeksiyon sınırları.
- `FusionLauncher.UI.cs`, `.ResultsUI.cs`, `.VictoryUI.cs`, `.Warehouse.cs`, `Presentation/ElectionTelevisionState.cs`: üç şehrin metinleri, geçmiş düğme/sonuç satırı sayısı; görsel tasarım değişmedi.
- `Presentation/PresentationAudio.Events.cs`: yalnızca şehir indeks kontrolü; hiçbir ses/karışım değişmedi.
- `Backend/PoliticalAI/Speech/SpeechEvaluator.cs`, `Live/LiveStateStore.cs`, `Live/LiveEndpoints.cs`: girdi/projeksiyon sınırları ve paket uyumluluğu.
- `KnowledgeBase/Approved/{campaign,economy,election,timeout}-v1.md`: yalnızca kamusal güncel kural bilgisi. Timeout belgesindeki eski altı-slot açıklaması da fiili iki-slot akışına düzeltildi; 120s kuralı değişmedi.
- `Tools/Deployment/Supervisor/ServiceSupervisor.cs`: eşleşen health etiketi. Yeni paketleme/derlenmiş kod kontrol araçları; mevcut mimari korundu.
- Editor/backend testleri, çıkarılabilir iki-süreç fixture'ları ve launcher'ları yeni sınırlara uyarlandı. `RevisionPhase1Checks.cs` yeni izole build girişidir.
- `Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md` §12 ve README güncellendi. Kasım27 belgesi, tarihsel M5 §11 ve şehir sanat varlıkları silinmedi. Akademik belgeler yenilenmedi.

Tam dosya bazlı neden envanteri: [modified-files.json](../evidence/modified-files.json). Unity'nin oluşturduğu alakasız orphan-meta/satır sonu farkları geri alındı; görsel varlık, render ayarı veya ses değişikliği bırakılmadı.

## Otomatik ve iki-süreç kanıtları

| Kontrol | Gerçek sonuç / kanıt (`../evidence/`) |
|---|---|
| Unity compile + eski kritik test zinciri | PASS; `unity-clean-builds.log`. Phase A–I, isim/UI/privacy, M1–M5, VoiceFix mimarisi, AI invalidation ve final testleri |
| Şehir üretimi | 256 seed'de yalnızca 0/1/3, her maç345000; 6 farklı sıralamanın tümü. 2/4 nüfus sorgusu reddedildi; kamu yüzdeleri100 |
| Süre/kuyruk | 30s, iki slot, iki segment, altı kayıt derlenmiş sabitleri; erken bitiş 1/14999/15000/15001/29999/30000ms, tekrarlı/stale/3. segment reddi |
| Seçim / telefon / runoff | 829872 tick örneği; 9216 eşzamanlı maske/nüfus kombinasyonu +2500 satın alma aralık örneği;30603 runoff puan örneği +1000 seeded fallback; korunmuş30/15/120 sınırları |
| Kazanan | 8 olası üç-şehir galip dizisi; 2–1 ve3–0, iki oyuncu yönü, popüler oydan bağımsız; eksik/çift/bozuk kayıt reddi |
| Backend | **147/147**, sıfır skip; `backend-tests/revision-final.trx`. Her iki rol/final, kaldırılmış şehir ve indeks reddi, schema, MCP/ActionPlan/RAG/kimlik/private-canary testleri |
| Gerçek STT motoru | **11/11**, Small CPU INT8; `stt-packaged-tests.txt`. Üretilmiş sessizlik, WAV/truncation, kuyruk, iki eşzamanlı istek, hata temizliği/geri kazanım; fiziksel konuşma değil |
| Tam maç, iki Fusion süreci | `campaign-campaign-211673bbc8d14e0a81518b997965aed9`: kontrollü puanlar, hızlandırılmış geçişler; altı konuşma, iki Ready kapısı/reset/duplicate, üç seçim ve üç telefon alışverişi/oyuncu, kilitli snapshot'lar345000, gizli Host verisinin Client'ta yokluğu, eski sonuç reddi, Overall%80/%20, üç bağış/oyuncu. Her iki peer sonunda **winner1 / 2–1**, balkon–depo–MatchComplete |
| Tam 30s AI kuyruğu | `queue-91ea3454b0b64c94a960d547d0edc458`: gerçek Fusion + kontrollü HTTP; dört segment ve iki final, altı benzersiz istek, iki peer Valid |
| Ses/STT/yeniden oturum | `multiplayer-990bb6bf7d9241fab06ce274831b625e`: gerçek PCM/mixer, sentetik ortak mikrofon klibi, Host↔Client ve rol değişimi. Sahne gain1; karşı propaganda yakında≈1/uzakta≈0.457, post-mixer sinyali mevcut. Duplicate/stale/self reddi, STT arızasında ses devamı, disconnect iptali/temizlik ve yeni iki-oyunculu lobby PASS |
| Client galibi ve final temizliği | `warehouse/integrated-client-740303124f074100aa559f36a8b30205`: Client2–1 kazanır; yetkisiz/uzak/stale E reddi, tek atış/düşme, yerde sabit poz,6s eylem, değişmez oy/Overall/para, ana menü, yeni lobby/aynı isimler/tek Runner PASS |
| Temiz paket başlangıcı | `packaging/clean-startup/results.txt`: gerçek Release Host/Client, daraltılmış PATH, kurulu Python/.NET gerekmeksizin STT hazır; Türkçe/boşluklu Client yolu; zorla parent çıkışında helper/servis temizliği |
| Servis güvenliği | `service-tests.txt`: eski backend reddi, uygun yeni backend/auth reuse, foreign key reddi, port çatışmasına zarar vermeme, corrupt model reddi, Retry, Client'ta AI açmama, local Small, gerçek Llama warmup, taşınabilir Ollama offline başlatma, sahip olunan süreçleri temizleme PASS |
| Derlenmiş izolasyon | `packaging/compiled-package-checks.json`, `probe-isolation.json`: Development/Release/Host/Client'ta probe yok; Release ile paket DLL'leri aynı; test build'inde **1334** üretim metodu birebir aynı. Ekler test sınıfları/anonim fixture kayıtları ve Unity script registry. Voice, hareket, telefon, düşme, Commander ve NPC hesap IL'leri korunur (NPC ctor yalnızca türetilmiş şehir sınırı5→3) |

### Gerçek Ollama (tam kampanya tekrarı yapılmadı)

`packaging/real-fusion-0c0a9fede78c444eb4a2d9e4ad1df1b5`, `real-inference-summary.json`:
- Yeni taşınabilir Supervisor/PoliticalAI, mevcut uyumlu yerel **llama3.1:8b** kullanıldı. Model çıkarımı gerçektir; STT metinleri kontrollü sentetik girdilerdir.
- İki gerçek Fusion peer, azami30s tur, dört segment + iki final: **6/6 başarılı**, iki tarafta Valid.
- Gözlenen tur duvar süresi29.980s (render/snapshot örnekleme); yetkili tick farkı tam30s.
- Konuşma sonundan Valid'e **15.645s**; istek başına en yüksek ölçülen kuyruk dâhil yaş **8.120s**.
- Çıkarım ortalaması **3.625s**, min3.401s, max4.137s. Kritik sınır **120s** korunur. Bunlar bu yerel/sentetik/ısınmış-model koşulunun ölçümüdür, tüm donanımlara garanti değildir.
- Backend auth'suz health401/403 ve aynı Windows kullanıcısında ikinci paket engeli doğrulandı. Üretim tek-paket lease'i değiştirilmedi: ikinci Fusion peer bare probe'dur; Client paketi ayrıca temiz başlangıç testinden geçti.

## Ekonomik etki — otomatik dengeleme yok

Bağış aynı kalır: `round(5 × (quality + averageAudienceSupport))`, geçerli kendi sahne konuşması başına0–1000PC. İlk bakiye0, karşı propaganda için ayrı bağış yok, invalid/boş puansız slot kazanç sağlamaz. İlk Overall doğrudan kurulup sonraki konuşmalarda%80 eski+%20 yeni uygulanır.

| Ölçü | Önceki M6 | Phase1 |
|---|---:|---:|
| Sahne/bağış fırsatı oyuncu başına |5|3|
| Maçtaki toplam sahne slotu |10|6|
| Kişi başına teorik bağış tavanı |5000|3000|
| Örnek: kalite50 ve destek50 her sahnede |2500|1500|

Fırsat ve teorik tavan **%40 azalır**; bunun gerçek kazanç/oy etkisi kısa konuşma ve oyuncu performansına bağlıdır. Telefon seçenekleri **300/500/800/1200/2000** kalır. Her şehirde aynı seçeneği bir kez almak üç şehirde toplam900/1500/2400/3600/6000PC gerektirir. Oyuncu başına3000 tavanıyla1200 veya2000 seçeneği üç şehirde birden alınamaz; tek şehirde beş seçeneğin toplam4800 bedeli de bu tavanı aşar. Önceden tüm beş şehirde aynı seçeneğin toplam bedeli1500/2500/4000/6000/10000 idi. Fiyat, başlangıç parası, bağış formülü veya+10pp sınırı artırılmadı; yeni dengeleme ayrı onay gerektirir.

## Yeni teslim yolları

- **Host:** `D:/PNL_Distribution/RevisionPhase1_3Cities30s_v1/Host`
- **Client:** `D:/PNL_Distribution/RevisionPhase1_3Cities30s_v1/Client`
- Temiz build'ler: aynı kökte `Development/` ve `Release/`.
- Her pakette `PoliticiansNeverLie.exe` açılır; tüm klasör birlikte taşınır. Client Unity Hub/Ollama kurulumu istemez. Her PC kendi localhost STT8765 servisini kullanır; AI/backend yalnızca Host'tadır.
- Host yaklaşık **7.86GiB**, Client **0.97GiB**. Oyunun Release/Host/Client DLL SHA256: `91ca3c92340bee5193a9dee830d11c7c48328e3f6e0a74e6a1fb499257ae79ce`.
- Portlar8765/5166/11434 public/LAN'a açılmaz. Eski paketle aynı anda çalıştırmayın; önce kapatın. Yeni Host ve Client birlikte kullanılmalı; M6/Classic60/Mac eski istemciyle karıştırmayın.
- `Probe`, `Probe2`, `Probe3`, `evidence/packaging/HostProbe`, `Source`, `Staging` teslim paketi değildir. Release'te geçici sürücü yoktur. ZIP/akademik paket yenilenmedi.

## Sınırlar ve fiziksel iki-PC kontrol listesi

1. İki yeni paketi farklı Windows PC'lerde açın; isimleri girin, Host oda kurar/Client katılır, servisler hazırken Ready verin. Eski backend portu tutuyorsa onu normal kapatıp Retry yapın.
2. İzmir/Konya/Erzincan'ın birer kez rastgele geldiğini ve kamusal yüzdelerin100 olduğunu kontrol edin. Her şehirde iki oyuncu birer30s sahne konuşması yapmalı. Birini8–12s'de End Speech ile bitirin; tam30s ve erken kısmi son metni notebook'ta inceleyin.
3. İki yönde aynı anda gerçek mikrofonla konuşun; STT ayrı oyuncularda kalmalı, stage tüm alanda, counter yakın/uzak duyulmalı. Kişisel mikrofon doğruluğu/ağ gecikmesi bu otomasyonda fiziksel olarak test edilmedi.
4. Şehir1/2 özetlerinden sonra iki ayrı Ready; şehir3'ten sonra ek Ready olmadan seçim. Üç adet30s sayım/15s telefon; para yalnızca sahibi tarafından görülmeli, önceki kilitli sonuç değişmemeli.
5. En az iki şehir alan kişi balkon60s/erken End, kazanan E, tek atış/düşme ve WIN görmeli. Ana menüye dönüp yeni maçı başlatın; eski şehir/para/isim eşleştirmesi sızmamalı. Aktif maçta Client'ı kapatınca Host iptali görünmeli.
6.1920×1080 ve1366×768'de Tab, notebook, şehir1/3–3/3 göstergeleri/üç sonuç satırı ve telefon düğmelerini gözle kontrol edin. Mevcut layout geometri testleri geçti; gizli pencere screenshot'ları siyah çıktığı için bu görseller gerçek görsel kabul kanıtı sayılmadı.

İlk kampanya denemesi terminal sonuç dosyasının tekrar yazılmasındaki fixture paylaşım yarışında kaldı; atomik tek yayınla düzeltildi ve tüm maç yeniden geçti. Eski voice fixture yeni oda kurulmadan Client'ı başlatıyordu; yalnızca fixture'ın Host-ready beklemesi düzeltildi ve ses/yeni oturum tekrar geçti. `-nographics` depo testi instancing desteklemedi; D3D ile tekrarlandı ve geçti. İlk STT denemesinde sistem Python'unda faster-whisper yoktu; paketin Python3.12'siyle11/11 geçti. Bunlar gizlenmiş üretim hataları olarak raporlanmadı.

Mevcut Llama anlamsal puanlama sınırlamaları ve önceki public-release lisans belirsizlikleri korunur; model/rubrik/lisanslar bu fazda değiştirilmedi. Normal render'da kararlı60FPS tüm donanımlar için yeniden benchmark edilmedi; cap60 doğrulandı. Fiziksel iki-PC kabulü bekliyor; otomatik kontrollerde çözülmemiş Phase1 işlevsel hata yok.
