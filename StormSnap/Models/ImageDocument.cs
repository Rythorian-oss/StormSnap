using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Windows.Media.Imaging;

namespace StormSnap.Models
{
    /// <summary>
    /// Represents a loaded or captured image document, holding the bitmap data,
    /// its file path, modification state, and an undo history.
    /// All bitmap sources are frozen for cross‑thread safety.
    /// Implements IDisposable to release bitmap resources when no longer needed.
    /// </summary>
    public sealed class ImageDocument : IDisposable, INotifyPropertyChanged
    {
        private readonly Stack<BitmapSource> _undoStack = new Stack<BitmapSource>();
        private BitmapSource? _currentImage;

        /// <summary>
        /// Gets or sets the currently displayed image. Setting this marks the document as modified.
        /// The bitmap is frozen if possible.
        /// </summary>
        public BitmapSource? CurrentImage
        {
            get => _currentImage;
            set
            {
                _currentImage = value;
                if (_currentImage != null && _currentImage.CanFreeze)
                    _currentImage.Freeze();
                IsModified = true;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentImage)));
            }
        }

        /// <summary>
        /// The absolute path of the file associated with this image, or null if it was captured and not yet saved.
        /// </summary>
        public string? FilePath { get; private set; }

        public void SetFilePath(string? filePath)
        {
            if (string.Equals(FilePath, filePath, StringComparison.OrdinalIgnoreCase)) return;
            FilePath = filePath;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FilePath)));
        }

        /// <summary>
        /// Indicates whether the document has unsaved changes.
        /// </summary>
        public bool IsModified
        {
            get => _isModified;
            set
            {
                if (_isModified == value) return;
                _isModified = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsModified)));
            }
        }
        private bool _isModified;

        /// <summary>
        /// Returns true if there is at least one undo state available.
        /// </summary>
        public bool HasUndo => _undoStack.Count > 0;

        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// Initializes a new ImageDocument with the given bitmap and optional file path.
        /// The document is considered modified if no file path is provided.
        /// </summary>
        /// <param name="image">The initial bitmap (must not be null).</param>
        /// <param name="filePath">Path to the file on disk, or null for a new capture.</param>
        public ImageDocument(BitmapSource image, string? filePath = null)
        {
            if (image == null)
                throw new ArgumentNullException(nameof(image));

            CurrentImage = image; // this freezes if possible
            FilePath = filePath;
            IsModified = string.IsNullOrEmpty(filePath);
        }

        /// <summary>
        /// Pushes the current image state onto the undo stack so it can be restored later.
        /// The stack is limited to 20 entries to avoid excessive memory use.
        /// </summary>
        public void PushUndoState()
        {
            if (CurrentImage == null) return;

            // Clone the current source (creates a writable copy)
            var copy = CurrentImage.Clone();
            if (copy.CanFreeze)
                copy.Freeze();

            _undoStack.Push(copy);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasUndo)));

            // Prune excess history
            while (_undoStack.Count > 20)
                _undoStack.Pop();
        }

        /// <summary>
        /// Restores the previous image state from the undo stack, if available.
        /// </summary>
        /// <returns>True if an undo operation was performed; otherwise false.</returns>
        public bool Undo()
        {
            if (!HasUndo) return false;
            CurrentImage = _undoStack.Pop();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasUndo)));
            return true;
        }

        /// <summary>
        /// Releases all bitmap resources and clears the undo stack.
        /// </summary>
        public void Dispose()
        {
            CurrentImage = null;
            _undoStack.Clear();
        }
    }
}