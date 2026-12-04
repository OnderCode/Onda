# OndaNotification

Tek bir bildirim: başlık, metin, tür, zaman, okundu durumu, gönderen ve isteğe bağlı eylem düğmesi.

**Paket:** `Onda.WinForms`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `ActionText` | `string` | `""` | Doluysa satırın altında bu metinle küçük bir eylem düğmesi çıkar (ör. "Onayla"). |
| `Icon` | `string` | `""` | Segoe Fluent/MDL2 ikon glifi. Boşsa türe göre varsayılan ikon kullanılır. |
| `Id` | `string` | `"ff6a7a0bf49d42e391271d7429fd5d91"` | Bildirimin kimliği (varsayılan: yeni Guid). Boş değer verilirse yeni kimlik üretilir. |
| `IsRead` | `bool` | `false` | Okundu mu? Okunmamış bildirim kalın başlık, nokta ve zil rozetiyle öne çıkar. |
| `Kind` | `OndaMessageKind` | `Info` | Tür: ikon rengini ve varsayılan ikonu belirler. |
| `Sender` | `string` | `""` | Gönderenin adı; doluysa satırda küçük avatar (baş harfler) ve ad görünür. |
| `Tag` | `object` |  | Uygulamanın bildirimle ilişkilendirdiği serbest nesne. |
| `Text` | `string` | `""` | Ayrıntı metni; panelde en fazla 2 satır gösterilir. |
| `Time` | `DateTime` |  | Bildirimin zamanı (gruplama ve göreli zaman bundan türetilir). |
| `Title` | `string` | `""` | Kalın başlık satırı. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaNotification(string title, string text = "", OndaMessageKind kind = OndaMessageKind.Info, DateTime? time = null)` | Bildirim oluşturur. |

## İlgili türler

### OndaMessageKind

| Değer | Açıklama |
|---|---|
| `Info` | Bilgi mesajı. |
| `Success` | Başarı mesajı. |
| `Warning` | Uyarı mesajı. |
| `Error` | Hata mesajı. |
| `Question` | Soru; onay istemek için. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
