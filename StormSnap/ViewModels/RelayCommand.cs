using System;
using System.Windows.Input;

namespace StormSnap.ViewModels
{
    /// <summary>
    /// A command implementation that delegates execution to a provided Action.
    /// Supports both parameterless and parameterized commands.
    /// Optimized for WPF MVVM patterns with proper CanExecute handling.
    /// </summary>
    public class RelayCommand : ICommand
    {
        private readonly Action<object?> _execute;
        private readonly Predicate<object?>? _canExecute;

        /// <summary>
        /// Creates a new command that can always execute.
        /// </summary>
        public RelayCommand(Action execute) : this(_ => execute(), null) { }

        /// <summary>
        /// Creates a new command with conditional execution.
        /// </summary>
        public RelayCommand(Action<object?> execute, Predicate<object?>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        /// <summary>
        /// Defines the method that determines whether the command can execute.
        /// </summary>
        public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;

        /// <summary>
        /// Defines the method to be called when the command is invoked.
        /// </summary>
        public void Execute(object? parameter) => _execute(parameter);

        /// <summary>
        /// Occurs when changes occur that affect whether or not the command should execute.
        /// Uses CommandManager.RequerySuggested for automatic WPF integration.
        /// </summary>
        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        /// <summary>
        /// Manually raises the CanExecuteChanged event.
        /// Call this when CanExecute conditions change.
        /// </summary>
        public void NotifyCanExecuteChanged() => CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>
    /// A generic command implementation that delegates execution to a provided Action{T}.
    /// </summary>
    public class RelayCommand<T> : ICommand
    {
        private readonly Action<T?> _execute;
        private readonly Predicate<T?>? _canExecute;

        public RelayCommand(Action<T?> execute) : this(execute, null) { }

        public RelayCommand(Action<T?> execute, Predicate<T?>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object? parameter)
        {
            if (parameter == null && default(T) != null)
                return _canExecute?.Invoke(default!) ?? true;

            try
            {
                return _canExecute?.Invoke((T?)parameter!) ?? true;
            }
            catch (InvalidCastException)
            {
                return false;
            }
        }

        public void Execute(object? parameter)
        {
            try
            {
                _execute((T?)parameter!);
            }
            catch (InvalidCastException ex)
            {
                throw new InvalidCastException(
                    $"Cannot execute command: parameter type '{parameter?.GetType().Name}' " +
                    $"is not compatible with expected type '{typeof(T).Name}'.", ex);
            }
        }

        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public void NotifyCanExecuteChanged() => CommandManager.InvalidateRequerySuggested();
    }
}   