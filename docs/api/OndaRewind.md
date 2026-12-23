# OndaRewind

Tablonun geçmişini gösteren zaman çubuğu. Çubuk geri çekilince [`OndaGrid`](OndaGrid.md) o andaki hâline döner: değişen hücreler işaretlenir, sonradan silinen satırlar geri gelir, sonradan eklenenler kaybolur. Sıralama, filtre, arama ve toplamlar da o ana göredir. Geçmişteyken tablo salt okunurdur; Esc bugüne döndürür.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [tablo › Tablo geçmişi (OndaRewind)](../tablo.md#tablo-geçmişi-ondarewind)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AllowRestore` | `bool` | `true` | Geçmişteyken sağ tık menüsünde "Bu değeri geri getir" çıksın mı. Tablo düzenlenebilir değilse yalnız [`Restoring`](OndaRewind.md) olayı dinleniyorsa kullanılabilir. |
| `CurrentChange` *(salt okunur)* | [OndaChange](OndaChange.md) |  | Şu an anlatılan değişiklik (son geçilen); bugündeyken null. |
| `Grid` | [OndaGrid](OndaGrid.md) | `null` | Geçmişi gösterilecek tablo. |
| `IsRewound` *(salt okunur)* | `bool` | `false` | Tablo geçmişteki bir anı mı gösteriyor. |
| `Log` | [OndaChangeLog](OndaChangeLog.md) |  | Değişiklik günlüğü ([`OndaChangeLog`](OndaChangeLog.md)). |
| `RecordEdits` | `bool` | `false` | Tabloda yapılan hücre düzenlemeleri günlüğe kendiliğinden yazılsın mı. Değişiklikleri uygulama kaydedip günlüğe ekliyorsa kapalı bırakın, yoksa iki kez yazılır. |
| `RecordName` | `Func<object, string>` |  | Kaydın çubukta ve ipucunda görünecek adı. Verilmezse ilk metin kolonu kullanılır. |
| `Time` *(salt okunur)* | `DateTime?` |  | Gösterilen an; bugündeyken null. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `PositionChanged` | `EventArgs` | Gösterilen an değişince. |
| `Restoring` | `OndaRestoreEventArgs` | Bir hücre geçmişteki değerine döndürülmeden önce. İptal edilebilir ya da değer uygulamaca yazılabilir. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `GoTo(DateTime time)` | Tabloyu verilen andaki hâline getirir. O andan sonra değişiklik yoksa bugüne döner. |
| `GoToCellChange(object item, OndaGridColumn column, bool previous) → bool` | Hücrenin bulunulan andan önceki (ya da sonraki) değişikliğine gider; yoksa false. |
| `GoToNext() → bool` | Bir sonraki değişikliği uygular. Bugündeyse false. |
| `GoToNow()` | Bugünkü hâle döner; tablo yeniden düzenlenebilir olur. |
| `GoToPrevious() → bool` | Bir önceki değişikliğin öncesine gider: o değişikliğin hücresinde eski değer görünür. Başta ise false. |
| `Restore(object item, OndaGridColumn column) → bool` | Geçmişteyken hücreyi o anki değerine döndürür: bugüne dönülür, değer hücreye yazılır ve [`OndaGrid.CellValueChanged`](OndaGrid.md) tetiklenir. Değer zaten aynıysa, satır silinmişse ya da işlem iptal edilirse false. |

## İlgili türler

### OndaRestoreEventArgs

Geçmişteki bir değer geri getirilmeden önceki bilgi ([`Restoring`](OndaRewind.md)).

| Özellik | Tür | Açıklama |
|---|---|---|
| `Column` | OndaGridColumn | Kolon. |
| `CurrentValue` | object | Bugünkü değer. |
| `Field` | string | Alan adı. |
| `Handled` | bool | True yapılırsa tablo hücreye yazmaz: değeri siz yazdınız demektir. |
| `Item` | object | Kayıt. |
| `Key` | object | Kaydın anahtarı. |
| `Value` | object | Geri getirilecek değer. |

> Bu sayfada yalnız `OndaRewind` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
