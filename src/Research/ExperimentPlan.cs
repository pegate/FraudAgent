using System.Text.Json;

namespace Research;

public record Design(string Id, string Dataset, string[] Prompts, int Cases, int Repetitions, string[]? CaseIds = null);
public record Condition(string Id, string Version, string Hash);
public record Manifest(Design Design, Condition[] Conditions, string[] Cases, string DatasetHash,
                       string CodeHash, string ProtocolHash, string Model, string Endpoint, int Temperature,
                       int ToolRounds, string[] Tools, string Runtime, int DailyCap);
public record Slot(string Id, string Prompt, int Repetition);
public static class Plan
{
    public const string Model = "nvidia/nemotron-3.5-super-vl-120b-a12b";
    public const string Endpoint = "https://integrate.api.nvidia.com/v1";
    public const int MaxRounds = 6;
    public static Manifest Create(string name, Dictionary<string,Prompt> library)
    {
        var d = Files.Read<Design>(Files.At("research","config",Files.Slug(name)+".json"));
        if (d.Id != name || d.Cases < 1 || d.Repetitions < 1 || d.Prompts.Length == 0 ||
            d.Prompts.Distinct().Count() != d.Prompts.Length) throw new InvalidDataException("Invalid experiment design");
        var all = Dataset.Load(d.Dataset);
        var review = all.Where(t => Dataset.Rules(all,t).Decision == Decision.Review).Select(t=>t.Id).ToHashSet();
        var ids = d.CaseIds ?? review.OrderBy(id=>Files.Digest("SE421-selection-v1/"+id),StringComparer.Ordinal).Take(d.Cases).ToArray();
        if (ids.Length != d.Cases || ids.Distinct().Count()!=ids.Length || ids.Any(id=>!review.Contains(id)))
            throw new InvalidDataException("Invalid case selection");
        var files = Directory.GetFiles(Files.At("src"),"*",SearchOption.AllDirectories)
            .Select(p=>Path.GetRelativePath(Files.Root,p).Replace('\\','/'))
            .Where(p=>!p.Contains("/bin/") && !p.Contains("/obj/") && (p.EndsWith(".cs") || p.EndsWith(".csproj")))
            .Order(StringComparer.Ordinal);
        string code = Files.Fingerprint(files.Select(p=>new[]{p,Files.Digest(File.ReadAllText(Files.At(p)).ReplaceLineEndings("\n"))}).ToArray());
        return new(d,d.Prompts.Select(id=>new Condition(id,library[id].Version,library[id].Hash)).ToArray(),ids,
            Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Dataset.PathFor(d.Dataset)))),
            code,Files.Digest(File.ReadAllText(Files.At("EXPERIMENT_PROTOCOL.md")).ReplaceLineEndings("\n")), Model,Endpoint,0,MaxRounds,
            ["GetCardHistory","GetCardStatistics","GetCountryRisk"],Environment.Version.ToString(),750);
    }
    public static string PathFor(string name) => Files.At("research","frozen",Files.Slug(name)+".json");
    public static void Freeze(Manifest plan)
    {
        string path = PathFor(plan.Design.Id);
        if (File.Exists(path)) Verify(plan);
        else Files.Write(path,plan,false);
    }
    public static void Verify(Manifest plan)
    {
        if (Files.Fingerprint(Files.Read<Manifest>(PathFor(plan.Design.Id))) != Files.Fingerprint(plan))
            throw new InvalidDataException("Frozen condition changed. Use a new experiment ID.");
    }
    public static IEnumerable<Slot> Schedule(Manifest p)
    {
        for (int rep=1; rep<=p.Design.Repetitions; rep++)
            for (int i=0;i<p.Cases.Length;i++)
                for (int j=0;j<p.Conditions.Length;j++)
                    yield return new(p.Cases[i],p.Conditions[(j+i+rep-1)%p.Conditions.Length].Id,rep);
    }
}
