// İşlem listesini JSON dosyasına kaydeder ve dosyadan okur.

using System.Text.Json;
using System.Text.Json.Serialization;

public static class TransactionStore
{
    // Girintili JSON; enum'lar sayı yerine metin olarak yazılır
    static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static void Save(List<Transaction> transactions, string path) =>
        File.WriteAllText(path, JsonSerializer.Serialize(transactions, Options));

    public static List<Transaction> Load(string path) =>
        JsonSerializer.Deserialize<List<Transaction>>(File.ReadAllText(path), Options) ?? new();
}
