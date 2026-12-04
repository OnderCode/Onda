# OndaTour

Uygulama içi ürün turu: yeni kullanıcıya ekranı adım adım tanıtır. Sahip formun üstünde karartma katmanı açar, her adımda bir kontrolü yuvarlak bir "delik"le vurgular ve yanında oklu bir balon gösterir; adım değişince delik ve balon kayar. Klavye: →/Enter ileri, ← geri, Esc kapat. `var tour = new OndaTour(); tour.Steps.Add(new OndaTourStep(_search, "Arama", "Müşteri adı, kodu ya da telefon yazın.")); tour.Steps.Add(new OndaTourStep(_grid, "Liste", "Satıra çift tıklayarak kartı açın.")); tour.ShowOnce(this, "musteriler-turu"); // yalnız ilk açılışta`

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** `Component`  
**Kılavuz:** [kabuk-ve-gezinme › OndaTour](../kabuk-ve-gezinme.md#ondatour)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AllowSkip` | `bool` | `true` | Balonda "Turu atla" bağlantısı (son adımda gösterilmez). |
| `AllowTargetInteraction` | `bool` | `false` | true: delik tıklamayı vurgulanan kontrole geçirir (ör. kullanıcıya düğmeye basmasını söylemek için). |
| `BackText` | `string` | `null` | "Geri" düğmesinin metni; boşsa [`OndaStrings`](OndaStrings.md) kullanılır. |
| `CloseOnOverlayClick` | `bool` | `false` | Karartmaya (delik ve balon dışına) tıklayınca tur kapanır. |
| `CurrentIndex` *(salt okunur)* | `int` | `-1` | Gösterilen adımın sırası; çalışmıyorsa -1. |
| `DimOpacity` | `float` | `0.55` | Karartmanın koyuluğu (0..0,95). |
| `FinishText` | `string` | `null` | Son adımdaki "Bitir" düğmesinin metni; boşsa [`OndaStrings`](OndaStrings.md) kullanılır. |
| `IsRunning` *(salt okunur)* | `bool` | `false` | Tur şu an gösteriliyor mu. |
| `NextText` | `string` | `null` | "İleri" düğmesinin metni; boşsa [`OndaStrings`](OndaStrings.md) kullanılır. |
| `ShowProgress` | `bool` | `true` | Balonun altında nokta göstergesi ve "2 / 5" metni. |
| `SkipText` | `string` | `null` | "Turu atla" bağlantısının metni; boşsa [`OndaStrings`](OndaStrings.md) kullanılır. |
| `Steps` *(salt okunur)* | `List<OndaTourStep>` |  | Turun adımları (sırayla gösterilir). Tur çalışırken değiştirilmemelidir. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `Finished` | `OndaTourFinishedEventArgs` | Tur bitince: sona kadar gidildi mi, atlandı mı, sahip form mu kapandı. |
| `StepChanged` | `OndaTourStepEventArgs` | Tur adımı değişince (ilk adım dahil). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaTour(IContainer container)` | Tur oluşturur ve bileşeni kapsayıcıya ekler. |
| `Back()` | Önceki adıma döner (ilk adımda bir şey yapmaz). |
| `GoTo(int index)` | Verilen sıradaki adıma atlar. |
| `Next()` | Sonraki adıma geçer; son adımdaysa turu "tamamlandı" diye bitirir. |
| `Reset(string key)` *(statik)* | Anahtarın "gösterildi" kaydını siler; [`ShowOnce`](OndaTour.md) turu yeniden gösterir. |
| `ShowOnce(Form owner, string key) → bool` | Turu yalnız `key` anahtarı için daha önce tamamlanmadı/atlanmadıysa başlatır. Tur kullanıcı kararıyla biterse (bitir, atla, kapat) anahtar `%LOCALAPPDATA%\Onda\tours.txt` dosyasına yazılır; dosya okunamıyorsa tur gösterilir. Sahip form turun ortasında kapanırsa anahtar yazılmaz. Dönüş: tur başlatıldı mı. |
| `Start(Form owner)` | Turu `owner` formunun üzerinde ilk adımdan başlatır. Çalışıyorsa önce kapatılır; adım yoksa bir şey yapmaz. |
| `Stop()` | Turu kapatır ([`Finished`](OndaTour.md) olayında `OndaTourFinishedEventArgs.Completed` false). |
| `WasShown(string key) → bool` *(statik)* | Anahtar için tur daha önce tamamlandı ya da atlandı mı. |

## İlgili türler

### OndaTourFinishedEventArgs

Tur bitince.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Completed` | bool | true: kullanıcı son adımı da geçip "Bitir"e bastı; false: tur atlandı ya da kapatıldı. |
| `LastIndex` | int | Tur biterken gösterilen adımın sırası. |
| `OwnerClosed` | bool | Tur, sahip form kapandığı için sona erdi (kullanıcı kararı sayılmaz). |
| `Skipped` | bool | Atlandı mı (`OndaTourFinishedEventArgs.Completed`'ın tersi). |

### OndaTourStepEventArgs

Tur adımı değişince.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Index` | int | Gösterilen adımın sırası (0'dan). |
| `PreviousIndex` | int | Önceki adımın sırası; ilk adımda -1. |
| `Step` | OndaTourStep | Gösterilen adım. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
