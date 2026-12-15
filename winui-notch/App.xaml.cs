using System.Threading;
using DynamicNotch.Helpers;
using DynamicNotch.Services;
using Microsoft.UI.Xaml;

namespace DynamicNotch;

public partial class App : Application
{
    private const string MutexName = @"Local\DynamicNotch.SingleInstance.v1";

    private Window? _window;
    private Mutex? _mutex;
    private bool _ownsMutex;

    public static AppSettingsHost Settings { get; } = new();

    public App()
    {
        InitializeComponent();
        UnhandledException += (_, e) => e.Handled = true;
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _mutex = new Mutex(initiallyOwned: true, name: MutexName, createdNew: out _ownsMutex);
        if (!_ownsMutex)
        {
            Current.Exit();
            return;
        }

        Settings.Reload();

        // Default ON: first run and every launch re-bind the Run key to this exe
        // so Windows starts Dynamic Notch after reboot / login.
        if (!Settings.FileExists)
        {
            Settings.Current.StartWithWindows = true;
            Settings.Save();
        }

        StartupRegistration.EnsureRegistered(Settings.Current.StartWithWindows);

        _window = new MainWindow();
        _window.Closed += (_, _) => ReleaseMutex();
        _window.Activate();

        // After UI settles, release unused pages from the working set.
        _window.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            _ = Task.Run(async () =>
            {
                await Task.Delay(2500);
                MemoryOptimizer.TrimWorkingSet();
            });
        });
    }

    private void ReleaseMutex()
    {
        if (!_ownsMutex || _mutex is null) return;
        try { _mutex.ReleaseMutex(); } catch { /* ignore */ }
        _mutex.Dispose();
        _mutex = null;
        _ownsMutex = false;
    }
}

public sealed class AppSettingsHost
{
    public AppSettings Current { get; private set; } = new();

    public bool FileExists => File.Exists(AppSettings.SettingsPath);

    public void Reload() => Current = AppSettings.Load();

    public void Save() => Current.Save();
}
