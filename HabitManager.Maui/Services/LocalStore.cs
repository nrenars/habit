using System.Text.Json;
using HabitManager.Shared;

namespace HabitManager.Maui.Services;

// Kādu darbību lietotājs izdarīja bez servera un kura vēl jānosūta
public enum OpType { Create, Update, Archive, Restore, Complete }

public class PendingOp
{
    public OpType Type { get; set; }
    public Guid HabitId { get; set; }            // lokālais (pagaidu) vai servera id
    public DateTime? Date { get; set; }          // Complete: kurai dienai
    public string Name { get; set; } = "";       // Create / Update dati
    public string Note { get; set; } = "";
    public Frequency Frequency { get; set; }
    public WeekDays ScheduledDays { get; set; }
}

// Viss, ko telefons glabā failā
public class LocalState
{
    public string UserId { get; set; } = "";                      // kuram lietotājam pieder šie dati
    public List<HabitDto> Habits { get; set; } = new();           // pēdējais zināmais saraksts
    public List<PendingOp> Pending { get; set; } = new();         // rinda uz sinhronizāciju
    public Dictionary<Guid, Guid> IdMap { get; set; } = new();    // pagaidu id -> servera id
}

public static class LocalStore
{
    private static readonly string FilePath =
        Path.Combine(FileSystem.AppDataDirectory, "habits-local.json");

    public static LocalState Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<LocalState>(File.ReadAllText(FilePath)) ?? new LocalState();
        }
        catch
        {
            // bojāts fails: sākam no tukša stāvokļa
        }

        return new LocalState();
    }

    public static void Save(LocalState state)
        => File.WriteAllText(FilePath, JsonSerializer.Serialize(state));
}