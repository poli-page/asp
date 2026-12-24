using System.Text.Json;
using System.Text.Json.Nodes;

namespace PoliPage.AspNetCore.IntegrationTests.Contract;

/// <summary>
/// The pinned API contract (<c>contract.json</c> of poli-page/api-contract), read from the path
/// in <c>POLI_CONTRACT</c>.
/// Only the <c>kind: "impl"</c> cases are for this library; the <c>sdk</c> cases are the SDK's.
/// </summary>
internal sealed class ContractFile
{
    /// <summary>The contract.json layout this harness reads.</summary>
    public const int FormatVersion = 4;

    private static readonly Lazy<ContractFile> Shared = new(Load);

    private ContractFile(
        string? unavailableReason,
        IReadOnlyList<string> problems,
        IReadOnlyDictionary<string, JsonObject> implCases,
        IReadOnlyList<string> implIds,
        JsonObject? policy)
    {
        UnavailableReason = unavailableReason;
        Problems = problems;
        ImplCases = implCases;
        ImplIds = implIds;
        Policy = policy;
    }

    public static ContractFile Current => Shared.Value;

    /// <summary>Set when the contract cannot be run: why.</summary>
    public string? UnavailableReason { get; }

    /// <summary>What is wrong with the contract file.</summary>
    public IReadOnlyList<string> Problems { get; }

    /// <summary>Every <c>kind: "impl"</c> case, by id.</summary>
    public IReadOnlyDictionary<string, JsonObject> ImplCases { get; }

    /// <summary>The impl case ids, in contract order.</summary>
    public IReadOnlyList<string> ImplIds { get; }

    public JsonObject? Policy { get; }

    private static ContractFile Load()
    {
        var path = Environment.GetEnvironmentVariable("POLI_CONTRACT");
        if (string.IsNullOrEmpty(path))
        {
            return Unavailable(
                "POLI_CONTRACT is not set: set it to the path of the contract.json of the commit "
                + "api-contract.pin names (poli-page/api-contract)");
        }

        JsonObject root;
        try
        {
            root = JsonNode.Parse(File.ReadAllText(path)) as JsonObject
                ?? throw new JsonException("not a JSON object");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return Unavailable($"cannot read the contract at {path}: {ex.Message}");
        }

        if (root["formatVersion"] is not JsonValue version || !version.TryGetValue<int>(out var format))
            return Unavailable($"{path} is not a contract.json: it has no formatVersion");
        if (format != FormatVersion)
        {
            return Unavailable(
                $"contract.json formatVersion {format} is not supported (this harness reads format {FormatVersion}): "
                + "update tests/PoliPage.AspNetCore.IntegrationTests/Contract");
        }

        return FromContract(root);
    }

    private static ContractFile FromContract(JsonObject root)
    {
        var problems = new List<string>();
        var implCases = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
        var implIds = new List<string>();
        var cases = root["cases"] as JsonArray ?? [];
        for (var i = 0; i < cases.Count; i++)
        {
            var item = cases[i] as JsonObject;
            var id = item?["id"] is JsonValue idValue && idValue.TryGetValue<string>(out var s) ? s : null;
            var kind = item?["kind"] is JsonValue kindValue && kindValue.TryGetValue<string>(out var k) ? k : null;
            switch (kind)
            {
                case "sdk":
                    // The SDK's own cases: its repository runs them.
                    break;
                case "impl" when id is not null:
                    if (implCases.TryAdd(id, item!))
                        implIds.Add(id);
                    else
                        problems.Add($"case id {id} appears twice");
                    break;
                default:
                    problems.Add($"cases[{i}] ({id}) has kind \"{kind}\": this harness knows only \"sdk\" and \"impl\"");
                    break;
            }
        }

        if (implIds.Count == 0)
            problems.Add("the contract has no \"impl\" case");

        return new ContractFile(null, problems, implCases, implIds, root["policy"] as JsonObject);
    }

    private static ContractFile Unavailable(string reason)
        => new(
            reason,
            [reason],
            new Dictionary<string, JsonObject>(StringComparer.Ordinal),
            [],
            null);
}
