namespace HabitManager.Web.Services;

public enum NotificationKind { Success, Error }

public record Notification(string Text, NotificationKind Kind)
{
    public string CssClass => Kind == NotificationKind.Success ? "alert-success" : "alert-error";
}

public class NotificationService
{
    public Notification? Current { get; private set; }

    public event Action? Changed;

    public void Success(string text) => Set(new Notification(text, NotificationKind.Success));

    public void Error(string text) => Set(new Notification(text, NotificationKind.Error));

    public void Clear() => Set(null);

    private void Set(Notification? notification)
    {
        Current = notification;
        Changed?.Invoke();
    }
}
