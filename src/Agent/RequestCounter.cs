// Günlük API istek sayacı: ham client'a giden her isteği sayar, günlük limit dolunca isteği göndermeden durdurur.
// Sayı data/api_usage.json dosyasında {date, count} olarak tutulur; gün değişince sıfırlanır.

using System.Text.Json;
using Microsoft.Extensions.AI;

public class DailyLimitReachedException(int limit)
    : Exception($"Daily request limit reached ({limit}). Try again tomorrow or raise LLM_DAILY_LIMIT.");

public class RequestCounter(IChatClient inner, int limit, string path) : DelegatingChatClient(inner)
{
    record Usage(string Date, int Count);
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);   // alan adları: date, count

    public int Count { get; private set; } = Load(path).Count;

    // Not: sadece non-streaming istekler sayılır (agent streaming kullanmaz)
    public override Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var usage = Load(path);               // gün değiştiyse sıfırlanmış olarak gelir
        if (usage.Count >= limit) throw new DailyLimitReachedException(limit);

        // İstek gönderilmeden ÖNCE sayılır (hata alsa bile kota harcanmış olabilir)
        Count = usage.Count + 1;
        File.WriteAllText(path, JsonSerializer.Serialize(new Usage(usage.Date, Count), Json));
        return base.GetResponseAsync(messages, options, cancellationToken);
    }

    static Usage Load(string path)
    {
        var today = DateTime.Now.ToString("yyyy-MM-dd");   // yerel gün
        if (File.Exists(path) && JsonSerializer.Deserialize<Usage>(File.ReadAllText(path), Json) is { } u && u.Date == today)
            return u;
        return new Usage(today, 0);
    }
}
