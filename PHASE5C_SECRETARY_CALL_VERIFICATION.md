# Phase 5C — Sekreter seçim gecesi telefon aramaları

4 Aralık 2026. **Uygulama, temiz build/paketler, otomatik testler ve yerel iki-process Fusion doğrulaması tamamlandı.** Fiziksel iki-PC mikrofon/hoparlör/fare kabulü yapılmadı. Yeni ücretli OpenAI inference çağrısı **0**. Phase 5D, commit, merge veya push yok.

## Doğrulanmış başlangıç ve teslim

- Doğru baz: `D:\PNL_Distribution\Phase5B_SpeechTiming\Source`, `revision/phase5b-speech-timing`, [tamamlanmış Phase5B raporu](../../Phase5B_SpeechTiming/Source/PHASE5B_SPEECH_TIMING_VERIFICATION.md).
- Git `32f670678e2cc277e714c5ce43338410faf38396` **artı doğrulanmış 216 overlay girdisi**, 4853 dosyanın birebir hash eşitliği; yalnızca eski commit alınmadı. [Başlangıç manifesti](../evidence/phase5b-baseline.json).
- Yeni kaynak: `D:\PNL_Distribution\Phase5C_SecretaryCall\Source`, branch `revision/phase5c-secretary-call`; değişiklikler commit edilmedi.
- Önceki Host/Client DLL SHA256: `0d0ed2fd4802ab83368a7e40bf5936e269e6a8fdc3f0cd851da9904cc3c838c8`.
- Yeni Release/Host/Client DLL SHA256: `2992754f01c44f0714ea34851b853bb9136a0c7e6f3aa2974c31085c6e2bf45c`.

| Çıktı | Tam yol |
|---|---|
| Portable Host | `D:\PNL_Distribution\Phase5C_SecretaryCall\Host\PoliticiansNeverLie.exe` |
| Portable Client | `D:\PNL_Distribution\Phase5C_SecretaryCall\Client\PoliticiansNeverLie.exe` |
| Temiz Development | `D:\PNL_Distribution\Phase5C_SecretaryCall\Deliverables\Development` |
| Temiz Release | `D:\PNL_Distribution\Phase5C_SecretaryCall\Deliverables\Release` |

Paket sürümü `Phase5C.SecretaryCall.1`. Backend/supervisor değişmediği için doğrulanmış `Phase5B.SpeechTiming.1` servis sağlık sözleşmesi bilerek korunur. Host 3258 dosya / 1,148,429,357 bayt; Client 2902 dosya / 1,040,407,187 bayt. Runtime'lar önceki paketlerle byte-identical; Client backend/Ollama/API anahtarı içermez. Önceki bütün Phase5B kaynak dosyaları ve iki paket manifesti korunur. `Probe*` klasörleri dağıtılacak build değildir.

## Öneri hesabı ve gizlilik

`SecretaryOpportunity.TryChoose` yalnızca tamamlanmış **kamusal mevcut şehir** sayımı, nüfus, yerel oyuncunun yetkili bakiyesi ve kendi kullanılan-seçenek maskesini alır. Hiçbir snapshot, NPC, rakip bakiye/satın alma, gelecekteki sonuç veya önceden örneklenmiş gerçek etki girdisi yoktur. Bu veri MCP/LLM'ye gönderilmez.

Mevcut oy aktarımı aynıdır: `round_symmetric(population × (ownBasisPoints − otherBasisPoints) / 10000)`. Bir oy rakipten alınarak oyuncuya verildiği için görünen oy farkı aktarımın iki katı kadar kapanır. Sayım bitmeden veya toplam nüfus tutmuyorsa teklif oluşmaz.

