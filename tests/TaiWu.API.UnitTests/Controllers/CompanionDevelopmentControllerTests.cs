using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using NSubstitute;
using TaiWu.Application.CompanionCandidates;
using TaiWu.Application.CompanionDevelopment;
using TaiWu.Domain.CompanionCandidates;
using TaiWu.Domain.CompanionDevelopment;
using TaiWuAPI.Configuration;
using TaiWuAPI.Contracts.CompanionDevelopment;
using TaiWuAPI.Controllers;
using Xunit;

namespace TaiWu.API.UnitTests.Controllers;

public sealed class CompanionDevelopmentControllerTests
{
    [Fact]
    public async Task Complete_gap_response_maps_the_authoritative_read_model()
    {
        var action = await Execute(
            Request(),
            SnapshotRead(Confirmed(40)),
            TestContext.Current.CancellationToken);

        var ok = Assert.IsType<OkObjectResult>(action.Result);
        var response = Assert.IsType<CompanionDevelopmentApiResponse>(ok.Value);
        Assert.Equal(CompanionDevelopmentApiStatus.Complete, response.Status);
        Assert.Null(response.Failure);
        Assert.Equal(response.Fingerprint, response.Fingerprints!.Result);
        Assert.Equal("companion:9", response.Baseline!.CharacterReference);
        Assert.Equal(9, response.Baseline.CharacterId);
        Assert.Equal(
            CompanionDevelopmentApiSnapshotStatus.Complete,
            response.Baseline.SnapshotStatus);
        Assert.Equal(
            CompanionDevelopmentApiPlanOutcome.GapReported,
            response.Readiness!.Outcome);
        Assert.False(response.Readiness.HasVerifiedPlan);
        var gap = Assert.Single(response.Gaps);
        Assert.Equal(
            CompanionDevelopmentApiCurrentEvidenceState.Confirmed,
            gap.CurrentState);
        Assert.Equal((short)40, gap.CurrentValue);
        Assert.Equal((short)50, gap.TargetValue);
        Assert.Equal(10, gap.NumericGap);
        Assert.Equal(
            CompanionDevelopmentApiGapState.PositiveGap,
            gap.GapState);
        Assert.NotEmpty(response.Evidence);
        Assert.NotEmpty(response.Limitations);
        Assert.Empty(response.Opportunities);
        Assert.Empty(response.Phases);
        Assert.Empty(response.Alternatives);
        Assert.Equal(1, response.WorkCounts.SnapshotReads);
        Assert.Equal(1, response.WorkCounts.BaselineConstructions);
        Assert.Equal(1, response.WorkCounts.GapEvaluations);
        Assert.Equal(0, response.Coverage!.EvaluatedOpportunityCount);
        Assert.Equal(2_000, response.Bounds!.MaximumElapsedMilliseconds);
    }

    [Fact]
    public async Task Missing_and_confirmed_zero_are_distinct_public_facts()
    {
        var missing = Response(await Execute(
            Request(),
            SnapshotRead(null),
            TestContext.Current.CancellationToken));
        var zero = Response(await Execute(
            Request(),
            SnapshotRead(Confirmed(0)),
            TestContext.Current.CancellationToken));

        var missingGap = Assert.Single(missing.Gaps);
        Assert.Equal(
            CompanionDevelopmentApiCurrentEvidenceState.Missing,
            missingGap.CurrentState);
        Assert.Null(missingGap.CurrentValue);
        var zeroGap = Assert.Single(zero.Gaps);
        Assert.Equal(
            CompanionDevelopmentApiCurrentEvidenceState.Confirmed,
            zeroGap.CurrentState);
        Assert.Equal((short)0, zeroGap.CurrentValue);
    }

