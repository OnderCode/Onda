# OndaStatusStep

Durum akışı adımı: ad, alt yazı (tarih ya da kişi), ikon ve durum.

**Paket:** `Onda.WinForms`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Caption` | `string` | `""` | Adın altındaki küçük yazı (tarih, kişi). Boşsa süren, atlanan ve hatalı adımlarda durum metni görünür. |
| `Icon` | `string` | `""` | İşaretçinin içindeki Segoe Fluent ikon glifi; boşsa adım numarası. Tamamlanan adımda onay işareti görünür. |
| `State` | `OndaStepState` | `Pending` | Adımın durumu. Doğrudan atanırsa o adım değişir; sıralı ilerletmek için [`OndaStatusFlow.Advance`](OndaStatusFlow.md) kullanın. |
| `Tag` | `object` |  | Uygulamanın adıma bağladığı veri. |
| `Text` | `string` | `""` | Adımın adı ("Onay", "Sevk"). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `new OndaStatusStep(string text, string caption = "", string icon = "", OndaStepState state = OndaStepState.Pending)` | Adı, alt yazısı, ikonu ve durumuyla adım oluşturur. |

## İlgili türler

### OndaStepState

Durum akışındaki bir adımın durumu.

| Değer | Açıklama |
|---|---|
| `Pending` | Sırası gelmedi. |
| `Current` | Şu an süren adım. |
| `Done` | Tamamlandı. |
| `Skipped` | Atlandı (çizgi üzerinden geçilir, geri alınırken uğranmaz). |
| `Failed` | Hata verdi; akış bu adımda durur. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
