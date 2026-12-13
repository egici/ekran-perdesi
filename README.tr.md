# Ekran Perdesi

**Ekran Perdesi**, sistem tepsisinde çalışan, kurulum gerektirmeyen küçük bir Windows aracıdır:

- **Karartma perdesi** – seçili ekranın sol kenarını kaplayan siyah şerit. `Ctrl+Alt+P`, tepsi simgesine çift tık ya da exe'yi ikinci kez çalıştırmak (görev çubuğuna sabitliyken pratik) aç/kapat yapar. Tutamaçla genişlik ayarlanır, `Esc` gizler. İstenirse alanı görev çubuğu gibi ayırır (AppBar) ve pencereleri dışarıda tutar.
- **Ekran başına yazılımsal parlaklık ve renk teması** – gama rampası (olmazsa tıklamayı geçiren katman). `Ctrl+Alt+Artı/Eksi`, tepsi simgesi üstünde fare tekerleği ya da menü.
- **FancyZones benzeri pencere düzeni** – ekran başına 1–6 × 1–6 ızgara. Sürüklerken `Ctrl` basılı tutunca bölgeler görünür; `Ctrl+Alt+Ok` ön plandaki pencereyi komşu bölgeye (ya da komşu ekrana) taşır; `Ctrl+Alt+G` ya da sürüklerken çift `Ctrl` otomatik dizer.
- **Ek** – 20-20-20 göz molası hatırlatıcısı, Windows ile başlat; ayarlar `%APPDATA%\EkranPerdesi\settings.json` içinde.

İnternet bağlantısı kullanmaz, .NET kurulumu gerektirmez.

[English README](README.md)

## Ekran görüntüleri

| Sol kenarda perde (masaüstü bulanıklaştırıldı) | Tepsi menüsü | Genişletilmiş perde |
|---|---|---|
| ![Perde](docs/ekran-goruntuleri/01-perde-acik-ve-kapali-ust-ekran-sol-kenar.png) | ![Menü](docs/ekran-goruntuleri/02-menu-ve-davranis-alt-menusu.png) | ![Genişletilmiş](docs/ekran-goruntuleri/03-tutamacla-genisletilmis-perde.png) |

## İndirme ve çalıştırma

1. **Releases** sayfasından `EkranPerdesi-<sürüm>-win-x64.exe` dosyasını indir; SHA-256 değerini yanında yayımlanan değerle karşılaştır:
   ```powershell
   Get-FileHash .\EkranPerdesi-1.2.1-win-x64.exe -Algorithm SHA256
   ```
2. Çift tıkla. Pencere açılmaz; uygulama saatin yanındaki tepside yaşar (görünmüyorsa `^` okuna tıkla). Tüm ayarlar için simgeye sağ tıkla.
3. Kapatmak için tepsi menüsünden **Uygulamadan çık**. Çıkışta özgün gama değerleri geri yüklenir.

**SmartScreen:** exe dijital olarak imzalı değildir; Windows "Windows PC'nizi korudu" uyarısı gösterebilir. SHA-256 eşleşiyorsa **Ek bilgi → Yine de çalıştır**. İstersen aşağıdaki adımlarla kendin derleyebilirsin.

Gereksinim: Windows 10 sürüm 2004 ve sonrası / Windows 11, 64-bit.

### Klavye kısayolları

| Kısayol | İşlev |
|---|---|
| `Ctrl+Alt+P` | Perdeyi aç / kapat |
| `Ctrl+Alt+Artı/Eksi` | Parlaklık artır / azalt (hedef ekran). AltGr = Ctrl+Alt olan düzenlerde (Türkçe Q) yalnızca **sol** Alt ile çalışır; AltGr karakterleri yazılmaya devam eder. Türkçe Q'da Artı için sayısal tuş takımını kullan. |
| `Ctrl+Alt+Ok` | Ön plandaki pencereyi komşu bölgeye / ekrana taşı |
| `Ctrl+Alt+G` | O ekrandaki pencereleri otomatik diz |
| Sürüklerken `Ctrl` basılı | Bölgeleri göster, bırakınca oturt |
| Sürüklerken çift `Ctrl` | O ekrandaki pencereleri otomatik diz |

## Kaynaktan derleme

[.NET 10 SDK](https://dotnet.microsoft.com/download) gerekir (yönetici izni olmadan kullanıcı klasörüne kurulabilir: `dotnet-install.ps1 -Channel 10.0 -InstallDir <klasör>`, ardından `DOTNET_ROOT=<klasör>`).

```bat
yayinla.cmd
```

Çıktı: tek dosya, bağımsız `publish\release\EkranPerdesi.exe` (~49 MB). Windows Forms desteklemediği için trimming kapalıdır. Geliştirme için `dotnet build` yeterlidir.

Gerçek ayarlarına dokunmadan denemek için `EKRANPERDESI_AYAR_DIZINI` ortam değişkeniyle başka bir klasör gösterebilirsin. Günlük dosyası ayar klasöründeki `EkranPerdesi.log`.

## Kaynak kod nereden geldi? (dürüst not)

Bu aracın özgün kaynak kodu kaybolmuştu; elde yalnızca yazarın kendi yayımladığı 1.1.0 exe'si vardı. Bu depodaki kod, **o exe'nin ILSpy ile geri derlenmesiyle kurtarıldı**, yeniden derlenebilir hâle getirildi, ardından düzeltilip geliştirildi (1.2.0, 1.2.1). Bu yüzden bazı adlar ve yapı makine üretimi görünür, özgün yorumlar yoktur. Çalışma, yazarın isteğiyle yapay zekâ kodlama asistanlarıyla yapıldı. Ayrıntılı inceleme (düzeltilen 18 hata, neyin doğrulanıp neyin doğrulanamadığı): [docs/INCELEME.md](docs/INCELEME.md).

## macOS portu (deneysel)

[`mac/`](mac/) klasörü, perde + parlaklık özelliklerinin macOS 13+ için **deneysel ve test edilmemiş** Swift (SwiftPM) MVP'sini içerir. Hiç Mac'te derlenmedi ya da çalıştırılmadı. Bkz. [mac/README_MAC.md](mac/README_MAC.md).

## Katkı, güvenlik, lisans

- [CONTRIBUTING.md](CONTRIBUTING.md) · [SECURITY.md](SECURITY.md) · [CHANGELOG.md](CHANGELOG.md)
- Lisans: [MIT](LICENSE) © 2026 Yunus Emre Ekinci