Muhafazakâr seçim politikası: görünen fark `g` için tek taraflı **öne geçme** eşiği `floor(g/2)+1` oy. Katalogdaki kullanılmamış, karşılanabilir seçenekler arasından maksimum olası aktarımı bu eşiğe ulaşan **en ucuz** seçenek seçilir. Yalnızca beraberliğe yeten üst sınırı kesin bir kazanma fırsatı gibi sunmaz; manuel telefon/runoff kuralları değişmez. Dar farkla öndeki oyuncu için aynı büyüklükte destek güçlendirme eşiği kullanılır; ona “öndeyiz ama sonuç yakın” denir. Bu iki bağımsız oyuncunun da uygun olabilmesini sağlar, rakibin özel hamlesi tahmin edilmez.

Önceki kendi satın alımları varsa kalan +10 puan tavanı, bu seçeneklerin yayımlanmış min/max aralıklarından sınırlandırılır; gizli gerçek örnekler okunmaz. Aralık **olasılık veya garanti değildir**. Büyük fark, yetersiz bakiye veya uygun kullanılmamış seçenek yoksa arama yoktur. Oyuncu/şehir başına en fazla bir teklif; ret sonrası yeniden zil yoktur.

### Sayısal örnekler

- 120.000 seçmende 58.800 / 61.200 (49/51): öne geçmek için 1.201 oy aktarımı gerekir. $300 çiğ köfte seçeneği +0,5–1,5 puan, yani 600–1.800 oy aralığına sahiptir. Rakip hiç harcamazsa düşük örnek 59.400 / 60.600, yüksek örnek 60.600 / 59.400 olur. **Bu yalnızca sınır örneğidir; kazanma garantisi değildir.**
- Gerçek kontrollü iki-peer onay koşusu: iki taraf da $300 ödedi, bakiyeler $2.000 → $1.700. Host'un mevcut ledger'ında örnekler 127/128 basis point; net aktarım −12 oy. Sonuç **58.788 / 61.212 = 120.000**. [Ölçülen kayıt](../evidence/{"original":58800,"originalSecond":61200,"effects":[127,128],"final":58788,"finalSecond":61212,"pop":120000}/host-result.txt). Gizli etki değerleri yalnızca çıkarılmış test sürücüsünün kanıt dosyasında bulunur; oyun UI/RPC/LLM verisi değildir.
- Yanıtsız/süresi dolan koşuda etkiler 0/0; 58.800 / 61.200 aynen kaldı, bakiyeler $2.000. [Kanıt](../evidence/{"original":58800,"originalSecond":61200,"effects":[0,0],"final":58800,"finalSecond":61200,"pop":120000}/host-result.txt).
- 150.000 seçmende 72.000 / 78.000: öne geçmek için 3.001 oy gerekir. $500 seçeneğinin en yüksek 3.000 oyu yalnızca beraberliktir; bu otomatik politika, mümkünse $800/+1,5–3 puan seçeneğini tercih eder. Fiyatlar ve runoff kuralları değiştirilmez.

## Yetki, işlem ve süre

Host `BeginPhoneSpending` içinde mevcut 15 saniyelik timer ile teklifi hemen üretir. 30 saniyelik sayım ve 15 saniyelik harcama korunur; API beklemesi/süre uzatma yoktur. Mevcut on-demand OpenAI Sekreter Q&A/ActionPlan davranışı aynıdır. Yeni arama metni açıkça **“Kurala dayalı öneri”** olarak etiketlenir; isteğe bağlı AI dil zenginleştirmesi eklenmedi.

- Özel teklif, `[RpcTarget]` ile yalnız sahibine gider. Rakip teklif kimliği, seçenek, maliyet, özel bakiye veya onayı görmez. Masa telefonu kullanımının önceden izinli kamusal görünürlüğü korunur.
- ONAYLA RPC'si oyuncu kimliği veya satın alma seçeneği taşımaz. Fusion'ın authenticated `RpcInfo.Source` değeri ve Host'ta saklanan teklif esas alınır. Tam session/city/phone-start/offer-id/deadline/aktif oyuncu doğrulanır.
- Teklif, işlemden **önce** tüketilir. Kullanılmış seçenek, güncel bakiye ve güncel kendi uygunluğu tekrar kontrol edilir. Proaktif arama, E/yakınlık şartını gerektirmeyen onaylı alternatif yoldur.
- Masa telefonu ve eski onaylı ActionPlan yakınlık şartlarını korur; hepsi tek `CommitPhonePurchase` → mevcut `PhoneSpendingLedger.TryBuy` işlemini kullanır. Aynı maskeler, fiyatlar, örnekler ve +10 tavanı; ayrı bütçe veya yeni oy formülü yoktur.
- REDDET hiçbir ledger mutasyonu yapmaz, seçeneği kullanılmış saymaz. Süre/phase/session değişimi ve disconnect, teklifi ve zili kapatır; geç/replay onay yeni şehirde veya kilitli oyda çalışmaz.

