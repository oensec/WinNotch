using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DynamicNotch.Controls;

public sealed partial class TopRightCorner : UserControl
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };

    public TopRightCorner()
    {
        InitializeComponent();
        _timer.Tick += (_, _) => ClockText.Text = DateTime.Now.ToString("h:mm tt");
        _timer.Start();
        ClockText.Text = DateTime.Now.ToString("h:mm tt");
        Unloaded += (_, _) => _timer.Stop();
    }
}
