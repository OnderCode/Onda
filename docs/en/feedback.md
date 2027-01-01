# Feedback, status and motion

Components that show the user the result of an action, a waiting state or the status of records: notification (toast), message box, button, skeleton, progress, badge, avatar, empty state and activity timeline. Motion (animation) settings are described at the end of the page. All examples assume `using Onda;`.

- [OndaToast](#ondatoast)
- [OndaMessageBox](#ondamessagebox)
- [OndaButton](#ondabutton)
- [OndaSkeleton and OndaGrid.IsLoading](#ondaskeleton-and-ondagridisloading)
- [OndaProgress](#ondaprogress)
- [OndaBadge](#ondabadge)
- [OndaAvatar and OndaAvatarGroup](#ondaavatar-and-ondaavatargroup)
- [OndaEmptyState](#ondaemptystate)
- [OndaTimeline](#ondatimeline)
- [OndaCalendarHeatmap](#ondacalendarheatmap)
- [OndaStatusFlow](#ondastatusflow)
- [OndaSplitButton](#ondasplitbutton)
- [Motion and animations](#motion-and-animations)

---

## OndaToast

Short notifications at the bottom right of the screen that do not take the focus. Use them to report the result of an action ("Record saved") without interrupting. It is a static class; you do not create objects.

![OndaToast, OndaMessageBox and skeleton](../images/motion-acik.png)

### Quick start
```csharp
OndaToast.Success("Fatura kaydedildi.");
OndaToast.Warning("Stok kritik seviyede.", "Depo");
OndaToast.Error("Sunucuya ulaşılamadı. Bağlantınızı kontrol edin.");

// The "Record deleted — Undo" pattern
OndaToast.Undo("Kayıt silindi.", () => RestoreInvoice(invoiceId));

// Your own action button
OndaToast.Show("Sipariş #1042 sevk edildi.", OndaMessageKind.Info, null, ("Göster", () => OpenOrder(1042)));

// Set the duration (ms)
OndaToast.Show("Yedekleme tamamlandı.", OndaMessageKind.Success, "Yedek", durationMs: 7000);
```

### Methods
| Method | Description |
|---|---|
| `Success`, `Info`, `Warning`, `Error` `(message, title = null)` | A notification by kind. Without a title the default title of the kind is used (Success, Information, Warning, Error). |
| `Show(message, kind = Info, title = null, durationMs = 3200)` | General form. `kind`: `OndaMessageKind` (`Info`, `Success`, `Warning`, `Error`, `Question`). |
| `Show(message, kind, title, (string Text, Action Click) action)` | A notification with an action button. It lasts 6 seconds. Pressing the button closes the notification and runs the action. |
| `Undo(message, undo, title = null, kind = Info)` | An action notification whose button reads "Undo". |
| `DismissAll()` | Closes all open notifications. |

### Main properties
| Property | Type | Default | Description |
|---|---|---|---|
| `UndoText` | `string` | "Undo" (`OndaStrings.Current.Undo`) | Text of the undo button. |
| `OverflowFormat` | `string` | "+{0} notifications" | Text on the card that collects overflowing notifications; `{0}` = count. |
| `OverflowHint` | `string` | "Click to close" | Second line of the collecting card. |

Default durations: `Success`/`Info`/`Warning` 3.2 s, `Error` 5 s, with an action 6 s. If `durationMs` is 0 or less the notification does not close by itself (close it by clicking or dragging it to the right).

### Stacking
- Notifications are stacked with the newest at the bottom and slide in from the right.
- At most 4 are visible at once. The rest are collected in a "+N notifications" card; clicking it closes the hidden ones.
- The time stops while the mouse is over a notification. The bar at the bottom shows the time left.
- You can also close a notification by dragging it to the right.
- Notifications use the working area of the screen that holds the active window.

### Events
None. The action button runs the `Action` you pass to `Show`/`Undo`. If the action throws, its message is shown as an error notification.

### Tips
- For errors the user must read use `OndaMessageBox`, not a notification; a notification disappears after a few seconds.
- For actions that can be undone, such as deleting, doing it first and offering `OndaToast.Undo` is smoother than asking for confirmation.
- The texts (`Undo`, "+N notifications", the titles of the kinds) come from `OndaStrings`; to change the language see [Theme and localization](theme-and-localization.md).
- With animations off, notifications appear and disappear at once without sliding.

---

## OndaMessageBox

A themed message box that dims its owner. Used instead of the standard `MessageBox`, with shortcuts for information, warning, error and confirmation.

### Quick start
```csharp
// Yes/No question
if (OndaMessageBox.Ask(this, "Seçili 3 fatura silinecek. Bu işlem geri alınamaz. Devam edilsin mi?", "Faturaları sil"))
    DeleteInvoices();

// Evaluate the result yourself
var result = OndaMessageBox.Show(this, "Değişiklikler kaydedilsin mi?", "Çıkış",
    OndaMessageKind.Question, MessageBoxButtons.YesNoCancel);
if (result == DialogResult.Cancel) return;

OndaMessageBox.Info(this, "Aktarım tamamlandı.");
OndaMessageBox.Success(this, "Fatura gönderildi.");
OndaMessageBox.Warning(this, "Müşterinin vadesi geçmiş 2 faturası var.");
OndaMessageBox.Error(this, "Bağlantı kurulamadı.");
```

### Methods
| Method | Description |
|---|---|
| `Show(owner, text, title = null, kind = Info, buttons = OK)` | General form; returns a `DialogResult`. |
| `Ask(owner, text, title = null)` | Asks Yes/No; `true` for Yes. The default title is "Confirm". |
| `Info`, `Success`, `Warning`, `Error` `(owner, text, title = null)` | A box with a single button ("OK"). |
| `DefaultTitle(kind)` | The default title of the kind (Information, Success, Warning, Error, Question). |

`owner` can be `null`; the box opens in the middle of the screen.

### Main properties
| Property | Type | Default | Description |
|---|---|---|---|
| `DimOwner` | `bool` | `true` | Dims the owner window while the box is open (if `owner` is given). |

### Button sets
These `MessageBoxButtons` values are supported:

| Value | Buttons |
|---|---|
| `OK` | OK |
| `OKCancel` | OK, Cancel |
| `YesNo` | Yes, No |
| `YesNoCancel` | Yes, No, Cancel |
| `RetryCancel` | Try again, Cancel |

The texts come from `OndaStrings.Current`. The first button is the default (Enter); it is red for the error kind. `Esc` triggers "Cancel"/"No" (or the only button).

### Keyboard
| Key | Action |
|---|---|
| Enter | Default (first) button |
| Esc | Cancel / No / the only button |

### Tips
- The box sets its height from the text; still, keep the text short. You can use line breaks (`\n`) for detail.
- Always give the relevant form as `owner`; otherwise nothing is dimmed and the box opens in the middle of the screen.
- Unsupported button sets such as `AbortRetryIgnore` fall back to a single "OK" button.
- The system sound plays when the box opens.

---

## OndaButton

A modern button: 8 looks, ready-made actions, shape and size options, keyboard shortcut, busy state and badge.

![Buttons and inputs](../images/comp-acik.png)

### Quick start
```csharp
var save = new OndaButton { Action = OndaAction.Save, Shortcut = Keys.Control | Keys.S };
var delete = new OndaButton { Action = OndaAction.Delete };
var cancel = new OndaButton { Action = OndaAction.Cancel };

var export = new OndaButton { Text = "Raporu hazırla", Kind = OndaButtonKind.Soft };
export.Click += async (_, _) =>
{
    export.Busy = true;                       // spinner, clicks are ignored
    try { await BuildReportAsync(); OndaToast.Success("Rapor hazırlandı."); }
    finally { export.Busy = false; }
};

var inbox = new OndaButton { Text = "Mesajlar", Kind = OndaButtonKind.Secondary, Badge = "3" };
```

### Looks
`OndaButtonKind`: `Primary` (filled, accent colour), `Secondary` (surface colour, bordered), `Outline` (border), `Ghost` (flat), `Soft` (soft fill), `Danger`, `Success`, `Warning` (filled, meaning colours).

### Ready-made actions (OndaAction)
When `Action` is set the text, icon and look are filled in. The texts come from `OndaStrings`.

| Action | Text | Look |
|---|---|---|
| `Save` | Save | Primary |
| `New` | New | Primary |
| `Edit` | Edit | Soft |
| `Delete` | Delete | Danger |
| `Cancel` | Cancel | Secondary |
| `Close` | Close | Secondary |
| `Ok` | OK | Primary |
| `Search` | Search | Soft |
| `Refresh` | Refresh | Secondary |
| `Print` | Print | Secondary |
| `Export` | Export | Secondary |
| `Excel` | Excel | Success |
| `Filter` | Filter | Secondary |
| `Back` | Back | Ghost |
| `Next` | Next | Primary |
| `Send` | Send | Primary |
| `Upload` | Upload | Secondary |
| `Download` | Download | Secondary |
| `Settings` | Settings | Ghost |
| `Copy` | Copy | Secondary |

`OndaActions.Get(action)` returns the text, icon and look as a tuple; `OndaActions.KeyText(Keys)` writes a shortcut as "Ctrl+S".

### Main properties
| Property | Type | Default | Description |
|---|---|---|---|
| `Kind` | `OndaButtonKind` | `Primary` | Look. |
| `Action` | `OndaAction` | `None` | Ready-made action; sets the text, icon and `Kind`. |
| `Shape` | `OndaButtonShape` | `Rounded` | `Rounded`, `Pill`, `Sharp`. |
| `ButtonSize` | `OndaButtonSize` | `Medium` | `Small` (30), `Medium` (36), `Large` (44) logical pixels high. |
| `Icon` | `string` | `""` | Segoe Fluent Icons glyph. |
| `CustomColor` | `Color` | empty | Your own colour instead of the colour of the kind. |
| `Gradient` | `bool` | `false` | Diagonal gradient on filled buttons. |
| `Badge` | `string` | `""` | Small red badge at the top right ("3", "New"). Hidden if empty. |
| `Shortcut` | `Keys` | `None` | Clicks the button from anywhere on the form (for example `Keys.F2`, `Keys.Control \| Keys.N`). |
| `ShowShortcut` | `bool` | `true` | Shows the shortcut in dimmed text next to the caption. |
| `Busy` | `bool` | `false` | Busy state: a spinner instead of the icon, wait cursor, clicks ignored. |
| `DialogResult` | `DialogResult` | `None` | Sets the result of its form when clicked. |

The button implements `IButtonControl`, so it can be used as `AcceptButton`/`CancelButton`. `PerformClick()` clicks it from code (only if enabled and not busy).

### Events
| Event | When |
|---|---|
| `Click` | By mouse, Space, the shortcut or `PerformClick()`. Not raised while `Busy`. |

### Keyboard
| Key | Action |
|---|---|
| Space | Clicks the focused button |
| `Shortcut` key | Clicks from anywhere on the form (inside an `OndaForm`) |
| Enter / Esc | If it is set as `AcceptButton` / `CancelButton` |

### Tips
- In an object initialiser write `Action` before `Kind`. Setting `Action` also sets `Kind` to the look of the action; a `Kind` written afterwards is kept.
- `Action` fills the text only if `Text` is empty; your own text is left alone.
- `Shortcut` works only inside an `OndaForm` (or a class derived from it); a plain `Form` does not catch the key.
- Because clicks are swallowed while `Busy`, you do not need extra code to stop a double click from starting the same action twice.
- Try your `Kind` in the dark theme too; text and border colours adjust to the theme by themselves.

---

## OndaSkeleton and OndaGrid.IsLoading

Grey shapes with a light passing over them that hold the place of the content until data arrives. Instead of an empty screen or a spinner they show in advance what the page will look like.

### Quick start
```csharp
// Card or profile skeleton: a few skeletons side by side
var avatar = new OndaSkeleton { Shape = OndaSkeletonShape.Circle, Size = new Size(52, 52) };
var lines  = new OndaSkeleton { Shape = OndaSkeletonShape.Text, Lines = 3, Width = 280 };
var photo  = new OndaSkeleton { Shape = OndaSkeletonShape.Rect, Size = new Size(340, 72) };

// When data arrives hide the skeleton and show the real content
async Task LoadCustomerAsync()
{
    foreach (var s in new[] { avatar, lines, photo }) s.Visible = true;
    var customer = await repo.GetCustomerAsync(id);
    foreach (var s in new[] { avatar, lines, photo }) s.Visible = false;
    nameLabel.Text = customer.Name;
}

// Grid (OndaGrid): skeleton rows are drawn instead of data rows
grid.IsLoading = true;
try { grid.DataSource = await repo.ListCustomersAsync(); }
finally { grid.IsLoading = false; }
```

### OndaSkeleton properties
| Property | Type | Default | Description |
|---|---|---|---|
| `Shape` | `OndaSkeletonShape` | `Text` | `Text` (lines, the last one short), `Circle` (diameter is the smaller of width and height), `Rect` (block with rounded corners). |
| `Lines` | `int` | `3` | Number of lines in text mode (1–20); the height follows it. |
| `Shimmer` | `bool` | `true` | Whether a light passes over it. |
| `LoadingText` | `string` | "Loading" | Name read by the screen reader. |

### OndaGrid loading state
| Property | Type | Default | Description |
|---|---|---|---|
| `IsLoading` | `bool` | `false` | While `true`, 8–12 skeleton rows are drawn instead of data rows; the header and filter row stay normal. Editing and row dragging end. The screen reader is told the grid is "busy". |
| `LoadingText` | `string` | "Loading…" | Text shown in the footer while loading. |

### Tips
- A skeleton should resemble the real layout, in the same size and place, so the page does not shift when data arrives.
- The animation stops when an `OndaSkeleton` is not visible; you do not need to do anything when hiding it.
- Set `LoadingText` on an `OndaSkeleton` to fix its screen reader name.
- Turn `IsLoading` off in a `finally` block even if the operation fails; otherwise the grid looks as if it is loading forever.
- With animations off `OndaSkeleton` stops the moving light and the shapes stay still.

---

## OndaProgress

Progress indicator: horizontal bar or ring, an indeterminate animation for work of unknown length, percentage text and colour by level.

![Avatar, badge, progress, empty state](../images/prims-acik.png)

### Quick start
```csharp
// Green / yellow / red by level
var depot = new OndaProgress { Caption = "Merkez depo doluluğu", Value = 64, Kind = OndaProgressKind.Auto, Height = 44 };

// Ring
var target = new OndaProgress
{
    ProgressStyle = OndaProgressStyle.Ring, Caption = "Aylık hedef", Value = 72, Size = new Size(104, 104),
};

// Unknown length: the bar slides, the ring spins
var busy = new OndaProgress { Indeterminate = true, Kind = OndaProgressKind.Info, ShowText = false };

// Update the value (moves smoothly)
target.Value = 85;
```

### Main properties
| Property | Type | Default | Description |
|---|---|---|---|
| `Value` | `float` | `0` | Current value (`Minimum`–`Maximum`). When it changes, the visible level moves smoothly over 450 ms. |
| `Minimum` | `float` | `0` | Smallest value. |
| `Maximum` | `float` | `100` | Largest value. |
| `ProgressStyle` | `OndaProgressStyle` | `Bar` | `Bar` or `Ring`. The size is set accordingly (bar 240×24, ring 96×96). |
| `Kind` | `OndaProgressKind` | `Primary` | `Primary`, `Success`, `Warning`, `Danger`, `Info` or `Auto`. |
| `WarnAt` | `int` | `75` | Percentage at which the `Auto` kind turns yellow. |
| `DangerAt` | `int` | `90` | Percentage at which the `Auto` kind turns red. |
| `Indeterminate` | `bool` | `false` | Indeterminate progress. |
| `ShowText` | `bool` | `true` | Percentage text (right of the bar, middle of the ring). Hidden when indeterminate. |
| `Caption` | `string` | `""` | Caption: at the left of the top line for the bar, below the percentage for the ring. |
| `Thickness` | `int` | `0` | Ring thickness (logical pixels); 0 = from the size. |

### Events
| Event | When |
|---|---|
| `ValueChanged` | When `Value` changes. |

### Tips
- Use the `Auto` kind for values where "full is bad", such as storage, quota or disk usage; for task progress use `Primary` or `Success`.
- If you use a caption make the bar at least 44 high; the caption line and the bar must fit together.
- An indeterminate bar runs only while the control is visible; one on a hidden page does not use the processor.
- The screen reader role is "progress bar"; the value is read as a percentage, and "busy" is reported when indeterminate.

---

## OndaBadge

Status label: pill-shaped text with a soft fill, a dot in front (optionally pulsing), a numbered notification badge and a dot-only form. It sizes itself to the text.

### Quick start
```csharp
var status = new OndaBadge { Text = "Çevrimiçi", Kind = OndaBadgeKind.Success, ShowDot = true };
var live   = new OndaBadge { Text = "Canlı", Kind = OndaBadgeKind.Success, ShowDot = true, Pulse = true };
var wait   = new OndaBadge { Text = "Onay bekliyor", Kind = OndaBadgeKind.Warning, BadgeStyle = OndaBadgeStyle.Outline };
var unread = new OndaBadge { Count = 128, Kind = OndaBadgeKind.Danger, BadgeStyle = OndaBadgeStyle.Solid };   // "99+"
var dot    = new OndaBadge { ShowDot = true, Kind = OndaBadgeKind.Danger };                                   // dot only
```

### Main properties
| Property | Type | Default | Description |
|---|---|---|---|
| `Text` | `string` | `""` | Badge text. |
| `Kind` | `OndaBadgeKind` | `Neutral` | `Neutral`, `Primary`, `Success`, `Warning`, `Danger`, `Info`. |
| `BadgeStyle` | `OndaBadgeStyle` | `Soft` | `Soft` (soft fill), `Solid` (full fill), `Outline` (border). |
| `ShowDot` | `bool` | `false` | Coloured dot before the text. Without text only the dot is drawn. |
| `Pulse` | `bool` | `false` | A wave spreads around the dot (a live feel). Works with `ShowDot`. |
| `Count` | `int` | `-1` | With 0 or more a number is shown instead of the text. -1 = no number. |
| `MaxCount` | `int` | `99` | If the number is larger than this, "99+" is written. |
| `CustomColor` | `Color` | empty | Your own colour instead of `Kind`. |
| `AutoSize` | `bool` | `true` | Sizes itself to the text; the height is fixed (22 logical pixels). |

### Events
None.

### Tips
- If you do not want the badge when the count is 0, use `Visible = count > 0`; `Count = 0` writes "0".
- Colour alone should not carry the meaning: always write text such as "Awaiting approval" (colour blindness, screen readers).
- The visible text (or number) is given to the screen reader as the name of the badge.
- For badges in grid cells (OndaGrid) there is the `OndaColumnKind.Badge` column kind.

---

## OndaAvatar and OndaAvatarGroup

Person avatar: initials (with the Turkish upper-case rule), a stable colour derived from the name, an optional photo and an online status dot. `OndaAvatarGroup` overlaps several avatars and collects the rest in a "+N" circle.

### Quick start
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
    ExtraCount = 5,        // 5 more people not in the list
    MaxVisible = 4,
    AvatarSize = 34,
};

// To build it from names only
var names = new OndaAvatarGroup { Names = new[] { "Elif Öztürk", "Can Aksoy", "Burak Çelik" } };
```

### OndaAvatar properties
| Property | Type | Default | Description |
|---|---|---|---|
| `FullName` | `string` | `""` | Full name; the initials and colour come from it ("ilker şahin" → "İŞ"). |
| `Image` | `Image?` | `null` | Photo; initials are drawn if there is none. Cropped from the centre to fill. |
| `AvatarSize` | `int` | `40` | Diameter (logical pixels, 16–256). |
| `Shape` | `OndaAvatarShape` | `Circle` | `Circle` or `Rounded` (rounded square). |
| `Presence` | `OndaPresence` | `None` | Status dot at the bottom right: `Online` (green), `Busy` (red), `Away` (yellow), `Offline` (grey). |
| `RingColor` | `Color` | empty | Colour of the ring around the status dot; the card surface if empty. Match it to the background if that is different. |

`OndaAvatar.InitialsOf(name)` returns the initials as text.

### OndaAvatarGroup properties
| Property | Type | Default | Description |
|---|---|---|---|
| `Items` | `IReadOnlyList<OndaAvatarItem>` | empty | The people. Each item: name, optional photo, status (`OndaAvatarItem(name, image = null, presence = None)`). |
| `Names` | `string[]` | empty | Builds the list from names only. |
| `ExtraCount` | `int` | `0` | Number of extra people not in the list who count towards "+N". |
| `AvatarSize` | `int` | `32` | Diameter (16–128). |
| `MaxVisible` | `int` | `4` | Maximum number of avatars drawn (1–20); the rest become "+N". |
| `Overlap` | `float` | `0.28` | Overlap ratio (0 = side by side, up to 0.6). |
| `Shape` | `OndaAvatarShape` | `Circle` | Avatar shape. |
| `RingColor` | `Color` | empty | Colour of the ring that separates the avatars. |
| `MoreText` | `string` | "{0} more people" | Tooltip of the "+N" circle; `{0}` = number of remaining people. |

The hovered avatar rises and comes forward; its name (with the status, if any) appears in the tooltip.

### Events
None.

### Tips
- The colour is derived from the name in a stable way, so a person has the same colour on every screen.
- If the avatar sits on a background other than a card, set `RingColor` to that colour; otherwise the ring of the status dot keeps the card colour.
- The screen reader name is "Full Name, Online"; the group reads all names and the "+N" count.
- The status texts (Online, Busy…) are translated through `OndaStrings`.

---

## OndaEmptyState

A designed empty state: a large icon with a halo, a title, a description and up to two buttons, centred in the area. Used when a grid is empty or a search finds nothing.

### Quick start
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

### Main properties
| Property | Type | Default | Description |
|---|---|---|---|
| `Icon` | `string` | `""` | Large icon glyph (Segoe Fluent Icons). No icon if empty. |
| `Title` | `string` | "No records yet" | Title (`OndaStrings.Current.EmptyStateTitle`). |
| `Description` | `string` | `""` | Description; wraps in a narrow area. |
| `PrimaryText` | `string` | `""` | Text of the primary button. Hidden if empty. |
| `SecondaryText` | `string` | `""` | Text of the secondary button. Hidden if empty. |
| `PrimaryIcon` | `string` | `""` | Icon of the primary button. |
| `ShowBorder` | `bool` | `false` | Draws a dashed frame around it (like a drop area). |

The secondary button is on the left and the primary on the right (the main action is on the right).

### Events
| Event | When |
|---|---|
| `PrimaryClick` | When the primary button is clicked. |
| `SecondaryClick` | When the secondary button is clicked. |

### What happens when it does not fit
The content height adapts to the area:

1. If the area is lower than 230 logical pixels the icon shrinks (76 → 52) and the gaps narrow.
2. If it still does not fit, the icon is hidden first.
3. If that is not enough, the description is hidden.

The title and buttons are the last to go; a button is never cut off. Text is at most 380 logical pixels wide and wraps in a narrow area.

### Tips
- If you only want to inform (no buttons), leave `PrimaryText` and `SecondaryText` empty.
- When a search finds nothing, a single secondary action such as "Clear filters" gives the user a way out.
- The title font comes from the theme, and its colours adapt to the dark theme by themselves.
- The screen reader name is "Title. Description".

---

## OndaTimeline

Activity stream: coloured nodes on a vertical line, day headings ("Today", "Yesterday", "12 November"), relative times ("3 min ago"), a "Show more" link for long descriptions and the person who did it. Used to show the history of a record (created, approved, payment received…).

![Accordion and activity timeline](../images/accordion-acik.png)

### Quick start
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

// New event: slides in at the top if it is the latest
feed.Items.Add(new OndaTimelineItem(DateTime.Now, "Sipariş sevk edildi", kind: OndaTimelineKind.Success));
```

### OndaTimelineItem
| Property | Type | Description |
|---|---|---|
| `Time` | `DateTime` | Time of the activity; the relative time and day heading come from it. |
| `Title` | `string` | Bold title line. |
| `Description` | `string` | Optional detail; a "more" link appears beyond 3 lines. |
| `Kind` | `OndaTimelineKind` | `Info`, `Success`, `Warning`, `Danger`, `Neutral`: node colour and default icon. |
| `User` | `string` | The person who did it (not shown if empty). |
| `Icon` | `string` | Glyph in the node; the default of the kind if empty. |
| `Tag` | `object?` | A free object you associate with the entry. |

Constructor: `OndaTimelineItem(DateTime time, string title, string description = "", OndaTimelineKind kind = Info, string user = "", string icon = "")`.

### Main properties
| Property | Type | Default | Description |
|---|---|---|---|
| `Items` | `OndaTimelineItemCollection` | empty | The entries. `AddRange(...)` adds many with a single layout pass (no animation). |
| `NewestFirst` | `bool` | `true` | The latest entry at the top. |
| `AnimateNewItems` | `bool` | `true` | A new latest entry slides in at the top. |
| `ShowUser` | `bool` | `true` | Show the line with the person. |
| `MaxDescriptionLines` | `int` | `3` | Maximum number of lines before the "more" link. |
| `Now` | `DateTime` | system clock | The moment taken as "now". Can be fixed for demos and tests. |
| `MoreText`, `LessText` | `string` | "Show more", "Show less" | Link texts. |
| `TodayText`, `YesterdayText` | `string` | "Today", "Yesterday" | Day headings. |
| `EmptyTitle`, `EmptyText` | `string` | "No activity yet", … | Empty-state texts. |
| `AccessibleListName` | `string` | "Activity stream" | Name for the screen reader. |

All text properties come from `OndaStrings` by default.

### Methods
| Method | Description |
|---|---|
| `ScrollToTop()` | Scrolls to the top. |
| `ScrollTo(item)` | Brings the entry into view. |
| `ToggleExpanded(item)` / `IsExpanded(item)` | Expands and collapses a long description; asks for its state. |
| `OndaTimeline.FormatRelative(time, now)` | Relative time text (static). |
| `OndaTimeline.FormatDay(day, now, today = null, yesterday = null)` | Day heading text (static). |
| `OndaTimeline.FormatFull(time)` | Full date text (static): "Thursday, November 12, 2026, 14:20". |

### Relative time and day groups
Entries are grouped by day, each group with a heading such as "Today", "Yesterday" or "November 12" (with the year if it differs). The time in the row is written like this:

| Difference | Text |
|---|---|
| Less than 1 minute | now |
| Less than 1 hour | 3 min ago |
| Today, less than 6 hours | 2 h ago |
| Today, older | today 14:20 |
| Yesterday | yesterday 14:20 |
| Last 7 days | Tuesday 09:05 |
| Older | November 12 14:20 |

Hovering the time shows the full date in a tooltip.

### Events
| Event | When |
|---|---|
| `ItemClick` | When an entry is clicked (`e.Item`). Clicking the "Show more" link does not raise it. |

### Keyboard
| Key | Action |
|---|---|
| ↑ / ↓ | Smooth scrolling |
| PageUp / PageDown | Scrolls one page |
| Home / End | To the top / bottom |
| Mouse wheel | Smooth scrolling |

### Tips
- Only visible rows are drawn, so thousands of entries run smoothly. To add many at the start use `Items.AddRange` instead of `Items.Add`.
- The order comes from `Time`; the order of adding does not matter.
- If a new entry arrives while the user reads older ones further down, the view does not move; the entry is added without animation.
- A screen reader reads the stream as a "list" and each entry as a "list item" (title, relative time, person and description).

---

## OndaCalendarHeatmap

A yearly density calendar: shows values such as daily orders, sales, attendance or sign-ins on a 5-level colour scale (columns are weeks, rows are days). Month labels at the top, a summary and legend at the bottom; hovering shows a tooltip, clicking selects a day, dragging selects a date range. `Mode` switches to a large calendar of a single month.

![OndaCalendarHeatmap](../images/heatmap-acik.png)

### Quick start
```csharp
using Onda;

var siparisler = new OndaCalendarHeatmap
{
    ValueUnit = "sipariş",
    AllowRangeSelect = true,
    Width = 780,
};

// daily order counts (values on the same day are added up)
siparisler.SetValues(SiparisDeposu.GunlukSayilar()
    .Select(g => new KeyValuePair<DateTime, double>(g.Tarih, g.Adet)));

siparisler.DayClick += (_, e) =>
    bilgi.Text = $"{e.Date:d MMMM yyyy}: {e.Value:N0} sipariş";
siparisler.RangeSelected += (_, e) =>
    bilgi.Text = $"{e.From:d MMMM} – {e.To:d MMMM}: toplam {e.Total:N0} sipariş";

// a single-month calendar on a green scale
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

### Main properties
| Property | Type | Default | Description |
|---|---|---|---|
| `Values` | `IDictionary<DateTime, double>` | empty | Daily values (only the date part counts). Adding and removing updates the view. |
| `SetValues(...)` | method | | Replaces all values, adding up those on the same day; cells appear in a wave from left to right. |
| `Clear()`, `Replay()` | method | | Clears the values; replays the entry wave. |
| `GetValue(date)`, `GetLevel(date)` | method | | Value of a day (0 without data) and its colour level (0 empty, 1–4 darkening). |
| `Total` | `double` | — | Total in the displayed range (negative values do not count). |
| `Mode` | `OndaHeatmapMode` | `Year` | `Year`: yearly view. `Month`: a single month with day numbers. |
| `StartDate` / `EndDate` | `DateTime` | 53 weeks back from the end, aligned to Monday / today | First and last day of the year view. |
| `ViewMonth` | `DateTime` | this month | Month shown in the month view. The `‹ ›` buttons change it. |
| `CellSize` | `int` | `12` | Cell size (6 – 40). Used when `AutoFit` is off, and as a lower limit in the month view. |
| `CellGap` | `int` | `3` | Gap between cells (1 – 8). |
| `AutoFit` | `bool` | `true` | In the year view the cell size is set between 8 and 18 px from the width. |
| `ShowFooter` | `bool` | `true` | The summary and legend line at the bottom. |
| `Accent` | `Color` | theme accent | Colour of the single-colour scale; 4 shades from light to dark are produced. |
| `ColorScale` | `Color[]` | automatic | 5 colours: [0] empty cell, [1]–[4] light to dark. Setting `null` returns to the default; any other length throws `ArgumentException`. |
| `Thresholds` | `double[]?` | `null` | Upper limits of levels 1–3 (3 increasing values); anything above is level 4. If `null`, quartiles of the non-zero values are used. |
| `ValueUnit` | `string?` | `null` | Unit ("orders", "TL"). If `null`, `OndaStrings.HeatmapUnit` ("records"); empty text hides the unit. |
| `SummaryFormat`, `TooltipFormat` | `string?` | `null` | Patterns for the summary (`{0}` total, `{1}` unit, `{2}` period) and the tooltip (`{0}` value, `{1}` unit, `{2}` date); `OndaStrings` if `null`. |
| `ValueFormatter` | `Func<DateTime, double, string>?` | `null` | Produces the whole tooltip text; if given, `TooltipFormat` is ignored. |
| `AllowRangeSelect` | `bool` | `false` | Allows selecting a date range by dragging (or `Shift` + arrows). |
| `SelectedDate` | `DateTime?` | `null` | The selected day. |
| `SelectedFrom`, `SelectedTo` | `DateTime?` | `null` | First and last day of the selected range. |
| `ClearSelection()` | method | | Clears the day and range selection. |

### Events
| Event | When |
|---|---|
| `DayClick` | When a day is clicked or `Enter` is pressed on the selected day (`e.Date`, `e.Value`). |
| `RangeSelected` | When a range is selected (`e.From`, `e.To`, `e.Total`); needs `AllowRangeSelect`. |
| `SelectedDateChanged` | When `SelectedDate` changes. |

### Keyboard
| Key | Action |
|---|---|
| `←` `→` `↑` `↓` | Moves by day (`←`/`→` week and `↑`/`↓` day in the year view; the other way round in the month view). |
| `Home` / `End` | Goes to the first / last day of the week; with `Ctrl`, of the view. |
| `PageUp` / `PageDown` | One month back / forward. |
| `Shift` + movement | Selects a range (if `AllowRangeSelect` is on). |
| `Enter` | `DayClick` for the selected day. |
| `Esc` | Clears the selection. |

### Tips
- Prepare the values as daily totals and give them at once with `SetValues`; setting `Values[...]` one by one repaints each time.
- Level limits follow the data by default; to compare two heatmaps give both the same `Thresholds`.
- In the dark theme the accent colour follows the theme. If you use `OndaTheme.Colors` values for `Accent`, set it again when the theme changes (`OndaTheme.Changed`).
- For a stable picture in tests or screenshots give `Today` and `StartDate`/`EndDate`.

---

## OndaStatusFlow

A status strip that shows where a record is in its workflow: quote → approval → shipping → invoice → closed. Each step can be done, current, waiting, skipped or failed, and changes are animated with a smooth progress line. Drawn vertically in narrow areas.

![OndaStatusFlow](../images/flow-acik.png)

### Quick start
```csharp
using Onda;

var akis = new OndaStatusFlow { Dock = DockStyle.Top };
akis.AddStep("Teklif", "12 Kas · Ayşe D.", state: OndaStepState.Done);
akis.AddStep("Onay", "14 Kas · Mehmet A.", state: OndaStepState.Done);
akis.AddStep("Sevk", state: OndaStepState.Current);
akis.AddStep("Fatura");
akis.AddStep("Kapandı");

sevkEt.Click += (_, _) => akis.Advance();     // completes the current step and moves to the next
iptal.Click += (_, _) => akis.Fail();         // marks the current step as failed

akis.AllowStepClick = true;
akis.StepClick += (_, e) => GecmisiGoster(e.Step.Text);
```

### Main properties
| Property / method | Description |
|---|---|
| `AddStep(text, caption, icon, state)` | Adds a step. `caption` is the second line (date, person). |
| `Steps` | List of steps; the `Text`, `Caption`, `Icon`, `State` and `Tag` of each can be changed. |
| `CurrentIndex` | The current step; when set, earlier steps become done and later ones waiting. |
| `Advance()`, `GoBack()`, `Fail()`, `Reset()` | Moves the flow forward, back, marks it failed, restarts it. |
| `Orientation` | `Auto` (vertical if it does not fit), `Horizontal`, `Vertical`. |
| `MinStepWidth` | Minimum width per step when horizontal; below it `Auto` turns vertical. |
| `AllowStepClick` | Steps can be clicked. |

### Events
| Event | When |
|---|---|
| `CurrentChanged` | When the current step changes. |
| `StepClick` | When a step is clicked (`AllowStepClick`). `e.Index`, `e.Step`. |

With `AllowStepClick`, ←/→ (or ↑/↓) move between steps and Enter and Space count as a click. Screen readers read the steps as a list with their states.

---

## OndaSplitButton

A main action with a drop-down menu beside it: "Save and close", "Save and new" and "Save as draft" next to the "Save" button. Derives from `OndaButton`, with all its looks (`Kind`, `Icon`, `Busy`).

![OndaSplitButton](../images/color-acik.png)

### Quick start
```csharp
using Onda;

var kaydet = new OndaSplitButton { Text = "Kaydet", Icon = "\uE74E", Kind = OndaButtonKind.Primary, Width = 160 };
kaydet.ButtonClick += (_, _) => Kaydet();
kaydet.AddItem("Kaydet ve kapat", "", () => { Kaydet(); Close(); }, "Ctrl+Enter");
kaydet.AddItem("Kaydet ve yeni", "", () => { Kaydet(); YeniKayit(); }, "Ctrl+Shift+N");
kaydet.AddSeparator();
kaydet.AddItem("Taslak olarak kaydet", "", TaslakKaydet);
```

### Main properties
| Property / method | Description |
|---|---|
| `AddItem(text, icon, onClick, shortcut)` | Adds a menu item; the shortcut is only shown as text in the menu. |
| `AddSeparator()` | Separator. |
| `RememberLast` | The last item chosen becomes the main action (the button text changes to it). `ResetLast()` returns it to the original. |
| `ShowMenu()`, `IsMenuOpen` | Opens the menu from code. |

### Events
| Event | When |
|---|---|
| `ButtonClick` | When the main part is clicked. |
| `ItemClick` | When an item is chosen from the menu. |

Alt+↓ or F4 opens the menu with the keyboard.

---

## Motion and animations

The transitions in Onda (a notification sliding in, a dialog appearing, a card rising, switches and check boxes changing, the focus line of an input, the shimmer of a skeleton, a progress bar flowing, a new activity opening) depend on a single shared setting.

![Motion and feedback page, dark theme](../images/motion-koyu.png)

### Quick start
```csharp
// Turn off all animations (for example over remote desktop or as a user setting)
OndaTheme.Animations = false;

// Turn on again
OndaTheme.Animations = true;
```

### Main properties
| Property | Type | Default | Description |
|---|---|---|---|
| `OndaTheme.Animations` | `bool` | `true` | Whether transitions are animated. When off everything happens at once. |
| `OndaMessageBox.DimOwner` | `bool` | `true` | Dimming of the owner window when a message box opens. |
| `OndaTimeline.AnimateNewItems` | `bool` | `true` | Sliding in of a new entry. |
| `OndaSkeleton.Shimmer` | `bool` | `true` | Skeleton shimmer. |
| `OndaButton.Busy` | `bool` | `false` | Spinner on a busy button. |
| `OndaBadge.Pulse` | `bool` | `false` | Wave around the badge dot. |

### Respecting the Windows setting
Before every animation Onda checks `OndaTheme.Animations` and the Windows interface-effects setting (`SystemInformation.UIEffectsEnabled`). If either is off, animations do not run and values jump to their target. If the user turned effects off in Windows (accessibility, slow machine, remote connection) your application stays calm without extra work.

### What happens when it is off
- Notifications, dialogs, cards, switches and check boxes change without a transition.
- The moving light of skeletons (`OndaSkeleton` and `OndaGrid.IsLoading`), the sliding of indeterminate progress and the wave of a badge dot stop; the shapes are drawn still.
- The busy spinner of a button (`Busy`) keeps turning regardless of this setting, because it tells the user "waiting". The click ripple of a button does not depend on it either.

### Tips
- To offer a "Turn off animations" option one line is enough: `OndaTheme.Animations = false`. It does not raise `OndaTheme.Changed` and takes effect from the next transition.
- Motion is kept short (150–450 ms); design your own transitions in this range too. How to animate your own control is on the [Theme and localization](theme-and-localization.md#writing-your-own-control) page.
- Turning animations off while taking screenshots and running tests makes the results stable.

[← Guide contents](README.md)