## UI ve yeni varlıklar

Sağdaki dar telefon kartı (334×520 mantıksal px) portre, magenta vurgu, kısa kayarak giriş, Host-senkron kalan süre, gerçek katalog başlığı/fiyat/aralık ve kompakt ONAYLA/REDDET sunar. TV görüntüsü görünür kalır. Tam Tab paneli kendiliğinden açılmaz. Arama sırasında dünya input'u durur; kapatınca önceki panel/gizlilik durumu ve uygun odak durumunda mouse/FPS modu geri gelir. Tab/Esc reddeder. Aktif olmayan pencere güvenlik gereği mouse'u zorla yakalamaz; Tab ile yeniden alınır.

- [768p arama](../evidence/{"original":58800,"originalSecond":61200,"effects":[127,128],"final":58788,"finalSecond":61212,"pop":120000}/client-incoming-accept.png), [1080p arama](../evidence/{"original":58800,"originalSecond":61200,"effects":[127,128],"final":58788,"finalSecond":61212,"pop":120000}/host-incoming-accept.png).
- [768p arama sonrası TV](../evidence/{"original":58800,"originalSecond":61200,"effects":[127,128],"final":58788,"finalSecond":61212,"pop":120000}/client-accepted-tv.png), [1080p TV](../evidence/{"original":58800,"originalSecond":61200,"effects":[127,128],"final":58788,"finalSecond":61212,"pop":120000}/host-accepted-tv.png).
- [Aynı portreyle on-demand Sekreter](../evidence/campaign-campaign-367114792c79414194398346e4cc6676/client-sekreter.png).
- [WIN 1080p](../evidence/campaign-campaign-367114792c79414194398346e4cc6676/host-final-results.png), [WIN 768p](../evidence/campaign-campaign-367114792c79414194398346e4cc6676/client-final-results.png).

Görüntüler gerçek Unity render'ıdır, tasarım mockup'ı değildir; iki çözünürlük incelendi. Portre: `Assets/Game/Resources/Secretary/portrait.png`, bu proje için built-in **imagegen** ile üretilen özgün kurgusal yetişkin karakter; gerçek kişi/referans fotoğrafı/başka karakter kullanılmadı. [Tam üretim prompt’u](docs/PHASE5C_SECRETARY_ASSET_PROMPT.md) ve [varlık kökeni](Assets/Game/Resources/Secretary/PROVENANCE.md) kayıtlıdır. CC0 veya münhasır telif sahipliği iddia edilmez. Yeni zil `ringtone.wav`, örneksiz özgün 660/880 Hz PCM çift-zil sentezi; eski seslere dokunulmadı. Zil, mevcut **UI AudioMixer** grubunu ve Master/UI ses ayarlarını kullanır; tek AudioSource yeniden kullanılır. Köken dosyası paket `Licenses/SECRETARY_ASSETS.md` içine de konur.

## Ölçülmüş doğrulama

