using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Media;

namespace LevelUp.UI;

public sealed class WeekHeatmapCellVm : INotifyPropertyChanged
{
    private System.Windows.Media.Brush _fill;
    private bool _isSelected;

    public WeekHeatmapCellVm(DateOnly start, System.Windows.Media.Brush fill, string toolTip, Action<WeekHeatmapCellVm> onSelect)
    {
        Start = start;
        _fill = fill;
        ToolTip = toolTip;
        SelectCommand = new RelayCommand(() => onSelect(this));
    }

    public DateOnly Start { get; }
    public string ToolTip { get; }

    public System.Windows.Media.Brush Fill
    {
        get => _fill;
        set { _fill = value; Changed(); }
    }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
                return;

            _isSelected = value;
            Changed();
        }
    }

    public ICommand SelectCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Changed([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
