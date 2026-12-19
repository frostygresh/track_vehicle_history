using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Track_Vechicle_History.Services;
using Windows.System;

namespace Track_Vechicle_History.Controls
{
    /// <summary>
    /// Provides the <see cref="TextProperty"/> attached property for WinUI <see cref="TextBlock"/> controls,
    /// automatically converting embedded HTTP/HTTPS URLs into clickable inline <see cref="Hyperlink"/> runs.
    /// </summary>
    public static class LinkifiedText
    {
        /// <summary>
        /// Attached <see cref="DependencyProperty"/> holding raw text that should be parsed for embedded web URLs.
        /// </summary>
        public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached(
            "Text",
            typeof(string),
            typeof(LinkifiedText),
            new PropertyMetadata(string.Empty, OnTextChanged));

        /// <summary>Gets the raw linkified text bound to <paramref name="obj"/>.</summary>
        public static string GetText(DependencyObject obj) => (string)obj.GetValue(TextProperty);

        /// <summary>Sets the raw linkified text on <paramref name="obj"/>.</summary>
        public static void SetText(DependencyObject obj, string value) => obj.SetValue(TextProperty, value);

        /// <summary>
        /// Rebuilds the target <see cref="TextBlock"/>'s <see cref="TextBlock.Inlines"/> collection whenever
        /// the bound text changes, turning validated URLs into clickable hyperlinks.
        /// </summary>
        private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not TextBlock textBlock)
            {
                return;
            }

            textBlock.Inlines.Clear();
            string? text = e.NewValue as string;
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            foreach (TextSegment segment in UrlLinkParser.Tokenize(text))
            {
                if (segment.Uri is not null)
                {
                    Uri targetUri = segment.Uri;
                    var link = new Hyperlink();
                    link.Inlines.Add(new Run { Text = segment.Text });
                    link.Click += async (_, _) => await OpenWebUriAsync(targetUri);
                    ToolTipService.SetToolTip(link, $"Open {targetUri.AbsoluteUri}");
                    textBlock.Inlines.Add(link);
                }
                else
                {
                    textBlock.Inlines.Add(new Run { Text = segment.Text });
                }
            }
        }

        /// <summary>
        /// Launches a validated HTTP/HTTPS <see cref="Uri"/> in the user's default web browser.
        /// </summary>
        /// <param name="uri">The web URL to open.</param>
        public static async Task OpenWebUriAsync(Uri uri)
        {
            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            {
                return;
            }

            try
            {
                bool launched = await Launcher.LaunchUriAsync(uri);
                if (!launched)
                {
                    Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
                }
            }
            catch (Exception ex)
            {
                App.Garage.Notify("Could Not Open Link", $"Failed to launch {uri.AbsoluteUri}: {ex.Message}", InfoBarSeverity.Error);
            }
        }
    }
}
