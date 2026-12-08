using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.JSInterop;
using Powerlifting.Core;

namespace Powerlifting.Web.Services;

public sealed record Profile
{
    public Sex Sex { get; init; } = Sex.Male;
    public double? BodyweightKg { get; init; }
    public WeightUnit Unit { get; init; } = WeightUnit.Kg;
    public Equipment Equipment { get; init; } = Equipment.Raw;
}

/// <summary>
/// The app's state: the lifter's profile and training log, kept in the browser's localStorage.
/// Nothing leaves the device.
/// </summary>
public sealed class AppState(IJSRuntime js)
{
    private const string ProfileKey = "pl.profile.v1";
    private const string LogKey = "pl.log.v1";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        WriteIndented = true,
    };

    private List<LogEntry> _entries = [];
    private bool _loaded;

    public Profile Profile { get; private set; } = new();
    public IReadOnlyList<LogEntry> Entries => _entries;
    public WeightUnit Unit => Profile.Unit;
    public string UnitLabel => Units.Label(Profile.Unit);

    /// <summary>Plate step for rounding suggested weights in the current unit.</summary>
    public double RoundingStep => Profile.Unit == WeightUnit.Kg ? 2.5 : 5;

    public event Action? Changed;

    public async Task LoadAsync()
    {
        if (_loaded) return;
        _loaded = true;
        Profile = await ReadAsync<Profile>(ProfileKey) ?? new Profile();
        _entries = await ReadAsync<List<LogEntry>>(LogKey) ?? [];
        Changed?.Invoke();
    }

    public async Task SetProfileAsync(Profile profile)
    {
        Profile = profile;
        await WriteAsync(ProfileKey, profile);
        Changed?.Invoke();
    }

    public async Task AddAsync(LogEntry entry)
    {
        _entries.Add(entry);
        await SaveLogAsync();
    }

    public async Task RemoveAsync(Guid id)
    {
        _entries.RemoveAll(e => e.Id == id);
        await SaveLogAsync();
    }

    /// <summary>Merges imported sets, skipping any whose id is already in the log.</summary>
    public async Task<int> ImportAsync(IEnumerable<LogEntry> imported)
    {
        var known = _entries.Select(e => e.Id).ToHashSet();
        var fresh = imported.Where(e => known.Add(e.Id) && e.WeightKg > 0 && e.Reps is >= 1 and <= OneRepMax.MaxReps).ToList();
        _entries.AddRange(fresh);
        await SaveLogAsync();
        return fresh.Count;
    }

    public async Task ClearLogAsync()
    {
        _entries.Clear();
        await SaveLogAsync();
    }

    // Display helpers: convert stored kilograms to the lifter's unit.
    public double Show(double kg) => Units.FromKg(kg, Profile.Unit);
    public string Format(double kg, int decimals = 1) => $"{Math.Round(Show(kg), decimals):0.##} {UnitLabel}";
    public double ToKg(double value) => Units.ToKg(value, Profile.Unit);

    private async Task SaveLogAsync()
    {
        await WriteAsync(LogKey, _entries);
        Changed?.Invoke();
    }

    private async Task<T?> ReadAsync<T>(string key)
    {
        try
        {
            string? raw = await js.InvokeAsync<string?>("localStorage.getItem", key);
            return string.IsNullOrEmpty(raw) ? default : JsonSerializer.Deserialize<T>(raw, Json);
        }
        catch (JsonException)
        {
            return default; // Corrupt or old data: start clean rather than crash.
        }
    }

    private ValueTask WriteAsync<T>(string key, T value) =>
        js.InvokeVoidAsync("localStorage.setItem", key, JsonSerializer.Serialize(value, Json));
}
