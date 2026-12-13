# Ekran Perdesi 1.2.0 — İnceleme, düzeltmeler ve öneriler

Tarih: 11 Kasım 2026 · Yapay zekâ destekli kod incelemesi (yazarın isteğiyle) · Not: bu belge yayın öncesinde kişisel yol ve dosya adlarından arındırıldı.

## 0. Özet

- **Özgün kaynak kod kaybolmuştu.** Yazarın bilgisayarında proje dosyası bulunamadı; yalnızca yayımlanmış exe vardı. Bu yüzden kaynak, **yazarın kendi 1.1.0 exe'sinden geri derlendi**: tek dosya paketi açıldı (`EkranPerdesi.dll`, 147 KB), ILSpy (`ilspycmd` 11.2) ile C# projesine çevrildi (36 dosya, ~4300 satır, WinForms, .NET 10).
- Geri derlenen proje **hiç değiştirilmeden** derlendi ve özgün yayın ayarlarıyla (self-contained + tek dosya + composite ReadyToRun) 128.967.590 baytlık bir exe verdi (özgün: 128.844.506). Bu "temel" yapı çalıştırılıp özgün exe ile aynı davrandığı görüldü (aynı pencere, aynı kısayollar, aynı ayar dosyası, aynı gama değerleri).
- 18 sorun düzeltildi (aşağıda). Ayar dosyası biçimi aynı kaldı: yeni sürümle perde aç/kapat yapıldıktan sonra canlı `settings.json` yedeğiyle **bayt bayt aynıydı**.
- 1.2.0 exe: 49.322.166 bayt, SHA-256 `843246cf058101cd008a7d280932dcdbcf50b8d9b8f8a5dee6c8de690305cfd9`.
- Özgün 1.1.0 exe: 128.844.506 bayt, SHA-256 `57ef1a76ca5add2150b74e506177e4596845ddbe2c7d68dfb4937cf3b7e61b39`.
- Özel geliştirme geçmişi: 1) değiştirilmemiş geri derleme, 2) derlenebilir temel proje, 3) 1.2.0 düzeltmeleri, 4) belgeler. Açık kaynak depo tek bir temiz başlangıç commit'i ile yayımlandı.

## 1. Uygulama ne yapıyor?

Sistem tepsisinde yaşayan, görünür penceresi olmayan küçük bir Windows aracı:

1. **Karartma perdesi**: seçili ekranın sol kenarını kaplayan siyah şerit. Ctrl+Alt+P, tepsi simgesine çift tık ya da exe'yi ikinci kez çalıştırmak (görev çubuğuna sabitli simge) aç/kapat yapar. Sağ kenardaki tutamaçla genişlik ayarlanır; Esc gizler. "Pencereleri uzak tut" açıksa perde bir AppBar olarak çalışma alanını ayırır ve 700 ms'de bir pencereleri perde alanından dışarı iter.
2. **Yazılımsal parlaklık / renk teması**: ekran başına gama rampası (olmazsa yarı saydam, tıklamayı geçiren katman). Ctrl+Alt+Artı/Eksi (hedef ekran), tepsi simgesi üstünde tekerlek (tüm ekranlar), menü.
3. **Pencere düzeni (ızgara/snap)**: ekran başına 1–6 × 1–6 ızgara; pencereyi sürüklerken Ctrl ile bölgeler görünür, bırakınca oturur; Ctrl+Alt+Ok ile komşu bölge, Ctrl+Alt+G ya da sürüklerken çift Ctrl ile otomatik dizme.
4. **Ek**: 20-20-20 göz molası hatırlatıcısı, Windows ile başlat, ayarların `%APPDATA%\EkranPerdesi\settings.json` içinde saklanması.

## 2. Bulunan ve düzeltilen hatalar

"Canlı" = bu bilgisayarda (2 × 1920×1080, %100 ölçek, Türkçe Q klavye, tr-TR) hem eski (1.1.0 yeniden derlemesi) hem yeni sürümle çalıştırılıp gözlendi. "Kod" = yalnızca kod okuyarak.

