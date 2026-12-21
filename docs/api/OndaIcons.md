# OndaIcons

Sık kullanılan simgeler (Segoe Fluent Icons / Segoe MDL2 Assets karakterleri). [`OndaButton.Icon`](OndaButton.md) gibi simge alan özelliklere verilir: `btnKaydet.Icon = OndaIcons.Save;`. Tasarımcıda bu özellikler adla seçilen bir listeyle açılır.

**Paket:** `Onda.WinForms`

## Özellikler

| Özellik | Tür | Varsayılan | Açıklama |
|---|---|---|---|
| `All` *(salt okunur)* *(statik)* | `IReadOnlyList<KeyValuePair<string, string>>` |  | Bütün simgeler: ad → karakter (adlar [`OndaIcons`](OndaIcons.md) sabitleriyle aynı, alfabetik). |

## Metotlar

| Metot | Açıklama |
|---|---|
| `Find(string name) → string` | Adı verilen simgenin karakteri (büyük/küçük harf duyarsız; bulunamazsa null). |
| `NameOf(string glyph) → string` | Simge karakterinin adı (listede yoksa null). |

[← API başvurusu](README.md) · [Kılavuz](../README.md)
