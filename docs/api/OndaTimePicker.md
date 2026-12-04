# OndaTimePicker

Saat girişi. Hızlı yazım: "9" → 09:00, "930" → 09:30, "9:5" → 09:05, "21.15" → 21:15. ↑/↓ imlecin bulunduğu kısmı (saat/dakika) değiştirir; Alt+↓ / F4 ya da saat ikonu saat listesini açar.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaDropDownBase](OndaDropDownBase.md) → [OndaInputBase](OndaInputBase.md) → [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [girisler › OndaTimePicker](../girisler.md#ondatimepicker)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `InvalidTimeText` | `string` | `"Geçerli bir saat girin (örn. 09:30)"` | Geçersiz saat yazılınca hata metni. |
| `ListStep` | `int` | `30` | Açılır saat listesinin aralığı (dakika, 1–720). |
| `MaxTime` | `TimeSpan` | `23:59:59` | Seçilebilecek en geç saat. |
| `MinTime` | `TimeSpan` | `00:00:00` | Seçilebilecek en erken saat. |
| `MinuteStep` | `int` | `5` | ↑/↓ ile dakika kısmının değişim adımı (dakika, 1–60). |
| `NoMatchText` | `string` | `"Eşleşen saat yok"` | Yazılan metne uyan saat yokken listede görünen yazı. |
| `ShowSeconds` | `bool` | `false` | Saniye kısmını da gösterir (ss:dd:ss). |
| `TimeRangeFormat` | `string` | `"Saat {0} ile {1} arasında olmalı"` | Aralık dışı saat hatası; {0} en erken, {1} en geç saat. |
| `Value` | `TimeSpan?` | `null` | Seçili saat (gün içi süre). Boşsa null. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `ValueChanged` | `EventArgs` | Değer değişince oluşur (yazarken değil; odak çıkınca, Enter, liste ya da ↑/↓ ile). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `TryParse(string text, out TimeSpan value) → bool` *(statik)* | Esnek saat çözümleyici: "9", "930", "0930", "9:5", "21.15", "14:30:15". Saat 0-23, dakika/saniye 0-59. |

> Bu sayfada yalnız `OndaTimePicker` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaDropDownBase](OndaDropDownBase.md), [OndaInputBase](OndaInputBase.md), [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
