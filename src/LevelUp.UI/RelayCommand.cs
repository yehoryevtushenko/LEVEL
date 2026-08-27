using System.Windows.Input;
namespace LevelUp.UI;
public sealed class RelayCommand(Action execute) : ICommand { public event EventHandler? CanExecuteChanged { add { } remove { } } public bool CanExecute(object? p)=>true; public void Execute(object? p)=>execute(); }
public sealed class RelayCommand<T>(Action<T?> execute) : ICommand where T : class { public event EventHandler? CanExecuteChanged { add { } remove { } } public bool CanExecute(object? p)=>true; public void Execute(object? p)=>execute(p as T); }
