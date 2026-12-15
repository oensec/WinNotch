namespace DynamicNotch.Services;

/// <summary>
/// Quiet hours: manual toggle + automatic night window (22:00–07:00 local).
/// </summary>
public sealed class QuietHoursService
{
    private bool _manual;

    public event Action? Changed;

    public bool ManualEnabled
    {
        get => _manual;
        set
        {
            if (_manual == value) return;
            _manual = value;
            Changed?.Invoke();
        }
    }

    public void ToggleManual()
    {
        ManualEnabled = !_manual;
    }

    public bool IsInNightWindow
    {
        get
        {
            var h = DateTime.Now.Hour;
            return h >= 22 || h < 7;
        }
    }

    public bool IsActive => _manual || IsInNightWindow;

    public string Label => _manual ? "Quiet" : "Night";
}
