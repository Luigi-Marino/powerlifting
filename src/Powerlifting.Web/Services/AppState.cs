using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.JSInterop;
using Powerlifting.Core;

namespace Powerlifting.Web.Services;

/// <summary>A visitor's calculator settings. Saved in their browser only.</summary>
public sealed record Profile
{
    public Sex Sex { get; init; } = Sex.Male;
    public double? BodyweightKg { get; init; }
    public WeightUnit Unit { get; init; } = WeightUnit.Kg;
    public Equipment Equipment { get; init; } = Equipment.Raw;
}

/// <summary>Visitor preferences for the public tools (units, bodyweight), kept in localStorage.</summary>
public sealed class AppState(IJSRuntime js)
{
    private const string ProfileKey = "pl.profile.v1";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private bool _loaded;

    public Profile Profile { get; private set; } = new();
    public WeightUnit Unit => Profile.Unit;
    public string UnitLabel => Units.Label(Profile.Unit);

    /// <summary>Plate step for rounding suggested weights in the current unit.</summary>
    public double RoundingStep => Profile.Unit == WeightUnit.Kg ? 2.5 : 5;

    public event Action? Changed;

    public async Task LoadAsync()
    {
        if (_loaded) return;
        _loaded = true;
        try
        {
            string? raw = await js.InvokeAsync<string?>("localStorage.getItem", ProfileKey);
            if (!string.IsNullOrEmpty(raw)) Profile = JsonSerializer.Deserialize<Profile>(raw, Json) ?? new Profile();
        }
        catch (JsonException)
        {
            // Old or corrupt settings: start clean rather than crash.
        }
        Changed?.Invoke();
    }

    public async Task SetProfileAsync(Profile profile)
    {
        Profile = profile;
        await js.InvokeVoidAsync("localStorage.setItem", ProfileKey, JsonSerializer.Serialize(profile, Json));
        Changed?.Invoke();
    }

    // Display helpers: convert kilograms to the visitor's unit.
    public double Show(double kg) => Units.FromKg(kg, Profile.Unit);
    public string Format(double kg, int decimals = 1) => $"{Math.Round(Show(kg), decimals):0.##} {UnitLabel}";
    public double ToKg(double value) => Units.ToKg(value, Profile.Unit);
}
