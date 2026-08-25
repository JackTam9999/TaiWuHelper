using Microsoft.AspNetCore.Mvc;
using TaiWu.Application.CompanionDevelopment;
using TaiWuAPI.Contracts.CompanionDevelopment;
using TaiWuAPI.Localization;

namespace TaiWuAPI.Controllers;

[ApiController]
[Route("api/companion-development")]
public sealed class CompanionDevelopmentController(
    IPlanCompanionDevelopment planCompanionDevelopment) : ControllerBase
{
    [HttpPost("plan")]
    [ProducesResponseType<CompanionDevelopmentApiResponse>(
        StatusCodes.Status200OK)]
    [ProducesResponseType<CompanionDevelopmentApiResponse>(
        StatusCodes.Status206PartialContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status408RequestTimeout)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(
        StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<ProblemDetails>(
        StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CompanionDevelopmentApiResponse>> Plan(
        [FromBody] CompanionDevelopmentApiRequest? request,
        CancellationToken cancellationToken = default)
    {
        if (!Valid(request))
        {
            var language = request is not null
                    && Enum.IsDefined(request.Language)
                ? request.Language
                : CompanionDevelopmentApiLanguage.English;
            return ProblemResult(
                "COMPANION_DEVELOPMENT_REQUEST_INVALID",
                language,
                StatusCodes.Status400BadRequest);
        }

        CompanionDevelopmentPlanningRequest applicationRequest;
        try
        {
            applicationRequest = request!.ToApplication();
        }
        catch (Exception exception)
            when (exception is ArgumentException
                or ArgumentOutOfRangeException)
        {
            return ProblemResult(
                "COMPANION_DEVELOPMENT_REQUEST_INVALID",
                request!.Language,
                StatusCodes.Status400BadRequest);
        }

        var result = await planCompanionDevelopment.ExecuteAsync(
                applicationRequest,
                cancellationToken)
            .ConfigureAwait(false);
        if (result.Plan is not null)
        {
            var response = CompanionDevelopmentResponseMapper.Map(
                result,
                request!.Language);
            return result.Status == CompanionDevelopmentPlanningStatus.Complete
                ? Ok(response)
                : StatusCode(StatusCodes.Status206PartialContent, response);
        }

        return result.Status switch
        {
            CompanionDevelopmentPlanningStatus.InvalidRequest =>
                ProblemResult(result, request!.Language,
                    StatusCodes.Status400BadRequest),
            CompanionDevelopmentPlanningStatus.CandidateNotFound
                or CompanionDevelopmentPlanningStatus.SaveUnavailable =>
                    ProblemResult(result, request!.Language,
                        StatusCodes.Status404NotFound),
            CompanionDevelopmentPlanningStatus.Cancelled =>
                ProblemResult(result, request!.Language,
                    StatusCodes.Status408RequestTimeout),
            CompanionDevelopmentPlanningStatus.ChangedRevision =>
                ProblemResult(result, request!.Language,
                    StatusCodes.Status409Conflict),
            CompanionDevelopmentPlanningStatus.ProfileLimitExceeded
                or CompanionDevelopmentPlanningStatus.UnsupportedObjective
                or CompanionDevelopmentPlanningStatus.UnsupportedSourceVersion
                or CompanionDevelopmentPlanningStatus.StaleRegistry =>
                    ProblemResult(result, request!.Language,
                        StatusCodes.Status422UnprocessableEntity),
            _ => ProblemResult(result, request!.Language,
                StatusCodes.Status500InternalServerError)
        };
    }

    private ObjectResult ProblemResult(
        CompanionDevelopmentPlanningResult result,
        CompanionDevelopmentApiLanguage language,
        int statusCode) => ProblemResult(
        result.FailureIdentity ?? "COMPANION_DEVELOPMENT_PLANNING_FAILED",
        language,
        statusCode);

    private ObjectResult ProblemResult(
        string identity,
        CompanionDevelopmentApiLanguage language,
        int statusCode)
    {
        var problem = new ProblemDetails
        {
            Type = "urn:taiwu-helper:companion-development:"
                + identity.ToLowerInvariant().Replace('_', '-'),
            Status = statusCode,
            Title = "Companion development planning result",
            Detail = CompanionDevelopmentApiText.Failure(language, identity)
        };
        problem.Extensions["code"] = identity;
        return StatusCode(statusCode, problem);
    }

    private static bool Valid(CompanionDevelopmentApiRequest? request)
    {
        if (request is null
            || request.CharacterId <= 0
            || !ValidStable(request.CandidateSourceIdentity, 160)
            || !ValidStable(request.CandidateSourceVersion, 40)
            || !ValidStable(request.ObjectiveIdentity, 160)
            || !ValidStable(request.ObjectiveVersion, 40)
            || !ValidToken(request.RegistryIdentity, 160)
            || !ValidStable(request.RegistryVersion, 40)
            || !Enum.IsDefined(request.DisciplineDomain)
            || request.DisciplineDomain
                != CompanionDevelopmentApiDisciplineDomain.Martial
            || request.DisciplineType is < 0 or > 13
            || !Enum.IsDefined(request.Language)
            || !Valid(request.Bounds)
            || request.ComparisonObjective is not null
                && !Valid(request.ComparisonObjective))
        {
            return false;
        }

        return request.ComparisonObjective is null
            || !SameObjective(request.Objective(), request.ComparisonObjective);
    }

    private static bool Valid(CompanionDevelopmentApiObjectiveRequest request) =>
        ValidStable(request.Identity, 160)
        && ValidStable(request.Version, 40)
        && Enum.IsDefined(request.DisciplineDomain)
        && request.DisciplineDomain
            == CompanionDevelopmentApiDisciplineDomain.Martial
        && request.DisciplineType is >= 0 and <= 13;

    private static bool Valid(CompanionDevelopmentApiBoundsRequest? bounds) =>
        bounds is not null
        && bounds.MaximumOpportunityEvaluations is >= 0 and <= 256
        && bounds.MaximumPhases is >= 0 and <= 32
        && bounds.MaximumSteps is >= 0 and <= 256
        && bounds.MaximumExploredCombinations is >= 0 and <= 65_536
        && bounds.MaximumRetainedAlternatives is >= 0 and <= 256
        && bounds.MaximumElapsedMilliseconds is >= 1 and <= 30_000;

    private static bool SameObjective(
        CompanionDevelopmentApiObjectiveRequest first,
        CompanionDevelopmentApiObjectiveRequest second) =>
        string.Equals(first.Identity.Trim(), second.Identity.Trim(),
            StringComparison.Ordinal)
        && string.Equals(first.Version.Trim(), second.Version.Trim(),
            StringComparison.Ordinal)
        && first.DisciplineDomain == second.DisciplineDomain
        && first.DisciplineType == second.DisciplineType
        && first.MinimumValue == second.MinimumValue;

    private static bool ValidStable(string? value, int maximumLength) =>
        !string.IsNullOrWhiteSpace(value)
        && value.Trim().Length <= maximumLength
        && value.IndexOfAny(['|', '/', '\\', '\r', '\n']) < 0;

    private static bool ValidToken(string? value, int maximumLength) =>
        ValidStable(value, maximumLength)
        && value!.Trim().All(character => character is >= 'A' and <= 'Z'
            or >= '0' and <= '9'
            or '_'
            or '-'
            or '.'
            or '+'
            or ':');
}
