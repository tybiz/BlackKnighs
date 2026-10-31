using BlackKnights.Core.Content;
using Godot;

namespace BlackKnights.Game.Storage;

/// <summary>Campaign levels won so far, kept in <c>user://campaign.cfg</c> (offline, no server).</summary>
public sealed class CampaignProgress
{
    const string Path = "user://campaign.cfg";

    readonly HashSet<string> _completed;

    CampaignProgress(IEnumerable<string> completed) => _completed = [.. completed];

    public IReadOnlySet<string> Completed => _completed;

    public static CampaignProgress Load()
    {
        var file = new ConfigFile();
        if (file.Load(Path) != Error.Ok) return new CampaignProgress([]);
        return new CampaignProgress(file.GetValue("campaign", "completed", Array.Empty<string>()).AsStringArray());
    }

    public void MarkCompleted(string levelId)
    {
        if (!_completed.Add(levelId)) return;
        var file = new ConfigFile();
        file.SetValue("campaign", "completed", _completed.Order().ToArray());
        file.Save(Path);
    }

    /// <summary>The first level not won yet; the last one again once all are won; null without levels.</summary>
    public CampaignLevelDefinition? NextLevel(IReadOnlyList<CampaignLevelDefinition> levels) =>
        levels.FirstOrDefault(level => !_completed.Contains(level.Id)) ?? levels.LastOrDefault();
}
