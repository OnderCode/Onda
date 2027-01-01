namespace Onda;

/// <summary>Basılan ya da kaldırılan kaşe.</summary>
public class OndaStampEventArgs : EventArgs
{
    internal OndaStampEventArgs(object record, OndaStampMark stamp) { Record = record; Stamp = stamp; }

    /// <summary>Kaşenin kaydı.</summary>
    public object Record { get; }

    /// <summary>Kaşe: adı, basan, zamanı.</summary>
    public OndaStampMark Stamp { get; }
}

/// <summary>Kaşe basılmak üzere; <see cref="Cancel"/> ile engellenebilir.</summary>
public sealed class OndaStampingEventArgs : OndaStampEventArgs
{
    internal OndaStampingEventArgs(object record, OndaStampMark stamp) : base(record, stamp) { }

    /// <summary>Kaşe engellendi mi.</summary>
    public bool IsCancelled { get; private set; }

    internal string? Reason { get; private set; }

    /// <summary>Kaşeyi engeller.</summary>
    /// <param name="reason">Kullanıcıya gösterilecek neden: "Bütçe aşıldı."</param>
    public void Cancel(string? reason = null) { IsCancelled = true; Reason = reason; }
}
