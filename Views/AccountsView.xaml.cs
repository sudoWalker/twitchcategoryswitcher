using System.Windows.Controls;
using TwitchCategorySwitcher.ViewModels;

namespace TwitchCategorySwitcher.Views;

public partial class AccountsView : System.Windows.Controls.UserControl
{
    public AccountsView() => InitializeComponent();

    private void OnSteamApiKeyChanged(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is AccountsViewModel viewModel && sender is PasswordBox passwordBox
            && !string.IsNullOrEmpty(passwordBox.Password))
        {
            viewModel.State.Settings.SteamWebApiKey = passwordBox.Password;
        }
    }
}
