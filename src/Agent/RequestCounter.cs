using System.Text.Json;
using Microsoft.Extensions.AI;
using Research;

public class DailyLimitReachedException(int limit)
    : Exception($"Daily request limit reached ({limit}). Resume on a later day.");

public static class DailyUsage
{
    public record Usage(string Date, int Count);
    static Usage Read(string path)
    {
        string today = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        if (!File.Exists(path)) return new(today,0);
        using var document = JsonDocument.Parse(File.ReadAllBytes(path));
        var root = document.RootElement;
        string? date = root.GetProperty("date").GetString();
        var n = root.GetProperty("count").GetInt32();
        if (n < 0 || !DateOnly.TryParseExact(date,"yyyy-MM-dd",out _) || string.CompareOrdinal(date,today)>0)
            throw new InvalidDataException("Invalid request counter");
        return date==today ? new(today,n) : new(today,0);
    }
    public static int Current(string path)
    {
        using var gate=Files.Lock(path+".lock");
        return Read(path).Count;
    }
    public static int Charge(string path,int limit)
    {
        using var gate=Files.Lock(path+".lock");
        var usage=Read(path);
        if(usage.Count>=limit) throw new DailyLimitReachedException(limit);
        Files.Write(path,usage with {Count=usage.Count+1});
        return usage.Count+1;
    }
}

public class RequestCounter(IChatClient inner,int limit,string path) : DelegatingChatClient(inner)
{
    public int Count {get;private set;} = DailyUsage.Current(path);
    public override Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,ChatOptions? options=null,CancellationToken cancellationToken=default)
    {
        Count=DailyUsage.Charge(path,limit);
        return base.GetResponseAsync(messages,options,cancellationToken);
    }
}
