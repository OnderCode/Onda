# OndaActions

**Paket:** `Onda.WinForms`

## Metotlar

| Metot | Açıklama |
|---|---|
| `Get(OndaAction a) → ValueTuple<string, string, OndaButtonKind>` | Eylemin metni ([`OndaStrings.Current`](OndaStrings.md)), ikonu ve stili. |
| `KeyText(Keys k) → string` | Tuş birleşimini okunur metne çevirir (örn. Ctrl+Shift+N, Del, Enter); `None` için boş döner. |

## İlgili türler

### OndaAction

Hazır işlem tipleri: metni, ikonu ve rengi otomatik ayarlar.

| Değer | Açıklama |
|---|---|
| `None` | Hazır işlem yok; metin ve ikon elle verilir. |
| `Save` | Kaydet. |
| `New` | Yeni kayıt. |
| `Edit` | Düzenle. |
| `Delete` | Sil. |
| `Cancel` | İptal. |
| `Close` | Kapat. |
| `Ok` | Tamam. |
| `Search` | Ara. |
| `Refresh` | Yenile. |
| `Print` | Yazdır. |
| `Export` | Dışa aktar. |
| `Excel` | Excel'e aktar. |
| `Filter` | Filtrele. |
| `Back` | Geri. |
| `Next` | İleri. |
| `Send` | Gönder. |
| `Upload` | Yükle. |
| `Download` | İndir. |
| `Settings` | Ayarlar. |
| `Copy` | Kopyala. |
| `Undo` | Geri al. |
| `Redo` | Yinele. |

### OndaButtonKind

| Değer | Açıklama |
|---|---|
| `Primary` | Dolu ana renk; sayfanın asıl işlemi. |
| `Secondary` | Yüzey renginde, kenarlıklı yardımcı buton. |
| `Outline` | Saydam zemin, renkli kenarlık ve yazı. |
| `Ghost` | Kenarlıksız; yalnız üzerine gelince hafif zemin alır. |
| `Soft` | Rengin yumuşak, açık tonlu zemini. |
| `Danger` | Dolu kırmızı; silme gibi geri alınamaz işlemler. |
| `Success` | Dolu yeşil; onay ve başarı işlemleri. |
| `Warning` | Dolu turuncu; dikkat gerektiren işlemler. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
