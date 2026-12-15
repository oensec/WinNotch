using Windows.System.Power;

namespace DynamicNotch.Services;

public sealed class BatterySnapshot
{
    public int Percent { get; init; }
    public bool IsCharging { get; init; }
    public bool IsOnBattery { get; init; }
    public bool IsLow => Percent > 0 && Percent <= 20 && !IsCharging;
    public bool ShouldShow => IsCharging || IsLow;
}

public sealed class BatteryMonitor
{
    public event Action? Changed;

    public BatteryMonitor()
    {
        try
        {
            PowerManager.BatteryStatusChanged += (_, _) => Changed?.Invoke();
            PowerManager.RemainingChargePercentChanged += (_, _) => Changed?.Invoke();
            PowerManager.PowerSupplyStatusChanged += (_, _) => Changed?.Invoke();
        }
        catch
        {
            // Power APIs unavailable on some devices
        }
    }

    public BatterySnapshot Snapshot()
    {
        try
        {
            var percent = PowerManager.RemainingChargePercent;
            var supply = PowerManager.PowerSupplyStatus;
            var status = PowerManager.BatteryStatus;
            var charging = supply == PowerSupplyStatus.Adequate || supply == PowerSupplyStatus.Inadequate
                ? status is BatteryStatus.Charging or BatteryStatus.Idle
                : status == BatteryStatus.Charging;
            // Prefer explicit charging; also treat "plugged + not discharging" as charging glance.
            if (supply is PowerSupplyStatus.Adequate or PowerSupplyStatus.Inadequate)
                charging = status != BatteryStatus.Discharging;

            return new BatterySnapshot
            {
                Percent = percent,
                IsCharging = charging && status != BatteryStatus.Discharging,
                IsOnBattery = supply == PowerSupplyStatus.NotPresent || status == BatteryStatus.Discharging
            };
        }
        catch
        {
            return new BatterySnapshot { Percent = -1 };
        }
    }
}
