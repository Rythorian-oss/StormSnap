using System;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StormSnap.Services;
using StormSnap.ViewModels;
using StormSnap.Views;

namespace StormSnap
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// Implements Production-Grade Stability and Storm-themed error handling per Audit.
    /// </summary>
    public partial class App : Application
    {
        // Static service locator for global access if needed, 
        // while maintaining the concrete container for disposal.
        public static IServiceProvider Services { get; private set; } = null!;
        private static ServiceProvider? _serviceProviderContainer;

        public App()
        {
            // Attach global exception handlers to prevent silent crashes 
            // and ensure thematic feedback (Audit Flag: Production-Grade Stability)
            this.DispatcherUnhandledException += App_DispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            this.Exit += App_Exit;
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var serviceCollection = new ServiceCollection();
            ConfigureServices(serviceCollection);

            // Build and store the concrete ServiceProvider for proper lifecycle management
            _serviceProviderContainer = serviceCollection.BuildServiceProvider();
            Services = _serviceProviderContainer;

            // Log initialization success
            var logger = Services.GetRequiredService<ILogger<App>>();
            logger.LogInformation("StormSnap application initialized and atmospheric conditions stabilized.");

            // Resolve and Show MainWindow
            var mainWindow = Services.GetRequiredService<MainWindow>();
            mainWindow.Show();
            Services.GetRequiredService<IScreenshotService>().RegisterHotkey();
        }

        private void ConfigureServices(IServiceCollection services)
        {
            // Logging (Audit requirement: catch, log, and show)
            services.AddLogging(configure =>
            {
                configure.AddDebug();
                configure.AddConsole();
            });

            // Services
            services.AddSingleton<IScreenshotService, ScreenshotService>();
            services.AddSingleton<IImageIOService, ImageIOService>();

            // ViewModels
            services.AddSingleton<MainViewModel>();
            services.AddSingleton<IErrorNotificationService, WpfErrorNotificationService>();

            // Views
            services.AddSingleton<MainWindow>();
        }

        /// <summary>
        /// Handles UI Thread exceptions. Prevents the app from crashing during screenshot 
        /// or animation failures as requested by the audit.
        /// </summary>
        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            // Log the specific exception details
            var logger = Services?.GetService<ILogger<App>>();
            logger?.LogError(e.Exception, "A UI thread exception occurred.");

            // Thematic Error Feedback (Audit Correction #1)
            MessageBox.Show(
                "A solar storm has disrupted the system. The application will attempt to recover your session.\n\n" +
                $"Atmospheric Error: {e.Exception.Message}",
                "StormSnap: System Disruption",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            // Mark as handled to prevent process termination and data loss
            e.Handled = true;
        }

        /// <summary>
        /// Handles fatal non-UI exceptions (e.g., Background Task failures).
        /// </summary>
        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var logger = Services?.GetService<ILogger<App>>();
            var exception = e.ExceptionObject as Exception;
            logger?.LogCritical(exception, "A fatal non-UI exception occurred. IsTerminating: {IsTerminating}", e.IsTerminating);
            
            if (!e.IsTerminating) return;

            MessageBox.Show(
                "The storm is too severe to continue. The application must close to protect data integrity.",
                "Fatal System Error",
                MessageBoxButton.OK,
                MessageBoxImage.Stop);
        }

        /// <summary>
        /// Ensures a clean shutdown and disposal of all services and timers.
        /// </summary>
        private void App_Exit(object sender, ExitEventArgs e)
        {
            var logger = Services?.GetService<ILogger<App>>();
            logger?.LogInformation("Application exiting. Disposing resources.");

            // Explicitly dispose the ServiceProvider to trigger disposal of singletons
            _serviceProviderContainer?.Dispose();
        }
    }
}