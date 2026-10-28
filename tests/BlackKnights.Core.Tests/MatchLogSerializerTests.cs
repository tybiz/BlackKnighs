using System.Text.Json;
using BlackKnights.Core.Cards;
using BlackKnights.Core.Content;

namespace BlackKnights.Core.Tests;

public class MatchLogSerializerTests
{
    [Theory]
    [InlineData(11UL, 110UL, "spyglass", "diamond")]
    [InlineData(12UL, 120UL, "ace", "diamond")]
    public void Deserialized_log_replays_to_the_same_hash(ulong seed, ulong botSeed, string knight0, string knight1)
    {
        var original = DeterminismTests.PlayRandomGame(seed, botSeed, knight0, knight1, checkpointEvery: 0, out _);

        var bytes = MatchLogSerializer.SerializeToUtf8Bytes(original.Log);
        var replay = MatchReplayer.Replay(MatchLogSerializer.Deserialize(bytes));

        Assert.Equal(original.ComputeHash(), replay.ComputeHash());
        Assert.Equal(original.Log.Commands, replay.Log.Commands);
    }

    [Fact]
    public void Knight_params_survive_the_round_trip()
    {
        var m = TestData.NewMatch("ace", "diamond");

        var log = MatchLogSerializer.Deserialize(MatchLogSerializer.Serialize(m.Log));

        var ace = log.Setup.Knights[0];
        Assert.Equal([1, 2, 10, 11], ace.Passives.Single().Params.GetProperty("values").EnumerateArray().Select(e => e.GetInt32()));
        Assert.Equal("Diamonds", log.Setup.Knights[1].Skills.Single().Params.GetProperty("requiredSuit").GetString());
    }

    [Theory]
    [InlineData("""{"type":"draw"}""")]
    [InlineData("""{"type":"pass"}""")]
    [InlineData("""{"type":"forfeit"}""")]
    [InlineData("""{"type":"play","card":12}""")]
    [InlineData("""{"type":"discard","card":3}""")]
    [InlineData("""{"type":"skill","skillId":"merge","cards":[4,5]}""")]
    public void Commands_use_a_stable_json_shape(string json)
    {
        var command = JsonSerializer.Deserialize<Command>(json, ContentLoader.JsonOptions);

        Assert.Equal(json, JsonSerializer.Serialize(command, ContentLoader.JsonOptions));
    }

    [Fact]
    public void Skill_without_cards_deserializes_to_empty_list()
    {
        var command = JsonSerializer.Deserialize<Command>("""{"type":"skill","skillId":"peek"}""", ContentLoader.JsonOptions);

        Assert.Equal(new UseSkillCommand("peek"), command);
    }

    [Fact]
    public void Card_id_is_a_plain_number() =>
        Assert.Equal("7", JsonSerializer.Serialize(new CardId(7)));

    [Fact]
    public void Unknown_format_version_is_rejected()
    {
        var json = MatchLogSerializer.Serialize(TestData.NewMatch().Log).Replace("\"formatVersion\":1", "\"formatVersion\":99");

        Assert.Throws<InvalidDataException>(() => MatchLogSerializer.Deserialize(json));
    }
}
