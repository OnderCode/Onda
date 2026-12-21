# OndaLookup

Aramalı, çok kolonlu açılır seçim kutusu. Yazdıkça bütün kolonlarda arar, ok tuşları ve Enter ile seçilir. DataSource: List<T>, DataTable, dizi…

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaDropDownBase](OndaDropDownBase.md) → [OndaInputBase](OndaInputBase.md) → [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [girisler › OndaLookup](../girisler.md#ondalookup)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Columns` *(salt okunur)* | `List<OndaGridColumn>` |  | Listede gösterilecek kolonlar. Boşsa yalnızca DisplayMember gösterilir. |
| `DataSource` | `object` |  | Seçilecek kayıtların kaynağı (liste, `DataTable` vb.). |
| `DisplayMember` | `string` | `""` | Kutuda görünecek özellik. Boşsa nesnenin ToString() değeri. |
| `MaxVisibleRows` | `int` | `8` | Listede en fazla kaç satır görünsün. |
| `MinSearchLength` | `int` | `1` | Sağlayıcının çağrılması için yazılması gereken en az karakter sayısı. |
| `PopupWidth` | `int` | `0` | Liste genişliği (0: otomatik). |
| `SearchDelay` | `int` | `300` | Yazmayı bırakınca sağlayıcıyı çağırmadan önce beklenen süre (ms). |
| `SearchProvider` | `Func<string, CancellationToken, Task<IEnumerable>>` |  | Uzaktan arama: dolu olduğunda yazdıkça ([`SearchDelay`](OndaLookup.md) kadar bekleyip) sağlayıcı çağrılır, önceki arama iptal edilir, dönen kayıtlar listede gösterilir; beklerken listede "Aranıyor…" yazar. null ise yerel süzme ([`DataSource`](OndaLookup.md)) çalışır. Sağlayıcı sonuçları kendisi süzer; grid bir daha süzmez. Sağlayıcıdaki hata listeyi boşaltır. |
| `SelectedItem` | `object` |  | Seçili kayıt; seçim yoksa null. Değişince [`SelectedValueChanged`](OndaLookup.md) oluşur. |
| `SelectedValue` | `object` |  | Seçili kaydın [`ValueMember`](OndaLookup.md) değeri (boşsa kaydın kendisi); atanınca eşleşen kayıt seçilir. |
| `ValueMember` | `string` | `""` | SelectedValue'nun okunacağı özellik (örn. Id). |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `SelectedItemChanged` | `EventArgs` | Seçili kayıt değişince (`DataBindings.Add("SelectedItem", ...)` için [`SelectedItem`](OndaLookup.md) özelliğinin değişim olayı). |
| `SelectedValueChanged` | `EventArgs` | Seçili kayıt değişince. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `DisplayOf(object item) → string` | Kaydın kutuda görünecek metnini döndürür ([`DisplayMember`](OndaLookup.md), boşsa ToString). |

> Bu sayfada yalnız `OndaLookup` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaDropDownBase](OndaDropDownBase.md), [OndaInputBase](OndaInputBase.md), [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
