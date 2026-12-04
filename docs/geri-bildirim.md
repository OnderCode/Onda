# Geri bildirim, durum ve hareket

Kullanıcıya işlemin sonucunu, bekleme durumunu ve kayıtların durumunu gösteren bileşenler: bildirim (toast), mesaj kutusu, düğme, iskelet, ilerleme, rozet, avatar, boş durum ve etkinlik akışı. Sayfanın sonunda hareket (animasyon) ayarları anlatılır. Bütün örneklerde `using Onda;` var sayılır.

- [OndaToast](#ondatoast)
- [OndaMessageBox](#ondamessagebox)
- [OndaButton](#ondabutton)
- [OndaSkeleton ve OndaGrid.IsLoading](#ondaskeleton-ve-ondagridisloading)
- [OndaProgress](#ondaprogress)
- [OndaBadge](#ondabadge)
- [OndaAvatar ve OndaAvatarGroup](#ondaavatar-ve-ondaavatargroup)
- [OndaEmptyState](#ondaemptystate)
- [OndaTimeline](#ondatimeline)
- [OndaCalendarHeatmap](#ondacalendarheatmap)
- [OndaStatusFlow](#ondastatusflow)
- [OndaSplitButton](#ondasplitbutton)
- [Hareket ve animasyonlar](#hareket-ve-animasyonlar)

---

## OndaToast

Ekranın sağ altında beliren, odağı çalmayan kısa bildirimler. İşlem sonucunu ("Kayıt başarılı") pencereyi bölmeden söylemek için kullanın. Statik sınıftır; nesne oluşturmazsınız.

![OndaToast, OndaMessageBox ve iskelet](images/motion-acik.png)

### Hızlı başlangıç
```csharp
OndaToast.Success("Fatura kaydedildi.");
OndaToast.Warning("Stok kritik seviyede.", "Depo");
OndaToast.Error("Sunucuya ulaşılamadı. Bağlantınızı kontrol edin.");

// "Kayıt silindi — Geri al" deseni
OndaToast.Undo("Kayıt silindi.", () => RestoreInvoice(invoiceId));

// Kendi eylem düğmen
OndaToast.Show("Sipariş #1042 sevk edildi.", OndaMessageKind.Info, null, ("Göster", () => OpenOrder(1042)));

// Süreyi belirt (ms)
OndaToast.Show("Yedekleme tamamlandı.", OndaMessageKind.Success, "Yedek", durationMs: 7000);
```

### Metotlar
| Metot | Açıklama |
|---|---|
| `Success`, `Info`, `Warning`, `Error` `(message, title = null)` | Türe göre bildirim. Başlık verilmezse türün varsayılan başlığı (Başarılı, Bilgi, Uyarı, Hata) gelir. |
| `Show(message, kind = Info, title = null, durationMs = 3200)` | Genel biçim. `kind`: `OndaMessageKind` (`Info`, `Success`, `Warning`, `Error`, `Question`). |
| `Show(message, kind, title, (string Text, Action Click) action)` | Eylem düğmeli bildirim. Süre 6 saniyedir. Düğmeye basılınca bildirim kapanır ve eylem çalışır. |
| `Undo(message, undo, title = null, kind = Info)` | Düğme metni "Geri al" olan eylemli bildirim. |
| `DismissAll()` | Açık bütün bildirimleri kapatır. |

### Önemli özellikler
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `UndoText` | `string` | "Geri al" (`OndaStrings.Current.Undo`) | Geri al düğmesinin metni. |
| `OverflowFormat` | `string` | "+{0} bildirim" | Taşan bildirimlerin toplu kartındaki metin; `{0}` = sayı. |
| `OverflowHint` | `string` | "Kapatmak için tıklayın" | Toplu kartın ikinci satırı. |

Varsayılan süreler: `Success`/`Info`/`Warning` 3,2 sn, `Error` 5 sn, eylemli bildirim 6 sn. `durationMs` 0 ya da küçükse bildirim kendiliğinden kapanmaz (üzerine tıklayarak ya da sağa sürükleyerek kapatılır).

### Üst üste yığılma
- Bildirimler en yeni en altta olacak biçimde alt alta dizilir; sağdan kayarak girer.
- Aynı anda en fazla 4 bildirim görünür. Fazlası "+N bildirim" kartında toplanır; karta tıklamak gizlenenleri kapatır.
- Fare bildirimin üzerindeyken süre durur. Alttaki çubuk kalan süreyi gösterir.
- Bildirimi sağa sürükleyerek de kapatabilirsiniz.
- Bildirimler etkin pencerenin bulunduğu ekranın çalışma alanına yerleşir.

### Olaylar
Yok. Eylem düğmesinin işlevi `Show`/`Undo` çağrısına verdiğiniz `Action` ile çalışır. Eylem içinde bir istisna oluşursa mesajı hata bildirimi olarak gösterilir.

### İpuçları
- Kullanıcının mutlaka okuması gereken hatalar için bildirim değil `OndaMessageBox` kullanın; bildirim birkaç saniye sonra kaybolur.
- Silme gibi geri alınabilir işlemlerde onay sormak yerine önce işlemi yapıp `OndaToast.Undo` ile geri alma imkânı vermek daha akıcıdır.
- Metinler (`Undo`, "+N bildirim", türlerin başlıkları) `OndaStrings` üzerinden gelir; dili değiştirmek için [Tema ve yerelleştirme](tema-ve-yerellestirme.md) sayfasına bakın.
- Animasyonlar kapalıysa bildirimler kaymadan, anında belirir ve kaybolur.

---

## OndaMessageBox

Temalı, karartmalı mesaj kutusu. Standart `MessageBox` yerine kullanılır; bilgi, uyarı, hata ve onay sorusu için hazır kısayolları vardır.

### Hızlı başlangıç
```csharp
// Evet/Hayır sorusu
if (OndaMessageBox.Ask(this, "Seçili 3 fatura silinecek. Bu işlem geri alınamaz. Devam edilsin mi?", "Faturaları sil"))
    DeleteInvoices();

// Sonucu kendiniz değerlendirin
var result = OndaMessageBox.Show(this, "Değişiklikler kaydedilsin mi?", "Çıkış",
    OndaMessageKind.Question, MessageBoxButtons.YesNoCancel);
if (result == DialogResult.Cancel) return;

OndaMessageBox.Info(this, "Aktarım tamamlandı.");
OndaMessageBox.Success(this, "Fatura gönderildi.");
OndaMessageBox.Warning(this, "Müşterinin vadesi geçmiş 2 faturası var.");
OndaMessageBox.Error(this, "Bağlantı kurulamadı.");
```

### Metotlar
| Metot | Açıklama |
|---|---|
| `Show(owner, text, title = null, kind = Info, buttons = OK)` | Genel biçim; `DialogResult` döner. |
| `Ask(owner, text, title = null)` | Evet/Hayır sorar; Evet ise `true`. Varsayılan başlık "Onay". |
| `Info`, `Success`, `Warning`, `Error` `(owner, text, title = null)` | Tek düğmeli ("Tamam") kutu. |
| `DefaultTitle(kind)` | Türün varsayılan başlığı (Bilgi, Başarılı, Uyarı, Hata, Soru). |

`owner` `null` olabilir; kutu ekranın ortasında açılır.

### Önemli özellikler
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `DimOwner` | `bool` | `true` | Kutu açıkken sahibi pencereyi karartır (`owner` verilmişse). |

### Düğme kümeleri
`MessageBoxButtons` değerlerinden şunlar desteklenir:

| Değer | Düğmeler |
|---|---|
| `OK` | Tamam |
| `OKCancel` | Tamam, Vazgeç |
| `YesNo` | Evet, Hayır |
| `YesNoCancel` | Evet, Hayır, Vazgeç |
| `RetryCancel` | Tekrar dene, Vazgeç |

Metinler `OndaStrings.Current` içinden gelir. İlk düğme varsayılandır (Enter); hata türünde kırmızı çizilir. `Esc`, "Vazgeç"/"Hayır" düğmesini (tek düğme varsa onu) tetikler.

### Klavye
| Tuş | İşlev |
|---|---|
| Enter | Varsayılan (ilk) düğme |
| Esc | Vazgeç / Hayır / tek düğme |

### İpuçları
- Kutu uzun metne göre yüksekliğini ayarlar; yine de metni kısa tutun. Ayrıntı için satır sonu (`\n`) kullanabilirsiniz.
- `owner` olarak her zaman ilgili formu verin; verilmezse karartma yapılmaz ve kutu ekran ortasında açılır.
- `AbortRetryIgnore` gibi desteklenmeyen düğme kümeleri tek "Tamam" düğmesine düşer.
- Kutu açılırken sistem sesi çalar.

---

## OndaButton

Modern düğme: 8 görünüm, hazır eylemler, şekil ve boyut seçenekleri, klavye kısayolu, yükleniyor durumu ve rozet.

![Düğmeler ve girişler](images/comp-acik.png)

### Hızlı başlangıç
```csharp
var save = new OndaButton { Action = OndaAction.Save, Shortcut = Keys.Control | Keys.S };
var delete = new OndaButton { Action = OndaAction.Delete };
var cancel = new OndaButton { Action = OndaAction.Cancel };

var export = new OndaButton { Text = "Raporu hazırla", Kind = OndaButtonKind.Soft };
export.Click += async (_, _) =>
{
    export.Busy = true;                       // dönen gösterge, tıklamalar yok sayılır
    try { await BuildReportAsync(); OndaToast.Success("Rapor hazırlandı."); }
    finally { export.Busy = false; }
};

var inbox = new OndaButton { Text = "Mesajlar", Kind = OndaButtonKind.Secondary, Badge = "3" };
```

### Görünümler
`OndaButtonKind`: `Primary` (dolu, vurgu rengi), `Secondary` (yüzey rengi, çerçeveli), `Outline` (çerçeve), `Ghost` (düz), `Soft` (yumuşak dolgu), `Danger`, `Success`, `Warning` (dolu, anlam renkleri).

### Hazır eylemler (OndaAction)
`Action` ayarlanınca metin, ikon ve görünüm otomatik gelir. Metinler `OndaStrings` içinden alınır.

| Eylem | Metin | Görünüm |
|---|---|---|
| `Save` | Kaydet | Primary |
| `New` | Yeni | Primary |
| `Edit` | Düzenle | Soft |
| `Delete` | Sil | Danger |
| `Cancel` | Vazgeç | Secondary |
| `Close` | Kapat | Secondary |
| `Ok` | Tamam | Primary |
| `Search` | Ara | Soft |
| `Refresh` | Yenile | Secondary |
| `Print` | Yazdır | Secondary |
| `Export` | Dışa aktar | Secondary |
| `Excel` | Excel | Success |
| `Filter` | Filtrele | Secondary |
| `Back` | Geri | Ghost |
| `Next` | İleri | Primary |
| `Send` | Gönder | Primary |
| `Upload` | Yükle | Secondary |
| `Download` | İndir | Secondary |
| `Settings` | Ayarlar | Ghost |
| `Copy` | Kopyala | Secondary |

`OndaActions.Get(action)` metin, ikon ve görünümü demet olarak verir; `OndaActions.KeyText(Keys)` bir kısayolu "Ctrl+S" biçiminde yazıya çevirir.

### Önemli özellikler
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Kind` | `OndaButtonKind` | `Primary` | Görünüm. |
| `Action` | `OndaAction` | `None` | Hazır eylem; metin, ikon ve `Kind` değerini ayarlar. |
| `Shape` | `OndaButtonShape` | `Rounded` | `Rounded`, `Pill`, `Sharp`. |
| `ButtonSize` | `OndaButtonSize` | `Medium` | `Small` (30), `Medium` (36), `Large` (44) mantıksal piksel yükseklik. |
| `Icon` | `string` | `""` | Segoe Fluent Icons glifi. |
| `CustomColor` | `Color` | boş | Türün rengi yerine kendi rengin. |
| `Gradient` | `bool` | `false` | Dolu düğmelerde çapraz renk geçişi. |
| `Badge` | `string` | `""` | Sağ üstte küçük kırmızı rozet ("3", "Yeni"). Boşsa görünmez. |
| `Shortcut` | `Keys` | `None` | Formun her yerinden düğmeyi tıklar (örn. `Keys.F2`, `Keys.Control \| Keys.N`). |
| `ShowShortcut` | `bool` | `true` | Kısayolu metnin yanında soluk yazıyla gösterir. |
| `Busy` | `bool` | `false` | Yükleniyor durumu: ikon yerine dönen gösterge, bekleme imleci, tıklamalar yok sayılır. |
| `DialogResult` | `DialogResult` | `None` | Tıklanınca bulunduğu formun sonucunu belirler. |

Düğme `IButtonControl` uygular; `AcceptButton`/`CancelButton` olarak atanabilir. `PerformClick()` kodla tıklar (yalnız etkin, boş ve meşgul değilse).

### Olaylar
| Olay | Ne zaman |
|---|---|
| `Click` | Fare, Boşluk tuşu, kısayol ya da `PerformClick()` ile. `Busy` iken tetiklenmez. |

### Klavye
| Tuş | İşlev |
|---|---|
| Boşluk | Odaktaki düğmeyi tıklar |
| `Shortcut` tuşu | Formun her yerinden tıklar (`OndaForm` içinde) |
| Enter / Esc | `AcceptButton` / `CancelButton` olarak atanmışsa |

### İpuçları
- Nesne başlatıcıda `Action` değerini `Kind`'dan önce yazın. `Action` atanırken `Kind` da eylemin görünümüne ayarlanır; sonradan yazdığınız `Kind` korunur.
- `Action` yalnız `Text` boşsa metni doldurur; kendi metninizi yazdıysanız ona dokunmaz.
- `Shortcut` yalnız `OndaForm` (ya da türevi) içinde çalışır; düz `Form` içinde tuş yakalanmaz.
- `Busy` durumunda tıklama yutulduğu için çift tıklamayla aynı işlemin iki kez başlamasını ayrıca engellemeniz gerekmez.
- `Kind` değerini koyu temada da deneyin; metin ve kenarlık renkleri temaya göre kendiliğinden ayarlanır.

---

## OndaSkeleton ve OndaGrid.IsLoading

Veri gelene kadar içeriğin yerini tutan gri şekiller ve üzerlerinden süzülen ışık. Boş bir ekran ya da dönen çark yerine sayfanın nasıl görüneceğini önceden gösterir.

### Hızlı başlangıç
```csharp
// Kart ya da profil iskeleti: yan yana birkaç iskelet
var avatar = new OndaSkeleton { Shape = OndaSkeletonShape.Circle, Size = new Size(52, 52) };
var lines  = new OndaSkeleton { Shape = OndaSkeletonShape.Text, Lines = 3, Width = 280 };
var photo  = new OndaSkeleton { Shape = OndaSkeletonShape.Rect, Size = new Size(340, 72) };

// Veri gelince iskeleti gizleyip gerçek içeriği gösterin
async Task LoadCustomerAsync()
{
    foreach (var s in new[] { avatar, lines, photo }) s.Visible = true;
    var customer = await repo.GetCustomerAsync(id);
    foreach (var s in new[] { avatar, lines, photo }) s.Visible = false;
    nameLabel.Text = customer.Name;
}

// Tablo (OndaGrid): veri satırları yerine iskelet satırlar çizilir
grid.IsLoading = true;
try { grid.DataSource = await repo.ListCustomersAsync(); }
finally { grid.IsLoading = false; }
```

### OndaSkeleton özellikleri
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Shape` | `OndaSkeletonShape` | `Text` | `Text` (satırlar, son satır kısa), `Circle` (yuvarlak; genişlik ve yükseklikten küçüğü çap), `Rect` (yuvarlak köşeli blok). |
| `Lines` | `int` | `3` | Metin biçiminde satır sayısı (1–20); yükseklik buna göre ayarlanır. |
| `Shimmer` | `bool` | `true` | Üzerinden ışık süzülsün mü. |
| `LoadingText` | `string` | "Yükleniyor" | Ekran okuyucunun okuduğu ad. |

### OndaGrid yükleme durumu
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `IsLoading` | `bool` | `false` | `true` iken veri satırları yerine 8–12 iskelet satır çizilir; başlık ve filtre satırı normal kalır. Düzenleme ve satır sürükleme sonlandırılır. Ekran okuyucuya "meşgul" durumu bildirilir. |
| `LoadingText` | `string` | "Yükleniyor…" | Yükleniyorken alt bilgide görünen yazı. |

### İpuçları
- İskelet gerçek içeriğin yerleşimine benzemeli: aynı boyutta ve aynı yerde olmalı, böylece veri gelince sayfa kaymaz.
- `OndaSkeleton` görünür değilse animasyon durur; gizlediğinizde ek bir şey yapmanız gerekmez.
- `OndaSkeleton` için `LoadingText` değerini atayarak ekran okuyucu adını kesinleştirin.
- İşlem başarısız olsa bile `IsLoading` değerini `finally` bloğunda kapatın; yoksa tablo sonsuza kadar yükleniyor görünür.
- Animasyonlar kapalıyken `OndaSkeleton` ışık hareketini durdurur, şekiller sabit kalır.

---

## OndaProgress

İlerleme göstergesi: yatay çubuk ya da halka, süresi bilinmeyen işlemler için belirsiz (indeterminate) animasyon, yüzde yazısı ve doluluğa göre renk.

![Avatar, rozet, ilerleme, boş durum](images/prims-acik.png)

### Hızlı başlangıç
```csharp
// Doluluğa göre yeşil / sarı / kırmızı
var depot = new OndaProgress { Caption = "Merkez depo doluluğu", Value = 64, Kind = OndaProgressKind.Auto, Height = 44 };

// Halka
var target = new OndaProgress
{
    ProgressStyle = OndaProgressStyle.Ring, Caption = "Aylık hedef", Value = 72, Size = new Size(104, 104),
};

// Süre bilinmiyor: çubuk kayar, halka döner
var busy = new OndaProgress { Indeterminate = true, Kind = OndaProgressKind.Info, ShowText = false };

// Değeri güncelle (yumuşakça geçer)
target.Value = 85;
```

### Önemli özellikler
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Value` | `float` | `0` | Geçerli değer (`Minimum`–`Maximum`). Değişince görünen oran 450 ms'de yumuşakça ilerler. |
| `Minimum` | `float` | `0` | En küçük değer. |
| `Maximum` | `float` | `100` | En büyük değer. |
| `ProgressStyle` | `OndaProgressStyle` | `Bar` | `Bar` ya da `Ring`. Boyut buna göre ayarlanır (çubuk 240×24, halka 96×96). |
| `Kind` | `OndaProgressKind` | `Primary` | `Primary`, `Success`, `Warning`, `Danger`, `Info` ya da `Auto`. |
| `WarnAt` | `int` | `75` | `Auto` türünde sarıya geçilen yüzde. |
| `DangerAt` | `int` | `90` | `Auto` türünde kırmızıya geçilen yüzde. |
| `Indeterminate` | `bool` | `false` | Belirsiz ilerleme. |
| `ShowText` | `bool` | `true` | Yüzde yazısı (çubukta sağda, halkada ortada). Belirsiz durumda gizlenir. |
| `Caption` | `string` | `""` | Başlık: çubukta üst satırda solda, halkada yüzdenin altında. |
| `Thickness` | `int` | `0` | Halka kalınlığı (mantıksal piksel); 0 = boyuta göre. |

### Olaylar
| Olay | Ne zaman |
|---|---|
| `ValueChanged` | `Value` değişince. |

### İpuçları
- `Auto` türü depo, kota, disk doluluğu gibi "dolu olması kötü" değerler için; görev ilerlemesi için `Primary` ya da `Success` kullanın.
- Çubuğun yüksekliğini başlık kullanıyorsanız en az 44 yapın; başlık satırı ve çubuk birlikte sığmalıdır.
- Belirsiz çubuk yalnız kontrol görünürken çalışır; gizli bir sayfadaki gösterge işlemciyi yormaz.
- Ekran okuyucu rolü "ilerleme çubuğu"dur; değer yüzde olarak okunur, belirsiz durumda "meşgul" bildirilir.

---

## OndaBadge

Durum etiketi: yumuşak dolgulu hap biçiminde metin, başında nokta (isteğe bağlı yanıp sönen), sayılı bildirim rozeti ve yalnız nokta biçimleri. Metne göre kendiliğinden boyutlanır.

### Hızlı başlangıç
```csharp
var status = new OndaBadge { Text = "Çevrimiçi", Kind = OndaBadgeKind.Success, ShowDot = true };
var live   = new OndaBadge { Text = "Canlı", Kind = OndaBadgeKind.Success, ShowDot = true, Pulse = true };
var wait   = new OndaBadge { Text = "Onay bekliyor", Kind = OndaBadgeKind.Warning, BadgeStyle = OndaBadgeStyle.Outline };
var unread = new OndaBadge { Count = 128, Kind = OndaBadgeKind.Danger, BadgeStyle = OndaBadgeStyle.Solid };   // "99+"
var dot    = new OndaBadge { ShowDot = true, Kind = OndaBadgeKind.Danger };                                   // yalnız nokta
```

### Önemli özellikler
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Text` | `string` | `""` | Rozet metni. |
| `Kind` | `OndaBadgeKind` | `Neutral` | `Neutral`, `Primary`, `Success`, `Warning`, `Danger`, `Info`. |
| `BadgeStyle` | `OndaBadgeStyle` | `Soft` | `Soft` (yumuşak dolgu), `Solid` (tam dolgu), `Outline` (çerçeve). |
| `ShowDot` | `bool` | `false` | Metnin başında renkli nokta. Metin boşsa yalnız nokta çizilir. |
| `Pulse` | `bool` | `false` | Noktanın çevresinde dalga yayılır (canlı hissi). `ShowDot` ile birlikte çalışır. |
| `Count` | `int` | `-1` | 0 ve üstü verilirse metin yerine sayı gösterilir. -1 = sayı yok. |
| `MaxCount` | `int` | `99` | Sayı bundan büyükse "99+" yazılır. |
| `CustomColor` | `Color` | boş | `Kind` yerine kendi rengin. |
| `AutoSize` | `bool` | `true` | Metne göre boyutlanır; yükseklik sabittir (22 mantıksal piksel). |

### Olaylar
Yok.

### İpuçları
- Sayı 0 olduğunda rozeti göstermek istemiyorsanız `Visible = count > 0` yapın; `Count = 0` "0" yazar.
- Renk tek başına anlam taşımasın: "Onay bekliyor" gibi metni her zaman yazın (renk körlüğü, ekran okuyucu).
- Rozet adı olarak görünen metin (ya da sayı) ekran okuyucuya iletilir.
- Tablo (OndaGrid) hücresinde rozet görünümü için `OndaColumnKind.Badge` sütun türü vardır.

---

## OndaAvatar ve OndaAvatarGroup

Kişi avatarı: baş harfler (Türkçe büyük harf kuralıyla), addan üretilen kararlı renk, isteğe bağlı fotoğraf ve çevrimiçi durum noktası. `OndaAvatarGroup` birkaç avatarı üst üste bindirir; sığmayanları "+N" yuvarlağında toplar.

### Hızlı başlangıç
```csharp
var avatar = new OndaAvatar { FullName = "İlker Şahin", Presence = OndaPresence.Online, AvatarSize = 36 };

var team = new OndaAvatarGroup
{
    Items = new[]
    {
        new OndaAvatarItem("İlker Şahin", null, OndaPresence.Online),
        new OndaAvatarItem("Ayşe Yılmaz", null, OndaPresence.Busy),
        new OndaAvatarItem("Mehmet Demir"),
    },
    ExtraCount = 5,        // listede olmayan 5 kişi daha
    MaxVisible = 4,
    AvatarSize = 34,
};

// Yalnız adlardan kurmak için
var names = new OndaAvatarGroup { Names = new[] { "Elif Öztürk", "Can Aksoy", "Burak Çelik" } };
```

### OndaAvatar özellikleri
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `FullName` | `string` | `""` | Ad soyad; baş harfler ve renk buradan gelir ("ilker şahin" → "İŞ"). |
| `Image` | `Image?` | `null` | Fotoğraf; yoksa baş harfler çizilir. Ortadan kırpılarak kaplanır. |
| `AvatarSize` | `int` | `40` | Çap (mantıksal piksel, 16–256). |
| `Shape` | `OndaAvatarShape` | `Circle` | `Circle` ya da `Rounded` (yuvarlatılmış kare). |
| `Presence` | `OndaPresence` | `None` | Sağ alttaki durum noktası: `Online` (yeşil), `Busy` (kırmızı), `Away` (sarı), `Offline` (gri). |
| `RingColor` | `Color` | boş | Durum noktasının çevresindeki halkanın rengi; boşsa kart yüzeyi. Zemin farklıysa onunla eşleyin. |

`OndaAvatar.InitialsOf(name)` baş harfleri yazı olarak verir.

### OndaAvatarGroup özellikleri
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Items` | `IReadOnlyList<OndaAvatarItem>` | boş | Kişiler. Her öğe: ad, isteğe bağlı fotoğraf, durum (`OndaAvatarItem(name, image = null, presence = None)`). |
| `Names` | `string[]` | boş | Yalnız adlardan kişi listesi kurar. |
| `ExtraCount` | `int` | `0` | Listede olmayan ama "+N"ye katılacak ek kişi sayısı. |
| `AvatarSize` | `int` | `32` | Çap (16–128). |
| `MaxVisible` | `int` | `4` | En çok kaç avatar çizilir (1–20); fazlası "+N" olur. |
| `Overlap` | `float` | `0.28` | Binme oranı (0 = yan yana, 0,6'ya kadar). |
| `Shape` | `OndaAvatarShape` | `Circle` | Avatar biçimi. |
| `RingColor` | `Color` | boş | Avatarları ayıran halkanın rengi. |
| `MoreText` | `string` | "{0} kişi daha" | "+N" yuvarlağının ipucu; `{0}` = kalan kişi sayısı. |

Üzerine gelinen avatar yukarı kalkar ve öne çıkar; adı (varsa durumuyla birlikte) ipucunda görünür.

### Olaylar
Yok.

### İpuçları
- Renk addan kararlı biçimde üretilir; aynı kişi her ekranda aynı renktedir.
- Avatar kartın dışındaki bir zeminde duruyorsa `RingColor` değerini zeminin rengine eşitleyin, aksi halde durum noktasının halkası kart rengiyle kalır.
- Ekran okuyucu adı "Ad Soyad, Çevrimiçi" biçimindedir; grup bütün adları ve "+N" sayısını okur.
- Durum metinleri (Çevrimiçi, Meşgul…) `OndaStrings` üzerinden çevrilir.

---

## OndaEmptyState

Tasarlanmış boş durum: halelenmiş büyük ikon, başlık, açıklama ve en çok iki düğme. Alanın ortasında durur. Tablo boş kaldığında ya da arama sonuç vermediğinde kullanılır.

### Hızlı başlangıç
```csharp
var empty = new OndaEmptyState
{
    Title = "Henüz sipariş yok",
    Description = "Bu müşteri için kayıtlı sipariş bulunamadı. İlk siparişi oluşturarak başlayabilirsiniz.",
    PrimaryText = "Yeni sipariş",
    SecondaryText = "İçe aktar",
    Size = new Size(360, 260),
};
empty.PrimaryClick += (_, _) => OpenNewOrder();
empty.SecondaryClick += (_, _) => ImportOrders();

var noResult = new OndaEmptyState { Title = "Sonuç bulunamadı", Description = "Filtreleri temizleyin.", ShowBorder = true };
```

### Önemli özellikler
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Icon` | `string` | `""` | Büyük ikon glifi (Segoe Fluent Icons). Boşsa ikon çizilmez. |
| `Title` | `string` | "Henüz kayıt yok" | Başlık (`OndaStrings.Current.EmptyStateTitle`). |
| `Description` | `string` | `""` | Açıklama; dar alanda sarar. |
| `PrimaryText` | `string` | `""` | Birincil düğmenin metni. Boşsa düğme gizli. |
| `SecondaryText` | `string` | `""` | İkincil düğmenin metni. Boşsa düğme gizli. |
| `PrimaryIcon` | `string` | `""` | Birincil düğmenin ikonu. |
| `ShowBorder` | `bool` | `false` | Çevresine kesikli çerçeve çizer (bırakma alanı gibi). |

İkincil düğme solda, birincil düğme sağda durur (asıl eylem sağdadır).

### Olaylar
| Olay | Ne zaman |
|---|---|
| `PrimaryClick` | Birincil düğmeye tıklanınca. |
| `SecondaryClick` | İkincil düğmeye tıklanınca. |

### Sığmayınca ne olur
İçerik yüksekliği alana göre ayarlanır:

1. Alan 230 mantıksal pikselden alçaksa ikon küçülür (76 → 52) ve boşluklar daralır.
2. Hâlâ sığmıyorsa önce ikon gizlenir.
3. Yine sığmıyorsa açıklama gizlenir.

Başlık ve düğmeler en son bırakılan öğelerdir; düğme hiçbir zaman kesilmez. Metin 380 mantıksal pikseli geçmez ve dar alanda kendiliğinden sarar.

### İpuçları
- Yalnız bilgi vermek istiyorsanız (düğmesiz) `PrimaryText` ve `SecondaryText` boş kalsın.
- Arama sonucu yokken "Filtreleri temizle" gibi tek bir ikincil eylem sunmak, kullanıcıyı çıkmazdan kurtarır.
- Başlık yazı tipi temadan gelir; renkleri koyu temada da kendiliğinden uyarlanır.
- Ekran okuyucu adı "Başlık. Açıklama" biçimindedir.

---

## OndaTimeline

Etkinlik akışı: dikey çizgi üzerinde renkli düğümler, güne göre gruplama başlıkları ("Bugün", "Dün", "12 Kasım"), göreli zaman ("3 dk önce"), uzun açıklamalarda "Devamını göster" bağlantısı ve işlemi yapan kişi. Bir kaydın geçmişini (oluşturuldu, onaylandı, ödeme alındı…) göstermek için kullanılır.

![Açılır bölümler ve etkinlik akışı](images/accordion-acik.png)

### Hızlı başlangıç
```csharp
var feed = new OndaTimeline { Size = new Size(420, 480) };

feed.Items.AddRange(new[]
{
    new OndaTimelineItem(DateTime.Now.AddMinutes(-3), "Ödeme alındı",
        "Havale ile 48.500,00 ₺ tahsil edildi.", OndaTimelineKind.Success, "Ayşe Yılmaz"),
    new OndaTimelineItem(DateTime.Now.AddHours(-5), "Fatura gönderildi",
        kind: OndaTimelineKind.Info, user: "İlker Şahin"),
    new OndaTimelineItem(DateTime.Now.AddDays(-1), "Vade hatırlatması", "Müşteriye e-posta gönderilemedi.",
        OndaTimelineKind.Warning),
});

feed.ItemClick += (_, e) => OpenDetail(e.Item.Tag);

// Yeni olay: en güncelse üstte kayarak belirir
feed.Items.Add(new OndaTimelineItem(DateTime.Now, "Sipariş sevk edildi", kind: OndaTimelineKind.Success));
```

### OndaTimelineItem
| Özellik | Tür | Açıklama |
|---|---|---|
| `Time` | `DateTime` | Etkinliğin zamanı; göreli zaman ve gün başlığı bundan türetilir. |
| `Title` | `string` | Kalın başlık satırı. |
| `Description` | `string` | İsteğe bağlı ayrıntı; 3 satırdan uzunsa "devamı" bağlantısı çıkar. |
| `Kind` | `OndaTimelineKind` | `Info`, `Success`, `Warning`, `Danger`, `Neutral`: düğüm rengi ve varsayılan ikon. |
| `User` | `string` | İşlemi yapan kişi (boşsa gösterilmez). |
| `Icon` | `string` | Düğümdeki glif; boşsa türe göre varsayılan. |
| `Tag` | `object?` | Kayıtla ilişkilendirdiğiniz serbest nesne. |

Oluşturucu: `OndaTimelineItem(DateTime time, string title, string description = "", OndaTimelineKind kind = Info, string user = "", string icon = "")`.

### Önemli özellikler
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Items` | `OndaTimelineItemCollection` | boş | Kayıtlar. `AddRange(...)` birçok kaydı tek yerleşimle ekler (animasyon yok). |
| `NewestFirst` | `bool` | `true` | En güncel kayıt üstte. |
| `AnimateNewItems` | `bool` | `true` | Yeni en güncel kayıt üstte kayarak belirir. |
| `ShowUser` | `bool` | `true` | İşlemi yapan kişi satırı görünsün. |
| `MaxDescriptionLines` | `int` | `3` | "Devamı" bağlantısından önce gösterilen en çok satır. |
| `Now` | `DateTime` | sistem saati | "Şimdi" kabul edilen an. Demo ve test için sabitlenebilir. |
| `MoreText`, `LessText` | `string` | "Devamını göster", "Daha az göster" | Bağlantı metinleri. |
| `TodayText`, `YesterdayText` | `string` | "Bugün", "Dün" | Gün başlıkları. |
| `EmptyTitle`, `EmptyText` | `string` | "Henüz etkinlik yok", … | Boş durum metinleri. |
| `AccessibleListName` | `string` | "Etkinlik akışı" | Ekran okuyucudaki ad. |

Metin özelliklerinin hepsi varsayılan olarak `OndaStrings` içinden gelir.

### Yöntemler
| Yöntem | Açıklama |
|---|---|
| `ScrollToTop()` | En üste kaydırır. |
| `ScrollTo(item)` | Kaydı görünür alana getirir. |
| `ToggleExpanded(item)` / `IsExpanded(item)` | Uzun açıklamayı açar, kapatır; durumunu sorar. |
| `OndaTimeline.FormatRelative(time, now)` | Göreli zaman metni (statik). |
| `OndaTimeline.FormatDay(day, now, today = null, yesterday = null)` | Gün başlığı metni (statik). |
| `OndaTimeline.FormatFull(time)` | Tam tarih metni (statik): "12 Kasım 2026 Perşembe, 14:20". |

### Göreli zaman ve gün grupları
Kayıtlar güne göre gruplanır; her grubun başında "Bugün", "Dün" ya da "12 Kasım" (yıl farklıysa "12 Kasım 2025") başlığı çıkar. Satırdaki zaman şöyle yazılır:

| Fark | Metin |
|---|---|
| 1 dakikadan az | şimdi |
| 1 saatten az | 3 dk önce |
| Bugün, 6 saatten az | 2 sa önce |
| Bugün, daha eski | bugün 14:20 |
| Dün | dün 14:20 |
| Son 7 gün | Salı 09:05 |
| Daha eski | 12 Kasım 14:20 |

Zamanın üzerine gelince tam tarih ipucunda görünür.

### Olaylar
| Olay | Ne zaman |
|---|---|
| `ItemClick` | Bir kayda tıklanınca (`e.Item`). "Devamını göster" bağlantısına tıklamak olayı tetiklemez. |

### Klavye
| Tuş | İşlev |
|---|---|
| ↑ / ↓ | Yumuşak kaydırma |
| PageUp / PageDown | Bir sayfa kaydırır |
| Home / End | En üste / en alta |
| Fare tekerleği | Yumuşak kaydırma |

### İpuçları
- Yalnız görünen satırlar çizildiği için binlerce kayıt akıcı çalışır. Yine de başlangıçta çok kayıt ekleyecekseniz `Items.Add` yerine `Items.AddRange` kullanın.
- Kayıtların sırası `Time` değerinden gelir; ekleme sırasının önemi yoktur.
- Kullanıcı aşağıda eski kayıtları okurken yeni kayıt gelirse görünüm kaymaz; yeni kayıt animasyonsuz eklenir ve okunan yer sabit kalır.
- Ekran okuyucuda akış "liste", her kayıt "liste öğesi" olarak okunur (başlık, göreli zaman, kişi ve açıklama).

---

## OndaCalendarHeatmap

Yıllık yoğunluk takvimi: günlük sipariş, satış, devam ya da giriş sayısı gibi değerleri 5 seviyeli renk ölçeğiyle gösterir (sütun hafta, satır gün). Üstte ay etiketleri, altta özet ve lejant bulunur; üzerine gelince ipucu çıkar, tıklayınca gün seçilir, sürükleyince tarih aralığı seçilir. `Mode` ile tek aylık büyük takvim görünümüne geçilir.

![OndaCalendarHeatmap](images/heatmap-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

var siparisler = new OndaCalendarHeatmap
{
    ValueUnit = "sipariş",
    AllowRangeSelect = true,
    Width = 780,
};

// günlük sipariş sayıları (aynı güne gelen değerler toplanır)
siparisler.SetValues(SiparisDeposu.GunlukSayilar()
    .Select(g => new KeyValuePair<DateTime, double>(g.Tarih, g.Adet)));

siparisler.DayClick += (_, e) =>
    bilgi.Text = $"{e.Date:d MMMM yyyy}: {e.Value:N0} sipariş";
siparisler.RangeSelected += (_, e) =>
    bilgi.Text = $"{e.From:d MMMM} – {e.To:d MMMM}: toplam {e.Total:N0} sipariş";

// tek aylık takvim, yeşil ölçek
var devam = new OndaCalendarHeatmap
{
    Mode = OndaHeatmapMode.Month,
    ViewMonth = DateTime.Today,
    AutoFit = false,
    CellSize = 28,
    ShowFooter = false,
    Accent = OndaTheme.Colors.Success,
    ValueUnit = "giriş",
};
```

### Önemli özellikler
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `Values` | `IDictionary<DateTime, double>` | boş | Günlük değerler (yalnız tarih kısmı esastır). Ekleyip çıkarmak görünümü günceller. |
| `SetValues(...)` | metot | | Bütün değerleri değiştirir; aynı güne gelenleri toplar; hücreler soldan sağa dalgayla belirir. |
| `Clear()`, `Replay()` | metot | | Değerleri siler; giriş dalgasını yeniden oynatır. |
| `GetValue(date)`, `GetLevel(date)` | metot | | Günün değeri (veri yoksa 0) ve renk seviyesi (0 boş, 1–4 koyulaşan). |
| `Total` | `double` | — | Görüntülenen aralıktaki toplam (negatifler sayılmaz). |
| `Mode` | `OndaHeatmapMode` | `Year` | `Year`: yıllık görünüm. `Month`: tek ay, gün numaralı. |
| `StartDate` / `EndDate` | `DateTime` | bitişten 53 hafta geri, Pazartesiye hizalı / bugün | Yıl görünümünün ilk ve son günü. |
| `ViewMonth` | `DateTime` | bu ay | Ay görünümünde gösterilen ay. Ay görünümünde `‹ ›` düğmeleri değiştirir. |
| `CellSize` | `int` | `12` | Hücre boyutu (6 – 40). `AutoFit` kapalıyken ve ay görünümünde alt sınır olarak kullanılır. |
| `CellGap` | `int` | `3` | Hücre boşluğu (1 – 8). |
| `AutoFit` | `bool` | `true` | Yıl görünümünde hücre boyutu genişliğe göre 8 – 18 px arasında ayarlanır. |
| `ShowFooter` | `bool` | `true` | Alt özet ve lejant satırı. |
| `Accent` | `Color` | tema vurgusu | Tek renkli ölçeğin rengi; açıktan koyuya 4 ton üretilir. |
| `ColorScale` | `Color[]` | otomatik | 5 renk: [0] boş hücre, [1]–[4] açıktan koyuya. `null` atamak varsayılana döner; 5 renkten farklı uzunluk `ArgumentException` verir. |
| `Thresholds` | `double[]?` | `null` | 1.–3. seviyenin üst sınırları (3 artan değer); üstü 4. seviye. `null` ise sıfır olmayan değerlerin dörtte bir dilimleri kullanılır. |
| `ValueUnit` | `string?` | `null` | Birim ("sipariş", "TL"). `null` ise `OndaStrings.HeatmapUnit` ("kayıt"); boş metin birimi gizler. |
| `SummaryFormat`, `TooltipFormat` | `string?` | `null` | Özet (`{0}` toplam, `{1}` birim, `{2}` dönem) ve ipucu (`{0}` değer, `{1}` birim, `{2}` tarih) kalıpları; `null` ise `OndaStrings`. |
| `ValueFormatter` | `Func<DateTime, double, string>?` | `null` | İpucu metnini tamamen üretir; verilirse `TooltipFormat` yok sayılır. |
| `AllowRangeSelect` | `bool` | `false` | Sürükleyerek (ya da `Shift` + oklar) tarih aralığı seçmeye izin verir. |
| `SelectedDate` | `DateTime?` | `null` | Seçili gün. |
| `SelectedFrom`, `SelectedTo` | `DateTime?` | `null` | Seçili aralığın ilk ve son günü. |
| `ClearSelection()` | metot | | Gün ve aralık seçimini kaldırır. |

### Olaylar
| Olay | Ne zaman |
|---|---|
| `DayClick` | Bir güne tıklanınca ya da seçili günde `Enter`'a basılınca (`e.Date`, `e.Value`). |
| `RangeSelected` | Aralık seçilince (`e.From`, `e.To`, `e.Total`); `AllowRangeSelect` gerekir. |
| `SelectedDateChanged` | `SelectedDate` değişince. |

### Klavye
| Tuş | İşlev |
|---|---|
| `←` `→` `↑` `↓` | Güne göre gezinir (yıl görünümünde `←`/`→` hafta, `↑`/`↓` gün; ay görünümünde tersi). |
| `Home` / `End` | Haftanın ilk / son gününe gider; `Ctrl` ile görünümün ilk / son gününe. |
| `PageUp` / `PageDown` | Bir ay geri / ileri. |
| `Shift` + gezinme | Aralık seçer (`AllowRangeSelect` açıkken). |
| `Enter` | Seçili gün için `DayClick`. |
| `Esc` | Seçimi kaldırır. |

### İpuçları
- Değerleri günlük toplam olarak hazırlayıp `SetValues` ile tek seferde verin; tek tek `Values[...]` atamak her seferinde yeniden çizer.
- Seviye sınırları varsayılan olarak veriye göre belirlenir; iki farklı haritayı karşılaştıracaksanız aynı `Thresholds` değerlerini verin.
- Koyu temada vurgu rengi temaya uyar. `Accent` için `OndaTheme.Colors` değerlerini kullanıyorsanız tema değişince yeniden atayın (`OndaTheme.Changed`).
- Testte ya da ekran görüntüsünde sabit görünüm için `Today` ve `StartDate`/`EndDate` değerlerini verin.

---

## OndaStatusFlow

Bir kaydın iş akışındaki yerini gösteren durum şeridi: teklif → onay → sevk → fatura → kapandı. Her adım tamamlandı, şu anki, bekliyor, atlandı ya da başarısız olabilir; geçişler yumuşak bir ilerleme çizgisiyle canlanır. Dar alanlarda dikey çizilir.

![OndaStatusFlow](images/flow-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

var akis = new OndaStatusFlow { Dock = DockStyle.Top };
akis.AddStep("Teklif", "12 Kas · Ayşe D.", state: OndaStepState.Done);
akis.AddStep("Onay", "14 Kas · Mehmet A.", state: OndaStepState.Done);
akis.AddStep("Sevk", state: OndaStepState.Current);
akis.AddStep("Fatura");
akis.AddStep("Kapandı");

sevkEt.Click += (_, _) => akis.Advance();     // şu anki adımı tamamlar, sonrakine geçer
iptal.Click += (_, _) => akis.Fail();         // şu anki adımı başarısız işaretler

akis.AllowStepClick = true;
akis.StepClick += (_, e) => GecmisiGoster(e.Step.Text);
```

### Önemli özellikler
| Özellik / metot | Açıklama |
|---|---|
| `AddStep(text, caption, icon, state)` | Adım ekler. `caption` alt satırdır (tarih, kişi). |
| `Steps` | Adım listesi; her adımın `Text`, `Caption`, `Icon`, `State`, `Tag` değeri değiştirilebilir. |
| `CurrentIndex` | Şu anki adım; atanınca öncekiler tamamlandı, sonrakiler bekliyor olur. |
| `Advance()`, `GoBack()`, `Fail()`, `Reset()` | Akışı ilerletir, geri alır, başarısız işaretler, başa döner. |
| `Orientation` | `Auto` (sığmazsa dikey), `Horizontal`, `Vertical`. |
| `MinStepWidth` | Yatay çizimde adım başına en az genişlik; altına düşerse `Auto` dikeye geçer. |
| `AllowStepClick` | Adımlar tıklanabilir. |

### Olaylar
| Olay | Ne zaman |
|---|---|
| `CurrentChanged` | Şu anki adım değişince. |
| `StepClick` | Adıma tıklanınca (`AllowStepClick`). `e.Index`, `e.Step`. |

`AllowStepClick` açıkken adımlar arasında ←/→ (ya da ↑/↓) ile gezilir, Enter ve Boşluk tıklama sayılır. Ekran okuyucular adımları liste olarak, durumlarıyla okur.

---

## OndaSplitButton

Ana eylem ve yanında açılır menü: "Kaydet" düğmesinin yanında "Kaydet ve kapat", "Kaydet ve yeni", "Taslak olarak kaydet". `OndaButton`'dan türer; bütün görünümleri (`Kind`, `Icon`, `Busy`) aynıdır.

![OndaSplitButton](images/color-acik.png)

### Hızlı başlangıç
```csharp
using Onda;

var kaydet = new OndaSplitButton { Text = "Kaydet", Icon = "\uE74E", Kind = OndaButtonKind.Primary, Width = 160 };
kaydet.ButtonClick += (_, _) => Kaydet();
kaydet.AddItem("Kaydet ve kapat", "", () => { Kaydet(); Close(); }, "Ctrl+Enter");
kaydet.AddItem("Kaydet ve yeni", "", () => { Kaydet(); YeniKayit(); }, "Ctrl+Shift+N");
kaydet.AddSeparator();
kaydet.AddItem("Taslak olarak kaydet", "", TaslakKaydet);
```

### Önemli özellikler
| Özellik / metot | Açıklama |
|---|---|
| `AddItem(text, icon, onClick, shortcut)` | Menü öğesi ekler; kısayol yalnız menüde yazı olarak gösterilir. |
| `AddSeparator()` | Ayraç. |
| `RememberLast` | Son seçilen öğe ana eylem olur (düğme metni ona döner). `ResetLast()` ile ilk haline döner. |
| `ShowMenu()`, `IsMenuOpen` | Menüyü koddan açar. |

### Olaylar
| Olay | Ne zaman |
|---|---|
| `ButtonClick` | Ana bölüme tıklanınca. |
| `ItemClick` | Menüden bir öğe seçilince. |

Alt+↓ ya da F4 menüyü klavyeyle açar.

---

## Hareket ve animasyonlar

Onda'daki geçişler (bildirimin kayması, diyaloğun belirmesi, kartın yükselmesi, anahtar ve onay kutusunun geçişi, giriş kutusunun odak çizgisi, iskeletin parlaması, ilerleme çubuğunun akması, yeni etkinliğin açılması) tek bir ortak ayara bağlıdır.

![Hareket ve geri bildirim sayfası, koyu tema](images/motion-koyu.png)

### Hızlı başlangıç
```csharp
// Bütün animasyonları kapat (ör. uzak masaüstü ya da kullanıcı ayarı)
OndaTheme.Animations = false;

// Yeniden aç
OndaTheme.Animations = true;
```

### Önemli özellikler
| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `OndaTheme.Animations` | `bool` | `true` | Geçiş animasyonları açık mı. Kapalıyken her şey anında olur. |
| `OndaMessageBox.DimOwner` | `bool` | `true` | Mesaj kutusu açılırken sahibi pencerenin kararması. |
| `OndaTimeline.AnimateNewItems` | `bool` | `true` | Yeni kaydın kayarak belirmesi. |
| `OndaSkeleton.Shimmer` | `bool` | `true` | İskelet parlaması. |
| `OndaButton.Busy` | `bool` | `false` | Düğmedeki dönen yükleniyor göstergesi. |
| `OndaBadge.Pulse` | `bool` | `false` | Rozet noktasının dalga yayması. |

### Windows ayarına saygı
Onda her animasyondan önce `OndaTheme.Animations` değerine ve Windows'un arayüz efektleri ayarına (`SystemInformation.UIEffectsEnabled`) bakar. İkisinden biri kapalıysa animasyonlar çalışmaz, değerler hedefe anında atlar. Kullanıcı Windows'ta efektleri kapattıysa (erişilebilirlik, düşük performanslı makine, uzak bağlantı) uygulamanız ek bir şey yapmadan sakin kalır.

### Kapalıyken ne olur
- Bildirimler, diyaloglar, kartlar, anahtarlar ve onay kutuları geçişsiz değişir.
- İskeletin (`OndaSkeleton` ve `OndaGrid.IsLoading`) ışık süzülmesi, belirsiz ilerlemenin kayması ve rozet nokta dalgası durur; şekiller sabit çizilir.
- Düğmenin yükleniyor göstergesi (`Busy`) bu ayardan bağımsız olarak dönmeye devam eder; çünkü "bekliyorum" bilgisini taşır. Düğmenin tıklama dalgası da bu ayara bağlı değildir.

### İpuçları
- Kullanıcıya "Animasyonları kapat" seçeneği sunacaksanız tek satır yeterli: `OndaTheme.Animations = false`. Bu ayar `OndaTheme.Changed` olayını tetiklemez; bir sonraki geçişten itibaren etkili olur.
- Hareket kısa tutulur (150–450 ms); kendi geçişlerinizi de bu aralıkta tasarlayın. Kendi kontrolünüzde nasıl animasyon yazılacağı [Tema ve yerelleştirme](tema-ve-yerellestirme.md#kendi-kontrolünü-yazma) sayfasında.
- Ekran görüntüsü ve test alırken animasyonları kapatmak sonuçları kararlı yapar.

[← Kılavuz ana sayfası](README.md)
