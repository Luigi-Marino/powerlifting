using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Powerlifting.Core;

namespace Powerlifting.Web.Services;

/// <summary>
/// My current numbers, from my-lifts.json in the repo root. The deploy workflow copies it to
/// data/my-lifts.json and adds "updated": the date the file was last changed.
/// </summary>
public sealed record MyLifts
{
    public WeightUnit Unit { get; init; } = WeightUnit.Kg;
    public double Squat { get; init; }
    public double Bench { get; init; }
    public double Deadlift { get; init; }
    public double? Bodyweight { get; init; }
    public DateOnly? Updated { get; init; }

    public double SquatKg => Units.ToKg(Squat, Unit);
    public double BenchKg => Units.ToKg(Bench, Unit);
    public double DeadliftKg => Units.ToKg(Deadlift, Unit);
    public double TotalKg => SquatKg + BenchKg + DeadliftKg;
    public double? BodyweightKg => Bodyweight is { } bw ? Units.ToKg(bw, Unit) : null;

    public double Kg(Lift lift) => lift switch
    {
        Lift.Squat => SquatKg,
        Lift.Bench => BenchKg,
        _ => DeadliftKg,
    };
}

public sealed class MyLiftsSource(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private Task<MyLifts?>? _load;

    public Task<MyLifts?> GetAsync() => _load ??= LoadAsync();

    private async Task<MyLifts?> LoadAsync()
    {
        try
        {
            using var response = await http.GetAsync("data/my-lifts.json");
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<MyLifts>(Json);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            return null;
        }
    }
}
