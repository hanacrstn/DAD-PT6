using System.Globalization;
using System.Net;
using Microsoft.VisualBasic.FileIO;
using RouteWatch.Core;
using RouteWatch.Desktop;
using Xunit;

namespace RouteWatch.Tests;

public sealed class ShipmentTests
{
    private const string Address = "http://hublink.test";
    private const string BranchOne = "BR-001";
    private const string BranchTwo = "BR-002";

    [Fact]
    public async Task TC01_ValidResponsePreservesFieldsAndRejectsAnotherBranch()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();

        Assert.Equal(2, await RefreshAsync(env, "branch-001.json"));
        Assert.Equal("/api/shipments?branchCode=BR-001", env.Handler.LastRequest!.PathAndQuery);
        var saved = await env.Service.GetBranchAsync(BranchOne);
        Assert.Collection(saved,
            s => AssertShipment(s, "TRACK-01", BranchOne, "Cagayan de Oro", "Valencia", "Pending", "2026-11-10T08:30:00Z"),
            s => AssertShipment(s, "TRACK-02", BranchOne, "Depot, North", "Dock \"A\"", "InTransit", "2026-11-10T09:15:00Z"));

        await Assert.ThrowsAsync<InvalidDataException>(() => RefreshAsync(env, "branch-002.json"));
        Assert.Equal(Snapshot(saved), Snapshot(await env.Service.GetBranchAsync(BranchOne)));
        Assert.Empty(await env.Service.GetBranchAsync(BranchTwo));
    }

    [Fact]
    public async Task TC02_HttpFailurePreservesSavedRows()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();
        await RefreshAsync(env, "branch-001.json");
        var before = Snapshot(await env.Service.GetBranchAsync(BranchOne));
        env.Handler.Status = HttpStatusCode.ServiceUnavailable;

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => RefreshAsync(env, "empty-001.json"));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, error.StatusCode);
        Assert.Equal(before, Snapshot(await env.Service.GetBranchAsync(BranchOne)));
    }

    [Fact]
    public async Task TC03_InvalidJsonPreservesSavedRows()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();
        await RefreshAsync(env, "branch-001.json");
        var before = Snapshot(await env.Service.GetBranchAsync(BranchOne));

        var error = await Assert.ThrowsAsync<InvalidDataException>(() => RefreshAsync(env, "invalid.json"));

        Assert.Contains("invalid JSON", error.Message);
        Assert.Equal(before, Snapshot(await env.Service.GetBranchAsync(BranchOne)));
    }

    [Fact]
    public async Task TC04_RefreshUpsertsAndPreservesOmittedRows()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();

        Assert.Equal(2, await RefreshAsync(env, "branch-001.json"));
        var original = await env.Service.GetBranchAsync(BranchOne);
        Assert.Equal(new[] { "TRACK-01", "TRACK-02" }, original.Select(s => s.TrackingNumber));

        Assert.Equal(2, await RefreshAsync(env, "branch-001.json"));
        Assert.Equal(Snapshot(original), Snapshot(await env.Service.GetBranchAsync(BranchOne)));

        Assert.Equal(2, await RefreshAsync(env, "branch-001-update.json"));
        var updated = await env.Service.GetBranchAsync(BranchOne);
        Assert.Collection(updated,
            s => AssertShipment(s, "TRACK-01", BranchOne, "Cagayan de Oro", "Valencia", "Delivered", "2026-11-12T10:00:00Z"),
            s => AssertShipment(s, "TRACK-02", BranchOne, "Depot, North", "Dock \"A\"", "InTransit", "2026-11-10T09:15:00Z"),
            s => AssertShipment(s, "TRACK-03", BranchOne, "Iligan", "Butuan", "Exception", "2026-11-12T11:00:00Z"));
        Assert.Equal(original[0].Id, updated[0].Id);
        Assert.Equal(original[1].Id, updated[1].Id);

        Assert.Equal(0, await RefreshAsync(env, "empty-001.json"));
        Assert.Equal(Snapshot(updated), Snapshot(await env.Service.GetBranchAsync(BranchOne)));
    }

    [Fact]
    public async Task TC05_BranchesKeepTheirOwnRecordsFiltersAndSummaries()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();
        await RefreshAsync(env, "branch-001.json");
        await RefreshAsync(env, "branch-002.json", BranchTwo);
        var vm = new MainViewModel(env.Service) { BranchCode = BranchOne };

        await vm.LoadCommand.ExecuteAsync(null);
        Assert.Collection(vm.VisibleShipments,
            s => AssertShipment(s, "TRACK-01", BranchOne, "Cagayan de Oro", "Valencia", "Pending", "2026-11-10T08:30:00Z"),
            s => AssertShipment(s, "TRACK-02", BranchOne, "Depot, North", "Dock \"A\"", "InTransit", "2026-11-10T09:15:00Z"));
        Assert.Equal(new ShipmentSummary(2, 1, 1, 0, 0), SummaryOf(vm));
        vm.SelectedStatus = "Delivered";
        Assert.Empty(vm.VisibleShipments);

        vm.BranchCode = BranchTwo;
        await vm.LoadCommand.ExecuteAsync(null);
        AssertShipment(Assert.Single(vm.VisibleShipments), "TRACK-01", BranchTwo, "Davao", "Tagum", "Delivered", "2026-11-11T08:00:00Z");
        Assert.Equal(new ShipmentSummary(1, 0, 0, 1, 0), SummaryOf(vm));
        vm.SelectedStatus = "InTransit";
        Assert.Empty(vm.VisibleShipments);
        Assert.Equal(new ShipmentSummary(1, 0, 0, 1, 0), SummaryOf(vm));
    }

    [Fact]
    public async Task TC06_FilterChangesVisibleRowsButNotSummary()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();
        await RefreshAsync(env, "branch-001.json");
        var vm = new MainViewModel(env.Service) { BranchCode = BranchOne };
        var expected = new ShipmentSummary(2, 1, 1, 0, 0);

        await vm.LoadCommand.ExecuteAsync(null);
        Assert.Equal(new[] { "TRACK-01", "TRACK-02" }, vm.VisibleShipments.Select(s => s.TrackingNumber));
        Assert.Equal(expected, SummaryOf(vm));

        vm.SelectedStatus = "InTransit";
        Assert.Equal("TRACK-02", Assert.Single(vm.VisibleShipments).TrackingNumber);
        Assert.Equal(expected, SummaryOf(vm));

        vm.SelectedStatus = "All";
        Assert.Equal(new[] { "TRACK-01", "TRACK-02" }, vm.VisibleShipments.Select(s => s.TrackingNumber));
        Assert.Equal(expected, SummaryOf(vm));
    }

    [Fact]
    public async Task TC07_ExportParsesAsCsvAndIncludesOnlyDisplayedShipments()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();
        env.Handler.Body = TestEnvironment.Fixture("branch-001.json").Replace("Depot, North", "Depot, North\\r\\nGate 2");
        await env.Service.RefreshAsync(Address, BranchOne);
        var path = Path.Combine(Path.GetTempPath(), $"routewatch-export-{Guid.NewGuid():N}.csv");
        var vm = new MainViewModel(env.Service)
        {
            BranchCode = BranchOne,
            SelectedStatus = "InTransit",
            ChooseExportFileAsync = _ => Task.FromResult<string?>(path)
        };

        try
        {
            await vm.LoadCommand.ExecuteAsync(null);
            Assert.Equal("TRACK-02", Assert.Single(vm.VisibleShipments).TrackingNumber);
            await vm.ExportCommand.ExecuteAsync(null);

            using var csv = new TextFieldParser(path) { HasFieldsEnclosedInQuotes = true, TrimWhiteSpace = false };
            csv.SetDelimiters(",");
            Assert.Equal(new[] { "TrackingNumber", "Origin", "Destination", "Status", "LastUpdatedUtc" }, csv.ReadFields());
            Assert.Equal(new[] { "TRACK-02", "Depot, North\r\nGate 2", "Dock \"A\"", "InTransit", "2026-11-10T09:15:00Z" }, csv.ReadFields());
            Assert.True(csv.EndOfData);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task TC08_NewServiceReadsTheSameFileBackedDatabase()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();
        await RefreshAsync(env, "branch-001.json");

        // Each ShipmentService call disposes its database context before returning.
        using var restartedClient = new HttpClient(new FakeHttpHandler());
        var restarted = new ShipmentService(restartedClient, env.Options);
        await restarted.InitializeAsync();

        Assert.Collection(await restarted.GetBranchAsync(BranchOne),
            s => AssertShipment(s, "TRACK-01", BranchOne, "Cagayan de Oro", "Valencia", "Pending", "2026-11-10T08:30:00Z"),
            s => AssertShipment(s, "TRACK-02", BranchOne, "Depot, North", "Dock \"A\"", "InTransit", "2026-11-10T09:15:00Z"));
    }

    private static Task<int> RefreshAsync(TestEnvironment env, string fixture, string branch = BranchOne)
    {
        env.Handler.Body = TestEnvironment.Fixture(fixture);
        return env.Service.RefreshAsync(Address, branch);
    }

    private static ShipmentSummary SummaryOf(MainViewModel vm) =>
        new(vm.TotalCount, vm.PendingCount, vm.InTransitCount, vm.DeliveredCount, vm.ExceptionCount);

    private static ShipmentState[] Snapshot(IEnumerable<Shipment> shipments) =>
        shipments.Select(s => new ShipmentState(s.Id, s.TrackingNumber, s.BranchCode, s.Origin, s.Destination,
            s.Status, s.LastUpdatedUtc, s.LastUpdatedUtc.Offset)).ToArray();

    private sealed record ShipmentState(int Id, string Tracking, string Branch, string Origin, string Destination,
        string Status, DateTimeOffset Timestamp, TimeSpan Offset);

    private static void AssertShipment(Shipment shipment, string tracking, string branch, string origin,
        string destination, string status, string timestamp)
    {
        Assert.Equal(tracking, shipment.TrackingNumber);
        Assert.Equal(branch, shipment.BranchCode);
        Assert.Equal(origin, shipment.Origin);
        Assert.Equal(destination, shipment.Destination);
        Assert.Equal(status, shipment.Status);
        Assert.Equal(DateTimeOffset.Parse(timestamp, CultureInfo.InvariantCulture), shipment.LastUpdatedUtc);
        Assert.Equal(TimeSpan.Zero, shipment.LastUpdatedUtc.Offset);
    }
}
