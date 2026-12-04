# OndaFileDrop

Sürükle-bırak dosya alanı: kesikli kenarlı bırakma bölgesi ve altında eklenen dosyaların listesi.

**Paket:** `Onda.WinForms`  
**Türediği sınıf:** [OndaControl](OndaControl.md) → `Control`  
**Kılavuz:** [girisler › OndaFileDrop](../girisler.md#ondafiledrop)

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `AllowedExtensions` | `string[]` |  | İzin verilen uzantılar (".pdf" ya da "pdf"); boşsa hepsi. |
| `BrowseText` | `string` | `"Dosya seç"` | Kontrolün ekran okuyucudaki adı (AccessibleName verilmemişse). |
| `DialogTitle` | `string` | `"Dosya seç"` | Dosya iletişim kutusu başlığı. |
| `DropText` | `string` | `"Dosyaları buraya sürükleyin ya da "` | Boş alandaki ana metin (bağlantıdan önceki kısım). |
| `Files` *(salt okunur)* | `IReadOnlyList<string>` |  | Eklenen dosyaların tam yolları. |
| `FilterAllText` | `string` | `"Tüm dosyalar"` | Dosya iletişim kutusunda "tüm dosyalar" süzgeci. |
| `FilterSupportedText` | `string` | `"Desteklenen dosyalar"` | Dosya iletişim kutusunda "desteklenen dosyalar" süzgeci. |
| `FolderRejectedText` | `string` | `"Klasörler eklenemez"` | Klasör bırakıldı. |
| `MaxFileSize` | `long` | `10485760` | Dosya başına en büyük boyut (bayt); 0 sınırsız. |
| `MaxFiles` | `int` | `0` | En çok kaç dosya eklenebilir; 0 sınırsız. |
| `MaxSizeText` | `string` | `"en fazla {0}"` | İpucunda tür ile boyut arasındaki bölüm: "en fazla {0}". |
| `Multiple` | `bool` | `true` | false: yeni dosya eskisinin yerine geçer. |
| `NotFoundText` | `string` | `"Dosya bulunamadı"` | Dosya bulunamadı. |
| `PickText` | `string` | `"seçin"` | Bağlantı gibi görünen "seçin" metni. |
| `RemoveText` | `string` | `"Kaldır"` | Kaldır düğmesinin erişilebilirlik adı. |
| `SupportedText` | `string` | `"{0}"` | Altta soluk ipucu: türler. |
| `TooLargeText` | `string` | `"Dosya çok büyük (en fazla {0})"` | Çok büyük dosya ({0} = sınır). |
| `TooManyText` | `string` | `"En fazla {0} dosya eklenebilir"` | Çok fazla dosya ({0} = sınır). |
| `TypeRejectedText` | `string` | `"Bu dosya türü desteklenmiyor"` | İzin verilmeyen tür. |

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `FileRejected` | `OndaFileRejectedEventArgs` | Bir dosya kurallara uymadığı için eklenmeyince. |
| `FilesChanged` | `EventArgs` | Eklenen dosyalar değişince (ekleme, kaldırma, temizleme). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `AddFiles(IEnumerable<string> paths)` | Dosyaları doğrulayarak ekler (klasörler ve bulunamayanlar reddedilir). |
| `BrowseFiles()` | Dosya seçme penceresini açar. |
| `Clear()` | Bütün dosyaları listeden kaldırır. |
| `RemoveFile(string path) → bool` | Listeden bir dosyayı kaldırır. |

## İlgili türler

### OndaFileRejectedEventArgs

Reddedilen dosya bilgisi.

| Özellik | Tür | Açıklama |
|---|---|---|
| `Message` | string | Kullanıcıya gösterilebilir açıklama. |
| `Name` | string | Dosya (ya da klasör) adı. |
| `Reason` | OndaFileRejectReason | Reddedilme nedeni. |

> Bu sayfada yalnız `OndaFileDrop` içinde tanımlanan üyeler var. Ortak üyeler için: [OndaControl](OndaControl.md).

[← API başvurusu](README.md) · [Kılavuz](../README.md)
