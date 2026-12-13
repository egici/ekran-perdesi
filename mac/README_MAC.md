> **EXPERIMENTAL / DENEYSEL — untested.** This macOS port has never been compiled or run on a Mac. Expect build errors. Contributions from Mac users are welcome.

# Ekran Perdesi — macOS (Apple Silicon) — Faz 1 / MVP

Bu klasör, macOS için **yeniden yazılmış** Ekran Perdesi'nin ilk sürümünü (MVP)
içeren bir **Swift kaynak projesidir**. Windows sürümü macOS'ta çalışamadığı için
(WinForms + Win32) bu ayrı bir uygulamadır.

> Önemli: Bu kod Windows'ta yazıldı ve **hiç derlenip test edilmedi** — Mac gerektiriyor.
> İlk derlemede hata çıkarsa lütfen bir issue açın.

## Gereksinimler
- Apple Silicon (veya Intel) Mac, **macOS 13+**
- **Xcode** ya da **Command Line Tools** (Swift için):
  Terminal'de `xcode-select --install`

## Çalıştırma (en hızlı test)
1. Bu `EkranPerdesiMac` klasörünü Mac'ine kopyala.
2. Terminal'i aç ve klasöre gir:
   ```
   cd /klasörün/yolu/EkranPerdesiMac
   swift run
   ```
3. Menü çubuğunda (sağ üstte) bir **ay simgesi** belirir. Tıkla → menü açılır.
   (Uygulama Dock'ta görünmez; menü çubuğunda yaşar.)
4. Durdurmak için menüden **Çıkış**.

## Bu MVP'de ÇALIŞAN özellikler
- Menü çubuğu simgesi ve menüsü
- **Karartma perdesi**: seçili ekranın sol bölümünü kaplar (Genişlik: 1/3, 1/2, 2/3; Opaklık: %100/85/70)
- **Parlaklık** (tüm ekranlar, overlay ile %20–%100)
- **Renk temaları** (nötr/sıcak/kehribar/gece kırmızısı/sinema)
- **Karartılacak ekran** seçimi (çok monitör)
- **Ayarların kalıcılığı** (`~/Library/Application Support/EkranPerdesi/settings.json`)
- **Girişte başlat** (yalnızca aşağıdaki "gerçek .app" adımından sonra tam çalışır)
- Ekran ekleme/çıkarmada otomatik yeniden uygulama

## Bu MVP'de henüz OLMAYAN (sonraki fazlar)
- Pencere snap/bölge yönetimi (macOS Erişilebilirlik izni gerektirir)
- Global klavye kısayolları ve çift‑Ctrl
- Menü çubuğu simgesinde tekerlekle parlaklık
- Perdeyi fareyle sürükleyerek genişletme

## Gerçek bir .app + "girişte başlat" + notarization (dağıtım için, sonra)
`swift run` hızlı test içindir. Dağıtılabilir, imzalı bir uygulama için:
1. Xcode'da **macOS App** hedefi oluştur, `Sources/EkranPerdesiMac` içindeki
   `.swift` dosyalarını ekle.
2. Info.plist'e **`LSUIElement = YES`** ekle (Dock'ta görünmesin).
3. **Signing & Capabilities** → Developer ID ile imzala; ardından
   `xcrun notarytool` ile **notarize** + `stapler staple`.
4. `.dmg` veya `.zip` olarak dağıt.
   (Notarization için ücretli Apple Developer hesabı gerekir; aksi halde Gatekeeper
   "geliştirici doğrulanamadı" uyarısı verir.)

## Notlar
- MVP'de perde **tıklamaları geçirir** (altındaki uygulamaları engellemez); sadece
  görsel olarak karartır. İstenirse sonraki fazda etkileşimli hale getirilebilir.
- Hiçbir özel izin gerektirmez (pencere yönetimi sonraki fazda Erişilebilirlik ister).
