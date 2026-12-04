# OndaFormAttribute

Sınıftan derleme anında kayıt formu ve tablo kolonları üretir (Onda Source Generator, yansıma yok). `Musteri` sınıfı için `MusteriOndaForm` statik sınıfı oluşur: `Edit(owner, item)`, `Configure(grid)`, `Configure(list)`. `[OndaForm(Title = "Müşteri")] public class Musteri { [OndaField(Label = "Ünvan", Required = true, Span = true)] public string Unvan { get; set; } = ""; [OndaField(Kind = OndaFieldKind.Vkn)] public string VergiNo { get; set; } = ""; public decimal Bakiye { get; set; } } // MusteriOndaForm.Edit(this, musteri); MusteriOndaForm.Configure(grid);`

**Paket:** `Onda.Core`  
**Türediği sınıf:** `Attribute`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Columns` | `int` | `2` | Form satırındaki alan sayısı (1–4, varsayılan 2). |
| `Title` | `string` | `null` | Düzenleme penceresinin başlığı (boşsa sınıf adı). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaFormAttribute(string title)` | Pencere başlığını verir. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
