# OndaDatePicker

Türkçe takvimli tarih kutusu. Hızlı yazım: "5" → bu ayın 5'i, "5.3" → bu yılın 5 Mart'ı, "05032026", "b" → bugün. ↑/↓ ile gün değişir, Alt+↓ / F4 takvimi açar.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaDropDownBase](OndaDropDownBase.md) → [OndaInputBase](OndaInputBase.md) → [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [girisler › OndaDatePicker](../girisler.md#ondadatepicker)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `MaxDate` | `DateTime?` | `null` | Seçilebilecek en geç gün; null ise sınır yok. |
| `MinDate` | `DateTime?` | `null` | Seçilebilecek en erken gün; null ise sınır yok. |
| `Value` | `DateTime?` | `null` | Seçili gün (saat atılır, sınırlara çekilir); boşsa null. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `ValueChanged` | `EventArgs` | Seçili gün değişince. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Parse(string s) → DateTime?` *(statik)* | Esnek tarih çözümleyici. |

> Bu sayfada yalnız `OndaDatePicker` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaDropDownBase](OndaDropDownBase.md), [OndaInputBase](OndaInputBase.md), [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