| # | Sorun | Nerede | Nasıl görünüyordu | Düzeltme | Doğrulama |
|---|-------|--------|-------------------|----------|-----------|
| 1 | **AltGr + "-" (`\|` karakteri) yazılamıyor, parlaklık düşüyor** | `MaskForm.RegisterHotKeys`, `HotKeyManager` | Türkçe Q'da AltGr = Ctrl+Alt. `RegisterHotKey(Ctrl+Alt+OemMinus)` tuşu yutuyordu. Test: `a`, AltGr+`-`, AltGr+`<`, AltGr basılıyken iki kez `-`, `b` → 1.1.0'da metin `a\|b`, DISPLAY30 parlaklığı %45→%20. | AltGr ile karakter üreten tuşlar (kurulu klavye düzenlerine bakılarak) artık `RegisterHotKey` yerine mevcut klavye kancasında, yalnızca **sol Alt** ile ele alınıyor; sağ Alt (AltGr) basılıysa tuşa dokunulmuyor. | Canlı: 1.2.0'da metin `a\|\|\|\|b`, parlaklık değişmedi; Ctrl+Sol Alt+`-` hâlâ %45→%35 yapıyor. |
| 2 | **Ctrl+tık, pencereyi ızgara bölgesine fırlatıyor** | `WindowDragSnapManager.Poll` | Izgara açık bir ekranda Ctrl basılıyken sol tuşa basmak yetiyordu; pencerenin sürüklenip sürüklenmediğine bakılmıyordu (Gezgin'de Ctrl ile çoklu seçim, tarayıcıda Ctrl+tık). Test penceresi yerinden oynatılmadan (2300,-800,2720,-580) → (2410,-1080,3370,-540) oldu. | Bölge gösterme/oturtma yalnızca pencere gerçekten taşınıyorsa: `GUI_INMOVESIZE` ya da fare tuşu basılıyken konumu değiştiyse. | Canlı: 1.2.0'da Ctrl+tık pencereyi oynatmadı; başlık çubuğundan gerçek sürükleme + Ctrl yine bölgeye oturttu. |
| 3 | **Çökme/zorla kapatma sonrası ekran kalıcı karanlık** | `DisplayGammaManager.Apply` | "Özgün" gama rampası ilk uygulamada okunuyor. Uygulama karartılmışken öldürülürse yeni kopya karartılmış rampayı "özgün" sanıyor; çıkışta ve "%100"de ekran karanlık kalıyor. 1.1.0: `taskkill /F` + yeniden başlat + normal çıkış → rampa %37'de kaldı. | Okunan rampa karartılmış görünüyorsa (üç kanalın en yüksek değeri < %97) doğrusal rampa özgün kabul ediliyor, günlüğe yazılıyor. | Canlı: aynı senaryoda 1.2.0 çıkışta %100'e döndü. |
| 4 | **Uyku/kilit/RDP/ekran değişimi sonrası parlaklık ayarı kayboluyor** | `MaskForm.WndProc`, `BrightnessOverlayManager` | Windows bu olaylarda gama rampasını sıfırlar; uygulama yalnızca `WM_DISPLAYCHANGE`'te ve bir kez yeniden uyguluyordu. Menü %45 derken ekran %100 kalabiliyordu. | (a) `WM_POWERBROADCAST` (uyanma), `WM_WTSSESSION_CHANGE` (kilit açma, konsol/RDP bağlanma), `WM_DPICHANGED`, `WM_DISPLAYCHANGE` sonrası 1,2 sn ve 5,2 sn'de iki kez yeniden uygulama; (b) 10 sn'de bir "rampa özgün/doğrusal değere dönmüş mü" denetimi (başka programın bilerek koyduğu rampayla çekişmez). | Canlı ama **sentetik**: rampa dışarıdan sıfırlandı → 8,0 sn'de geri geldi; pencereye gönderilen sahte uyanma/kilit açma iletileriyle 1,1–1,2 sn'de geri geldi. Gerçek uyku/RDP denenmedi. |
| 5 | **Her açılışta perde bir an görünüp kayboluyor** | `MaskForm.OnShown` | `Application.Run` formu gösteriyor, perde kapalıysa `OnShown` gizliyordu. 1.1.0: açılışta pencere görünür yakalandı. | `SetVisibleCore`: ilk çağrıda yalnızca pencere tanıtıcısı oluşturuluyor; perde açıksa gösteriliyor. | Canlı: 1.2.0'da açılış boyunca pencere hiç görünür olmadı; perde açık kaydedilmişse açılışta görünür geldi. |
| 6 | **PerMonitorV2 DPI modu hiç etkin olmamış** | `Program.Main` | Üretilen `ApplicationConfiguration.Initialize()` önce SystemAware ayarlıyor, ardından gelen `SetHighDpiMode(PerMonitorV2)` etkisiz kalıyordu. Çalışan 1.1.0 sürecinde `GetProcessDpiAwareness` = 1 (System) ölçüldü. Farklı ölçekli ekranlarda `Screen.Bounds` (sanallaştırılmış) ile DWM pencere sınırları (fiziksel) uyuşmaz. | `ApplicationHighDpiMode=PerMonitorV2` proje ayarı; `WM_DPICHANGED` sonrası düzen yeniden uygulanıyor. | Günlük: "DPI modu=PerMonitorV2". İki ekran da %100 olduğu için karışık DPI davranışı **doğrulanamadı**. |
| 7 | **Bozuk ayar dosyası sessizce siliniyor; kayıt atomik değil; hatalar yutuluyor** | `AppSettings.Load/Save` | Okuma hatasında varsayılanlar yükleniyor, ilk kayıtta kullanıcının dosyası eziliyordu. `File.WriteAllText` doğrudan hedefe yazıyordu (yarım dosya riski). `catch {}` ile hiçbir iz kalmıyordu. | Bozuk dosya `settings.bozuk-TARİH.json` olarak saklanıyor + günlük + tepsi uyarısı; kayıt geçici dosya + yer değiştirme, 3 deneme; gecikmeli kayıt başarısızsa yeniden deneniyor; okuma paylaşımlı. Ayrıca: yorum, sondaki virgül, tırnak içinde sayı kabul ediliyor; **tanınmayan alanlar kaydederken korunuyor**; `NaN` değerleri temizleniyor. | Canlı: `"WidthFraction": 0,5` içeren bozuk dosya → yedek kopya oluştu, uygulama açıldı, yeni dosya geçerli JSON. Elle düzenlenmiş dosya (küçük harfli alan, `"0.25"`, bilinmeyen `GelecekSurumAlani`) doğru okundu ve alan korundu. |
| 8 | **Kısayol kaydı başarısızlığı sessiz** | `MaskForm.RegisterHotKeys` | `RegisterHotKey` dönüş değeri atılıyordu; başka program kısayolu tutuyorsa kullanıcı neden çalışmadığını göremiyordu. | Başarısız kısayollar günlüğe (Win32 hata koduyla), tepsi uyarısına ve Davranış menüsüne yazılıyor. | Canlı: başka süreç Ctrl+Alt+G'yi aldı → günlükte "Win32 hata 1409 = başka bir program kullanıyor"; diğer kısayollar çalıştı. Tepsi balonu ekran görüntüsünde **görülmedi** (bu bilgisayarda bildirimler kapalı olabilir). |
| 9 | **Günlük yok; hata penceresi fırtınası; ikinci kopya sinyalinde çökme olasılığı** | `Program` | Her yakalanmamış hata bir `MessageBox` açıyordu (700 ms zamanlayıcıda hata = üst üste pencereler). İkinci kopyanın aç/kapat sinyali, form hazır değilken/kapanırken gelirse iş parçacığı havuzunda `BeginInvoke` istisnası süreci düşürebilirdi. | `%APPDATA%\EkranPerdesi\EkranPerdesi.log` (512 KB'ta döner); zamanlayıcı gövdeleri korumalı; hata penceresi aynı anda tek ve aynı hata için 30 sn'de bir; sinyal geri çağrısı korumalı. Menüye "Günlük dosyasını aç" ve sürüm satırı eklendi. | Günlük canlı görüldü; hata yolları kod. |
| 10 | **Perde odaktayken Alt+F4 tüm uygulamayı kapatıyor** | `MaskForm.WndProc` | Perdeye tıklanınca odak alıyor; Alt+F4 uygulamadan çıkıyordu. | `SC_CLOSE` yalnızca perdeyi gizler (Esc gibi). Dışarıdan `WM_CLOSE` ve menüdeki "Uygulamadan çık" değişmedi. | Canlı: `WM_SYSCOMMAND/SC_CLOSE` gönderildi → perde gizlendi, süreç yaşıyor. |
| 11 | **Fare kancası her tekerlek olayında Explorer'a çağrı yapıyor** | `TrayWheelHook` | Sistemdeki her kaydırmada `Shell_NotifyIconGetRect` (süreçler arası) çağrılıyordu; Explorer yavaşsa tüm kaydırma gecikir, Windows kancayı söker. | Simge konumu 1,5 sn önbellekte. | Özellik canlı çalışıyor (simge üstünde tekerlek: iki ekran %45→%40→%45); gecikme farkı ölçülmedi. |
| 12 | Perde Alt+Tab'da ayrı pencere | `MaskForm.CreateParams` | Genişletilmiş stil 0x10008 idi. | `WS_EX_TOOLWINDOW` (0x10088). | Stil canlı okundu; Alt+Tab listesi gözle denetlenmedi. |
| 13 | Bağlı olmayan ekranın ızgara kaydı 90 ms yoklamayı sürekli çalıştırıyor | `AppSettings.HasAnyEnabledGrid` | Canlı ayarda ızgara yalnızca `DISPLAY2`'de açık, o ekran şu an yok; yoklama yine de çalışıyordu. | Yalnızca bağlı ekranlar sayılıyor. | Kod. |
| 14 | Uyku/kilit sonrası kancalar düşebilir; Explorer yeniden başlayınca AppBar kaydı kaybolur | `KeyboardHook`, `TrayWheelHook`, `MaskForm` | Çift Ctrl ve tekerlek özellikleri yeniden başlatana kadar ölür; perde çalışma alanını ayırmaz. | Ortam olaylarında kancalar yeniden kuruluyor; `TaskbarCreated` iletisinde AppBar yeniden kaydediliyor. | Sentetik iletilerle canlı: yeniden kurulumdan sonra kanca kısayolu çalıştı. Gerçek Explorer yeniden başlatması denenmedi. |
| 15 | Donmuş pencere arayüz iş parçacığını kilitleyebilir; gizli (cloaked) pencereler taşınıyor | `WindowGuard` | 700 ms'lik korumada `ShowWindow` eşzamanlıydı; başka sanal masaüstündeki pencereler de taşınıyordu. | Korumada `ShowWindowAsync`; `DWMWA_CLOAKED` pencereler atlanıyor. | Kod. |
| 16 | "Windows ile başlat" taşınmış exe'yi göstermeye devam ediyor | `StartupManager` | Kayıt var ama dosya yoksa menü işaretli, açılışta hiçbir şey başlamıyor. | Açılışta kayıt yalnızca gösterdiği dosya yoksa güncelleniyor; hatalar günlüğe. | Kod. Kullanıcının Run anahtarına dokunmamak için **denenmedi** (şu an kayıt yok). |
| 17 | Bölge katmanı sürükleme boyunca 90 ms'de bir baştan çiziliyor | `GlassZoneOverlay.Render` | 1080p'de çağrı başına ~8 MB bitmap + GDI nesneleri. | Girdi değişmediyse yeniden çizilmiyor. | Snap canlı çalıştı; kazanç ölçülmedi. |
| 18 | Exe 129 MB | proje dosyası | Tüm çerçeve "composite ReadyToRun" olarak ikinci kez gömülmüş (`EkranPerdesi.r2r.dll` 67 MB), sıkıştırma yok, 13 dilin kaynakları (9 MB) gömülü ama `InvariantGlobalization` yüzünden hiç yüklenmiyor. | Composite kapalı (uygulama kodu yine R2R), `EnableCompressionInSingleFile`, `SatelliteResourceLanguages=en`. | Canlı: 49,3 MB; tüm testler bu yapıyla yapıldı. |

### Boyut küçültmenin bedeli (ölçüldü)

| Yapı | Boyut | Açılış (pencere hazır) | 2. kopya ile aç/kapat | Bellek (çalışma kümesi / özel) |
|------|-------|------------------------|-----------------------|--------------------------------|
| 1.1.0 ayarları | 129 MB | 0,25–0,32 sn | 0,07 sn | 61 MB / 17 MB |
| **1.2.0 (teslim edilen, sıkıştırılmış)** | **49 MB** | 0,35–0,50 sn | 0,14 sn | 122 MB / 53 MB |
| 1.2.0 sıkıştırmasız (denendi, teslim edilmedi) | 107 MB | — | — | 59 MB / 15 MB |

Sıkıştırma dosyayı 58 MB küçültüyor ama yaklaşık 36 MB fazla özel bellek kullanıyor. Bellek daha önemliyse `EkranPerdesi.csproj` içinde `EnableCompressionInSingleFile` değerini `false` yapıp `yayinla.cmd` çalıştırmak yeter. Trimming (`PublishTrimmed`) kullanılmadı: Windows Forms desteklemiyor.

## 3. Denetlenip sorunsuz bulunanlar

- **Boşta işlemci**: 1.1.0 süreci 2 sa 20 dk'da toplam 8,7 sn işlemci kullanmıştı. 1.2.0: 60 sn'de 0 ms; tanıtıcı 393→393, GDI nesnesi 30→30.
- **Türkçe yerel ayar / ondalık virgül**: `System.Text.Json` kültürden bağımsız, ayrıca uygulama `InvariantGlobalization` ile derleniyor. tr-TR sistemde `WidthFraction` `0.08333333333333333` olarak yazılıp okunuyor.
- **Ayar biçimi**: 1.2.0 ile aç/kapat sonrası canlı dosya yedeğiyle bayt bayt aynı (879 bayt). Eksik alanlar varsayılanla doluyor.
- **Odak çalma**: Ctrl+Alt+P ile üç aç/kapat boyunca ön plandaki pencere değişmedi.
- **Tek kopya**: ikinci çalıştırma yeni süreç bırakmıyor, perdeyi aç/kapat yapıyor (iki sürümde de).
- **Tepsi simgesi ömrü / çıkış**: normal çıkışta simge kaldırılıyor, gama geri yükleniyor, kısayollar ve kancalar bırakılıyor. Menü simgeleri önbellekli (sızıntı yok).
- **Tıklamayı geçiren parlaklık katmanı**: `WS_EX_TRANSPARENT | NOACTIVATE | TOOLWINDOW` doğru. (Bu bilgisayarda gama yolu çalıştığı için katman yolu çalışırken görülmedi.)
- **AppBar ileti kodları** (`ABM_NEW/QUERYPOS/SETPOS/REMOVE`) doğru.
- **.NET bağımlılığı**: çalışan süreçte `C:\Program Files\dotnet` altından yüklenen modül yok (44 modül). .NET kurulu olmayan bir bilgisayarda ayrıca denenmedi.

## 4. Değiştirilmeyen ama bilinmesi gerekenler

1. **Ctrl+Alt+Artı/Eksi yalnızca hedef ekranı değiştiriyor**; `BENI_OKU.txt` "tüm ekranlar" diyor. Alışılmış davranışı bozmamak için dokunulmadı; hangisinin istendiğine kullanıcı karar vermeli.
2. **Türkçe Q'da ana klavyeden Ctrl+Alt+Artı mümkün değil**: bu düzende `VK_OEM_PLUS` tuşu yok (`+` = Shift+4). Yalnızca sayısal tuş takımındaki `+` çalışır.
3. **Ekranlar `\\.\DISPLAYn` adıyla kaydediliyor ve bu adlar değişiyor.** Canlı ayarda DISPLAY1, 2, 3, 29, 30 için kayıt var; şu an bağlı olanlar 29 ve 30. Perde hedefi (`DISPLAY2`) yok, bu yüzden "birincil olmayan en büyük ekran" yedeğine düşüyor; DISPLAY2 için açık olan 2×4 ızgara şu an hiçbir ekranda etkin değil.
4. Perde açıkken, çalışma alanı ayrıldığı için o ekrandaki **masaüstü simgeleri sağa kayıyor**, kapanınca geri geliyor (ekran görüntüsü 01).
5. Pencere koruması tam ekran uygulamaları da perde alanından dışarı iter; yönetici olarak çalışan pencereleri taşıyamaz.
6. Her aç/kapat bir bildirim balonu üretir.
7. Exe aynı yola konursa görev çubuğu sabitlemesi çalışmaya devam eder; dosya taşınırsa Windows masaüstü simgesini yeniden yerleştirebilir.

## 5. Doğrulanamayanlar

- Gerçek uyku/uyanma, kilitle/aç, RDP/uzak masaüstü yeniden bağlanma, monitör takıp çıkarma, çözünürlük değişimi (yalnızca pencereye gönderilen sahte iletiler ve dışarıdan gama sıfırlama ile denendi).
- Farklı ölçekli (karışık DPI) ekranlar; ayar pencerelerinin (Özel ızgara / Özel parlaklık) %100 dışı ölçekte görünümü — bu pencereler sabit piksel yerleşimli, dokunulmadı.
- Tam ekran oyunlar/uygulamalar.
- Gerçek Explorer yeniden başlatması; Windows oturumu kapatma/kapanış sırasında davranış.
- Tepsi uyarı balonlarının görünmesi (günlük kayıtları görüldü, balon ekran görüntüsüne girmedi).
- "Windows ile başlat" (Run anahtarına dokunulmadı), göz molası hatırlatıcısı (20 dk), Ctrl+Alt+G / Ctrl+Alt+Ok / çift Ctrl ile dizme (kullanıcının pencerelerini yeniden yerleştireceği için denenmedi; kodları değişmedi).
- .NET kurulu olmayan temiz bir bilgisayarda çalıştırma.
- SmartScreen uyarısı: exe imzasız (`NotSigned`); yeni dosya olduğu için uyarı yeniden çıkabilir.

Not: testlerde canlı `settings.json`, karşılaştırmalardan sonra her seferinde yedeğinden geri yüklendi.

## 6. Öneriler (öncelik sırasıyla)

| # | Öneri | Neden | Kaba emek |
|---|-------|-------|-----------|
| 1 | **Ekranları kalıcı kimlikle eşle** (monitör aygıt yolu / EDID; `EnumDisplayDevices` ile) ve eski `DISPLAYn` kayıtlarını taşı | Bölüm 4/3: RDP/uzak masaüstü oturumlarında adlar değişince parlaklık, tema, ızgara ve perde hedefi kayboluyor. Kullanıcının günlük yaşadığı en olası sorun. | 0,5–1 gün |
| 2 | **Kaynağı güvenceye al**: bu depo artık tek kaynak | Özgün kaynak kaybolmuş; geri derleme yorumları ve özgün adların bir kısmını geri getirmez. | Yapıldı (açık kaynak depo) |
| 3 | **Kısayolları ayarlanabilir yap**, Türkçe Q için Artı tuşunu çöz, `BENI_OKU` ile gerçek davranışı (hedef ekran / tüm ekranlar) eşitle | Bölüm 4/1–2; çakışmada kullanıcıya çıkış yolu verir. | 0,5 gün |
| 4 | **Gerçek donanım parlaklığı seçeneği** (DDC/CI `SetMonitorBrightness`, dizüstünde WMI) | Gama ile karartma kontrastı düşürür, arka ışık gücünü azaltmaz, Windows tarafından sık sıfırlanır. | 1–2 gün |
| 5 | **Tam ekran algılama**: tam ekran uygulama öndeyken perde ve pencere korumasını duraklat | Oyun/video sırasında pencerenin itilmesini önler. | 0,5 gün |
| 6 | **Bildirimleri azalt**: aç/kapat balonunu ayara bağla; DPI'ya duyarlı ayar pencereleri | Bildirim merkezinde birikme; yüksek ölçekte kırpılan metin. | 2–3 saat |
| 7 | **Birim testleri** (`AppSettings`, `ScreenZoneCalculator`, gama rampası) ve tek komutla yayın | Bu incelemedeki denemeler elle yapıldı; gerilemeyi yakalayacak test yok. | 0,5 gün |
| 8 | **Kod imzalama** ya da en azından zip + SHA-256 ile dağıtım | SmartScreen uyarısı; başkalarına verirken güven. Sertifika ücretli — kullanıcı kararı. | 0,5 gün + sertifika |

## 7. Yeniden derleme

- .NET SDK 10 (10.0.404 ile denendi) yönetici izni olmadan kullanıcı klasörüne kurulabilir (`dotnet-install.ps1 -InstallDir ...`). Geri derleme için ILSpy komut satırı (`ilspycmd`) kullanıldı.
- Derleme: depo kökünde `yayinla.cmd` → `publish\release\EkranPerdesi.exe` (ayrıntı: README.md). Aynı kaynak aynı baytları üretiyor (iki ayrı yayın karşılaştırıldı).
- Test için ayar dizini `EKRANPERDESI_AYAR_DIZINI` ortam değişkeniyle değiştirilebilir (canlı ayarlara dokunmadan denemek için eklendi).
- Ekran görüntüleri: `docs\ekran-goruntuleri\` (özel içerik görünmesin diye kırpıldı/bulanıklaştırıldı). Özgün kılavuz: `docs\BENI_OKU-1.1.0-ozgun.txt`.

## 8. 1.2.1 (11 Kasım 2026): Ctrl+Alt+Ok ekranlar arasında

- **Sorun:** Ctrl+Alt+Ok yalnızca pencerenin bulunduğu ekranın ızgarası içinde komşu bölge arıyordu. Ekranlar üst üste diziliyken (birincil 0,0; ikinci 1450,-1080) "yukarı" üst ekrana geçmiyordu; ızgara kapalı ekranda dört ok da hiçbir şey yapmıyordu.
- **Düzeltme** (`ScreenGridManager.TryGetDirectionalTarget`, `MaskForm.MoveActiveWindowDirection`): o yönde bölge yoksa o yöndeki komşu ekrana geçilir. Hedef ekranda ızgara varsa pencereye en yakın bölgeye oturur; yoksa pencere aynı göreli konum ve boyutla taşınır. Ekranı kaplamış pencere hedef ekranda yine ekranı kaplar.
- **İkinci düzeltme:** kısayol artık önce ön plandaki pencereyi taşır. Eskiden en son oturtulan pencere öncelikliydi; başka pencereye geçilse bile eskisi taşınıyordu.
- **Çalıştırarak denendi** (2 × 1920×1080, kendi test penceresiyle): ızgaralı düzende (alt 2×2, üst 4×2, ayrı ayar dizini) sağ/sol/aşağı/yukarı bölge içinde, ızgara kenarında yukarı ile üst ekranın alt sırasına, oradan aşağı ile alt ekrana geçiş; ızgarasız canlı ayarla yukarı/aşağı ekran değiştirme, sol/sağ (o yönde ekran yok) hareketsiz; büyütülmüş pencere iki yönde büyütülmüş kaldı. Başka hiçbir pencere oynamadı, canlı ayar dosyası değişmedi.
- **Bilinen kusur:** büyütülmüş pencere ekran değiştirdikten sonra küçültülürse eski boyutuna değil hedef ekranın %80'ine döner.
- **Denenmedi:** yan yana ya da farklı ölçekli ekranlar, üçüncü ekran.
