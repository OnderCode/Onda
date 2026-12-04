# OndaNumericUpDown

Sayı girişi: sağda ▲▼ düğmeleri (basılı tutunca hızlanır), ↑/↓ ±Increment, PageUp/PageDown ±Increment×10, fare tekerleği (odaktayken) ±Increment, Home/End = Minimum/Maximum. Odak çıkınca sınıra sıkıştırır ve biçimler.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaInputBase](OndaInputBase.md) → [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [girisler › OndaNumericUpDown](../girisler.md#ondanumericupdown)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AllowEmpty` | `bool` | `false` | Açıksa alan boş bırakılabilir (`Value` null olur); kapalıyken boşsa [`Minimum`](OndaNumericUpDown.md) değerine döner. |
| `DecimalPlaces` | `int` | `0` | Ondalık hane sayısı (0-10). |
| `Increment` | `decimal` | `1` | Ok tuşları ve ▲▼ düğmeleriyle değişim adımı (mutlak değeri alınır). |
| `Maximum` | `decimal` | `1000000` | İzin verilen en büyük değer; [`Minimum`](OndaNumericUpDown.md)'un altına inerse o da düşer. |
| `Minimum` | `decimal` | `0` | İzin verilen en küçük değer; [`Maximum`](OndaNumericUpDown.md)'un üstüne çıkarsa o da yükselir. |
| `ThousandsSeparator` | `bool` | `true` | Odakta değilken binlik ayırıcıyı gösterir (1.250,50). |
| `Value` | `decimal?` | `0` | Geçerli değer. AllowEmpty kapalıyken boş bırakılamaz (null verilirse Minimum olur). |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `ValueChanged` | `EventArgs` | Değer değişince (yazarken geçerli bir sayıya ulaşınca da) oluşur. |

> Bu sayfada yalnız `OndaNumericUpDown` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaInputBase](OndaInputBase.md), [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
