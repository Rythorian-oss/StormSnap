using System;
using System.Windows;
using System.Windows.Controls.Primitives;
using SkiaSharp;
using SkiaSharp.Views.Desktop;
using SkiaSharp.Views.WPF;
using StormSnap.ViewModels;

namespace StormSnap.Views
{
    public partial class MainWindow : Window
    {
        // --------------------------------------------------------------------
        // 1️⃣  Static paint instance reused for every frame to reduce GC pressure
        // --------------------------------------------------------------------
        private static readonly SKPaint LightningPaint = new SKPaint
        {
            Color = SKColors.Cyan,          // Matches Storm Theme
            StrokeWidth = 2,
            IsStroke = true,
            IsAntialias = true
        };

        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();

            // --------------------------------------------------------------------
            // 2️⃣  Guard against null ViewModel to avoid NullReferenceException
            // --------------------------------------------------------------------
            DataContext = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

            // --------------------------------------------------------------------
            // 3️⃣  Subscribe to PaintSurface if not already wired in XAML
            // --------------------------------------------------------------------
            // SkiaView.PaintSurface += OnPaintSurface;   // uncomment if event is not wired in XAML
        }

        /// <summary>
        /// SkiaSharp PaintSurface Event Handler
        /// Draws GPU‑accelerated graphics (e.g., Lightning Bolts)
        /// </summary>
        private void OnPaintSurface(object sender, SKPaintSurfaceEventArgs e)
        {
            try
            {
                SKSurface surface = e.Surface;
                SKCanvas canvas = surface.Canvas;

                // --------------------------------------------------------------------
                // 4️⃣  Clear screen with transparency to show WPF background
                // --------------------------------------------------------------------
                canvas.Clear(SKColors.Transparent);

                // --------------------------------------------------------------------
                // 5️⃣  Reuse static paint instance; create path on‑the‑fly
                // --------------------------------------------------------------------
                using var path = new SKPath();
                path.MoveTo(100, 0);
                path.LineTo(120, 100);
                path.LineTo(80, 150);
                path.LineTo(150, 300);

                canvas.DrawPath(path, LightningPaint);
                // No manual Dispose(); the 'using' block handles it
            }
            catch (Exception ex)
            {
                // --------------------------------------------------------------------
                // 6️⃣  Exception handling to prevent UI freeze
                // --------------------------------------------------------------------
                System.Diagnostics.Debug.WriteLine($"Render error: {ex}");
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ResizeGrip_DragDelta(object sender, DragDeltaEventArgs e)
        {
            Width = Math.Max(MinWidth, Width + e.HorizontalChange);
            Height = Math.Max(MinHeight, Height + e.VerticalChange);
        }
    }
}