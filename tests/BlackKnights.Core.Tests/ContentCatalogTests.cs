using BlackKnights.Core.Content;

namespace BlackKnights.Core.Tests;

public class ContentCatalogTests
{
    /// <summary>In-memory content, keyed by path relative to the content root.</summary>
    sealed class MemorySource(Dictionary<string, string> files) : IContentSource
    {
        public string ReadText(string relativePath) =>
            files.TryGetValue(relativePath, out var text) ? text : throw new FileNotFoundException(relativePath);

        public IReadOnlyList<string> ListFiles(string relativeDirectory, string extension) =>
            files.Keys.Where(p => p.StartsWith(relativeDirectory + "/") && p.EndsWith(extension))
                .Select(p => p[(relativeDirectory.Length + 1)..]).ToArray();
    }

    static Dictionary<string, string> MinimalFiles() => new()
    {
        ["rules/default.json"] = "{}",
        ["knights/hero.json"] = """{ "id": "hero", "name": "Hero", "maxHp": 30 }""",
        ["enemies/rat.json"] = """{ "id": "rat", "name": "Rat", "maxHp": 5 }""",
        ["bots/rat.json"] = """{ "id": "rat", "name": "Rat", "knight": "rat" }""",
    };

    [Fact]
    public void Loads_the_real_content_directory()
    {
        var catalog = ContentCatalog.Load(new DirectoryContentSource(TestData.ContentDir));

        Assert.Equal(21, catalog.Rules.Target);
        Assert.Equal(["ace", "diamond", "spyglass"], catalog.Knights.Select(k => k.Id));
        Assert.Equal("goblin", catalog.Character("goblin").Id);
        Assert.Null(catalog.FindKnight("goblin")); // enemies are not playable knights
        Assert.Equal("goblin", catalog.CharacterOf(catalog.Bot("goblin")).Id);
        Assert.Equal("road_goblin", catalog.Campaign[0].Id);
    }

    [Fact]
    public void Built_in_content_matches_the_content_directory()
    {
        var builtIn = ContentCatalog.LoadBuiltIn();
        var files = ContentCatalog.Load(new DirectoryContentSource(TestData.ContentDir));

        Assert.Equal(files.Knights.Select(k => k.Id), builtIn.Knights.Select(k => k.Id));
        Assert.Equal(files.Bots.Select(b => b.Id), builtIn.Bots.Select(b => b.Id));
        Assert.Equal(files.Campaign.Select(l => l.Id), builtIn.Campaign.Select(l => l.Id));
        Assert.Equal(files.Character("goblin").MaxHp, builtIn.Character("goblin").MaxHp);
        Assert.Equal(files.Rules.SuitEffects.Keys, builtIn.Rules.SuitEffects.Keys);
    }

    [Fact]
    public void Works_with_any_source_and_optional_folders()
    {
        var files = MinimalFiles();
        files.Remove("bots/rat.json");
        files.Remove("enemies/rat.json");

        var catalog = ContentCatalog.Load(new MemorySource(files));

        Assert.Single(catalog.Knights);
        Assert.Empty(catalog.Enemies);
        Assert.Empty(catalog.Bots);
    }

    [Fact]
    public void Bot_for_a_missing_character_fails()
    {
        var files = MinimalFiles();
        files["bots/ghost.json"] = """{ "id": "ghost", "name": "Ghost", "knight": "nobody" }""";

        var error = Assert.Throws<InvalidDataException>(() => ContentCatalog.Load(new MemorySource(files)));
        Assert.Contains("ghost", error.Message);
    }

    [Fact]
    public void Broken_json_names_the_file()
    {
        var files = MinimalFiles();
        files["knights/broken.json"] = "{ not json";

        var error = Assert.Throws<InvalidDataException>(() => ContentCatalog.Load(new MemorySource(files)));
        Assert.Contains("knights/broken.json", error.Message);
    }

    [Fact]
    public void An_id_cannot_be_both_knight_and_enemy()
    {
        var files = MinimalFiles();
        files["enemies/hero.json"] = """{ "id": "hero", "name": "Evil twin", "maxHp": 5 }""";

        Assert.Throws<InvalidDataException>(() => ContentCatalog.Load(new MemorySource(files)));
    }

    [Fact]
    public void Unknown_effects_fail()
    {
        var files = MinimalFiles();
        files["knights/hero.json"] = """{ "id": "hero", "name": "Hero", "maxHp": 30, "skills": [ { "id": "x", "effect": "Nope" } ] }""";

        Assert.Throws<InvalidDataException>(() => ContentCatalog.Load(new MemorySource(files)));
    }

    [Fact]
    public void Campaign_levels_are_ordered_and_need_an_existing_bot()
    {
        var files = MinimalFiles();
        files["campaign/b.json"] = """{ "id": "second", "order": 2, "title": "B", "opponent": "rat" }""";
        files["campaign/a.json"] = """{ "id": "first", "order": 1, "title": "A", "opponent": "rat", "lore": [ { "text": "Once" } ] }""";

        var catalog = ContentCatalog.Load(new MemorySource(files));
        Assert.Equal(["first", "second"], catalog.Campaign.Select(l => l.Id));
        Assert.Equal("Once", catalog.Campaign[0].Lore[0].Text);

        files["campaign/c.json"] = """{ "id": "third", "order": 3, "title": "C", "opponent": "nobody" }""";
        var error = Assert.Throws<InvalidDataException>(() => ContentCatalog.Load(new MemorySource(files)));
        Assert.Contains("third", error.Message);
    }
}
