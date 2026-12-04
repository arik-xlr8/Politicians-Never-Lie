# Phase 5B — 40 saniyelik konuşma ve 5 saniyelik hazırlık

4 Aralık 2026. **Otomatik doğrulama ve yerel iki süreçli Fusion testleri tamamlandı.** Fiziksel iki-PC mikrofon/hoparlör/fare kabulü yapılmadı. Bu fazda ücretli OpenAI çağrısı gönderilmedi. Phase 5C/5D, commit, merge veya push yok.

## Teslim ve doğru kaynak

| Çıktı | Tam yol |
|---|---|
| One-Click Host | `D:\PNL_Distribution\Phase5B_SpeechTiming\Host\PoliticiansNeverLie.exe` |
| One-Click Client | `D:\PNL_Distribution\Phase5B_SpeechTiming\Client\PoliticiansNeverLie.exe` |
| Temiz Development | `D:\PNL_Distribution\Phase5B_SpeechTiming\Deliverables\Development` |
| Temiz Release | `D:\PNL_Distribution\Phase5B_SpeechTiming\Deliverables\Release` |
| Eşleşen kaynak | `D:\PNL_Distribution\Phase5B_SpeechTiming\Source` (`revision/phase5b-speech-timing`) |

Baz **doğrulanmış Phase5A_UI/Source** ve [Phase5A raporu](../../Phase5A_UI/Source/PHASE5A_UI_VERIFICATION.md). Git `32f670678e2cc277e714c5ce43338410faf38396` **artı Phase5A'nın 203 overlay girdisi**, toplam 4.841 kaynak dosyası hash eşitliğiyle kopyalandı. Yalnızca eski commit baz alınmadı. Phase5A Host/Client oyun DLL SHA256 `70fc0ff5143b4b0b9b6d79749d4b80ca46688e79820edd115a5f61df44ea768e`. [Başlangıç manifesti](../evidence/phase5a-baseline.json).

Yeni oyun/paket/backend sözleşmesi `Phase5B.SpeechTiming.1`. Release/Host/Client oyun DLL SHA256 `0d0ed2fd4802ab83368a7e40bf5936e269e6a8fdc3f0cd851da9904cc3c838c8`. Host 3257 dosya / 1,147,711,787 bayt; Client 2901 dosya / 1,039,689,617 bayt. Eski dağıtımların tam manifestleri değişmedi. `Probe`, `ProbeQueue`, `ProbeFinal` yalnızca test adaylarıdır; dağıtılacak build değildir.

## Yalnızca onaylanan iki değişiklik

1. Her sahne slotu **en fazla 40 saniye**; eşzamanlı karşı propaganda aynı pencerede. Üç şehir × iki slot = altı sahne konuşması, azami toplam canlı sahne süresi **240 saniye**. Erken bitirme korunur.
2. Mevcut hazırlık ve ilk-konuşma inceleme Ready kapılarında iki oyuncu onayladıktan sonra **tek, Host-senkron 5 saniyelik HAZIRLAN!**. Gelecek konuşmacı/karşı propaganda rolleri mevcut HUD'da gösterilir. Sayaç sıfırda doğrudan canlı konuşmaya geçer.

```text
Lobi Ready + servis hazır
  → Şehir hazırlığı: iki Ready
  → HAZIRLAN! 5 sn → Konuşma 1: en çok 40 sn / erken bitiş
  → İki rolün zorunlu değerlendirmeleri tamam / atomik geçersiz
  → Sonuç incelemesi: iki Ready
  → HAZIRLAN! 5 sn → Konuşma 2: en çok 40 sn / erken bitiş
  → İki rolün zorunlu değerlendirmeleri tamam / atomik geçersiz
  → Şehir özeti: iki Ready
  → Sonraki şehir hazırlığı; üçüncü şehirden sonra seçim gecesi
```

Maçta **6 hazırlık sayacı, 9 mevcut kampanya Ready kapısı**. Ek Ready ekranı/3 saniye/15 saniye hazırlık/30 saniye inceleme/10 saniye özet beklemesi eklenmedi. Seçim sayımı 30 sn, telefon 15 sn, runoff 30 sn, balkon 60 sn ve depo süreleri aynı.

## Uygulama ve güvenlik sınırları

