using System.Text;
using System.Windows;
using System.Net.Http;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using DictionaryApp.Models;
using DictionaryApp.Services;

namespace DictionaryApp;

public partial class MainWindow : Window
{
    private const double CollapsedDefinitionsHeight = 92;
    private const double ExpandedDefinitionsHeight = 210;
    private readonly DictionaryLookupService _dictionaryLookupService;
    private readonly WordSuggestionService _wordSuggestionService;
    private IReadOnlyList<DefinitionItem> _allDefinitions = [];
    private bool _showAllDefinitions;
    private bool _isApplyingSuggestion;
    private CancellationTokenSource? _suggestionCts;

    public MainWindow()
    {
        InitializeComponent();

        var httpClient = new HttpClient();
        var cache = new DictionaryCache(TimeSpan.FromMinutes(10));
        _wordSuggestionService = new WordSuggestionService(httpClient);
        _dictionaryLookupService = new DictionaryLookupService(
            new DictionaryApiService(httpClient),
            new MyMemoryTranslationService(httpClient),
            cache);
    }

    private async void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        await PerformSearchAsync();
    }

    private void BindResult(DictionaryLookupResult result)
    {
        PhoneticTextBlock.Text = string.IsNullOrWhiteSpace(result.Phonetic)
            ? "Phonetic not available."
            : result.Phonetic;

        HindiMeaningTextBlock.Text = result.HindiMeaning;
        CacheTextBlock.Text = result.FromCache
            ? $"Cached at {result.CachedAt:hh:mm:ss tt}"
            : $"Saved to cache at {result.CachedAt:hh:mm:ss tt}";

        _allDefinitions = result.Definitions;
        _showAllDefinitions = false;
        UpdateDefinitionsView();
        DefinitionsListBox.MaxHeight = _allDefinitions.Count > 1 ? CollapsedDefinitionsHeight : ExpandedDefinitionsHeight;
        DefinitionsListBox.Opacity = 1;

        SynonymsTextBlock.Text = result.Synonyms.Count == 0
            ? string.Empty
            : $"Synonyms: {string.Join(", ", result.Synonyms)}";
    }

    private async void WordTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isApplyingSuggestion)
        {
            return;
        }

        var query = WordTextBox.Text.Trim();
        _suggestionCts?.Cancel();

        if (query.Length < 2)
        {
            SuggestionPopup.IsOpen = false;
            SuggestionListBox.ItemsSource = null;
            SuggestionListBox.SelectedIndex = -1;
            return;
        }

        var cts = new CancellationTokenSource();
        _suggestionCts = cts;

        try
        {
            await Task.Delay(200, cts.Token);
            var suggestions = await _wordSuggestionService.GetSuggestionsAsync(query, cts.Token);

            if (cts.IsCancellationRequested || !string.Equals(query, WordTextBox.Text.Trim(), StringComparison.Ordinal))
            {
                return;
            }

            SuggestionListBox.ItemsSource = suggestions;
            SuggestionListBox.SelectedIndex = -1;
            SuggestionPopup.IsOpen = suggestions.Count > 0;
        }
        catch (OperationCanceledException)
        {
        }
        catch
        {
            SuggestionPopup.IsOpen = false;
        }
    }

    private async void WordTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if ((e.Key == Key.Down || e.Key == Key.Up) && SuggestionPopup.IsOpen && SuggestionListBox.Items.Count > 0)
        {
            var direction = e.Key == Key.Down ? 1 : -1;
            var nextIndex = SuggestionListBox.SelectedIndex;

            if (nextIndex < 0)
            {
                nextIndex = e.Key == Key.Down ? 0 : SuggestionListBox.Items.Count - 1;
            }
            else
            {
                nextIndex = Math.Max(0, Math.Min(SuggestionListBox.Items.Count - 1, nextIndex + direction));
            }

            SuggestionListBox.SelectedIndex = nextIndex;
            SuggestionListBox.ScrollIntoView(SuggestionListBox.SelectedItem);
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape && SuggestionPopup.IsOpen)
        {
            SuggestionPopup.IsOpen = false;
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Enter)
        {
            SuggestionPopup.IsOpen = false;
            e.Handled = true;
            await PerformSearchAsync();
        }
    }

    private void SuggestionListBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ApplySelectedSuggestion();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape)
        {
            SuggestionPopup.IsOpen = false;
            WordTextBox.Focus();
            e.Handled = true;
        }
    }

    private void SuggestionListBox_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        ApplySelectedSuggestion();
    }

    private void ApplySelectedSuggestion()
    {
        if (SuggestionListBox.SelectedItem is not string suggestion)
        {
            return;
        }

        _isApplyingSuggestion = true;
        WordTextBox.Text = suggestion;
        WordTextBox.CaretIndex = suggestion.Length;
        WordTextBox.Focus();
        SuggestionPopup.IsOpen = false;
        _isApplyingSuggestion = false;
    }

    private void ShowError(string message)
    {
        MessageBox.Show(this, message, "Dictionary App", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void UpdateDefinitionsView()
    {
        var visibleDefinitions = _showAllDefinitions || _allDefinitions.Count <= 1
            ? _allDefinitions
            : _allDefinitions.Take(1).ToList();

        DefinitionsListBox.ItemsSource = visibleDefinitions;
        MoreDefinitionsTextBlock.Visibility = _allDefinitions.Count > 1
            ? Visibility.Visible
            : Visibility.Collapsed;
        MoreDefinitionsTextBlock.Text = _showAllDefinitions ? "Show less" : "Show more";
    }

    private async void MoreDefinitionsTextBlock_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_allDefinitions.Count <= 1)
        {
            return;
        }

        MoreDefinitionsTextBlock.IsHitTestVisible = false;

        try
        {
            if (_showAllDefinitions)
            {
                await AnimateDefinitionsAsync(DefinitionsListBox.ActualHeight, CollapsedDefinitionsHeight, 1, 0.88);
                _showAllDefinitions = false;
                UpdateDefinitionsView();
                DefinitionsListBox.MaxHeight = CollapsedDefinitionsHeight;
                DefinitionsListBox.Opacity = 1;
            }
            else
            {
                _showAllDefinitions = true;
                UpdateDefinitionsView();
                DefinitionsListBox.MaxHeight = CollapsedDefinitionsHeight;
                DefinitionsListBox.UpdateLayout();
                await AnimateDefinitionsAsync(CollapsedDefinitionsHeight, ExpandedDefinitionsHeight, 0.88, 1);
            }
        }
        finally
        {
            MoreDefinitionsTextBlock.IsHitTestVisible = true;
        }
    }

    private Task AnimateDefinitionsAsync(double fromHeight, double toHeight, double fromOpacity, double toOpacity)
    {
        var tcs = new TaskCompletionSource();
        var duration = TimeSpan.FromMilliseconds(220);

        var heightAnimation = new DoubleAnimation
        {
            From = fromHeight,
            To = toHeight,
            Duration = duration,
            EasingFunction = new QuadraticEase
            {
                EasingMode = EasingMode.EaseInOut
            }
        };

        var opacityAnimation = new DoubleAnimation
        {
            From = fromOpacity,
            To = toOpacity,
            Duration = duration
        };

        heightAnimation.Completed += (_, _) =>
        {
            DefinitionsListBox.MaxHeight = toHeight;
            DefinitionsListBox.Opacity = toOpacity;
            tcs.TrySetResult();
        };

        DefinitionsListBox.BeginAnimation(MaxHeightProperty, heightAnimation);
        DefinitionsListBox.BeginAnimation(OpacityProperty, opacityAnimation);
        return tcs.Task;
    }

    private async Task PerformSearchAsync()
    {
        var word = WordTextBox.Text.Trim();
        var email = EmailTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(word))
        {
            ShowError("Please enter a word.");
            return;
        }

        SearchButton.IsEnabled = false;
        SuggestionPopup.IsOpen = false;

        try
        {
            var request = new LookupRequest(word, email);
            var result = await _dictionaryLookupService.LookupAsync(request);
            BindResult(result);
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
        finally
        {
            SearchButton.IsEnabled = true;
        }
    }
}
