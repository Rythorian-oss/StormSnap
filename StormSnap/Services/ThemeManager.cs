using System;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace StormSnap.Services
{
    /// <summary>
    /// Manages application theming and visual effects with thread-safe, 
    /// memory-optimized implementations.
    /// </summary>
    public static class ThemeManager
    {
        // Cached, frozen brush for zero-allocation repeated access
        // Frozen objects are thread-safe and immutable
        private static readonly LinearGradientBrush _stormBackground;

        // Thread-local Random to prevent thread-safety issues and seed correlation
        // Each thread gets its own instance with a unique seed
        private static readonly ThreadLocal<Random> _randomGenerator = new(() =>
        {
            // Use Guid to ensure unique seeds even for threads created simultaneously
            return new Random(Guid.NewGuid().GetHashCode());
        });

        private static Random RandomInstance => _randomGenerator.Value!;

        static ThemeManager()
        {
            // Initialize and freeze the background brush once
            _stormBackground = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Color.FromRgb(0x0A, 0x00, 0x1A), 0.0),
                    new GradientStop(Color.FromRgb(0x2D, 0x00, 0x33), 0.6),
                    new GradientStop(Color.FromRgb(0x1A, 0x1A, 0x2E), 1.0)
                }
            };
            _stormBackground.Freeze(); // Makes it immutable and thread-safe
        }

        /// <summary>
        /// Gets the cached storm background brush.
        /// Thread-safe, zero-allocation access.
        /// </summary>
        public static LinearGradientBrush StormBackground => _stormBackground;

        /// <summary>
        /// Draws a lightning bolt on the canvas with automatic fade-out.
        /// Thread-safe: marshals to UI thread if called from background.
        /// Memory-optimized: uses StreamGeometry and proper cleanup.
        /// </summary>
        public static void DrawLightningBolt(Canvas canvas, double height, double width)
        {
            if (canvas == null) throw new ArgumentNullException(nameof(canvas));
            if (height <= 0 || width <= 0) return;

            // Marshal to UI thread if necessary (prevents cross-thread exceptions)
            if (!canvas.Dispatcher.CheckAccess())
            {
                canvas.Dispatcher.Invoke(() => DrawLightningBolt(canvas, height, width));
                return;
            }

            var path = new Path
            {
                Stroke = new SolidColorBrush(Color.FromArgb(255, 0, 255, 255)),
                StrokeThickness = 1.2,
                Opacity = 0.9,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                // Optimize rendering
                SnapsToDevicePixels = true,
                UseLayoutRounding = true
            };

            // Use StreamGeometry instead of PathGeometry for better performance
            // StreamGeometry is lighter weight and cannot be animated (which we don't need)
            var geometry = new StreamGeometry();
            
            using (var context = geometry.Open())
            {
                double startX = RandomInstance.NextDouble() * width;
                context.BeginFigure(new Point(startX, 0), false, false);

                int segments = RandomInstance.Next(4, 12);
                double stepY = height / segments;
                double currentY = 0;
                double currentX = startX;

                for (int i = 0; i < segments; i++)
                {
                    currentY += stepY * (0.5 + RandomInstance.NextDouble());
                    currentX += (RandomInstance.NextDouble() - 0.5) * 100;
                    
                    // Clamp to canvas bounds
                    currentX = Math.Max(0, Math.Min(width, currentX));
                    currentY = Math.Min(height, currentY);

                    context.LineTo(new Point(currentX, currentY), true, false);
                }
            }
            
            // Freeze geometry for performance (immutable, thread-safe)
            geometry.Freeze();
            path.Data = geometry;

            canvas.Children.Add(path);

            // Create animation
            var fadeAnimation = new DoubleAnimation
            {
                To = 0,
                Duration = TimeSpan.FromMilliseconds(300),
                FillBehavior = FillBehavior.Stop // Important: prevents property from holding animated value
            };

            // Proper cleanup pattern to prevent memory leaks
            EventHandler? completedHandler = null;
            completedHandler = (sender, e) =>
            {
                // Unsubscribe immediately to prevent rooting
                fadeAnimation.Completed -= completedHandler;
                
                // Stop animation explicitly
                path.BeginAnimation(UIElement.OpacityProperty, null);
                
                // Remove from visual tree
                if (canvas.Children.Contains(path))
                {
                    canvas.Children.Remove(path);
                }
                
                // Force layout update to ensure removal
                canvas.UpdateLayout();
            };

            fadeAnimation.Completed += completedHandler;
            path.BeginAnimation(UIElement.OpacityProperty, fadeAnimation);
        }

        /// <summary>
        /// Clears all lightning bolts from the canvas.
        /// Useful for cleanup on window close.
        /// </summary>
        public static void ClearLightningBolts(Canvas canvas)
        {
            if (canvas == null) return;

            if (!canvas.Dispatcher.CheckAccess())
            {
                canvas.Dispatcher.Invoke(() => ClearLightningBolts(canvas));
                return;
            }

            // Remove all Path objects (lightning bolts)
            for (int i = canvas.Children.Count - 1; i >= 0; i--)
            {
                if (canvas.Children[i] is Path path)
                {
                    // Stop any running animations
                    path.BeginAnimation(UIElement.OpacityProperty, null);
                    canvas.Children.RemoveAt(i);
                }
            }
            
            canvas.UpdateLayout();
        }
    }
}   