    [Theory]
    [InlineData("INCOMPLETE", CompanionDevelopmentApiStatus.EvidenceIncomplete,
        CompanionDevelopmentApiCurrentEvidenceState.Incomplete)]
    [InlineData("STALE", CompanionDevelopmentApiStatus.StaleEvidence,
        CompanionDevelopmentApiCurrentEvidenceState.Stale)]
    [InlineData("CONFLICTING", CompanionDevelopmentApiStatus.Conflict,
        CompanionDevelopmentApiCurrentEvidenceState.Conflicting)]
    public async Task Authoritative_noncomplete_plans_use_partial_content(
        string state,
        CompanionDevelopmentApiStatus expectedStatus,
        CompanionDevelopmentApiCurrentEvidenceState expectedEvidence)
    {
        var fact = state switch
        {
            "INCOMPLETE" => CandidateProfileFact.Incomplete(
                Capability(),
                new CandidateUnavailableReason(
                    "CURRENT_INCOMPLETE",
                    "Synthetic incomplete fact."),
                []),
            "STALE" => CandidateProfileFact.Stale(
                Capability(),
                CandidateFactValue.Int16(40),
                Provenance("CONFIGURED_SAVE"),
                new CandidateUnavailableReason(
                    "CURRENT_STALE",
                    "Synthetic stale fact."),
                []),
            "CONFLICTING" => Conflicting(),
            _ => throw new InvalidOperationException()
        };

        var action = await Execute(
            Request(),
            SnapshotRead(fact),
            TestContext.Current.CancellationToken);

        var partial = Assert.IsType<ObjectResult>(action.Result);
        Assert.Equal(StatusCodes.Status206PartialContent, partial.StatusCode);
        var response = Assert.IsType<CompanionDevelopmentApiResponse>(
            partial.Value);
        Assert.Equal(expectedStatus, response.Status);
        Assert.Equal(expectedEvidence, Assert.Single(response.Gaps).CurrentState);
        Assert.NotNull(response.Fingerprints);
    }

    [Fact]
    public async Task Bounded_plan_retains_coverage_as_partial_content()
    {
        var workflow = new PlanCompanionDevelopment(
            Reader(SnapshotRead(Confirmed(40))),
            new BuildCompanionDevelopmentBaseline(),
            new AdvancingTimeProvider(TimeSpan.FromSeconds(3)));
        var action = await new CompanionDevelopmentController(workflow).Plan(
            Request(),
            TestContext.Current.CancellationToken);

        var partial = Assert.IsType<ObjectResult>(action.Result);
        Assert.Equal(StatusCodes.Status206PartialContent, partial.StatusCode);
        var response = Assert.IsType<CompanionDevelopmentApiResponse>(
            partial.Value);
        Assert.Equal(CompanionDevelopmentApiStatus.Bounded, response.Status);
        Assert.Equal(
            CompanionDevelopmentApiTerminator.BoundReached,
            response.Coverage!.Terminator);
        Assert.Equal(
            [CompanionDevelopmentApiBoundKind.Elapsed],
            response.Coverage.ReachedBounds);
    }

