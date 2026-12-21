# OndaButton

Modern buton: 8 görünüm, hazır işlem tipleri (Action), şekil, boyut, degrade, rozet, klavye kısayolu, dalga (ripple) efekti ve yükleniyor (Busy) durumu.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [geri-bildirim › OndaButton](../geri-bildirim.md#ondabutton)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Action` | `OndaAction` | `None` | Kaydet, Sil, Yeni… seçince metin, ikon ve renk kendiliğinden gelir. |
| `Badge` | `string` | `""` | Sağ üstte küçük rozet. Örn: "3", "Yeni". |
| `Busy` | `bool` | `false` | Yükleniyor durumu: döner halka gösterilir, tıklama yok sayılır ve imleç bekleme imleci olur. |
| `ButtonSize` | `OndaButtonSize` | `Medium` | Buton boyutu; seçilince yükseklik ve yazı tipi de değişir. |
| `Command` | `ICommand` |  | Tıklanınca (CanExecute doğruysa) çalıştırılan komut (MVVM). Komutun `CanExecuteChanged` olayı `Enabled` değerini günceller; olay başka iş parçacığından gelirse arayüz iş parçacığına aktarılır. Var olan `Click` olayı aynen çalışır. |
| `CommandParameter` | `object` |  | [`Command`](OndaButton.md)'a CanExecute/Execute'ta verilen parametre. |
| `CustomColor` | `Color` |  | Temanın yerine kendi rengin. Boşsa türün rengi kullanılır. |
| `DialogResult` | `DialogResult` | `None` | Tıklanınca bulunduğu formun `DialogResult` değeri olarak atanır; `None` ise atanmaz. |
| `Gradient` | `bool` | `false` | Dolu butonlarda çapraz renk geçişi. |
| `Icon` | `string` | `""` | Segoe Fluent Icons glifi. Örn: "" (kaydet). |
| `Kind` | `OndaButtonKind` | `Primary` | Butonun görünüm türü (renk ve doluluk). |
| `Shape` | `OndaButtonShape` | `Rounded` | Köşe şekli: yuvarlatılmış, hap ya da köşeli. |
| `Shortcut` | `Keys` | `None` | Formun her yerinden bu tuşla tıklanır (OndaForm içinde). Örn: F2, Ctrl+N. |
| `ShowShortcut` | `bool` | `true` | Kısayol tuşu ([`Shortcut`](OndaButton.md)) buton üzerinde ipucu olarak gösterilsin mi? |

## Metotlar

| Metot | Açıklama |
|---|---|
| `NotifyDefault(bool value)` | `IButtonControl` gereği; bu butonda bir işlem yapmaz. |
| `PerformClick()` | Butona tıklanmış gibi `Click` olayını tetikler; seçilemiyorsa, devre dışıysa ya da [`Busy`](OndaButton.md) ise bir şey yapmaz. |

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

### OndaButtonShape

| Değer | Açıklama |
|---|---|
| `Rounded` | Tema köşe yuvarlaklığında yuvarlatılmış köşeler. |
| `Pill` | Tam yuvarlak uçlu hap şekli. |
| `Sharp` | Neredeyse köşeli, çok hafif yuvarlatılmış. |

### OndaButtonSize

| Değer | Açıklama |
|---|---|
| `Small` | Küçük buton (30 px yükseklik, mantıksal). |
| `Medium` | Orta buton (36 px yükseklik, varsayılan). |
| `Large` | Büyük buton (44 px yükseklik). |

> Bu sayfada yalnız `OndaButton` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
