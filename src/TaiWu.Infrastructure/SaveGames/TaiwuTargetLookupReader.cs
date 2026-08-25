using GameData.ArchiveData;
using GameData.Domains;
using GameData.Domains.Character;
using System.Reflection;
using TaiWu.Application.Targets;

namespace TaiWu.Infrastructure.SaveGames;

internal sealed class TaiwuTargetLookupReader(
    TaiwuArchiveReadSession readSession,
    TaiwuGameTextResolver textResolver,
    TimeProvider timeProvider) : ITargetLookupReader
{
    public Task<TargetLookupSnapshot> ReadAsync(
        TargetLookupReadRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return readSession.ReadAsync(
            request.SaveFilePath,
            (context, token) => ProjectTargets(
                context,
                textResolver.CreateContext(
                    request.SaveFilePath,
                    request.Language),
                timeProvider.GetUtcNow(),
                token),
            cancellationToken);
    }

    private static TargetLookupSnapshot ProjectTargets(
        TaiwuArchiveReadContext readContext,
        TaiwuGameTextContext text,
        DateTimeOffset capturedAtUtc,
        CancellationToken cancellationToken)
    {
        List<TargetLookupWarning> warnings = [];
        if (readContext.LoadWarning is not null)
        {
            warnings.Add(
                new TargetLookupWarning(
                    readContext.LoadWarning.Code,
                    "The archive reached the expected standalone "
                    + $"event-runtime boundary: {readContext.LoadWarning.Detail}"));
        }

        var taiwuId = DomainManager.Taiwu.GetTaiwuCharId();
        List<TargetLookupEntry> entries = [];
        var unregisteredLocations = 0;
        var index = 0;
        foreach (var (characterId, character) in
                 DomainManager.Character.Characters.OrderBy(pair => pair.Key))
        {
            if (index++ % 128 == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            if (characterId == taiwuId)
            {
                continue;
            }

            if (TryMapCharacter(
                characterId,
                character,
                text,
                entries,
                warnings))
            {
                unregisteredLocations++;
            }
        }

        if (unregisteredLocations > 0)
        {
            warnings.Add(new TargetLookupWarning(
                "TARGET_LOCATION_UNREGISTERED",
                $"{unregisteredLocations} character records retained "
                + "nominal coordinates but were not present in their "
                + "map-block rosters; those locations were treated as "
                + "unavailable."));
        }

        return new TargetLookupSnapshot(
            capturedAtUtc,
            GetGameDataVersion(),
            entries,
            warnings);
    }

    private static bool TryMapCharacter(
        int characterId,
        Character character,
        TaiwuGameTextContext text,
        List<TargetLookupEntry> entries,
        List<TargetLookupWarning> warnings)
    {
        try
        {
            var displayName = text.ResolveCharacterName(character);
            var kind = TargetLookupKind.RegularCharacter;
            int? templateId = null;
            if (string.IsNullOrWhiteSpace(displayName))
            {
                displayName = text.ResolveFixedTemplateCharacterName(character);
                if (!string.IsNullOrWhiteSpace(displayName))
                {
                    kind = TargetLookupKind.StoryCharacter;
                    templateId = character.GetTemplateId();
                }
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                warnings.Add(
                    new TargetLookupWarning(
                        "TARGET_NAME_UNAVAILABLE",
                        $"Character {characterId} was omitted because its "
                        + "display name is unavailable."));
                return false;
            }

            var location = character.GetLocation();
            var isRegisteredAtLocation =
                TaiwuCharacterMapPresence.IsVerified(characterId, location);
            string? locationName = null;
            if (isRegisteredAtLocation)
            {
                try
                {
                    locationName = text.ResolveLocationName(location);
                }
                catch (Exception exception)
                    when (exception is ArgumentException
                        or InvalidOperationException
                        or IndexOutOfRangeException
                        or NullReferenceException)
                {
                    warnings.Add(
                        new TargetLookupWarning(
                            "TARGET_LOCATION_UNAVAILABLE",
                            $"Character {characterId} was retained without a "
                            + "localized location because its map context is "
                            + $"unavailable: {exception.Message}"));
                }
            }

            entries.Add(
                new TargetLookupEntry(
                    characterId,
                    displayName,
                    character.GetCurrAge(),
                    isRegisteredAtLocation ? location.AreaId : -1,
                    isRegisteredAtLocation ? location.BlockId : -1,
                    locationName,
                    kind,
                    templateId,
                    character.GetConsummateLevel()));
            return location.IsValid() && !isRegisteredAtLocation;
        }
        catch (Exception exception)
            when (exception is ArgumentException
                or InvalidOperationException
                or NullReferenceException)
        {
            warnings.Add(
                new TargetLookupWarning(
                    "TARGET_CONTEXT_UNAVAILABLE",
                    $"Character {characterId} was omitted because its "
                    + $"lookup context is unavailable: {exception.Message}"));
            return false;
        }
    }

    private static string? GetGameDataVersion()
    {
        var assembly = typeof(LocalArchiveFile).Assembly;
        var informationalVersion = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;
        return string.IsNullOrWhiteSpace(informationalVersion)
            ? assembly.GetName().Version?.ToString()
            : informationalVersion;
    }
}
