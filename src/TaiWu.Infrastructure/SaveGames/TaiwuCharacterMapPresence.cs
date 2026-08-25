using GameData.Domains;
using GameData.Domains.Map;

namespace TaiWu.Infrastructure.SaveGames;

internal static class TaiwuCharacterMapPresence
{
    public static bool IsVerified(int characterId, Location location)
    {
        if (characterId <= 0 || !location.IsValid())
        {
            return false;
        }

        try
        {
            var block = DomainManager.Map.GetBlock(location);
            if (ContainsCharacterOrGroupedBlock(block, characterId))
            {
                return true;
            }

            return ContainsCharacterInRelatedBlock(
                    location.AreaId,
                    block.RootBlockId,
                    location.BlockId,
                    characterId)
                || ContainsCharacterInRelatedBlock(
                    location.AreaId,
                    block.BelongBlockId,
                    location.BlockId,
                    characterId);
        }
        catch (Exception exception)
            when (exception is ArgumentException
                or InvalidOperationException
                or IndexOutOfRangeException
                or KeyNotFoundException
                or NullReferenceException)
        {
            return false;
        }
    }

    internal static bool ContainsCharacterOrGroupedBlock(
        MapBlockData block,
        int characterId)
    {
        ArgumentNullException.ThrowIfNull(block);
        if (ContainsCharacter(block, characterId))
        {
            return true;
        }

        return block.GroupBlockList?.Any(groupedBlock =>
            ContainsCharacter(groupedBlock, characterId)) == true;
    }

    internal static bool ContainsCharacter(
        MapBlockData block,
        int characterId)
    {
        ArgumentNullException.ThrowIfNull(block);
        return ContainsCharacter(
            characterId,
            block.CharacterSet,
            block.InfectedCharacterSet,
            block.FixedCharacterSet,
            block.EnemyCharacterSet);
    }

    internal static bool ContainsCharacter(
        int characterId,
        IReadOnlySet<int>? regularCharacters,
        IReadOnlySet<int>? infectedCharacters,
        IReadOnlySet<int>? fixedCharacters,
        IReadOnlySet<int>? enemyCharacters)
    {
        return regularCharacters?.Contains(characterId) == true
            || infectedCharacters?.Contains(characterId) == true
            || fixedCharacters?.Contains(characterId) == true
            || enemyCharacters?.Contains(characterId) == true;
    }

    private static bool ContainsCharacterInRelatedBlock(
        short areaId,
        short relatedBlockId,
        short sourceBlockId,
        int characterId)
    {
        if (relatedBlockId < 0 || relatedBlockId == sourceBlockId)
        {
            return false;
        }

        var relatedBlock = DomainManager.Map.GetBlock(areaId, relatedBlockId);
        return ContainsCharacterOrGroupedBlock(relatedBlock, characterId);
    }
}