- Yeni `SpeechPreparation` enum değeri **sona eklenir**; eski enum değerleri korunur. Host `PhaseTimer` oluşturur. Sadece bu fazda ve timer dolunca `BeginSpeech` çalışabilir. Duplicate Ready/başlatma ve erken End Speech girişimleri sayacı yeniden başlatamaz.
- Hazırlıkta `SpeechStartTick=0`, `SpeechDeadline=None`, `Transcripts=null`; canlı capture/influence pencereleri kapalı. Yeni ledger/AI kuyruğu/transactional audience preview ancak konuşma başladığında açılır. Mikrofon mute tercihi korunur. Önceki tur kimliğiyle gecikmiş yanıtlar yeni tura uygulanamaz. Disconnect hâlâ iptal eder.
- Ready revizyonu hazırlığa girişte sıfırlanır. İkinci konuşmada önce önceki slotun geçerli/geçersiz değerlendirme bariyeri doğrulanır, sonra slot indeksi ilerletilir; yeni slotun Pending durumu geçişi yanlışlıkla bloke etmez.
- `MaxSegments = ceil(40000/15000) = 3`. Mikrofonun mevcut otomatik uzunluğu **41 saniyeye** büyür; pipeline yeniden yazılmadı. Yaklaşık 1 saniyelik mevcut kenar bağlamı korunur: PCM istekleri nominal **16/17/11 saniye**, kelime sahipliği **0–15 / 15–30 / 30–40 saniye**. Erken bitişlerde son kısım kendi kesin bitiş zamanı ile kapanır.
- En fazla iki rol × (üç segment + bir final) = **8 değerlendirme kaydı**. Mevcut iki eşzamanlı istek sınırı, kuyruk dahil 120 saniye, boş konuşma ve atomik invalid-turn davranışı değişmedi. Final oyun metni için backend sınırı 3×2048+2 = **6146 karakter**, segment kimliği 0–2; dördüncü segment ve 6147 karakter reddedilir. Tüm RPC/JSON alan adları aynıdır; özel transkript-history payload sınırı yeterli kalır.
- `SpeechPreparation` kamusal MCP faz listesine eklendi; sadece kamusal gelecek rol/timer bilgisi taşınır. Hazırlık sayacı yeni Sekreter sorusu kabul etmez; eski izinli Ready/inceleme/özet ekranları aynı. Onaylı RAG ve Sekreter'in süre açıklamaları 40 saniyeye uyarlandı. **Puanlama prompt'u, model, API adapter'ı veya rubric değişmedi.**
- Orijinal crowd kliplerinin beş saniyede kesilmemesi için mevcut rally-ambience faz listesine hazırlık eklendi; mixer/gain/voice transport değişmedi. Seçim/balkon/depo sesi aynı.
- Eski iki-segment backend yanlışlıkla yeniden kullanılmasın diye yeni backend/supervisor health sözleşmesi eşleştirildi. Eski sözleşmeler reddedilir. Yeni port, API sağlayıcısı, paketleme sistemi veya anahtar dosyası yok.

## Ölçülmüş test sonuçları

