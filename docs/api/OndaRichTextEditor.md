# OndaRichTextEditor

Zengin metin düzenleyici: üstte araç çubuğu (kalın, italik, altı çizili, üstü çizili, yazı boyutu, yazı rengi, madde işareti, hizalama, geri al/yinele), altta `RichTextBox`. Tema renklerine uyar; Ctrl+B / Ctrl+I / Ctrl+U kısayolları çalışır. İçerik RTF olarak saklanır ([`Rtf`](OndaRichTextEditor.md)); [`Html`](OndaRichTextEditor.md) yalnız okunur, basit bir dışa aktarmadır (sınırları için [`RtfToHtml`](OndaRichTextEditor.md) açıklamasına bakın).

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Html` *(salt okunur)* | `string` | `""` | İçeriğin basit HTML karşılığı (yalnız okunur): paragraf, satır sonu, kalın, italik, altı çizili, üstü çizili, yazı rengi, boyut, hizalama ve madde işaretli liste. Yazı tipi ailesi, tablo, resim, numaralı liste ve girinti dışarı aktarılmaz. |
| `ReadOnly` | `bool` | `false` | Salt okunur: içerik değiştirilemez, araç çubuğu pasifleşir. |
| `Rtf` | `string` | `""` | İçerik RTF olarak. Atanan metin geçerli RTF değilse düz metin sayılır. |
| `SelectionBold` *(salt okunur)* | `bool` | `false` | Seçili metin kalın mı? (karışıksa false) |
| `SelectionBullet` *(salt okunur)* | `bool` | `false` | Seçili paragraf madde işaretli mi? |
| `SelectionItalic` *(salt okunur)* | `bool` | `false` | Seçili metin italik mi? (karışıksa false) |
| `SelectionLength` | `int` | `0` | Seçili metnin uzunluğu. |
| `SelectionStart` | `int` | `0` | Seçili metnin başlangıç konumu. |
| `SelectionUnderline` *(salt okunur)* | `bool` | `false` | Seçili metin altı çizili mi? (karışıksa false) |
| `Text` | `string` | `""` | İçeriğin düz metni (biçimsiz). |
| `ToolbarVisible` | `bool` | `true` | Araç çubuğu görünsün mü? |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `ContentChanged` | `EventArgs` | İçerik (metin, biçim ya da RTF) değişince. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `ChangeFontSize(float delta)` | Seçili metnin yazı boyutunu `delta` punto değiştirir (6 ile 96 arasında kalır). |
| `Clear()` | İçeriği siler. |
| `FocusEditor()` | Odağı yazı alanına verir. |
| `Redo()` | Geri alınan işlemi yineler. |
| `RtfToHtml(string rtf) → string` *(statik)* | RTF metnini basit HTML'e çevirir ([`Html`](OndaRichTextEditor.md) ile aynı kurallar): paragraf, satır sonu, kalın, italik, altı çizili, üstü çizili, yazı rengi, yazı boyutu (belge varsayılanından farklıysa), hizalama, madde işaretli liste. Geçersiz ya da boş girdide boş metin döner. |
| `Select(int start, int length)` | Metnin bir bölümünü seçer. |
| `SelectAll()` | Bütün içeriği seçer. |
| `SetAlignment(HorizontalAlignment alignment)` | Seçili paragrafların hizasını ayarlar (sol, orta, sağ). |
| `SetTextColor(Color color)` | Seçili metnin yazı rengini ayarlar; `Empty` temanın yazı rengine döndürür. |
| `ToggleBullet()` | Seçili paragrafları madde işaretli liste yapar ya da listeden çıkarır. |
| `ToggleStyle(FontStyle style)` | Seçili metnin biçimini (kalın, italik, altı çizili, üstü çizili) açar ya da kapatır; seçim yoksa yazılacak metni etkiler. |
| `Undo()` | Son işlemi geri alır. |

> Bu sayfada yalnız `OndaRichTextEditor` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
