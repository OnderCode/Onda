# OndaDiagnostics

Kütüphanenin yuttuğu ama bilinmesi gereken hatalar için tek çıkış: [`Error`](OndaDiagnostics.md) olayı ve `Trace` uyarısı. Uygulama olayı günlük sistemine bağlayabilir.

**Paket:** `Onda.Core`

## Olaylar

| Olay | Bağımsız değişken | Açıklama |
|---|---|---|
| `Error` *(statik)* | `OndaDiagnosticEventArgs` | Kütüphane içinde yakalanıp yutulan beklenmedik bir hata olduğunda tetiklenir (hatayı veren iş parçacığında). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Report(string source, Exception ex)` | Bir hatayı bildirir: olayı tetikler ve Trace'e uyarı yazar. İşleyici atarsa yutulur. |

## İlgili türler

### OndaDiagnosticEventArgs

Bir iç hata bildirimi ([`Error`](OndaDiagnostics.md)).

| Özellik | Tür | Açıklama |
|---|---|---|
| `Exception` | Exception | Yakalanan istisna. |
| `Source` | string | Bildirimi yapan bileşen ya da bölüm (ör. "Print"). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