| Test | Sonuç ve kanıt |
|---|---|
| Backend | **189/189** (mevcut 186 + 3 yeni vaka), 0 başarısız/atlanan. Kontrollü API yanıtları; [log](../evidence/backend-tests.txt), [TRX](../evidence/backend/phase5b.trx) |
| Local Whisper | **11/11**, 3,484 sn. Gerçek Small CPU INT8 ile üretilmiş sessizlik/bozuk WAV/sınır/kuyruk testleri; donanım mikrofonu değil. [log](../evidence/stt-tests.txt) |
| Unity kalıtılan zincir | Task1–9B/M1–M5/Ready/4A/4B/5A ve yeni 5B kontrolleri; temiz Dev+Release **exit 0**. [log](../evidence/unity-deliverables.log) |
| PCM/son segment | Üretim `QueueSegment` kodunda üretilmiş AudioClip ile **16/17/11 sn WAV**, üçüncü iş indeksi 2/EndMs40000; 30 saniye sonrası kelimeler ve uzun history korunur. 1,14999,15000,15001,29999,30000,30001,39999,40000 ms bitişleri ve iki rol/duplicate/red testleri geçti. Unity `PHASE5B PASS` |
| Tam Fusion kampanyası | **3 şehir, 345000 seçmen, 6 slot, 6 hazırlık, 9 Ready**, üç seçim/telefon, finale/WIN/temiz menü. Host ve Client aynı tick hedefleri/bitim segmentleri. Kontrollü skorlar; [Host](../evidence/campaign-campaign-28eac6406cbf45279d2ed3d4cdaac974/host-result.txt), [Client](../evidence/campaign-campaign-28eac6406cbf45279d2ed3d4cdaac974/client-result.txt) |
| Gerçek üretim değerlendirme kuyruğu | Tam 40 sn, iki gerçek Fusion peer, localhost kontrollü HTTP evaluator; **6 ayrı segment + 2 final, 8 benzersiz requestId**, her iki peer `Valid`, deadlock yok. Yeni OpenAI inference değil. [log](../evidence/queue-run.txt) |
| 120 sn hata davranışı | Simüle saatte119.99 bekle/120 invalid ve HTTP502 fixture: kısmi etkiler yok; önceki başarılı tur/Overall/para korunur, Ready sürer; late/duplicate reddi ve disconnect. [timeout](../evidence/invalidation-timeout.txt), [service](../evidence/invalidation-service.txt) |
| Hazırlık güvenliği | Altı sayacın her tick'inde STT capture/counter window/Ready/End Speech kapalı; Host'ta ledger/turn preview yok, para/Overall fingerprint sabit. Erken/tekrar start reddi; [tick kanıtı](../evidence/timing-peer-evidence.json) |
| Hazırlıkta disconnect | Client çıkışı Host'ta iptal; stale sayaç konuşma başlatamaz. [log](../evidence/disconnect-countdown.txt) |
| Mute/Whisper paylaşımı | İki yön, rol değişimi, mute aralıkları, kısmi son transcript; tümü mute erken slotta AI/bağış/Overall yok; yeni iki-peer lobi unmuted/tek Runner. [log](../evidence/mute-run.txt) |
| Spatial voice | İki yön/sahne PA/yakın-orta-uzak/filtre, yaklaşık199 paket/yön; STT hata sonrası ses, duplicate/self/stale reddi, ACK recovery/yeni lobi. [log](../evidence/voice-run.txt) |
| Phase5A korunum | Türkçe kompakt HUD/dolar/ses/defter, TV varsayılan gizli UI+Tab, telefon300, elde pistol/sol tık/tek shot/fall/WIN/menü geçti. Finale ve visual asset kodları byte-identical; önceki fiziksel input sınırları devam eder |
| Paketler | Gerçek portable STT+backend health, eski/yabancı backend reddi, retry/cleanup; temiz Host/Client sınırlı PATH ve Türkçe/boşluklu Client yolu. [servis](../evidence/deployment-tests.txt), [açılış](../evidence/packaging/startup.txt) |
| Derlenmiş izolasyon | **1397 üretim metodu** temiz Development ve son test build'inde aynı; sadece test/registry farkı. Temiz Dev/Release/Host/Client test sürücüsü0; 3/40/2/3/8/120/FPS60 sabitleri doğrulandı. [log](../evidence/packaging/compiled-verification.txt), [JSON](../evidence/packaging/probe-isolation.json) |
| Güvenlik/korunum | **6158 dosya** tarandı; beklenmeyen credential/test/source/PDB/Ollama0; Client backend içermez; STT baytları aynı; eski paketler ve açılış sonrası yeni manifestler değişmedi. [audit](../evidence/package-safety.json) |

Gerçek tam maçta iki süreçte eşleşen kayıtlar (64 tick/s; hazırlık 320 tick, tam konuşma 2560 tick):

| Slot | Şehir/slot indeksi | Hazırlık hedefi = canlı başlangıç | Konuşma deadline | Gerçek bitiş süresi | Segment/rol | Erken |
|---|---|---|---|---|---|---|
| 1 | 0/0 | 1762 | 4322 | 40000 ms | 3 | false |
| 2 | 0/1 | 5478 | 8038 | 31562 ms | 3 | true |
| 3 | 1/0 | 8806 | 11366 | 16547 ms | 2 | true |
| 4 | 1/1 | 10441 | 13001 | 828 ms | 1 | true |
| 5 | 2/0 | 11226 | 13786 | 875 ms | 1 | true |
| 6 | 2/1 | 11857 | 14417 | 40000 ms | 3 | false |

