using Microsoft.JSInterop;

namespace UAVTelemetry.Client.Services;

public class LeafletInterop : IAsyncDisposable
{
    private readonly IJSRuntime _jsRuntime;
    private IJSObjectReference? _module;

    public LeafletInterop(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public async Task InitializeAsync()
    {
        _module = await _jsRuntime.InvokeAsync<IJSObjectReference>("import", "./js/leaflet-interop.js");
    }

    public async Task<bool> InitMapAsync(string elementId, double lat, double lon, int zoom = 13)
    {
        return await _module!.InvokeAsync<bool>("initMap", elementId, lat, lon, zoom);
    }

    public async Task UpdateMarkerAsync(double lat, double lon)
    {
        await _module!.InvokeVoidAsync("updateMarker", lat, lon);
    }

    public async Task AddTrackPointAsync(double lat, double lon)
    {
        await _module!.InvokeVoidAsync("addTrackPoint", lat, lon);
    }

    public async Task ClearTrackAsync()
    {
        await _module!.InvokeVoidAsync("clearTrack");
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
            await _module.DisposeAsync();
    }
}