| Test | Sonuç | Kanıt |
|---|---|---|
| Unity / yeni fırsat sınırları | **12.096** öneri kombinasyonu; **6.003** eski yuvarlama eşitliği; tipli özel RPC sınırları, kaynak varlıkları ve iki çözünürlük | [Unity log](../evidence/unity-deliverables.log) |
| Kalıtılan Unity kontrolleri | Task1–9B/M1–M5/Ready/Overall/specialization/VoiceFix/5A/5B; 40/5/120/30/15 sözleşmeleri | Aynı log, `PHASE5C PASS` |
| Backend | **189/189**, 0 başarısız/atlanan; kontrollü sağlayıcı yanıtları, yeni inference değil | [TRX](../evidence/backend/phase5c.trx), [log](../evidence/backend-tests.txt) |
| Whisper STT | **11/11**, 2,531 sn; gerçek yerel Small CPU INT8, üretilmiş sessizlik/bozuk WAV/sınır testleri, fiziksel mikrofon değil | [log](../evidence/stt-tests.txt) |
| Tam gerçek Fusion kampanyası | İki peer, 3 şehir/345.000 seçmen, 6 slot, 6×5 sn hazırlık, 9 Ready; 40 sn tam ve erken bitiş, AI bariyeri, 3 seçim/masa alışverişi, balkon/tek atış/fall/WIN/menü; skorlar kontrollü | [Host](../evidence/campaign-campaign-367114792c79414194398346e4cc6676/host-result.txt), [Client](../evidence/campaign-campaign-367114792c79414194398346e4cc6676/client-result.txt) |
| Yeni call senaryoları | **7 ayrı iki-process koşu** (14 peer sonucu) | Aşağıdaki tablo |
| Paket servisleri | Gerçek portable STT/backend health, kimlik doğrulama, yabancı/eskimiş servis reddi, retry, owned-only cleanup | [servis testleri](../evidence/deployment-tests.txt) |
| Temiz paket açılışı | Kısıtlı PATH; Host/Client; Client Türkçe/boşluklu yol; STT hazır ve helper kapanışı | [startup](../evidence/packaging/startup.txt) |
| Temiz build/test izolasyonu | **1432 üretim metodu** Development ile Probe4'te aynı; yalnız test metotları/registry eklenir. Dev/Release/Host/Client geçici sürücü **0**, Release paket hash'leri aynı | [compiled log](../evidence/packaging/compiled-verification.txt), [JSON](../evidence/packaging/probe-isolation.json) |
| Kapsam/gizlilik | **167 kritik dosya byte-identical**; eski 4853 dosyanın 4844 tanesi yeni kaynakta aynı, yalnız 9 onaylı mevcut dosya değişti | [hash kapsamı](../evidence/source-scope-audit.json) |
| Paket taraması | 6160 dosya; beklenmeyen credential/test/PDB/Ollama 0; Client backend 0; eski manifestler ve açılış sonrası paketler korunur | [audit](../evidence/package-safety.json) |

| Koşu | Sonuç | İki peer kanıtı |
|---|---|---|
| accept | PASS — İki bağımsız özel arama; masadan uzakta onay; sahte kimlik/oturum/şehir/tick/token reddi; replay tek ücret | [Host](../evidence/{"original":58800,"originalSecond":61200,"effects":[127,128],"final":58788,"finalSecond":61212,"pop":120000}/host-result.txt), [Client](../evidence/{"original":58800,"originalSecond":61200,"effects":[127,128],"final":58788,"finalSecond":61212,"pop":120000}/client-result.txt) |
| reject | PASS — Ret: sıfır değişim, ardından E ile normal masa telefonu satın alımı | [Host](../evidence/{"original":73500,"originalSecond":76500,"effects":[58,92],"final":72990,"finalSecond":77010,"pop":150000}/host-result.txt), [Client](../evidence/{"original":73500,"originalSecond":76500,"effects":[58,92],"final":72990,"finalSecond":77010,"pop":150000}/client-result.txt) |
| expired | PASS — 15 sn dolunca zil/UI kapanır; geç onay sıfır ücret/etki | [Host](../evidence/{"original":58800,"originalSecond":61200,"effects":[0,0],"final":58800,"finalSecond":61200,"pop":120000}/host-result.txt), [Client](../evidence/{"original":58800,"originalSecond":61200,"effects":[0,0],"final":58800,"finalSecond":61200,"pop":120000}/client-result.txt) |
| race | PASS — Önce masadan aynı seçenek; mobil onay AlreadyPurchased; toplam yalnızca $300 | [Host](../evidence/{"original":58800,"originalSecond":61200,"effects":[94,96],"final":58776,"finalSecond":61224,"pop":120000}/host-result.txt), [Client](../evidence/{"original":58800,"originalSecond":61200,"effects":[94,96],"final":58776,"finalSecond":61224,"pop":120000}/client-result.txt) |
| disconnect | PASS — Arama sırasında Client çıkar: Host iptal, iki tarafta zil/UI temizliği | [Host](../evidence/secretary-disconnect-a01b86a4795e45b7b1481015148f2dc2/host-result.txt), [Client](../evidence/secretary-disconnect-a01b86a4795e45b7b1481015148f2dc2/client-result.txt) |
| large | PASS — 30/70 kamusal sonuç: iki oyuncuya da gereksiz arama yok | [Host](../evidence/secretary-large-3468a9e136a7465780f39cd61ea98813/host-result.txt), [Client](../evidence/secretary-large-3468a9e136a7465780f39cd61ea98813/client-result.txt) |
| funds | PASS — $299 bakiye: iki oyuncuya da karşılanamayacak öneri yok | [Host](../evidence/secretary-funds-96def781438f4dbb8abfa4c014318582/host-result.txt), [Client](../evidence/secretary-funds-96def781438f4dbb8abfa4c014318582/client-result.txt) |

