using System.Net.Http;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;

namespace SearchEngine
{
    public partial class MainWindow : Window
    {
        private static readonly HttpClient httpClient = CreateClient();

        private static HttpClient CreateClient()
        {
            HttpClient client = new HttpClient();
            client.DefaultRequestHeaders.Add(
                "User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
                "(KHTML, like Gecko) Chrome/124.0 Safari/537.36");
            return client;
        }

        public MainWindow()
        {
            InitializeComponent();
        }

        private async void searchBtn_Click(object sender, RoutedEventArgs e)
        {
            await Search(queryBox.Text);
        }

        private async void queryBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                await Search(queryBox.Text);
            }
        }

        private async Task Search(string query)
        {
            query = query.Trim();
            if (string.IsNullOrEmpty(query))
            {
                MessageBox.Show("Enter a query", "Warning",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            searchBtn.IsEnabled = false;
            resultsPanel.Children.Clear();
            statusLabel.Content = "Searching...";

            try
            {
                string url = "https://html.duckduckgo.com/html/?q=" + Uri.EscapeDataString(query);
                string html = await httpClient.GetStringAsync(url);

                List<SearchResult> results = ParseResults(html);

                if (results.Count == 0)
                {
                    statusLabel.Content = "Nothing found";
                    return;
                }

                foreach (SearchResult r in results)
                {
                    resultsPanel.Children.Add(GenerateCard(r));
                }

                statusLabel.Content = $"Results found: {results.Count}";
            }
            catch (Exception ex)
            {
                statusLabel.Content = "Search error";
                MessageBox.Show(ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                searchBtn.IsEnabled = true;
            }
        }

        private List<SearchResult> ParseResults(string html)
        {
            List<SearchResult> list = new List<SearchResult>();

            MatchCollection links = Regex.Matches(
                html,
                "class=\"result__a\"[^>]*href=\"(?<url>[^\"]+)\"[^>]*>(?<title>.*?)</a>",
                RegexOptions.Singleline);

            MatchCollection snippets = Regex.Matches(
                html,
                "class=\"result__snippet\"[^>]*>(?<text>.*?)</a>",
                RegexOptions.Singleline);

            for (int i = 0; i < links.Count; i++)
            {
                string url = ExtractUrl(links[i].Groups["url"].Value);
                string title = CleanHtml(links[i].Groups["title"].Value);
                if (string.IsNullOrWhiteSpace(title))
                    continue;

                string snippet = i < snippets.Count
                    ? CleanHtml(snippets[i].Groups["text"].Value)
                    : "";

                list.Add(new SearchResult { Title = title, Url = url, Snippet = snippet });
            }

            return list;
        }

        private string ExtractUrl(string raw)
        {
            Match m = Regex.Match(raw, "uddg=(?<u>[^&]+)");
            if (m.Success)
                return Uri.UnescapeDataString(m.Groups["u"].Value);

            if (raw.StartsWith("//"))
                return "https:" + raw;

            return raw;
        }

        private string CleanHtml(string raw)
        {
            string noTags = Regex.Replace(raw, "<.*?>", string.Empty);
            return System.Net.WebUtility.HtmlDecode(noTags).Trim();
        }

        private Border GenerateCard(SearchResult r)
        {
            TextBlock titleBlock = new TextBlock { TextWrapping = TextWrapping.Wrap };
            Hyperlink link = new Hyperlink(new Run(r.Title))
            {
                NavigateUri = new Uri(r.Url),
                FontSize = 18,
                FontWeight = FontWeights.Bold
            };
            link.RequestNavigate += Link_RequestNavigate;
            titleBlock.Inlines.Add(link);

            TextBlock urlBlock = new TextBlock
            {
                Text = r.Url,
                Foreground = new SolidColorBrush(Color.FromRgb(0, 128, 0)),
                FontSize = 12,
                Margin = new Thickness(0, 2, 0, 4),
                TextTrimming = TextTrimming.CharacterEllipsis
            };

            TextBlock snippetBlock = new TextBlock
            {
                Text = r.Snippet,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 14
            };

            StackPanel sp = new StackPanel { Orientation = Orientation.Vertical };
            sp.Children.Add(titleBlock);
            sp.Children.Add(urlBlock);
            sp.Children.Add(snippetBlock);

            return new Border
            {
                BorderThickness = new Thickness(1),
                BorderBrush = new SolidColorBrush(Color.FromRgb(220, 220, 220)),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 10),
                Child = sp
            };
        }

        private void Link_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = e.Uri.AbsoluteUri,
                UseShellExecute = true
            });
            e.Handled = true;
        }
    }

    public class SearchResult
    {
        public string Title { get; set; } = "";
        public string Url { get; set; } = "";
        public string Snippet { get; set; } = "";
    }
}
