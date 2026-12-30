using BatteryMonitor.Core;

namespace BatteryMonitor.Core.Tests;

public class RelaySessionTests
{
    private static byte[] Battery() => Convert.FromHexString(
        "01485242010004000100000001030100023400000000000000000000000000000000000000000000");

    private static byte[] Identity() => Convert.FromHexString(
        "024852490102070100000001343411070100080f4b65796368726f6e4b65796368726f6e2042312070726f000000000000000000000000000000000000000000");

    private static async Task<BatteryDevice> Read(RelaySession session, byte[] hri) =>
        Assert.Single(await session.ReadAsync(() => Task.FromResult(Battery()), _ => Task.FromResult(hri)));

    [Fact]
    public async Task Live_frame_uses_catalog_and_the_latest_level_then_caches_the_name()
    {
        var session = new RelaySession();
        var after = Battery();
        after[6]++;
        after[17] = 55;
        var reports = new Queue<byte[]>([Battery(), after, after]);
        int requests = 0;
        Task<IReadOnlyList<BatteryDevice>> ReadOnce() => session.ReadAsync(
            () => Task.FromResult(reports.Dequeue()), id =>
            {
                Assert.Equal(2, id);
                ++requests;
                return Task.FromResult(Identity());
            });

        for (int i = 0; i < 2; i++)
        {
            var device = Assert.Single(await ReadOnce());
            Assert.Equal("Keychron B1 Pro", device.Name);
            Assert.Equal(55, device.Parts[0].Level?.Percent);
            Assert.Equal("SIG:3434:0711", device.Diagnostics?.Product?.Key);
        }
        Assert.Equal(1, requests);
        Assert.Empty(reports);
    }

    [Fact]
    public async Task A_slot_change_during_the_feature_read_discards_the_name()
    {
        var replacement = Battery();
        replacement[8] = 2;
        replacement[17] = 77;
        var reports = new Queue<byte[]>([Battery(), replacement]);
        var result = await new RelaySession().ReadAsync(() => Task.FromResult(reports.Dequeue()),
            _ => Task.FromResult(Identity()));
        var device = Assert.Single(result);
        Assert.Equal("BLE keyboard", device.Name);
        Assert.Equal(77, device.Parts[0].Level?.Percent);
        Assert.Null(device.Diagnostics?.Product);
    }

    [Fact]
    public async Task Pending_is_retried_even_when_the_counter_has_not_changed()
    {
        var session = new RelaySession();
        var pending = Identity();
        pending[5] = 1;
        pending[6] = 0;
        pending.AsSpan(11).Clear();
        Assert.Equal("BLE keyboard", (await Read(session, pending)).Name);
        Assert.Equal("Keychron B1 Pro", (await Read(session, Identity())).Name);
    }

    [Fact]
    public async Task Older_firmware_still_reports_charge_without_repeated_unsupported_requests()
    {
        var session = new RelaySession();
        var device = await Read(session, []);
        Assert.Equal("BLE keyboard", device.Name);
        Assert.Equal(52, device.Parts[0].Level?.Percent);
        Assert.Single(await session.ReadAsync(() => Task.FromResult(Battery()), _ => throw new InvalidOperationException()));
    }

    [Fact]
    public async Task Second_slot_uses_feature_three_and_never_inherits_a_vacated_name()
    {
        var session = new RelaySession();
        var data = Battery();
        data.AsSpan(8, 16).CopyTo(data.AsSpan(24));
        data.AsSpan(8, 16).Clear();
        var hri = Identity();
        hri[0] = 3;
        var result = await session.ReadAsync(() => Task.FromResult(data), id =>
        {
            Assert.Equal(3, id);
            return Task.FromResult(hri);
        });
        Assert.Equal("Keychron B1 Pro", Assert.Single(result).Name);
        data.AsSpan(24).Clear();
        Assert.Empty(await session.ReadAsync(() => Task.FromResult(data), _ => throw new InvalidOperationException()));
        Assert.Equal("BLE keyboard", (await Read(session, [])).Name);
    }

    [Fact]
    public async Task Product_key_includes_source_and_unknown_products_use_the_brand_once()
    {
        var report = Identity();
        report[11] = 2;
        Assert.Equal("Keychron B1 pro", (await Read(new(), report)).Name);
        report[19] = 2;
        report.AsSpan(28).Clear();
        "K8"u8.CopyTo(report.AsSpan(28));
        Assert.Equal("Keychron K8", (await Read(new(), report)).Name);
        report[28] = 0xff;
        Assert.Equal("Keychron", (await Read(new(), report)).Name);
    }

    [Theory]
    [InlineData(0, 3)]
    [InlineData(3, 0)]
    [InlineData(4, 2)]
    [InlineData(5, 4)]
    [InlineData(6, 255)]
    [InlineData(7, 2)]
    [InlineData(11, 0)]
    [InlineData(19, 45)]
    [InlineData(63, 1)]
    public async Task Bad_feature_never_hides_a_valid_reading(int index, byte value)
    {
        var report = Identity();
        report[index] = value;
        var device = await Read(new(), report);
        Assert.Equal("BLE keyboard", device.Name);
        Assert.Equal(52, device.Parts[0].Level?.Percent);
    }
}
