using System.Reflection;
using System.Text.Json;
using BatteryMonitor.Core;
using BatteryMonitor.Windows;

namespace BatteryMonitor.App;

/// <summary>Shared by the tray, Settings and welcome guide. Changes are delivered on the UI thread.</summary>
public sealed class Preferences : IDisposable
{
    private static readonly string Build = typeof(App).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
    internal static readonly string Version = Build.Split('+')[0];
    public static readonly string VersionText = Build.Contains("+HRI", StringComparison.Ordinal)
        ? $"{Version} · HRI" : Build.Contains("+Diagnostics", StringComparison.Ordinal)
            ? $"{Version} · Diagnostics" : Version;
    private static readonly ReleaseVersion? Current = ReleaseVersion.Parse(Version);
    private readonly SettingsStore _store;
    private readonly HttpClient? _http;
    private CancellationTokenSource? _pending;
    private DateTimeOffset _retryAfter;

    public AppSettings Value { get; private set; }
    public bool IsStore { get; }
    public bool Saved { get; private set; } = true;
    public bool Checking => _pending != null;
    public bool Failed { get; private set; }
    public ReleaseVersion? Available { get; private set; }
    public bool Checked { get; private set; }
    public bool Skipped { get; private set; }
    public event Action? Changed;

    public Preferences(SettingsStore store, bool isStore, HttpMessageHandler? transport = null)
    {
        _store = store;
        IsStore = isStore;
        Value = store.Load(Current?.Rc != null);
        if (!isStore)
        {
            _http = new HttpClient(transport ?? new HttpClientHandler()) { MaxResponseContentBufferSize = 8 * 1024 * 1024 };
            if (Current != null && ReleaseVersion.Parse(Value.NotifiedVersion) is { } previous &&
                previous.CompareTo(Current) > 0 && (previous.Rc == null || Value.IncludeRc) &&
                Value.SkippedVersion != Value.NotifiedVersion)
                Available = previous;
        }
    }

    public void Apply(AppSettings next)
    {
        if (Value.IncludeRc != next.IncludeRc)
        {
            _pending?.Cancel();
            Available = null;
            Failed = Checked = Skipped = false;
            next = next with { LastCheck = null };
        }
        if (Value.AutomaticUpdates && !next.AutomaticUpdates)
            _pending?.Cancel();
        Value = next;
        Saved = _store.TrySave(next);
        Changed?.Invoke();
    }

    public void SetAutomaticUpdates(bool enabled)
    {
        if (!IsStore && Value.AutomaticUpdates != enabled)
            Apply(Value with { AutomaticUpdates = enabled });
    }

    public void Skip()
    {
        if (Available is not { } version)
            return;
        Available = null;
        Skipped = true;
        Apply(Value with { SkippedVersion = version.ToString() });
    }

    public async Task CheckAsync(bool manual)
    {
        var now = DateTimeOffset.UtcNow;
        if (_http == null || Checking || (!manual && (Current == null || now < _retryAfter || !Value.CheckDue(now))))
            return;
        if (Current == null)
        {
            Failed = true;
            Changed?.Invoke();
            return;
        }

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var cancel = new CancellationTokenSource();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancel.Token, timeout.Token);
        _pending = cancel;
        Failed = false;
        Changed?.Invoke();
        try
        {
            var update = await new ReleaseChecker(_http).FindUpdateAsync(Current, Value.IncludeRc, linked.Token);
            linked.Token.ThrowIfCancellationRequested();
            Checked = true;
            Skipped = !manual && update != null && update.ToString() == Value.SkippedVersion;
            Available = Skipped ? null : update;
            if (!manual && update != null && Value.ShouldNotify(update.ToString()))
                Notifications.Show("BatteryMonitor update available", $"Version {update} is available. Open Settings to view the release.");
            Apply(Value with { LastCheck = now, NotifiedVersion = update?.ToString() });
        }
        catch (Exception ex) when (ex is OperationCanceledException or HttpRequestException or JsonException or IOException)
        {
            if (!cancel.IsCancellationRequested)
            {
                Failed = true;
                _retryAfter = now.AddHours(1);
            }
        }
        finally
        {
            _pending = null;
            Changed?.Invoke();
        }
    }

    public void Dispose()
    {
        _pending?.Cancel();
        _http?.Dispose();
    }
}