Zil testlerinde gerçekten `AudioSource.isPlaying`, UI mixer grubu, UI volume=0 etkisi, yanıt/expiry/disconnect sonrası duruş kontrol edildi. Fiziksel hoparlörden dinleme iddia edilmez. UI callback'leri ve gerçek RPC'ler çalıştırıldı; iki gerçek bilgisayarda elle mouse/Tab tıklama kabulü hâlâ gereklidir.

## Değişen dosyalar ve kapsam

Yeni üretim dosyaları:
- `Assets/Game/Scripts/Networking/SecretaryOpportunity.cs`
- `Assets/Game/Scripts/Networking/MatchController.Secretary.cs`
- `Assets/Game/Scripts/Networking/FusionLauncher.Secretary.cs`
- `Assets/Game/Scripts/Presentation/PresentationAudio.Secretary.cs`

Mevcut dosyalardaki değişiklikler:
- `MatchController.Phone.cs`: offer başlangıcı ve ortak transaction'a delegasyon.
- `MatchController.cs`: yalnız yerel/Host offer süresi temizliği tick'leri.
- `PhoneSpendingLedger.cs`: aynı simetrik yuvarlamayı ortak saf metoda çıkarma; örnekleme/fiyat/tavan aynı.
- `FusionLauncher.cs`, `.UI.cs`: dar modal input/çizim/cleanup bağlantıları ve semantic düğme kimlikleri.
- `FusionLauncher.Assistant.cs`: aynı portreyi başlıkta gösterme; Q&A akışı aynı.
- `PresentationAudio.cs`: session reset'te yeni zili durdurma.
- `RevisionPhase1Checks.cs`: yeni build etiketi; `RevisionCampaignSmokeProbe.cs`: yeni aramayı reddedip eski masa testiyle devam eden yalnız-test adımı.

Yeni `Phase5CChecks`, `SecretaryCallSmokeProbe`, sürüme özel runner/assembler/compiled/package audit araçları ve bu rapor doğrulama içindir. Test sürücüleri yalnız `Tools/Verification` altında saklanır, **Assets ve teslim build'lerinde bulunmaz**. Scene, model, mevcut ses klibi, seçim/bağış/Overall formülü, mikrofon/voice, backend prompt/model, MCP, API veya RAG kodu değiştirilmedi.

