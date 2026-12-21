# OndaToolbarButton

Düğme; [`DropDownItems`](OndaToolbarButton.md) doluysa tıklayınca açılır menü gösterir.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaToolbarItem](OndaToolbarItem.md)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Action` | `OndaAction?` | `null` | Hazır eylem: metin ve ikonu [`OndaActions.Get`](OndaActions.md)'ten alır. |
| `Command` | `ICommand` |  | Tıklanınca (CanExecute doğruysa) çalıştırılan komut. `CanExecuteChanged` olayı [`Enabled`](OndaToolbarButton.md) değerini günceller (komut atanırken yakalanan arayüz bağlamına aktarılır). Düğme bir araç çubuğundan çıkarılınca komutu null yapmak olay bağlantısını keser. |
| `CommandParameter` | `object` |  | [`Command`](OndaToolbarButton.md)'a CanExecute/Execute'ta verilen parametre. |
| `DropDownItems` *(salt okunur)* | `Collection<OndaToolbarItem>` |  | Açılır menü öğeleri (düğme ve ayırıcı olabilir). |
| `Enabled` | `bool` | `true` | Kapalıysa düğme soluk görünür ve tıklanamaz. |
| `Hint` | `string` | `""` | Fareyle üzerine gelince gösterilen ipucu. |
| `Icon` | `string` | `""` | Düğmenin Segoe Fluent Icons glifi. |
| `Text` | `string` | `""` | Düğmenin metni. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `Click` | `EventArgs` | Düğme tıklanınca (açılır menü öğeleri için de). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaToolbarButton(string text, string icon = "", EventHandler onClick = null)` | — |

## İlgili türler

### OndaAction

Hazır işlem tipleri: metni, ikonu ve rengi otomatik ayarlar.

| Değer | Açıklama |
|---|---|
| `None` | Hazır işlem yok; metin ve ikon elle verilir. |
| `Save` | Kaydet. |
| `New` | Yeni kayıt. |
| `Edit` | Düzenle. |
| `Delete` | Sil. |
| `Cancel` | İptal. |
| `Close` | Kapat. |
| `Ok` | Tamam. |
| `Search` | Ara. |
| `Refresh` | Yenile. |
| `Print` | Yazdır. |
| `Export` | Dışa aktar. |
| `Excel` | Excel'e aktar. |
| `Filter` | Filtrele. |
| `Back` | Geri. |
| `Next` | İleri. |
| `Send` | Gönder. |
| `Upload` | Yükle. |
| `Download` | İndir. |
| `Settings` | Ayarlar. |
| `Copy` | Kopyala. |
| `Undo` | Geri al. |
| `Redo` | Yinele. |

> Bu sayfada yalnız `OndaToolbarButton` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaToolbarItem](OndaToolbarItem.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