    [Theory]
    [InlineData(CompanionDevelopmentSnapshotReadStatus.CandidateNotFound,
        CompanionCandidateSnapshotReadStatus.Complete, 404)]
    [InlineData(CompanionDevelopmentSnapshotReadStatus.SaveUnavailable,
        CompanionCandidateSnapshotReadStatus.SaveUnavailable, 404)]
    [InlineData(CompanionDevelopmentSnapshotReadStatus.UnsupportedVersion,
        CompanionCandidateSnapshotReadStatus.UnsupportedVersion, 422)]
    [InlineData(CompanionDevelopmentSnapshotReadStatus.ChangedRevision,
        CompanionCandidateSnapshotReadStatus.ChangedRevision, 409)]
    [InlineData(CompanionDevelopmentSnapshotReadStatus.ReadFailed,
        CompanionCandidateSnapshotReadStatus.ReadFailed, 500)]
    public async Task Source_failures_have_distinct_safe_http_results(
        CompanionDevelopmentSnapshotReadStatus snapshotStatus,
        CompanionCandidateSnapshotReadStatus sourceStatus,
        int expectedStatus)
    {
        var read = CompanionDevelopmentSnapshotReadResult.Failed(
            snapshotStatus,
            sourceStatus,
            "SYNTHETIC_SAFE_FAILURE",
            "Internal source detail that must not cross the boundary.");

        var action = await Execute(
            Request(),
            read,
            TestContext.Current.CancellationToken);

        var problemResult = Assert.IsType<ObjectResult>(action.Result);
        Assert.Equal(expectedStatus, problemResult.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(problemResult.Value);
        Assert.Equal("SYNTHETIC_SAFE_FAILURE", problem.Extensions["code"]);
        Assert.DoesNotContain("Internal source detail", problem.Detail);
    }

    [Fact]
    public async Task Unsupported_objective_stale_registry_and_cancellation_are_distinct()
    {
        var read = SnapshotRead(Confirmed(40));
        var unsupported = await Execute(
            Request(objectiveIdentity: "FOREIGN_OBJECTIVE"),
            read,
            TestContext.Current.CancellationToken);
        var stale = await Execute(
            Request(registryVersion: "0"),
            read,
            TestContext.Current.CancellationToken);
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        var cancelledResult = await Execute(
            Request(),
            read,
            cancelled.Token);

        AssertProblem(unsupported, 422, "DEVELOPMENT_OBJECTIVE_UNSUPPORTED");
        AssertProblem(stale, 422, "DEVELOPMENT_OPPORTUNITY_REGISTRY_STALE");
        AssertProblem(cancelledResult, 408, "DEVELOPMENT_PLANNING_CANCELLED");
    }

    [Fact]
    public async Task Invalid_shape_is_safe_and_does_not_invoke_workflow()
    {
        var workflow = Substitute.For<IPlanCompanionDevelopment>();
        var request = Request(characterId: 0);

        var action = await new CompanionDevelopmentController(workflow).Plan(
            request,
            TestContext.Current.CancellationToken);

        AssertProblem(
            action,
            400,
            "COMPANION_DEVELOPMENT_REQUEST_INVALID");
        await workflow.DidNotReceive().ExecuteAsync(
            Arg.Any<CompanionDevelopmentPlanningRequest>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Localization_changes_labels_not_semantic_fingerprints()
    {
        var result = new PlanCompanionDevelopment(
            Substitute.For<IReadCompanionDevelopmentSnapshot>())
            .ExecuteFromSnapshot(
                Request().ToApplication(),
                SnapshotRead(Confirmed(40)),
                TestContext.Current.CancellationToken);

        var english = CompanionDevelopmentResponseMapper.Map(
            result,
            CompanionDevelopmentApiLanguage.English);
        var chinese = CompanionDevelopmentResponseMapper.Map(
            result,
            CompanionDevelopmentApiLanguage.TraditionalChinese);

        Assert.Equal(english.Fingerprint, chinese.Fingerprint);
        Assert.Equal(english.Fingerprints, chinese.Fingerprints);
        Assert.Equal(
            english.Gaps.Select(item => item.EvidenceReferences),
            chinese.Gaps.Select(item => item.EvidenceReferences));
        Assert.NotEqual(
            english.Readiness!.Explanation,
            chinese.Readiness!.Explanation);
        Assert.NotEqual(
            Assert.Single(english.Gaps).StateLabel,
            Assert.Single(chinese.Gaps).StateLabel);
    }

    [Fact]
    public void Json_is_named_enum_only_and_repeatable_apart_from_elapsed_diagnostic()
    {
        var options = new JsonOptions();
        ApiJsonOptions.Configure(options);
        var json = JsonSerializer.Serialize(Request(),
            options.JsonSerializerOptions);
        Assert.Contains("\"disciplineDomain\":\"Martial\"", json);
        Assert.Contains("\"language\":\"English\"", json);
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<
            CompanionDevelopmentApiRequest>(
                "{\"disciplineDomain\":0}",
                options.JsonSerializerOptions));

        var workflow = new PlanCompanionDevelopment(
            Substitute.For<IReadCompanionDevelopmentSnapshot>());
        var request = Request().ToApplication();
        var snapshot = SnapshotRead(Confirmed(40));
        var firstResult = workflow.ExecuteFromSnapshot(
            request,
            snapshot,
            TestContext.Current.CancellationToken);
        var secondResult = workflow.ExecuteFromSnapshot(
            request,
            snapshot,
            TestContext.Current.CancellationToken);
        var first = WithoutElapsed(CompanionDevelopmentResponseMapper.Map(
            firstResult,
            CompanionDevelopmentApiLanguage.English));
        var second = WithoutElapsed(CompanionDevelopmentResponseMapper.Map(
            secondResult,
            CompanionDevelopmentApiLanguage.English));
        Assert.Equal(
            JsonSerializer.Serialize(first, options.JsonSerializerOptions),
            JsonSerializer.Serialize(second, options.JsonSerializerOptions));
    }

    private static CompanionDevelopmentApiResponse WithoutElapsed(
        CompanionDevelopmentApiResponse response) => response with
        {
            Coverage = response.Coverage! with
            {
                ElapsedMilliseconds = 0
            }
        };

    [Fact]
    public void Public_contract_is_api_owned_path_free_and_has_one_plan_route()
    {
        var contractTypes = typeof(CompanionDevelopmentApiRequest).Assembly
            .GetTypes()
            .Where(type => type.IsPublic
                && type.Namespace
                    == "TaiWuAPI.Contracts.CompanionDevelopment")
            .ToArray();
        Assert.NotEmpty(contractTypes);
        foreach (var type in contractTypes)
        {
            Assert.All(type.GetProperties(), property =>
            {
                Assert.DoesNotContain(property.Name, new[]
                {
                    "Path", "Raw", "Upload", "Screenshot", "Command", "Action"
                });
                Assert.False(ReferencesForbiddenAssembly(property.PropertyType));
            });
            Assert.All(type.GetConstructors().SelectMany(item =>
                item.GetParameters()), parameter =>
                Assert.False(ReferencesForbiddenAssembly(parameter.ParameterType)));
        }

        var methods = typeof(CompanionDevelopmentController).GetMethods(
                BindingFlags.Public
                | BindingFlags.Instance
                | BindingFlags.DeclaredOnly)
            .Where(method => !method.IsSpecialName)
            .ToArray();
        var method = Assert.Single(methods);
        Assert.Equal("Plan", method.Name);
        var post = Assert.Single(method.GetCustomAttributes<HttpPostAttribute>());
        Assert.Equal("plan", post.Template);
        Assert.Empty(method.GetCustomAttributes<HttpGetAttribute>());
    }

    private static bool ReferencesForbiddenAssembly(Type type)
    {
        if (type.IsArray)
        {
            return ReferencesForbiddenAssembly(type.GetElementType()!);
        }

        if (type.IsGenericType
            && type.GetGenericArguments().Any(ReferencesForbiddenAssembly))
        {
            return true;
        }

        var name = type.Assembly.GetName().Name;
        return name is "TaiWu.Domain"
            or "TaiWu.Application"
            or "TaiWu.Infrastructure"
            or "GameData";
    }

    private static async Task<ActionResult<CompanionDevelopmentApiResponse>>
        Execute(
            CompanionDevelopmentApiRequest request,
            CompanionDevelopmentSnapshotReadResult read,
            CancellationToken cancellationToken) =>
        await new CompanionDevelopmentController(
                new PlanCompanionDevelopment(Reader(read)))
            .Plan(request, cancellationToken);

    private static CompanionDevelopmentApiResponse Response(
        ActionResult<CompanionDevelopmentApiResponse> action)
    {
        var result = Assert.IsAssignableFrom<ObjectResult>(action.Result);
        Assert.Contains(result.StatusCode, new int?[]
        {
            StatusCodes.Status200OK,
            StatusCodes.Status206PartialContent
        });
        return Assert.IsType<CompanionDevelopmentApiResponse>(result.Value);
    }

    private static void AssertProblem(
        ActionResult<CompanionDevelopmentApiResponse> action,
        int status,
        string code)
    {
        var result = Assert.IsType<ObjectResult>(action.Result);
        Assert.Equal(status, result.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(result.Value);
        Assert.Equal(code, problem.Extensions["code"]);
    }

    private const string Sha =
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

    private static CompanionDevelopmentApiRequest Request(
        int characterId = 9,
        string objectiveIdentity =
            VerifiedCompanionDevelopmentObjectives
                .MartialBaseAptitudeTargetIdentity,
        string registryVersion =
            VerifiedCompanionDevelopmentOpportunityRegistry.SemanticVersion) =>
        new()
        {
            CharacterId = characterId,
            CandidateSourceIdentity =
                CompanionDevelopmentSnapshot.CandidateSourceRuleIdentity,
            CandidateSourceVersion =
                CompanionDevelopmentSnapshot.CandidateSourceRuleVersion,
            ObjectiveIdentity = objectiveIdentity,
            ObjectiveVersion =
                VerifiedCompanionDevelopmentObjectives.SemanticVersion,
            DisciplineDomain =
                CompanionDevelopmentApiDisciplineDomain.Martial,
            DisciplineType = 0,
            MinimumValue = 50,
            RegistryIdentity =
                VerifiedCompanionDevelopmentOpportunityRegistry.Identity,
            RegistryVersion = registryVersion,
            Bounds = new CompanionDevelopmentApiBoundsRequest()
        };

    private static IReadCompanionDevelopmentSnapshot Reader(
        CompanionDevelopmentSnapshotReadResult result)
    {
        var reader = Substitute.For<IReadCompanionDevelopmentSnapshot>();
        reader.ExecuteAsync(
                Arg.Any<CompanionDevelopmentSnapshotRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(result);
        return reader;
    }

    private static CompanionDevelopmentSnapshotReadResult SnapshotRead(
        CandidateProfileFact? targetFact)
    {
        var versions = Versions();
        var profile = new CandidateProfile(
            new CandidateIdentity(9),
            CandidateUniverseState.Eligible,
            versions,
            targetFact is null ? [] : [targetFact],
            []);
        var source = new CompanionCandidateSnapshot(
            DateTimeOffset.Parse("2026-08-25T10:00:00Z"),
            versions,
            [profile],
            omissions: [],
            warnings: [],
            diagnostics: [],
            displays: []);
        return new BuildCompanionDevelopmentSnapshot().Execute(
            CompanionCandidateSnapshotReadResult.Complete(source),
            new CompanionDevelopmentSnapshotRequest(profile.Identity),
            TestContext.Current.CancellationToken);
    }

    private static CandidateProfileSourceVersions Versions() => new(
        Sha,
        VerifiedCompanionDevelopmentObjectives.SupportedGameDataVersion,
        VerifiedCompanionDevelopmentObjectives.ProfileMappingVersion,
        VerifiedCompanionDevelopmentObjectives.DisciplineCatalogVersion,
        VerifiedCompanionDevelopmentObjectives.FingerprintSchemaVersion);

    private static CandidateProfileFieldIdentity Capability() => new(
        CandidateProfileField.BaseMartialQualification,
        new CandidateDisciplineIdentity(
            CandidateDisciplineDomain.Martial,
            0));

    private static CandidateFactProvenance Provenance(string identity) => new(
        CandidateEvidenceSourceKind.ConfiguredSave,
        identity,
        "1",
        Sha);

    private static CandidateProfileFact Confirmed(short value)
    {
        var provenance = Provenance("CONFIGURED_SAVE");
        return CandidateProfileFact.Confirmed(
            Capability(),
            CandidateFactValue.Int16(value),
            provenance,
            [new CandidateEvidenceReference("CURRENT_FACT", provenance)]);
    }

    private static CandidateProfileFact Conflicting()
    {
        var first = Provenance("FIRST_SOURCE");
        var second = Provenance("SECOND_SOURCE");
        return CandidateProfileFact.Conflicting(
            Capability(),
            [
                new CandidateConflictValue(
                    CandidateFactValue.Int16(40),
                    first,
                    []),
                new CandidateConflictValue(
                    CandidateFactValue.Int16(60),
                    second,
                    [])
            ],
            new CandidateConflictDecision(
                CandidateConflictDecisionKind.Unresolved,
                "NO_PRECEDENCE"),
            []);
    }

    private sealed class AdvancingTimeProvider(TimeSpan step) : TimeProvider
    {
        private long _timestamp;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp()
        {
            var current = _timestamp;
            _timestamp += step.Ticks;
            return current;
        }
    }
}
