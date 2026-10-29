using BlackKnights.Core.Content;
using BlackKnights.Core.Effects;

namespace BlackKnights.Core.Tests;

public class ContentTests
{
    [Fact]
    public void Default_ruleset_loads()
    {
        var rules = TestData.DefaultRules;

        Assert.Equal(21, rules.Target);
        Assert.Equal(20, rules.TickRate);
        Assert.Equal(500, rules.MsToTicks(rules.RoundDurationMs));
    }

    [Fact]
    public void All_knights_load_and_their_effects_exist()
    {
        var knights = ContentLoader.LoadKnights(Path.Combine(TestData.ContentDir, "knights"));
        var registry = EffectRegistry.CreateDefault();

        Assert.Equal(["ace", "diamond", "spyglass"], knights.Select(k => k.Id).Order());
        foreach (var knight in knights) registry.Validate(knight);
    }

    [Fact]
    public void Enemies_and_bots_load_and_every_bot_plays_an_existing_character()
    {
        var registry = EffectRegistry.CreateDefault();
        var enemies = ContentLoader.LoadKnights(Path.Combine(TestData.ContentDir, "enemies"));
        foreach (var enemy in enemies) registry.Validate(enemy);
        var knights = ContentLoader.LoadKnights(Path.Combine(TestData.ContentDir, "knights"));
        var characterIds = knights.Concat(enemies).Select(k => k.Id).ToHashSet();

        var bots = ContentLoader.LoadBots(Path.Combine(TestData.ContentDir, "bots"));

        Assert.Contains(enemies, e => e.Id == "goblin");
        Assert.DoesNotContain(knights, k => k.Id == "goblin"); // the server only loads knights/
        Assert.All(bots, b => Assert.Contains(b.Knight, characterIds));
        Assert.All(knights, k => Assert.Contains(bots, b => b.Knight == k.Id));
    }

    [Fact]
    public void Skills_declare_how_many_cards_they_target()
    {
        var merge = TestData.Knight("diamond").Skills.Single(s => s.Id == "merge");
        var peek = TestData.Knight("spyglass").Skills.Single(s => s.Id == "peek");

        Assert.Equal(2, merge.CardTargets);
        Assert.Equal(0, peek.CardTargets);
        Assert.Equal(2, TestData.NewMatch("diamond").ViewFor(0).You.Skills.Single().CardTargets);
    }

    [Fact]
    public void Unknown_property_is_rejected()
    {
        const string json = """{ "id": "x", "name": "X", "maxHp": 10, "maxHP2": 5 }""";

        Assert.ThrowsAny<System.Text.Json.JsonException>(() => ContentLoader.ParseKnight(json));
    }

    [Fact]
    public void Unknown_effect_fails_validation()
    {
        var knight = ContentLoader.ParseKnight("""{ "id": "x", "name": "X", "maxHp": 10, "skills": [ { "id": "s", "effect": "Nope" } ] }""");

        Assert.Throws<InvalidDataException>(() => EffectRegistry.CreateDefault().Validate(knight));
    }

    [Fact]
    public void Ms_to_ticks_rounds_up()
    {
        var rules = new Ruleset { TickRate = 20 };

        Assert.Equal(0, rules.MsToTicks(0));
        Assert.Equal(1, rules.MsToTicks(1));
        Assert.Equal(20, rules.MsToTicks(1000));
        Assert.Equal(21, rules.MsToTicks(1001));
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(3, 0)]
    [InlineData(4, 1)]
    [InlineData(6, 3)]
    public void Decay_bonus_grows_from_start_round(int round, int expected) =>
        Assert.Equal(expected, new DecayRules { StartRound = 4, ValuePerRound = 1 }.BonusFor(round));
}
