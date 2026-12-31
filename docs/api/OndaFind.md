# OndaFind

Pencerede arama: Ctrl+F sağ üstte küçük bir çubuk açar; alan adlarında, değerlerde, düğme ve onay kutusu yazılarında, tablo başlıklarında ve hücrelerinde arar. Kapalı [`OndaTabs`](OndaTabs.md) sekmeleri ve [`OndaAccordion`](OndaAccordion.md) bölümleri de aranır, başlıklarında kaç sonuç olduğu görünür. Enter sonrakine gider ve gerekirse sekmeyi açar; Esc kapatır, imleç bulunan yerde kalır.

Parola değerleri, programın gizlediği alanlar, filtreye takılan satırlar ve [`OndaShell`](OndaShell.md)'in açık olmayan sayfaları aranmaz. Sunucu kipindeki tabloda yalnız başlıklar aranır.

**Paket:** `Onda.WinForms`  
**Kılavuz:** [kabuk-ve-gezinme › OndaFind](../kabuk-ve-gezinme.md#ondafind)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `IsEnabled` *(salt okunur)* *(statik)* | `bool` |  | Kısayol açık mı. |
| `Shortcut` *(statik)* | `Keys` |  | Aramayı açan kısayol (varsayılan Ctrl+F). |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `RevealRequested` *(statik)* | `OndaRevealEventArgs` | Sonuç, [`Include`](OndaFind.md) ile tanıtılan gizli bir bölümde: bölümü gösterin. |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Close()` | Açık aramayı kapatır; imleç bulunan yere, yoksa aramadan önceki yerine gider. |
| `Disable()` | Kısayolu kapatır; açık aramayı da kapatır. [`Show`](OndaFind.md) çalışmayı sürdürür. |
| `Enable()` | Kısayolu bu arayüz iş parçacığındaki bütün pencerelerde açar. Program açılırken bir kez çağırın. Odak filtre satırı olan bir tablodaysa ilk Ctrl+F filtreye, ikincisi aramaya gider; [`OndaCodeEditor`](OndaCodeEditor.md) kendi aramasını kullanır. |
| `Ignore(Control control)` | Bu kontrol ve içindekiler aranmaz. |
| `Include(Control control)` | Gizliyken de aranacak bölüm: kendi sayfa geçişinizle gösterip gizlediğiniz panel gibi. Sonuca gidilirken [`RevealRequested`](OndaFind.md) gelir. Yetkisi olmadığı için gizlenen alanlarda kullanmayın. |
| `Show(Control control, string query = null)` | Kontrolün penceresinde aramayı açar (düğme ya da menü için). Açıksa kutuya geçer. |

## İlgili türler

### OndaRevealEventArgs

[`OndaTrail.RevealRequested`](OndaTrail.md) ve [`RevealRequested`](OndaFind.md) olaylarının bilgisi: gidilecek alan kapalı bir sayfada.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Control` | Control | Görünür olması gereken kontrol. İçinde bulunduğu sayfayı ya da bölümü gösterin. |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
