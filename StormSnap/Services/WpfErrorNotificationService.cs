using System;
using System.Windows;

namespace StormSnap.Services
{
    /// <summary>
    /// WPF implementation of the application notification abstraction.
    /// </summary>
    public sealed class WpfErrorNotificationService : IErrorNotificationService
    {
        public void Notify(string title, string message)
        {
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null || dispatcher.CheckAccess())
            {
                Show(title, message);
                return;
            }

            dispatcher.BeginInvoke(() => Show(title, message));
        }

        private static void Show(string title, string message)
        {
            MessageBox.Show(
                message,
                string.IsNullOrWhiteSpace(title) ? "StormSnap" : title,
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }
}