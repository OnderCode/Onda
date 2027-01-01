# IOndaStampStore

Kaşelerin durduğu yer. Hazır olanı [`OndaStampFolder`](OndaStampFolder.md); önemli onaylarda bu üç yöntemi yazıp kaşeleri veritabanında tutun.

**Paket:** `Onda.Core`

## Metotlar

| Metot | Açıklama |
|---|---|
| `Load() → IEnumerable<OndaStampMark>` | Bütün kaşeleri okur. Arayüz beklemesin diye arka plan iş parçacığında çağrılır: kendi bağlantınızı açın, kontrole dokunmayın. |
| `Remove(OndaStampMark stamp)` | Kaşeyi kaldırır; başkası kaldırmışsa hata vermez. |
| `Save(OndaStampMark stamp)` | Kaşeyi ekler; aynı [`OndaStampMark.Id`](OndaStampMark.md) varsa üstüne yazar. Hata atarsa kaşe basılmaz ve kullanıcıya söylenir. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
