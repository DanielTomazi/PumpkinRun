using System.Text.Json;
using System.Text.Json.Serialization;

namespace PumpkinRun.Game;

public sealed class RunRecord
{
    public int Score { get; set; }
    public int Meters { get; set; }
    public string Date { get; set; } = "";
    public Difficulty Difficulty { get; set; }
}

/// <summary>Progresso do jogador, gravado no armazenamento local do navegador.</summary>
public sealed class SaveData
{
    public const string Key = "pumpkin-run";

    public int Candies { get; set; }
    public int BestScore { get; set; }
    public int BestMeters { get; set; }
    public int TotalRuns { get; set; }
    public int BossesDefeated { get; set; }
    public string Skin { get; set; } = "classica";
    public List<string> OwnedSkins { get; set; } = ["classica"];
    public Dictionary<string, int> Upgrades { get; set; } = [];
    public List<Mission> Missions { get; set; } = [];
    public int MissionsCompleted { get; set; }
    public List<RunRecord> Records { get; set; } = [];
    public Difficulty Difficulty { get; set; } = Difficulty.Normal;
    public double MusicVolume { get; set; } = .5;
    public double EffectsVolume { get; set; } = .7;
    public bool Muted { get; set; }
    public bool ScreenShake { get; set; } = true;
    public bool Vibration { get; set; } = true;
    public string PlayerName { get; set; } = "";

    public int Level(string upgrade) => Upgrades.GetValueOrDefault(upgrade);

    public bool TryBuy(Skin skin)
    {
        if (OwnedSkins.Contains(skin.Id) || Candies < skin.Price) return false;
        Candies -= skin.Price;
        OwnedSkins.Add(skin.Id);
        return true;
    }

    public bool TryBuy(Upgrade upgrade)
    {
        var level = Level(upgrade.Id);
        if (level >= upgrade.Prices.Length || Candies < upgrade.Prices[level]) return false;
        Candies -= upgrade.Prices[level];
        Upgrades[upgrade.Id] = level + 1;
        return true;
    }

    public void AddRecord(RunRecord record)
    {
        Records.Add(record);
        Records = [.. Records.OrderByDescending(r => r.Score).Take(5)];
    }

    public string ToJson() => JsonSerializer.Serialize(this, SaveJson.Default.SaveData);

    public static SaveData FromJson(string? json)
    {
        if (string.IsNullOrEmpty(json)) return new SaveData();
        try
        {
            return JsonSerializer.Deserialize(json, SaveJson.Default.SaveData) ?? new SaveData();
        }
        catch (JsonException)
        {
            return new SaveData();
        }
    }
}

[JsonSerializable(typeof(SaveData))]
[JsonSerializable(typeof(RankingEntry))]
internal sealed partial class SaveJson : JsonSerializerContext;

/// <summary>Formato esperado pela API de ranking online.</summary>
public sealed record RankingEntry(
    [property: JsonPropertyName("nome")] string Name,
    [property: JsonPropertyName("pontos")] int Points);
