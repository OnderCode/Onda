# OndaPostcard

Tabloda seçili kayıtları telefonda okunabilen bir resme çevirir: Ctrl+Shift+C önizlemeyi açar, Enter resmi panoya kopyalar, Ctrl+S PNG olarak kaydeder. Önizlemede kolonlar resimden çıkarılabilir, başlık değiştirilebilir. Kolonlar sığmazsa kayıtlar alt alta dizilir.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** `Component`  
**Kılavuz:** [tablo › Resim olarak paylaşma (OndaPostcard)](../tablo.md#resim-olarak-paylaşma-ondapostcard)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Enabled` | `bool` | `true` | Kapalıysa kısayol önizlemeyi açmaz. |
| `Footer` | `string` | `""` | Resmin altına yazılan küçük yazı (firma adı gibi). |
| `Grid` | [OndaGrid](OndaGrid.md) | `null` | Resmi alınacak tablo. Bir tabloya aynı anda tek OndaPostcard bağlanır; sonuncusu geçerlidir. |
| `Logo` | `Image` | `null` | Başlığın yanındaki logo. Resim açık renkli çizilir; koyu zemin için hazırlanmış logo kullanmayın. |
| `MaxRows` | `int` | `40` | Resimde tek tek görünen en çok kayıt (1 ile 100 arası). Kalanların sayısı yazılır, toplam yine bütün seçimindir. |
| `Shortcut` | `Keys` | `C, Shift, Control` | Tabloda önizlemeyi açan tuşlar (Ctrl+Shift+C); `None` kısayolu kapatır. |
| `ShowDate` | `bool` | `true` | Başlığın altına bugünün tarihi yazılır. |
| `ShowTotals` | `bool` | `true` | Toplamı gösterilen kolonların ([`OndaGridColumn.ShowTotal`](OndaGridColumn.md)) seçili kayıtlardaki toplamı yazılır. |
| `Title` | `Func<string>` |  | Resmin başlığı; önizleme her açıldığında sorulur. Kullanıcı önizlemede değiştirebilir. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `Copying` | `OndaPostcardEventArgs` | Resim kopyalanmadan ya da kaydedilmeden hemen önce. `e.Cancel = true` paylaşımı durdurur; yetki denetimi ve kayıt tutmak içindir. [`Render`](OndaPostcard.md) bu olayı tetiklemez. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaPostcard(OndaGrid grid)` | Bileşeni tabloya bağlar. |
| `new OndaPostcard(IContainer container)` | Tasarımcı için: bileşeni forma ekler, form kapanınca birlikte kapanır. |
| `NeverShow(params string[] fields)` | Resme hiçbir zaman girmeyecek kolonlar: alan adı ya da başlık. Tabloda görünseler bile kullanıcı önizlemede açamaz. |
| `Render() → Bitmap` | Seçili kayıtların resmini önizleme açmadan döner (e-posta eki, rapor gibi); seçili kayıt ya da paylaşılabilecek kolon yoksa null. [`NeverShow`](OndaPostcard.md) kolonları burada da çıkmaz. Dönen resmi siz kapatırsınız (Dispose). |
| `Show()` | Seçili kayıtların önizlemesini açar. Seçili kayıt yoksa kısa bir bildirim gösterir. |
| `WarnWhenMixed(params string[] fields)` | Seçili kayıtlarda bu alanların birden çok değeri varsa önizlemede uyarır ve kopyalamadan önce sorar: bir müşterinin bilgisi ötekine gitmesin. Alan tabloda kolon olmak zorunda değildir; satır nesnesinin özelliği de olabilir. |

## İlgili türler

### OndaPostcardEventArgs

[`Copying`](OndaPostcard.md) olayının bilgisi: neyin paylaşılmak üzere olduğu.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Columns` | IReadOnlyList<OndaGridColumn> | Resimde görünen kolonlar. |
| `Items` | IReadOnlyList<object> | Seçili kayıtlar (resme sığmayanlar dahil). |
| `Title` | string | Resmin başlığı; başlık yoksa boş. |
| `ToFile` | bool | Resim dosyaya kaydediliyorsa true, panoya kopyalanıyorsa false. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
