# OndaForm

Kenarlıksız modern pencere: kendi başlık çubuğu, küçült/büyüt/kapat düğmeleri, gölge, kenardan boyutlandırma ve tema desteği. Formlarınızı Form yerine bundan türetin.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** `Form`  
**Kılavuz:** [gelistirici-araclari › Kaynak üretici ([OndaForm])](../gelistirici-araclari.md#kaynak-üretici-ondaform)  
**Kılavuz:** [kabuk-ve-gezinme › OndaForm](../kabuk-ve-gezinme.md#ondaform)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AnimateOpen` | `bool` | `false` | Açılırken %96 → %100 ölçek ve belirme animasyonu (150 ms). Gösterilmeden önce ayarlanmalı. |
| `CaptionHeight` | `int` | `42` | Başlık çubuğu yüksekliği (mantıksal piksel; en az 28). |
| `CloseOnEscape` | `bool` | `false` | Esc tuşuna basılınca pencere kapatılsın mı? |
| `DimOwner` | `bool` | `false` | Modal gösterilirken sahibi pencere hafifçe kararır (perde, kapanınca kalkar). |
| `DisplayRectangle` *(salt okunur)* | `Rectangle` |  | Dock/Anchor için kullanılabilir alan: başlık çubuğu ve kenar tutamakları hariç. |
| `Resizable` | `bool` | `true` | Pencere kenarından sürüklenerek yeniden boyutlandırılabilsin mi? Kapalıysa büyüt düğmesi de gizlenir. |
| `ShowMaximizeButton` | `bool` | `true` | Başlık çubuğunda büyüt/geri yükle düğmesi gösterilsin mi? ([`Resizable`](OndaForm.md) kapalıysa gösterilmez.) |
| `ShowMinimizeButton` | `bool` | `true` | Başlık çubuğunda simge durumuna küçült düğmesi gösterilsin mi? |
| `TitleIcon` | `string` | `""` | Başlığın solundaki ikon glifi (Segoe Fluent Icons). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
