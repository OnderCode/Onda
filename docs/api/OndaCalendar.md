# OndaCalendar

Türkçe, pazartesi başlangıçlı ay takvimi.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `DateSelected` | `DateTime` | Kullanıcı takvimden bir gün seçince. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `HandleKey(Keys k) → bool` | Gezinme tuşunu işler (ok tuşları gün/hafta, PageUp/PageDown ay, Home/End ayın başı/sonu); tuş işlendiyse true. |
| `SetDate(DateTime d)` | Takvimi verilen güne ve ayına getirir, günü seçili yapar. |

> Bu sayfada yalnız `OndaCalendar` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
