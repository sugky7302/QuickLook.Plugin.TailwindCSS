using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using QuickLook.Common.Plugin;

namespace QuickLook.Plugin.TailwindCSS
{
    public class Plugin : IViewer
    {
        private readonly object _initLock = new object();
        private string _tailwindCssPath;
        private const string TailwindHost = "tailwind.local";
        private const string ContentHost = "content.local";

        // 提高優先權以覆蓋內建 HtmlViewer
        public int Priority => int.MaxValue;

        public void Init()
        {
            try
            {
                EnsureTailwindCss();
            }
            catch
            {
                // 靜默忽略初始化失敗，等待 View 時再提示
            }
        }

        public bool CanHandle(string path)
        {
            if (Directory.Exists(path))
                return false;

            var ext = Path.GetExtension(path)?.ToLowerInvariant();
            return ext == ".html" || ext == ".htm" || ext == ".xhtml";
        }

        public void Prepare(string path, ContextObject context)
        {
            // 預設較大的檢視尺寸以便閱讀 HTML
            context.PreferredSize = new Size { Width = 1200, Height = 800 };
            // 顯示在 QuickLook 的標題，並標示使用 TailwindCSS 插件
            context.Title = $"{Path.GetFileName(path)} (TailwindCSS)";
            context.IsBusy = true;
        }

        public void View(string path, ContextObject context)
        {
            EnsureTailwindCss();

            // 建立 WebView2 作為檢視器
            var webView = new WebView2();
            webView.NavigationCompleted += (_, __) => { context.IsBusy = false; };
            webView.NavigationStarting += (_, __) => { context.IsBusy = true; };

            context.ViewerContent = webView;

            InitializeWebViewAsync(webView, path, context);
        }

        private async void InitializeWebViewAsync(WebView2 webView, string path, ContextObject context)
        {
            try
            {
                // 專屬使用者資料夾，避免與其他 WebView2 執行個體互相影響
                var userDataFolder = Path.Combine(Path.GetTempPath(), "QuickLook.Plugin.TailwindCSS", "WebView2");
                Directory.CreateDirectory(userDataFolder);

                var environment = await CoreWebView2Environment.CreateAsync(userDataFolder: userDataFolder);
                await webView.EnsureCoreWebView2Async(environment);

                // 將暫存路徑映射成虛擬主機，避免 file:// 被禁止載入
                if (!string.IsNullOrEmpty(_tailwindCssPath))
                {
                    var cssDir = Path.GetDirectoryName(_tailwindCssPath);
                    if (!string.IsNullOrEmpty(cssDir))
                    {
                        webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                            TailwindHost,
                            cssDir,
                            CoreWebView2HostResourceAccessKind.Allow);
                    }
                }
                // 將 HTML 所在資料夾也映射為虛擬主機，讓同目錄資源 (script/css) 可存取
                var contentDir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(contentDir))
                {
                    webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                        ContentHost,
                        contentDir,
                        CoreWebView2HostResourceAccessKind.Allow);
                }

                // 直接讀檔並插入 Tailwind，避免片段 HTML 無法注入 <head>/<html> 的情況
                var html = File.ReadAllText(path);
                var renderedHtml = BuildHtmlWithTailwind(path, html, _tailwindCssPath);
                webView.NavigateToString(renderedHtml);
            }
            catch (Exception ex)
            {
                // 任何失敗轉為錯誤訊息顯示
                context.IsBusy = false;
                context.ViewerContent = BuildError("Unable to load preview. Please ensure WebView2 runtime is installed.\r\n" + ex.Message);
            }
        }

        // BuildHtmlWithTailwind 讓讀檔後的 HTML 注入 Tailwind CSS
        private static string BuildHtmlWithTailwind(string path, string html, string cssPath)
        {
            var baseHref = $"https://{ContentHost}/";
            var cssLink = !string.IsNullOrEmpty(cssPath)
                ? $"<link rel=\"stylesheet\" href=\"https://{TailwindHost}/tailwind.css\">"
                : string.Empty;
            var baseTag = $"<base href=\"{baseHref}\" />";

            var hasHtmlTag = html.IndexOf("<html", StringComparison.OrdinalIgnoreCase) >= 0;
            var hasHeadTag = html.IndexOf("<head", StringComparison.OrdinalIgnoreCase) >= 0;

            if (hasHtmlTag && hasHeadTag)
            {
                // 在 <head> 後插入 base 與 tailwind
                var builder = new StringBuilder(html);
                var headEnd = html.IndexOf(">", html.IndexOf("<head", StringComparison.OrdinalIgnoreCase), StringComparison.OrdinalIgnoreCase);
                if (headEnd >= 0)
                {
                    builder.Insert(headEnd + 1, baseTag + cssLink);
                    return builder.ToString();
                }
            }

            if (hasHtmlTag)
            {
                // 有 <html> 但沒有 <head>，補一個 head
                var insertPos = html.IndexOf("<html", StringComparison.OrdinalIgnoreCase);
                var headContent = $"<head>{baseTag}{cssLink}</head>";
                var builder = new StringBuilder(html);
                var nextTag = html.IndexOf(">", insertPos, StringComparison.OrdinalIgnoreCase);
                if (nextTag >= 0)
                {
                    builder.Insert(nextTag + 1, headContent);
                    return builder.ToString();
                }
            }

            // 無 <html>，以簡易模板包裹
            var bodyContent = html;
            return $"<!doctype html><html><head>{baseTag}{cssLink}</head><body>{bodyContent}</body></html>";
        }

        private string EnsureTailwindCss()
        {
            if (!string.IsNullOrEmpty(_tailwindCssPath) && File.Exists(_tailwindCssPath))
                return _tailwindCssPath;

            lock (_initLock)
            {
                if (!string.IsNullOrEmpty(_tailwindCssPath) && File.Exists(_tailwindCssPath))
                    return _tailwindCssPath;

                // 從內嵌資源取得 tailwind.css 並寫入暫存路徑
                var assembly = typeof(Plugin).Assembly;
                var resourceName = assembly.GetManifestResourceNames()
                    .FirstOrDefault(n => n.EndsWith("tailwind.css", StringComparison.OrdinalIgnoreCase));

                if (resourceName == null)
                    throw new InvalidOperationException("Embedded tailwind.css not found.");

                var targetDir = Path.Combine(Path.GetTempPath(), "QuickLook.Plugin.TailwindCSS");
                Directory.CreateDirectory(targetDir);
                var targetPath = Path.Combine(targetDir, "tailwind.css");

                using (var stream = assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream == null)
                        throw new InvalidOperationException("Unable to open embedded tailwind.css stream.");

                    using (var file = File.Create(targetPath))
                    {
                        stream.CopyTo(file);
                    }
                }

                _tailwindCssPath = targetPath;
                return _tailwindCssPath;
            }
        }

        private static FrameworkElement BuildError(string message)
        {
            // 簡易錯誤視圖
            return new ScrollViewer
            {
                Padding = new Thickness(12),
                Content = new TextBlock
                {
                    Text = message,
                    TextWrapping = TextWrapping.Wrap
                }
            };
        }

        public void Cleanup()
        {
        }
    }
}
