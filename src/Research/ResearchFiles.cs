using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Research;

public static class Files
{
    public static string Root => Settings.FindRoot();
    public static string At(params string[] parts) => Path.Combine([Root, .. parts]);
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true, NewLine = "\n", Converters = { new JsonStringEnumConverter() },
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };
    public static T Read<T>(string path) => JsonSerializer.Deserialize<T>(File.ReadAllBytes(path), Json)
        ?? throw new InvalidDataException("Empty JSON document: " + Path.GetFileName(path));
    public static string Digest(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    public static string Fingerprint(object value) => Digest(JsonSerializer.Serialize(value, Json));
    public static void Write(string path, object value, bool replace = true)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, value, Json);
                stream.Flush(true);
            }
            File.Move(temp, path, replace);
        }
        finally { File.Delete(temp); }
    }
    public static FileStream Lock(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    }
    public static string Slug(string name) =>
        System.Text.RegularExpressions.Regex.IsMatch(name, @"\A[a-zA-Z0-9_-]{1,60}\z") ? name :
            throw new InvalidDataException("Expected a simple identifier.");
}

public record Prompt(string Id, string Version, string Name, string Technique, string Objective,
                     string Hypothesis, string[] History, string Weakness, string[] Parts)
{
    [JsonIgnore] public string Text { get; private set; } = "";
    [JsonIgnore] public string Hash => Files.Digest(Text);
    public static Dictionary<string, Prompt> Load()
    {
        string dir = Files.At("research", "prompts");
        var result = new Dictionary<string, Prompt>();
        foreach (var p in Files.Read<Prompt[]>(Path.Combine(dir,"library.json")))
        {
            Files.Slug(p.Id);
            if (new[]{p.Version,p.Name,p.Technique,p.Objective,p.Hypothesis,p.Weakness}.Any(string.IsNullOrWhiteSpace)
                || p.History.Length == 0 || p.Parts.Length == 0 || !result.TryAdd(p.Id,p))
                throw new InvalidDataException("Invalid or duplicate prompt: " + p.Id);
            p.Text = string.Join("\n\n", p.Parts.Select(part =>
            {
                if (Path.GetFileName(part) != part || !part.EndsWith(".txt", StringComparison.Ordinal))
                    throw new InvalidDataException("Invalid prompt part");
                var value = File.ReadAllText(Path.Combine(dir,part));
                if (string.IsNullOrWhiteSpace(value)) throw new InvalidDataException("Empty prompt");
                return value;
            }));
        }
        if (result["P0"].Text != SystemPrompt.Text) throw new InvalidDataException("P0 differs from SE423");
        return result;
    }
}

public static class Dataset
{
    public static string PathFor(string split) => split switch
    {
        "historical" => Files.At("data","transactions.json"),
        "development" or "heldout" => Files.At("research","datasets",split + ".json"),
        _ => throw new InvalidDataException("Unknown split")
    };
    public static void Prepare()
    {
        foreach (var (split,seed) in new[]{("development",42101),("heldout",42102)})
        {
            var all = DataGenerator.Generate(seed);
            foreach (var t in all)
            {
                t.Id = split[..1] + Files.Digest(seed + "-" + t.Id)[..12];
                t.CardId = split[..1] + Files.Digest(seed + "-" + t.CardId)[..12];
            }
            var path = PathFor(split);
            if (File.Exists(path))
            {
                if (Files.Fingerprint(Files.Read<List<Transaction>>(path)) != Files.Fingerprint(all))
                    throw new InvalidDataException("Dataset drift: " + split);
            }
            else Files.Write(path, all, false);
        }
    }
    public static List<Transaction> Load(string split)
    {
        var all = Files.Read<List<Transaction>>(PathFor(split));
        if (all.Count == 0 || all.Any(t => string.IsNullOrWhiteSpace(t.Id) || string.IsNullOrWhiteSpace(t.CardId))
            || all.Select(t => t.Id).Distinct().Count() != all.Count) throw new InvalidDataException("Empty or duplicated dataset");
        return all;
    }
    // Same-time peers have no recorded order. Only include the current transaction at its timestamp.
    public static RuleResult Rules(List<Transaction> all, Transaction t) =>
        new RuleEngine(all.Where(x => x.Timestamp < t.Timestamp || x.Id == t.Id).ToList()).Evaluate(t);
    public static object Input(Transaction t, RuleResult rules) => new
    {
        t.Id,t.CardId,t.Amount,t.Country,t.MerchantCategory,t.Timestamp,rules.TriggeredRules
    };
    public static object Context(List<Transaction> all, Transaction t, RuleResult rules)
    {
        var tools = new FraudTools(all,t);
        return new { transaction = Input(t,rules), history = tools.GetCardHistory(),
            statistics = tools.GetCardStatistics(), countryRisk = tools.GetCountryRisk(t.Country) };
    }
}
