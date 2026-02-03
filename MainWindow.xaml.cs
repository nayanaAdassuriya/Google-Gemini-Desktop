using Microsoft.Web.WebView2.Core;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace GeminiDesktop
{
    public partial class MainWindow : Window
    {
        private readonly Uri StartUri = new Uri("https://gemini.google.com/app");
        private readonly string LogFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "VisitedUrls.log");
        private readonly HashSet<string> AllowedHosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "gemini.google.com",
            "accounts.google.com",
            "accounts.google.lk",
            "accounts.youtube.com",
            "workspace.google.com",
            "one.google.com",
            "myaccount.google.com"
        };

        public MainWindow()
        {
            InitializeComponent();
        }

        private async void WebView_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await WebView.EnsureCoreWebView2Async();
                WebView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = true;
                WebView.CoreWebView2.Settings.AreDevToolsEnabled = false;
                WebView.CoreWebView2.Settings.IsScriptEnabled = true;
                // Removed IsSpellCheckEnabled as it is not available in this SDK version

                WebView.CoreWebView2.NavigationStarting += WebView_NavigationStarting;
                WebView.CoreWebView2.NewWindowRequested += WebView_NewWindowRequested;
                WebView.CoreWebView2.ContextMenuRequested += CoreWebView2_ContextMenuRequested;
                WebView.CoreWebView2.Navigate(StartUri.ToString());
            }
            catch (Exception ex)
            {
                MessageBox.Show("WebView2 initialization failed: " + ex.Message);
            }
        }

        private void LogUrl(string url)
        {
            try
            {
                File.AppendAllText(LogFilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {url}{Environment.NewLine}");
            }
            catch { }
        }

        private void WebView_NewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            LogUrl(e.Uri);
            if (IsAllowedHost(e.Uri))
            {
                e.Handled = true;
                WebView.CoreWebView2.Navigate(e.Uri); // Open in same WebView
            }
            else
            {
                e.Handled = true;
                try
                {
                    Process.Start(new ProcessStartInfo(e.Uri) { UseShellExecute = true });
                }
                catch { }
            }
        }

        private void WebView_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
        {
            LogUrl(e.Uri);
            if (IsAllowedHost(e.Uri) || e.Uri.Equals(StartUri.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                // Allow navigation in WebView
                return;
            }
            else
            {
                e.Cancel = true;
                try
                {
                    Process.Start(new ProcessStartInfo(e.Uri) { UseShellExecute = true });
                }
                catch { }
            }
        }

        private void CoreWebView2_ContextMenuRequested(object? sender, CoreWebView2ContextMenuRequestedEventArgs e)
        {
            // Show all default context menu items (no filtering)
            // No code needed here unless you want to customize further
        }

        private bool IsAllowedHost(string? url)
        {
            if (string.IsNullOrEmpty(url))
                return false;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
                return false;
            // Only allow exact matches from AllowedHosts
            return AllowedHosts.Contains(uri.Host);
        }
    }
}