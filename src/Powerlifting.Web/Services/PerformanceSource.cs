using System.Net;
using System.Net.Http.Json;
using Powerlifting.Core;

namespace Powerlifting.Web.Services;

/// <summary>Loads the published training summary (data/performance.json), written by tools/Powerlifting.Import.</summary>
public sealed class PerformanceSource(HttpClient http)
{
    private Task<PerformanceSummary?>? _load;

    public Task<PerformanceSummary?> GetAsync() => _load ??= LoadAsync();

    private async Task<PerformanceSummary?> LoadAsync()
    {
        try
        {
            using var response = await http.GetAsync("data/performance.json");
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<PerformanceSummary>(PerformanceJson.Options);
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException)
        {
            return null;
        }
    }
}