Puanlama karşılaştırması/gerçek API benchmark'ı yapılmadı. Yeni ücretli istek için onay istenmedi veya kullanılmadı; Phase5A'daki gerçek Sekreter çağrısı yalnızca **önceki sürümün** kanıtıdır. Güncel sürümün OpenAI adapter'ı/şema/timeout davranışı 189 kontrollü test, kaynak hash'i ve servis sağlık kontrolüyle doğrulandı.

## Gerçek görüntüler

| Görünüm | 1920×1080 / 1366×768 |
|---|---|
| HAZIRLAN! ve iki rol | [Host](../evidence/campaign-campaign-28eac6406cbf45279d2ed3d4cdaac974/host-countdown-0-0.png), [Client](../evidence/campaign-campaign-28eac6406cbf45279d2ed3d4cdaac974/client-countdown-0-0.png) |
| İkinci slotun ayrı sayacı | [Host](../evidence/campaign-campaign-28eac6406cbf45279d2ed3d4cdaac974/host-countdown-0-1.png), [Client](../evidence/campaign-campaign-28eac6406cbf45279d2ed3d4cdaac974/client-countdown-0-1.png) |
| Konuşma/HUD | [1080p](../evidence/campaign-campaign-28eac6406cbf45279d2ed3d4cdaac974/host-rally-0-0.png), [768p](../evidence/campaign-campaign-28eac6406cbf45279d2ed3d4cdaac974/client-rally-0-0.png) |
| TV varsayılan görünüm | [1080p](../evidence/campaign-campaign-28eac6406cbf45279d2ed3d4cdaac974/host-election-default-tv.png), [768p](../evidence/campaign-campaign-28eac6406cbf45279d2ed3d4cdaac974/client-election-default-tv.png) |
| WIN | [1080p](../evidence/campaign-campaign-28eac6406cbf45279d2ed3d4cdaac974/host-final-results.png), [768p](../evidence/campaign-campaign-28eac6406cbf45279d2ed3d4cdaac974/client-final-results.png) |

![Hazırlık 768p](../evidence/campaign-campaign-28eac6406cbf45279d2ed3d4cdaac974/client-countdown-0-0.png)

## Değişen dosyalar

Mevcut 4841 dosyanın 4811 tanesi byte-identical; **30 mevcut dosya değişti**, denetlenen **67 kritik dosya değişmedi**. Yeni dosyalar: `Phase5BChecks.cs`/meta, `Phase5BTests.cs`, onaylı süre eki, sürüme özel doğrulama/paketleme araçları ve bu rapor. Test sürücüleri sadece `Tools/Verification` içinde yeniden üretim içindir; Assets ve teslim build'lerinde yok. [Ayrıntılı hash kapsamı](../evidence/source-scope-audit.json).

- `Assets/Game/Editor/M5Checks.cs`
- `Assets/Game/Editor/M6AIStabilityChecks.cs`
- `Assets/Game/Editor/MatchInitializationChecks.cs`
- `Assets/Game/Editor/Phase2ReadyChecks.cs`
- `Assets/Game/Editor/RallyCampaignChecks.cs`
- `Assets/Game/Editor/RallyCityReadyChecks.cs`
- `Assets/Game/Editor/RallyPhaseGChecks.cs`
- `Assets/Game/Editor/RallyTurnChecks.cs`
- `Assets/Game/Editor/RevisionPhase1Checks.cs`
- `Assets/Game/Scripts/Networking/FusionLauncher.UI.cs`
- `Assets/Game/Scripts/Networking/LiveMcpBridge.cs`
- `Assets/Game/Scripts/Networking/MatchController.Campaign.cs`
- `Assets/Game/Scripts/Networking/MatchController.cs`
- `Assets/Game/Scripts/Presentation/PresentationAudio.Events.cs`
- `Assets/Game/Scripts/Speech/RallyTranscriptLedger.cs`
- `Backend/PoliticalAI/Commander/AdvisorContext.cs`
- `Backend/PoliticalAI/Commander/CommanderService.cs`
- `Backend/PoliticalAI/Commander/M2_RUNTIME.md`
- `Backend/PoliticalAI/KnowledgeBase/Approved/campaign-v1.md`
- `Backend/PoliticalAI/Live/LiveEndpoints.cs`
- `Backend/PoliticalAI/Live/LiveStateStore.cs`
- `Backend/PoliticalAI/Speech/SpeechEvaluator.cs`
- `Backend/PoliticalAI/Tests/LiveMcpTests.cs`
- `Backend/PoliticalAI/Tests/M5Tests.cs`
- `Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md`
- `README.md`
- `Tools/Deployment/Supervisor/ServiceSupervisor.cs`
- `Tools/Deployment/Tests/Program.cs`
- `Tools/Verification/M6AIStabilitySmokeProbe.cs`
- `Tools/Verification/RevisionCampaignSmokeProbe.cs`

