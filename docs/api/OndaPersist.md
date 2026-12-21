# OndaPersist

Kullanıcının arayüz tercihlerini kendiliğinden saklayıp geri yükler: pencere konumu/boyutu, grid düzeni (kolon sırası, genişlik, sıralama), bölücü konumu ve seçili sekme. Değerler [`OndaSettingsStore`](OndaSettingsStore.md)'da tutulur (varsayılan: `%LOCALAPPDATA%\<Uygulama>\onda-settings.json`). `public MainForm() { InitializeComponent(); OndaPersist.Attach(this, "main"); OndaPersist.Attach(grid, "main.grid"); }` `Attach`'i `InitializeComponent`'tan sonra çağırın. Anahtarlar tür başına ayrı yazılır; aynı anahtarı farklı kontrollerde kullanabilirsiniz.

**Paket:** `Onda.WinForms`

## Metotlar

| Metot | Açıklama |
|---|---|
| `Attach(Form form, string key)` | Pencerenin konum, boyut ve büyütülmüş durumunu saklar/geri yükler (varsayılan depo). |
| `Attach(OndaGrid grid, string key)` | Grid düzenini (kolon sırası, genişlik, görünürlük, sıralama, sabit kolon) saklar/geri yükler (varsayılan depo). |
| `Attach(OndaSplitContainer split, string key)` | Bölücü konumunu saklar/geri yükler (varsayılan depo). |
| `Attach(OndaTabs tabs, string key)` | Seçili sekmeyi saklar/geri yükler (varsayılan depo). |
| `Attach(Form form, string key, OndaSettingsStore store)` | Pencerenin konum, boyut ve büyütülmüş durumunu saklar/geri yükler. Kayıtlı konum artık hiçbir ekranda görünmüyorsa (ekran çıkarıldı, çözünürlük düştü) pencere birincil ekrana ortalanır; boyut ekrana sığacak şekilde kısılır. Kayıt pencere kapanırken ve taşıma/boyutlandırma bitince yazılır. |
| `Attach(OndaGrid grid, string key, OndaSettingsStore store)` | Grid düzenini [`OndaGrid.SaveLayout`](OndaGrid.md)/[`OndaGrid.LoadLayout`](OndaGrid.md) ile saklar/geri yükler. Kolonlar henüz yoksa (veri sonradan bağlanıyorsa) düzen ilk veri bağlanınca uygulanır. Kullanıcı düzeni değiştirince ([`OndaGrid.LayoutChanged`](OndaGrid.md)) kısa bir bekleyişle kaydedilir. "Varsayılana dön" yine koddaki ilk düzene döner. |
| `Attach(OndaSplitContainer split, string key, OndaSettingsStore store)` | Bölücü konumunu ([`OndaSplitContainer.SplitterDistance`](OndaSplitContainer.md)) saklar/geri yükler; sürükleme bitince kısa bir bekleyişle yazılır. |
| `Attach(OndaTabs tabs, string key, OndaSettingsStore store)` | Seçili sekmenin sırasını saklar/geri yükler. Sekmeler henüz eklenmediyse geri yükleme kontrol oluşturulunca yapılır (kayıt, geri yükleme bitmeden başlamaz; böylece ilk sekme kaydı ezmez). |
| `FitToScreens(Rectangle saved, IReadOnlyList<Rectangle> workAreas, Rectangle primary, Size minimumSize) → Rectangle` | Kayıtlı pencere dikdörtgenini ekranlara göre düzeltir. Başlık şeridi (üst 40 piksel) en az 100 piksel görünüyorsa konum korunur (boyut, o ekranın çalışma alanına sığacak şekilde kısılır); görünmüyorsa pencere `primary` ekranına ortalanır. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
