# OndaStatusFlow

İş akışı durum şeridi (Teklif → Onay → Sevk → Fatura → Kapandı): her adımda ikon, ad ve tarih/kişi alt yazısı; durumlar Tamamlandı / Sürüyor / Bekliyor / Atlandı / Başarısız. Süren adımda nabız halkası, tamamlanan kısma kadar animasyonla dolan çizgi. Dar alanda kendiliğinden dikey olur. Kayıt detay ekranlarının üst şeridi içindir (sihirbaz adımlarının yerine geçmez: bu bir durum göstergesidir).

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [geri-bildirim › OndaStatusFlow](../geri-bildirim.md#ondastatusflow)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AccessibleListName` | `string` | `"İş akışı"` | Ekran okuyucu için kontrol adı (boşsa dil metni). |
| `AllowStepClick` | `bool` | `false` | Adımlara tıklanabilsin (el imleci, klavyeyle gezme, [`StepClick`](OndaStatusFlow.md)). |
| `CurrentIndex` | `int` | `-1` | Süren (ya da hatalı) adımın sırası; hepsi tamamsa adım sayısı, akış başlamadıysa -1. Atamak önceki adımları tamamlar, sonrakileri beklemeye alır. |
| `IsVertical` *(salt okunur)* | `bool` | `false` | Şu an dikey mi çiziliyor. |
| `MinStepWidth` | `int` | `120` | Otomatik yönde adım başına gereken en az genişlik (mantıksal piksel, 60..400). |
| `Orientation` | `OndaFlowOrientation` | `Auto` | Yön: Auto'da adım başına [`MinStepWidth`](OndaStatusFlow.md) sığmazsa dikey olur. |
| `Steps` *(salt okunur)* | `OndaStatusStepCollection` |  | Akışın adımları. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `CurrentChanged` | `EventArgs` | Geçerli adım değişince (ilerletme, geri alma, hata ya da adımın durumu elle değişince). |
| `StepClick` | `OndaStatusStepEventArgs` | [`AllowStepClick`](OndaStatusFlow.md) açıkken bir adıma tıklanınca (ya da Enter/Space ile seçilince). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `AddStep(string text, string caption = "", string icon = "", OndaStepState state = OndaStepState.Pending) → OndaStatusStep` | Adım ekler ve döner. |
| `Advance() → bool` | Süren adımı tamamlayıp sıradakine geçer (ilk çağrıda akışı başlatır). Geçilemediyse (hata, bitti) false. |
| `Fail() → bool` | Süren adımı hatalı işaretler (akış orada durur). |
| `GoBack() → bool` | Hatalı adımı yeniden süren yapar; hata yoksa bir önceki adıma döner. Dönülemediyse false. |
| `PerformStepClick(int index)` | Adımı klavyeyle/kodla seçmiş gibi [`StepClick`](OndaStatusFlow.md) tetikler (yalnız [`AllowStepClick`](OndaStatusFlow.md) açıkken). |
| `PreferredHeightFor(int width) → int` | Verilen genişlikte gereken yükseklik (yatayda sabit, dikeyde adım sayısına göre). |
| `Reset()` | Bütün adımları bekliyor durumuna alır. |

## İlgili türler

### OndaFlowOrientation

Durum akışının yönü.

| Değer | Açıklama |
|---|---|
| `Auto` | Genişlik yetiyorsa yatay, yetmiyorsa dikey. |
| `Horizontal` | Her zaman yatay. |
| `Vertical` | Her zaman dikey. |

### OndaStepState

Durum akışındaki bir adımın durumu.

| Değer | Açıklama |
|---|---|
| `Pending` | Sırası gelmedi. |
| `Current` | Şu an süren adım. |
| `Done` | Tamamlandı. |
| `Skipped` | Atlandı (çizgi üzerinden geçilir, geri alınırken uğranmaz). |
| `Failed` | Hata verdi; akış bu adımda durur. |

### OndaStatusStepEventArgs

Durum akışında bir adıma tıklanınca.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Index` | int | Adımın sırası (0 tabanlı). |
| `Step` | OndaStatusStep | Tıklanan adım. |

> Bu sayfada yalnız `OndaStatusFlow` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