İlk test adaylarındaki üç sürücü sorunu (avatarı hazırlıkta bekleme, PowerShell ile Türkçe test adının encoding'i, public metoda private-reflection erişimi) yalnız test sürücüsünde düzeltildi. Başarısız aday kanıtları korunur; sonuç tablosu son **Probe4** koşularına dayanır. Eski Unity orphan PDB meta uyarılarının kaynak değişiklikleri geri alındı. Derlemeyi engelleyen hata veya otomatik doğrulamada açık başarısızlık kalmadı.

## Tekrarlama ve fiziksel iki-PC kontrolü

1. İki bilgisayara **Host/Client klasörlerinin tamamını** taşıyın. İkisi de Phase5C olsun. Host Windows kullanıcı `OPENAI_API_KEY` ortam değişkenini kullanır; anahtarı kaynak/paket/Client'a yazmayın. Her PC kendi localhost8765 Whisper servisini; yalnız Host localhost5166 PoliticalAI'yi çalıştırır. Portları internete açmayın. Photon/Host OpenAI için internet gerekir. Unity Hub, sistem Python/.NET veya Ollama kurulumu gerekmez.
2. Normal üç-şehir maçta 40 sn konuşma, 5 sn HAZIRLAN, Ready, mikrofon/mute, iki yön voice ve özgün kalabalık seslerini kontrol edin. Otomatik kampanya testinin kontrollü skorları gerçek API/STT konuşma kabulü yerine geçmez.
3. Seçim odasına girişte tam Tab UI kapalı, TV görünür olmalı. Uygun yakın sonuç ve yeterli kendi bakiye varsa yalnız harcama fazında özel arama gelmeli. Uygun değilse arama olmaması normaldir; her şehre zorla arama üretilmez.
4. 1080p/768p'de portre, fiyat/aralık, sayaç ve iki düğmeyi okuyun; yalnızca kendi teklifinizi görün. Master/UI seslerini değiştirip zilin bunlara uymasını dinleyin. Voice/Crowd kanalları değişmemeli.
5. Telefon masasından uzakta ONAYLA: tek katalog bedeli düşmeli, tekrar tık ücret yaratmamalı. REDDET/Tab/Esc: para ve satın-alındı maskesi değişmemeli; süre kaldıysa E ile masa telefonu hâlâ kullanılmalı. Aynı seçenek iki yoldan tekrar satın alınamamalı.
6. Aramayı 15 sn sonuna kadar yanıtsız bırakın: kapanmalı, zil kesilmeli, geç onay etkisiz olmalı. TV/cursor/önceki UI moduna dönüşü, özellikle odağa geri dönme ve önceden açık panel durumunu elle kontrol edin.
7. Arama sırasında bir PC'yi normal çıkarın: diğer peer'in mevcut iptal kuralı çalışmalı. Menüye dönüp yeni oda açın; eski arama/zil/teklif taşınmamalı. Finale, pistol tek sol tık, fall, WIN ve menü dönüşünü kontrol edin.

Odaklı test tekrarı: sürücüyü yalnız ayrı probe build'ine ekleyin, `Phase5CChecks.Probe -revisionOutput <yeni-klasör>`; sonra `Tools/Verification/Run-Phase5CSecretary.ps1 -Build <probe-folder> -Mode accept|reject|expired|race|disconnect|large|funds`. Tam kampanya runner'ı `Run-Phase5CCampaign.ps1` içindeki probe yolunu o adayla eşleştirin. Temiz build için sürücüleri Assets'ten çıkarıp `Phase5CChecks.Deliverables -revisionOutput <yeni-klasör>` kullanın. Var olan build üzerine yazma koruması vardır.

Kalan sınırlar: fiziksel iki-PC kabulü yapılmadı; yeni canlı ücretli OpenAI testi yapılmadı (bu özellik inference gerektirmez); gerçek mikrofon/STT doğruluğu ve farklı ses cihazlarında zil/voice dengesi manuel. Öneri yalnız mevcut açık sonuç ve kendi bilinen kaynaklarıyla muhafazakâr bir fırsat taramasıdır; rakip gizli harcaması veya kazanma olasılığı tahmin etmez. 60 FPS cap korunur; bu faz headroom benchmark'ı değildir. **Phase5C tamamlandı; Phase5D başlamadı.**
