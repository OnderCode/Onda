# OndaMessageBox

Temalı mesaj kutusu. `if (OndaMessageBox.Ask(this, "Silinsin mi?")) ...`

**Paket:** `Onda.WinForms`  
**Kılavuz:** [geri-bildirim › OndaMessageBox](../geri-bildirim.md#ondamessagebox)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `DimOwner` *(statik)* | `bool` |  | Mesaj kutusu açıkken sahibi pencere karartılsın mı? (varsayılan: evet) |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Ask(IWin32Window owner, string text, string title = null) → bool` | Evet/Hayır sorusu sorar; Evet seçilirse `true` döner. Başlık verilmezse "Onay" başlığı kullanılır. |
| `DefaultTitle(OndaMessageKind kind) → string` | Mesaj türünün varsayılan başlığı (Bilgi, Başarılı, Uyarı, Hata, Soru). |
| `Error(IWin32Window owner, string text, string title = null)` | Hata mesajı gösterir. |
| `Info(IWin32Window owner, string text, string title = null)` | Bilgi mesajı gösterir. |
| `Show(IWin32Window owner, string text, string title = null, OndaMessageKind kind = OndaMessageKind.Info, MessageBoxButtons buttons = MessageBoxButtons.OK) → DialogResult` | Mesaj kutusu gösterir. Başlık verilmezse türe göre [`OndaStrings.Current`](OndaStrings.md)'tan alınır (Bilgi, Uyarı…). |
| `Success(IWin32Window owner, string text, string title = null)` | Başarı mesajı gösterir. |
| `Warning(IWin32Window owner, string text, string title = null)` | Uyarı mesajı gösterir. |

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
