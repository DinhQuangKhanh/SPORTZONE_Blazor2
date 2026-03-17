namespace SportZone_Blazor.Services;

public enum ToastType
{
    Success,
    Error,
    Warning,
    Info
}

public class ToastMessage
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Message { get; set; } = string.Empty;
    public ToastType Type { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public interface IToastService
{
    event Action<ToastMessage>? OnShow;
    event Action<string>? OnHide;
    
    void ShowSuccess(string message);
    void ShowError(string message);
    void ShowWarning(string message);
    void ShowInfo(string message);
    void Hide(string id);
}

public class ToastService : IToastService
{
    public event Action<ToastMessage>? OnShow;
    public event Action<string>? OnHide;

    public void ShowSuccess(string message) => Show(message, ToastType.Success);
    public void ShowError(string message) => Show(message, ToastType.Error);
    public void ShowWarning(string message) => Show(message, ToastType.Warning);
    public void ShowInfo(string message) => Show(message, ToastType.Info);

    private void Show(string message, ToastType type)
    {
        var toast = new ToastMessage
        {
            Message = message,
            Type = type
        };
        OnShow?.Invoke(toast);
    }

    public void Hide(string id) => OnHide?.Invoke(id);
}

