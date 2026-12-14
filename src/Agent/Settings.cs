// Ayarları (API anahtarı, uç nokta, model, günlük limit) önce ortam değişkenlerinden, yoksa proje kökündeki .env dosyasından okur.
// Proje kökünü bulma mantığı da burada durur.

public class Settings
{
    public string ApiKey { get; private set; } = "";
    public string BaseUrl { get; private set; } = "";
    public string Model { get; private set; } = "";
    public int DailyLimit { get; private set; }

    // Ayarlar eksik/hatalıysa anlaşılır bir mesaj yazıp null döner (stack trace yok)
    public static Settings? Load()
    {
        var env = ReadEnvFile();
        string? Get(string key) => Environment.GetEnvironmentVariable(key) is { Length: > 0 } v ? v : env.GetValueOrDefault(key);

        var missing = new[] { "LLM_API_KEY", "LLM_BASE_URL", "LLM_MODEL", "LLM_DAILY_LIMIT" }
            .Where(k => string.IsNullOrWhiteSpace(Get(k))).ToList();
        if (missing.Count > 0)
        {
            Console.WriteLine($"Missing settings: {string.Join(", ", missing)}. Set them as environment variables or in the .env file (see .env.example).");
            return null;
        }
        if (!int.TryParse(Get("LLM_DAILY_LIMIT"), out var limit) || limit < 1)
        {
            Console.WriteLine("LLM_DAILY_LIMIT must be a positive number.");
            return null;
        }
        return new Settings { ApiKey = Get("LLM_API_KEY")!, BaseUrl = Get("LLM_BASE_URL")!, Model = Get("LLM_MODEL")!, DailyLimit = limit };
    }

    // Basit .env ayrıştırıcı: "ANAHTAR=değer" satırları; boş satır ve # yorumları atlanır
    static Dictionary<string, string> ReadEnvFile()
    {
        var result = new Dictionary<string, string>();
        var path = Path.Combine(FindRoot(), ".env");
        if (!File.Exists(path)) return result;

        foreach (var line in File.ReadAllLines(path))
        {
            var text = line.Trim();
            int eq = text.IndexOf('=');
            if (text.StartsWith('#') || eq <= 0) continue;
            result[text[..eq].Trim()] = text[(eq + 1)..].Trim().Trim('"');
        }
        return result;
    }

    // Çalışma klasöründen bağımsız olarak proje kökünü bulur:
    // derleme çıktısından yukarı doğru çıkıp src/FraudAgent.csproj içeren klasörü arar
    public static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "src", "FraudAgent.csproj")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("Project root not found.");
    }
}
