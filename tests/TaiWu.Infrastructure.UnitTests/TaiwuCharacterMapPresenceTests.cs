using TaiWu.Infrastructure.SaveGames;
using Xunit;

namespace TaiWu.Infrastructure.UnitTests;

public sealed class TaiwuCharacterMapPresenceTests
{
    private const int CharacterId = 53412;

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Registration_accepts_all_map_character_rosters(
        int rosterIndex)
    {
        IReadOnlySet<int>?[] rosters = [null, null, null, null];
        rosters[rosterIndex] = new HashSet<int> { CharacterId };

        Assert.True(TaiwuCharacterMapPresence.ContainsCharacter(
            CharacterId,
            rosters[0],
            rosters[1],
            rosters[2],
            rosters[3]));
    }

    [Fact]
    public void Nominal_coordinates_without_roster_membership_are_rejected()
    {
        Assert.False(TaiwuCharacterMapPresence.ContainsCharacter(
            CharacterId,
            regularCharacters: null,
            infectedCharacters: null,
            fixedCharacters: null,
            enemyCharacters: null));
    }
}
