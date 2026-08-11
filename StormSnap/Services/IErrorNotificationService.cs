namespace StormSnap.Services
{
    /// <summary>
    /// Presents user-facing notifications without coupling view models to WPF dialogs.
    /// </summary>
    public interface IErrorNotificationService
    {
        void Notify(string title, string message);
    }
}