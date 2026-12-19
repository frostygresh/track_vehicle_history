using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Track_Vechicle_History.Services;

namespace Track_Vechicle_History.Controls
{
    /// <summary>
    /// Displays the GNU General Public License v3.0 notice and full license text.
    /// Supports both mandatory first-run acceptance mode (requiring the user to check the agreement box
    /// before continuing) and read-only viewing mode from Settings.
    /// </summary>
    public sealed partial class LicenseAgreementDialog : ContentDialog
    {
        private readonly bool _requireAcceptance;

        /// <summary>
        /// Initializes a new instance of <see cref="LicenseAgreementDialog"/>.
        /// </summary>
        /// <param name="requireAcceptance">
        /// When <c>true</c>, shows the acceptance checkbox and disables the primary button until checked;
        /// when <c>false</c>, displays the license in read-only mode with only a Close button.
        /// </param>
        public LicenseAgreementDialog(bool requireAcceptance = true)
        {
            InitializeComponent();
            _requireAcceptance = requireAcceptance;

            ShortNoticeText.Text = LicenseService.ShortGplNotice;
            FullLicenseText.Text = LicenseService.LoadFullLicenseText();

            if (_requireAcceptance)
            {
                // Keep Accept disabled until the user explicitly confirms the checkbox.
                IsPrimaryButtonEnabled = false;
                AcceptLicenseCheckBox.Visibility = Visibility.Visible;
            }
            else
            {
                PrimaryButtonText = string.Empty;
                CloseButtonText = "Close";
                DefaultButton = ContentDialogButton.Close;
                AcceptLicenseCheckBox.Visibility = Visibility.Collapsed;
            }
        }

        /// <summary>Enables or disables the Accept button as the user toggles the agreement checkbox.</summary>
        private void AcceptLicenseCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (_requireAcceptance)
            {
                IsPrimaryButtonEnabled = AcceptLicenseCheckBox.IsChecked == true;
            }
        }
    }
}

