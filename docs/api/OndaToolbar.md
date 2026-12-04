# OndaToolbar

ERP düğme şeridi: düz (ghost) düğmeler, ayırıcı, sağa yaslı boşluk, açılır menülü düğme. Sığmayan öğeler sağdaki "…" menüsüne gider.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [kabuk-ve-gezinme › OndaToolbar](../kabuk-ve-gezinme.md#ondatoolbar)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Items` *(salt okunur)* | `OndaToolbarItemCollection` |  | Araç çubuğu öğeleri (düğme, ayraç, boşluk), soldan sağa. |
| `OverflowCount` *(salt okunur)* | `int` | `0` | "…" menüsüne giden öğe sayısı. |
| `VisibleItemCount` *(salt okunur)* | `int` | `0` | Şu an çubukta görünen (taşmayan) öğe sayısı. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `ItemClicked` | `OndaToolbarItemEventArgs` | Bir düğme (veya menü öğesi) tıklanınca. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `AddAction(OndaAction action, EventHandler onClick = null) → OndaToolbarButton` | Hazır bir eylemden (metin ve ikon [`OndaActions`](OndaActions.md)'tan) düğme ekler. |
| `AddButton(string text, string icon = "", EventHandler onClick = null) → OndaToolbarButton` | Metin, ikon ve isteğe bağlı tıklama işleyicisiyle düğme ekler. |
| `AddSeparator() → OndaToolbarSeparator` | Düğme grupları arasına ayraç çizgisi ekler. |
| `AddSpacer() → OndaToolbarSpacer` | Kalan boşluğu dolduran esnek boşluk ekler; sonraki öğeler sağa yaslanır. |
| `CloseMenu()` | Açık menüyü kapatır. |
| `PerformClick(OndaToolbarButton b)` | Düğmeyi tıklamış gibi çalıştırır (menülü düğmede menüyü açar). |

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

### OndaToolbarItemEventArgs

Araç çubuğu tıklama verisi.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Item` | OndaToolbarButton | — |

> Bu sayfada yalnız `OndaToolbar` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
