using System.Diagnostics;
using System.Windows.Navigation;

namespace LevelUp.UI.Views;

public partial class DashboardView : System.Windows.Controls.UserControl
{
    public DashboardView() => InitializeComponent();

    private void TodayTaskGuideHyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        e.Handled = true;
    }
}
