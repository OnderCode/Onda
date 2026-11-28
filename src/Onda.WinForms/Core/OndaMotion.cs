namespace Onda;

/// <summary>
/// Hareket dili: ortak yumuşatma eğrileri ve zamanlı geçiş (<see cref="Tween"/>).
/// <see cref="OndaTheme.Animations"/> kapalıysa ya da Windows animasyonları kapalıysa
/// (<see cref="SystemInformation.UIEffectsEnabled"/>) geçişler anında biter.
/// </summary>
internal static class OndaMotion
{
    /// <summary>Tek karenin varsayılan süresi (ms); denetim animasyonları bu adımla ilerler.</summary>
    public const int FrameMs = 16;

    public static bool On => OndaTheme.MotionOn;

    public static float EaseOut(float t) { t = MathX.Clamp(t, 0f, 1f); float u = 1 - t; return 1 - u * u * u; }
    public static float EaseIn(float t) { t = MathX.Clamp(t, 0f, 1f); return t * t * t; }
    public static float EaseInOut(float t) { t = MathX.Clamp(t, 0f, 1f); return t < 0.5f ? 4 * t * t * t : 1 - (float)Math.Pow(-2 * t + 2, 3) / 2; }
    public static float Linear(float t) => MathX.Clamp(t, 0f, 1f);

    /// <summary>Hedefi hafifçe aşıp geri oturan eğri (switch topuzu). t=1'de tam 1.</summary>
    public static float EaseOutBack(float t) => EaseOutBack(t, 2.2f);

    public static float EaseOutBack(float t, float overshoot)
    {
        t = MathX.Clamp(t, 0f, 1f);
        float u = t - 1;
        return 1 + (overshoot + 1) * u * u * u + overshoot * u * u;
    }

    /// <summary>Sönümlenen yatay sallanma: t=0 ve t=1'de 0, arada en çok ±amplitude.</summary>
    public static float Shake(float t, float amplitude)
    {
        t = MathX.Clamp(t, 0f, 1f);
        float damp = (1 - t) * (1 - t);
        return amplitude * damp * (float)Math.Sin(t * Math.PI * 2 * 3);
    }

    public static float Lerp(float a, float b, float t) => a + (b - a) * t;
}

/// <summary>Bir değeri hedefe doğru zaman ve yumuşatma eğrisiyle götürür (adımlı; test edilebilir).</summary>
internal sealed class Tween
{
    float _from, _to;
    int _duration, _elapsed;
    Func<float, float> _ease = OndaMotion.EaseOut;

    public Tween(float value = 0f) { Value = _from = _to = value; }

    /// <summary>Şu anki değer.</summary>
    public float Value { get; private set; }

    /// <summary>Gidilen hedef.</summary>
    public float Target => _to;

    /// <summary>0..1 ilerleme (süre oranı).</summary>
    public float Progress => _duration <= 0 ? 1f : (float)_elapsed / _duration;

    public bool Done => _elapsed >= _duration;

    /// <summary>Hedefi değiştirir; şu anki değerden başlar. Hareket kapalıysa anında biter.</summary>
    public void To(float target, int ms, Func<float, float>? ease = null)
    {
        _ease = ease ?? OndaMotion.EaseOut;
        if (!OndaMotion.On || ms <= 0) { Snap(target); return; }
        _from = Value;
        _to = target;
        _duration = ms;
        _elapsed = 0;
    }

    /// <summary>Animasyonsuz doğrudan değer.</summary>
    public void Snap(float value)
    {
        Value = _from = _to = value;
        _duration = _elapsed = 0;
    }

    /// <summary>Zamanı ilerletir; hâlâ sürüyorsa true.</summary>
    public bool Advance(int ms = OndaMotion.FrameMs)
    {
        if (Done) return false;
        _elapsed = Math.Min(_duration, _elapsed + ms);
        Value = _elapsed >= _duration ? _to : OndaMotion.Lerp(_from, _to, _ease((float)_elapsed / _duration));
        return !Done;
    }
}