Eski tarihsel doğrulama raporları korunur. Güncel teknik spesifikasyonun başına 5B öncelikli ek getirildi. Altı orphan Photon PDB meta dosyasının Unity importer kaynaklı kaldırılması/değişimi eski baytlara geri alındı.

## Giderilen test altyapısı sorunları

İlk yeni editor testinde history parçalama metodunun adı `Split` yazılmıştı; gerçek `Parts` API'sine düzeltildi. İlk STT komutu sistem Python'ında faster-whisper bulamadı; doğrulanmış paketin Python3.12 runtime'ıyla tüm11 test çalıştırıldı. İlk tam kampanya üçüncü şehir öncesi test kanıt dosyasının eşzamanlı okuma/yazma kilidiyle durdu; yalnızca sürücünün geçici dosya→atomic rename akışı düzeltildi ve tam kampanya tekrar geçti. Oyun mantığı bu dosyaları okumaz. Derlenmiş kod denetiminde constructor'daki counter endpoint dizisinin2→3 sabit farkı ayrıca doğrulandı; başka constructor farkı kabul edilmez.

## Manuel fiziksel iki-PC kontrol listesi / kalan sınırlamalar

1. Host ve Client **klasörlerinin tamamını** ayrı Windows PC'lere taşıyın. İkisi de Phase5B olmalı. Host Windows kullanıcı `OPENAI_API_KEY` ayarını kullanır; anahtarı dosyaya/Client'a koymayın. Her PC bağımsız localhost8765 Whisper; yalnızca Host localhost5166 PoliticalAI. Portları internete açmayın. İnternet Photon/Host OpenAI için gereklidir.
2. İlk şehir hazırlığında tek kişi Ready→beklemeli; ikinci Ready→iki ekranda HAZIRLAN!5→0; roller doğru; sayaç biterken40 sn başlamalı. Hazırlıkta söyledikleriniz transkripte girmemeli. Her şehirde ikinci konuşmada aynı5 sn, toplam6 sayaç.
3. Her iki oyuncu 0–15,15–30 ve30–40 aralıklarında ayırt edilebilir Türkçe cümle söylesin. Son10 saniyenin defterde birebir bulunduğunu, karışmadığını,30'da kesilmediğini kontrol edin. 8,20,35 saniyelerde erken bitirmeyi ayrı maçlarda deneyin. Gerçek STT doğruluğu/cihaz başlangıç gecikmesi bu otomatik fixture'larla garanti edilmez.
4. Hazırlık→konuşma geçerken mute tercihinin korunduğunu; STT/giden ses kapalıyken rakip sesinin normal kaldığını; yakın/uzak karşı propaganda ve sahne sesini iki yönde dinleyin. Orijinal kalabalık klipleri ve altı ses kontrolü aynı kalmalı.
5. AI bitmeden Ready ilerlememeli; gerçek servis sorunu puan uydurmamalı. İki Ready sonrası sonraki konuşma/şehir; eşit Genel Profil, uzmanlaşma, dolar/bağış ve özel alışveriş bilgilerini kontrol edin. Bu fazda gerçek ücretli API inference kabulü yapılmadı.
6. Üç şehrin seçim sayımı/15 sn telefon, gerekirse runoff; balkon, elde pistol ve UI kapalıyken kazananın tek sol tık atışı, düşüş/WIN, menü/yeni maç. Gerçek fare/klavye ve telefon erişimini ayrıca deneyin. Hazırlıkta bir PC çıkarsa diğerinde iptal olmalı; yeni maç eski sayaç/mute/Ready taşımamalı.

Yerel iki süreçli testler fiziksel iki-PC/hoparlör/gerçek mikrofon kabulü değildir. Screenshot'lar Unity render'ıdır, mockup değildir. 60 FPS cap korunmuştur; bu faz performans headroom benchmark'ı değildir. Mevcut Windows-only analyzer uyarıları ve Unity importer uyarıları build'i engellemedi. Otomatik doğrulamada açık engelleyici hata kalmadı. **Phase5B burada durur.**
