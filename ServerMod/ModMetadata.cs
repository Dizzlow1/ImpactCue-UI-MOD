using SPTarkov.Server.Core.Models.Spt.Mod;

namespace Dizzlow.ImpactCue.WebConfig;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.dizzlow.impactcue.webconfig";
    public string Name { get; init; } = "ImpactCue Web Config";
    public string Author { get; init; } = "Dizzlow";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("2.0.3");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~4.1.6");
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; } = "https://github.com/Dizzlow1/ImpactCue-UI-MOD";
    public string License { get; init; } = "MIT";
    public bool HasPrepatcher { get; init; } = false;
}
