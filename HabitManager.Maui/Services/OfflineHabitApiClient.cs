using HabitManager.Shared;

namespace HabitManager.Maui.Services;

// Ietinējs ap īsto klientu (HabitApiClient). Ekrāni runā ar šo klasi.
// Izmaiņas vispirms tiek saglabātas telefonā un likti rindā, tad mēģina sinhronizēt ar serveri.
public class OfflineHabitApiClient : IHabitApiClient
{
    private readonly IHabitApiClient _remote;
    private readonly LocalState _state = LocalStore.Load();
    private readonly SemaphoreSlim _lock = new(1, 1);
    private DateTime _retryAfter = DateTime.MinValue;   // lai pēc neveiksmes negaidītu 5 s taimautu katrā darbībā
    private bool _userReady;                            // true tikai pēc UseUserAsync (pēc pieteikšanās)

    public bool IsOffline { get; private set; }
    public int PendingCount => _state.Pending.Count;

    public OfflineHabitApiClient(IHabitApiClient remote)
    {
        _remote = remote;

        // tīkls atgriezies: mēģinām uzreiz
        Connectivity.Current.ConnectivityChanged += async (_, _) =>
        {
            _retryAfter = DateTime.MinValue;
            await SyncSafeAsync();
        };

        // un ik pēc 10 s (serveris var atgriezties arī bez tīkla izmaiņas)
        _ = Task.Run(async () =>
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
            while (await timer.WaitForNextTickAsync())
                await SyncSafeAsync();
        });
    }

    // Jāizsauc pēc pieteikšanās. Ja pieteicies cits lietotājs nekā iepriekš,
    // iztīra vecā lietotāja lokālos datus, lai tie netiktu parādīti un nosūtīti.
    public async Task UseUserAsync(string userId)
    {
        await _lock.WaitAsync();
        try
        {
            if (_state.UserId != userId)
            {
                _state.UserId = userId;
                _state.Habits = new();
                _state.Pending = new();
                _state.IdMap = new();
                LocalStore.Save(_state);
            }

            _userReady = true;
            _retryAfter = DateTime.MinValue;
        }
        finally
        {
            _lock.Release();
        }
    }

    // ---------- lasīšana ----------

    public async Task<List<HabitDto>> GetHabitsAsync(bool includeArchived = false)
    {
        await SyncSafeAsync();
        return await Locked(() => _state.Habits
            .Where(h => includeArchived || !h.IsArchived)
            .OrderBy(h => h.CreatedAt)
            .ToList());
    }

    public async Task<HabitDto> GetHabitAsync(Guid id)
    {
        await SyncSafeAsync();
        return await Locked(() => Find(id));
    }

    // Maui ekrāni šo neizmanto; vēsture ir pieejama tikai ar savienojumu
    public async Task<List<HabitCompletionDto>> GetCompletionsAsync(Guid id)
    {
        await SyncSafeAsync();
        return await _remote.GetCompletionsAsync(Resolve(id));
    }

    // ---------- izmaiņas (vispirms lokāli, tad rindā) ----------

    public async Task<HabitDto> CreateHabitAsync(CreateHabitRequest request)
    {
        var id = await Locked(() =>
        {
            var name = (request.Name ?? "").Trim();
            Validate(name, request.ScheduledDays);

            var habit = new HabitDto
            {
                Id = Guid.NewGuid(),                 // pagaidu id, serveris izdos īsto
                UserId = _state.UserId,
                Name = name,
                Note = request.Note ?? "",
                Status = HabitStatus.Active,
                Frequency = request.Frequency,
                ScheduledDays = request.ScheduledDays,
                CreatedAt = DateTime.Now,
                EditedAt = DateTime.Now
            };
            Refresh(habit);

            _state.Habits.Add(habit);
            Queue(new PendingOp
            {
                Type = OpType.Create,
                HabitId = habit.Id,
                Name = habit.Name,
                Note = habit.Note,
                Frequency = habit.Frequency,
                ScheduledDays = habit.ScheduledDays
            });
            return habit.Id;
        });

        await SyncSafeAsync();
        return await Locked(() => Find(id));
    }

    public async Task<HabitDto> UpdateHabitAsync(Guid id, UpdateHabitRequest request)
    {
        await LockedDo(() =>
        {
            var habit = Find(id);
            if (habit.IsArchived)
                throw new ApiException("An archived habit cannot be edited.");

            var name = (request.Name ?? "").Trim();
            Validate(name, request.ScheduledDays);

            habit.Name = name;
            habit.Note = request.Note ?? "";
            habit.Frequency = request.Frequency;
            habit.ScheduledDays = request.ScheduledDays;
            habit.EditedAt = DateTime.Now;
            Refresh(habit);

            Queue(new PendingOp
            {
                Type = OpType.Update,
                HabitId = habit.Id,
                Name = habit.Name,
                Note = habit.Note,
                Frequency = habit.Frequency,
                ScheduledDays = habit.ScheduledDays
            });
        });

        await SyncSafeAsync();
        return await Locked(() => Find(id));
    }

    public async Task<HabitDto> ArchiveHabitAsync(Guid id)
    {
        await LockedDo(() =>
        {
            var habit = Find(id);
            if (habit.IsArchived) return;

            habit.Status = HabitStatus.Archived;
            habit.EditedAt = DateTime.Now;
            Refresh(habit);
            Queue(new PendingOp { Type = OpType.Archive, HabitId = habit.Id });
        });

        await SyncSafeAsync();
        return await Locked(() => Find(id));
    }

    // Ja tavā interfeisā nav RestoreHabitAsync, izdzēs šo metodi
    public async Task<HabitDto> RestoreHabitAsync(Guid id)
    {
        await LockedDo(() =>
        {
            var habit = Find(id);
            if (!habit.IsArchived) return;

            habit.Status = HabitStatus.Active;
            habit.EditedAt = DateTime.Now;
            Refresh(habit);
            Queue(new PendingOp { Type = OpType.Restore, HabitId = habit.Id });
        });

        await SyncSafeAsync();
        return await Locked(() => Find(id));
    }

    public async Task<HabitCompletionDto> CompleteHabitAsync(Guid id, DateTime? date = null)
    {
        // dienu nofiksējam tagad, lai sinhronizējot vēlāk nebūtu "cita šodiena"
        var day = (date ?? DateTime.Today).Date;

        var completion = await Locked(() =>
        {
            var habit = Find(id);
            if (habit.IsArchived)
                throw new ApiException("An archived habit cannot be marked as completed.");
            if (day > DateTime.Today)
                throw new ApiException("A completion cannot be marked for a future date.");
            if ((habit.ScheduledDays & day.DayOfWeek.ToWeekDays()) == 0)
                throw new ApiException("The habit is not scheduled on this day of the week.");
            if (day == DateTime.Today && habit.IsCompletedToday)
                throw new ApiException("This habit already has a completion on this date.");

            habit.CompletionCount++;
            if (day == DateTime.Today)
                habit.IsCompletedToday = true;
            Refresh(habit);

            Queue(new PendingOp { Type = OpType.Complete, HabitId = habit.Id, Date = day });
            return new HabitCompletionDto { Id = Guid.NewGuid(), HabitId = habit.Id, Date = day };
        });

        await SyncSafeAsync();
        return completion;
    }

    // ---------- sinhronizācija ----------

    private async Task SyncSafeAsync()
    {
        if (!_userReady || DateTime.UtcNow < _retryAfter)
            return;

        await _lock.WaitAsync();
        try
        {
            await SyncCoreAsync();
        }
        catch (ApiUnavailableException)
        {
            IsOffline = true;
            _retryAfter = DateTime.UtcNow.AddSeconds(5);
        }
        catch (ApiException)
        {
            // servera kļūda ielādes laikā: paliekam pie lokālajiem datiem
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task SyncCoreAsync()
    {
        // 1) nosūta lokālās izmaiņas pa vienai, secībā
        while (_state.Pending.Count > 0)
        {
            var op = _state.Pending[0];
            var id = Resolve(op.HabitId);

            try
            {
                switch (op.Type)
                {
                    case OpType.Create:
                    {
                        var created = await _remote.CreateHabitAsync(new CreateHabitRequest
                        {
                            Name = op.Name,
                            Note = op.Note,
                            Frequency = op.Frequency,
                            ScheduledDays = op.ScheduledDays
                        });
                        _state.IdMap[op.HabitId] = created.Id;
                        break;
                    }
                    case OpType.Update:
                        await _remote.UpdateHabitAsync(id, new UpdateHabitRequest
                        {
                            Name = op.Name,
                            Note = op.Note,
                            Frequency = op.Frequency,
                            ScheduledDays = op.ScheduledDays
                        });
                        break;
                    case OpType.Archive:
                        await _remote.ArchiveHabitAsync(id);
                        break;
                    case OpType.Restore:
                        await _remote.RestoreHabitAsync(id);
                        break;
                    case OpType.Complete:
                        await _remote.CompleteHabitAsync(id, op.Date);
                        break;
                }
            }
            catch (ApiUnavailableException)
            {
                throw;   // nav savienojuma: darbība paliek rindā
            }
            catch (ApiException)
            {
                // serveris darbību noraidīja (konflikts): serveris uzvar, darbību atmetam
            }

            _state.Pending.RemoveAt(0);
            LocalStore.Save(_state);
        }

        // 2) rinda tukša: paņemam serveru stāvokli (tur veiktās izmaiņas)
        _state.Habits = await _remote.GetHabitsAsync(includeArchived: true);
        LocalStore.Save(_state);
        IsOffline = false;
    }

    // ---------- palīgmetodes ----------

    private Guid Resolve(Guid id)
        => _state.IdMap.TryGetValue(id, out var real) ? real : id;

    private HabitDto Find(Guid id)
    {
        id = Resolve(id);
        return _state.Habits.FirstOrDefault(h => h.Id == id)
            ?? throw new ApiException("Habit not found.");
    }

    private void Queue(PendingOp op)
    {
        _state.Pending.Add(op);
        LocalStore.Save(_state);
    }

    // Serveris šos laukus aprēķina pats; bez servera tos pārrēķinām šeit
    private static void Refresh(HabitDto habit)
    {
        var today = DateTime.Today;
        habit.IsScheduledToday = (habit.ScheduledDays & today.DayOfWeek.ToWeekDays()) != 0;
        habit.CanCompleteToday = habit.IsScheduledToday && !habit.IsCompletedToday && !habit.IsArchived;
    }

    private static void Validate(string name, WeekDays days)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ApiException("The habit name must not be empty.");
        if (name.Length > 100)
            throw new ApiException("The name must not exceed 100 characters.");
        if (days == WeekDays.None)
            throw new ApiException("Select at least one day of the week.");
    }

    private async Task<T> Locked<T>(Func<T> action)
    {
        await _lock.WaitAsync();
        try { return action(); }
        finally { _lock.Release(); }
    }

    private async Task LockedDo(Action action)
    {
        await _lock.WaitAsync();
        try { action(); }
        finally { _lock.Release(); }
    }
}