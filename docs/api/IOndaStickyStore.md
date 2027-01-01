# IOndaStickyStore

Notların durduğu yer. Hazır olanı [`OndaStickyFolder`](OndaStickyFolder.md); notlar veritabanında dursun isterseniz bu üç yöntemi yazın.

**Paket:** `Onda.Core`

## Metotlar

| Metot | Açıklama |
|---|---|
| `Load() → IEnumerable<OndaStickyNote>` | Bütün notları okur. Arayüz beklemesin diye arka plan iş parçacığında çağrılır: kendi bağlantınızı açın, kontrole dokunmayın. |
| `Remove(OndaStickyNote note)` | Notu kaldırır; başkası kaldırmışsa hata vermez. |
| `Save(OndaStickyNote note)` | Notu ekler; aynı [`OndaStickyNote.Id`](OndaStickyNote.md) varsa üstüne yazar. Hata atarsa kullanıcıya kaydedilemediği söylenir. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
