# OndaAddressPicker

Türkiye adres girişi: il (aramalı), ilçe (ile göre dolar), mahalle/semt, adres satırı ve posta kodu. Posta kodu seçili ille tutarlı olmalıdır; il boşken posta kodu girilirse il kendiliğinden seçilir. İç alanlar [`OndaInputBase`](OndaInputBase.md) olduğu için [`OndaValidate.All`](OndaValidate.md) hepsini doğrular.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [girisler › OndaAddressPicker, OndaAddress ve OndaTurkey](../girisler.md#ondaaddresspicker-ondaaddress-ve-ondaturkey)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AddressLayout` | `OndaAddressLayout` | `Stacked` | Alanların yerleşimi. |
| `AddressLine` | `string` | `""` | Cadde, sokak, bina ve daire numarası. |
| `District` | `string` | `""` | İlçe adı. Seçili ilin ilçesi değilse yok sayılır. |
| `Neighborhood` | `string` | `""` | Mahalle ya da semt (serbest metin). |
| `NeighborhoodProvider` | `Func<string, string, IEnumerable<string>>` |  | Mahalle önerileri: (il, ilçe) verilince o ilçenin mahalle adlarını döndürür. Boşsa mahalle serbest metindir. Alana odaklanınca çağrılır; listede olmayan yazı da kabul edilir. |
| `PostalCode` | `string` | `""` | 5 haneli posta kodu. |
| `Province` | `string` | `""` | İl adı. Listede olmayan değer il alanını boşaltır; il değişince ilçe temizlenir. |
| `ProvinceCode` *(salt okunur)* | `int?` | `null` | Seçili ilin plaka kodu; il yoksa null. |
| `ReadOnly` | `bool` | `false` | Yalnız gösterim: alanlar değiştirilemez. |
| `Required` | `bool` | `false` | Zorunlu: il ve ilçe boş bırakılamaz (başlıkta kırmızı yıldız). |
| `ShowNeighborhood` | `bool` | `true` | Mahalle/semt alanı görünsün mü. |
| `ShowPostalCode` | `bool` | `true` | Posta kodu alanı görünsün mü. |
| `Value` | [OndaAddress](OndaAddress.md) |  | Bütün alanların değeri tek nesne olarak; atanınca alanlar topluca güncellenir ([`AddressChanged`](OndaAddressPicker.md) bir kez). |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `AddressChanged` | `EventArgs` | Adres herhangi bir alanda değişince. |

## İlgili türler

### OndaAddressLayout

Adres kutusunun yerleşimi.

| Değer | Açıklama |
|---|---|
| `Stacked` | Tek sütun: her alan kendi satırında, tam genişlikte. |
| `Compact` | İki sütun: il \| ilçe, mahalle \| posta kodu, altta adres satırı. Dar alanda tek sütuna düşer. |
| `Inline` | İl ve ilçe tek satırda yan yana; diğer alanlar altında tek sütun. |

> Bu sayfada yalnız `OndaAddressPicker` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
