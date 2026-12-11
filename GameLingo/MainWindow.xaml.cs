using GameLingo.Services;
using GameLingo.Models;
using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace GameLingo
{
    public partial class MainWindow : Window
    {
        // Services
        private readonly MouseTracker _mouseTracker = new();
        private readonly ScreenCaptureService _screenCapture = new();

        readonly TranslationCacheService _translationCache =
        new(capacity: 5000);

        private SqliteTranslationCacheService? _sqliteCache;

        private TextDetectionService? _textDetector;
        private TextRecognitionService? _textRecognizer;

        private AdaptiveDetectionService? _adaptiveDetector;
        private DeepLTranslationService? _translator;

        // Mouse tracking
        private readonly DispatcherTimer _timer = new();
        private readonly Stopwatch _idleTimer = new();

        private MouseTracker.POINT _lastPosition;

        // Application state
        private bool _hasCaptured;
        private bool _isRunning;
        private bool _isCompact;
        private bool _isClosed;

        // Translation cancellation
        private CancellationTokenSource? _translationCts;

        // Development window dimensions
        private double _developmentWidth = 700;
        private double _developmentHeight = 780;

        public MainWindow()
        {
            InitializeComponent();

            InitializeServices();

            _timer.Interval = TimeSpan.FromMilliseconds(50);
            _timer.Tick += UpdateMousePosition;


            StatusText.Text = "Listo para iniciar";

            EnableCompactMode();
        }

        // Initialize OCR and translation services
        private void InitializeServices()
        {
            try
            {
                _sqliteCache = new SqliteTranslationCacheService(
                    capacity: 100000
                );

                Debug.WriteLine("SQLite cache initialized!");

                Debug.WriteLine(
                    $"Database: {_sqliteCache.DatabasePath}"
                );
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"SQLite initialization error: {ex}");
            }
            try
            {
                Debug.WriteLine("Loading detection model...");

                _textDetector = new TextDetectionService();

                Debug.WriteLine("Detection model loaded!");

                _adaptiveDetector = new AdaptiveDetectionService(
                    _screenCapture,
                    _textDetector
                );

                Debug.WriteLine("Adaptive detection initialized!");

                Debug.WriteLine("Loading recognition model...");

                _textRecognizer = new TextRecognitionService();

                Debug.WriteLine("Recognition model loaded!");
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.ToString());

                MessageBox.Show(
                    ex.Message,
                    "OCR Initialization Error"
                );
            }

            string? apiKey =
                Environment.GetEnvironmentVariable("DEEPL_API_KEY");

            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                _translator = new DeepLTranslationService(apiKey);

                Debug.WriteLine("Translation service initialized!");
            }
            else
            {
                Debug.WriteLine("DEEPL_API_KEY not found.");
            }
        }

        // Start or stop GameLingo
        private void StartStopButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_isRunning)
            {
                StopTracking();
            }
            else
            {
                StartTracking();
            }
        }

        private void StartTracking()
        {
            if (_textDetector == null ||
                _textRecognizer == null)
            {
                MessageBox.Show("OCR models are not loaded.");
                return;
            }

            if (_translator == null)
            {
                MessageBox.Show("DeepL API Key not found.");
                return;
            }

            _isRunning = true;
            _hasCaptured = false;

            _lastPosition = _mouseTracker.GetPosition();

            _idleTimer.Restart();
            _timer.Start();

            StartStopButton.Content = "Ⅱ Detener";

            StartStopButton.Background = new SolidColorBrush(
                System.Windows.Media.Color.FromArgb(32, 255, 255, 255)
            );

            StatusIndicator.Fill = new SolidColorBrush(
                System.Windows.Media.Color.FromRgb(74, 222, 128)
            );

            StatusText.Text = "GameLingo activo";

            TranslatedTextBlock.Text =
                "Coloca el cursor sobre un texto japonés...";

            Debug.WriteLine("GameLingo started.");
        }

        private void StopTracking()
        {
            _isRunning = false;
            _hasCaptured = false;

            _timer.Stop();
            _idleTimer.Stop();

            CancelTranslation();

            StartStopButton.Content = "▶ Iniciar";

            StartStopButton.Background = new SolidColorBrush(
                System.Windows.Media.Color.FromArgb(32, 255, 255, 255)
            );

            StatusIndicator.Fill = new SolidColorBrush(
                System.Windows.Media.Color.FromRgb(113, 113, 122)
            );

            StatusText.Text = "GameLingo detenido";

            TranslatedTextBlock.Text = "Presiona Iniciar";
            RecognizedTextBlock.Text = "—";

            CapturePreview.Source = null;
            SelectedTextPreview.Source = null;

            Debug.WriteLine("GameLingo stopped.");
        }

        // Switch between development and compact mode
        private void ModeButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_isCompact)
            {
                EnableDevelopmentMode();
            }
            else
            {
                EnableCompactMode();
            }

            CancelTranslation();

            _hasCaptured = false;
            _lastPosition = _mouseTracker.GetPosition();
            _idleTimer.Restart();
        }


        private void EnableCompactMode()
        {
            if (WindowState == WindowState.Maximized)
                WindowState = WindowState.Normal;

            // Preserve development window dimensions
            if (!_isCompact && Width >= 500)
            {
                _developmentWidth = Width;
                _developmentHeight = Height;
            }

            _isCompact = true;

            DevelopmentPanel.Visibility = Visibility.Collapsed;
            HeaderText.Visibility = Visibility.Collapsed;
            TranslationLabel.Visibility = Visibility.Collapsed;

            RootGrid.Margin = new Thickness(10);

            Grid.SetRow(TranslationPanel, 2);

            TranslationPanel.Margin = new Thickness(0);
            TranslationPanel.Padding = new Thickness(6);
            TranslationPanel.Background = Brushes.Transparent;

            // 80% background opacity
            WindowBorder.Background = new SolidColorBrush(
                System.Windows.Media.Color.FromArgb(204, 24, 24, 27)
            );

            WindowBorder.CornerRadius = new CornerRadius(12);

            MinWidth = 260;
            MinHeight = 120;

            Width = 340;
            Height = 160;

            Topmost = true;

            ModeButton.Content = "⤢";
            ModeButton.ToolTip = "Modo desarrollo";

            TranslatedTextBlock.FontSize = 16;
            TranslatedTextBlock.LineHeight = 23;

            CapturePreview.Source = null;
            SelectedTextPreview.Source = null;

            Debug.WriteLine("Compact mode enabled.");
        }



        private void EnableDevelopmentMode()
        {
            _isCompact = false;

            DevelopmentPanel.Visibility = Visibility.Visible;
            HeaderText.Visibility = Visibility.Visible;
            TranslationLabel.Visibility = Visibility.Visible;

            RootGrid.Margin = new Thickness(20);

            Grid.SetRow(TranslationPanel, 3);

            TranslationPanel.Margin = new Thickness(0, 15, 0, 0);
            TranslationPanel.Padding = new Thickness(15);
            TranslationPanel.MaxHeight = 180;

            WindowBorder.Background = new SolidColorBrush(
                System.Windows.Media.Color.FromRgb(24, 24, 27)
            );

            TranslationPanel.Background = new SolidColorBrush(
                System.Windows.Media.Color.FromRgb(39, 39, 42)
            );

            MinWidth = 320;
            MinHeight = 200;

            Width = _developmentWidth;
            Height = _developmentHeight;

            Topmost = false;

            ModeButton.Content = "⤡";
            ModeButton.ToolTip = "Modo compacto";

            TranslatedTextBlock.FontSize = 20;
            TranslatedTextBlock.LineHeight = 28;

            Debug.WriteLine("Development mode enabled.");
        }


        // Main OCR pipeline

        private async void UpdateMousePosition(
            object? sender,
            EventArgs e)
        {
            if (!_isRunning || _isClosed)
                return;

            var position = _mouseTracker.GetPosition();

            if (!_isCompact)
            {
                PositionText.Text =
                    $"X: {position.X} | Y: {position.Y}";
            }

            bool hasMoved =
                position.X != _lastPosition.X ||
                position.Y != _lastPosition.Y;

            if (hasMoved)
            {
                CancelTranslation();

                _idleTimer.Restart();

                _lastPosition = position;
                _hasCaptured = false;

                StatusText.Text = "Mouse moving...";

                return;
            }

            if (_idleTimer.ElapsedMilliseconds < 300 ||
                _hasCaptured)
            {
                return;
            }

            _hasCaptured = true;

            if (IsCursorOverGameLingo(position))
                return;

            if (_adaptiveDetector == null ||
                _textRecognizer == null)
            {
                return;
            }

            RecognitionResult recognition = RecognitionResult.Empty;
            string recognizedText = string.Empty;
            bool groupRejected = false;
            bool groupTemporary = false;

            try
            {
                var stopwatch = Stopwatch.StartNew();

                using (var detection = _adaptiveDetector.Detect(
                    position.X,
                    position.Y))
                {
                    stopwatch.Stop();

                    var bitmap = detection.Bitmap;
                    var regions = detection.Regions;
                    var selected = detection.SelectedRegion;

                    int localX = detection.LocalX;
                    int localY = detection.LocalY;

                    Debug.WriteLine(
                        $"Final capture: {bitmap.Width}x{bitmap.Height}"
                    );

                    Debug.WriteLine(
                        $"Accepted expansions: {detection.ExpansionCount}"
                    );

                    Debug.WriteLine(
                        $"Total adaptive detection: " +
                        $"{stopwatch.ElapsedMilliseconds} ms"
                    );

                    // Do not recognize text if the cursor moved.
                    var latestPosition = _mouseTracker.GetPosition();

                    if (latestPosition.X != position.X ||
                        latestPosition.Y != position.Y)
                    {
                        _hasCaptured = false;
                        _lastPosition = latestPosition;
                        _idleTimer.Restart();

                        return;
                    }

                    var group = new List<OpenCvSharp.Rect>();

                    if (selected.HasValue)
                    {
                        group = TextGroupService.Group(regions, selected.Value);
                        var groupBounds = TextGroupService.GetBounds(group);

                        if (!_isCompact)
                        {
                            using var preview = TextCropService.Crop(bitmap, groupBounds);
                            SelectedTextPreview.Source = ConvertToBitmapImage(preview);
                        }

                        var groupTimer = Stopwatch.StartNew();
                        var text = new StringBuilder();
                        var characters = new List<CharacterConfidence>();
                        double confidenceSum = 0;
                        double minimumConfidence = 1;
                        int characterCount = 0;
                        bool rejected = false;
                        bool temporary = false;

                        foreach (var column in group)
                        {
                            var cursor = _mouseTracker.GetPosition();
                            if (cursor.X != position.X || cursor.Y != position.Y)
                            {
                                _hasCaptured = false;
                                _lastPosition = cursor;
                                _idleTimer.Restart();
                                return;
                            }

                            using var crop = TextCropService.Crop(bitmap, column);
                            var result = _textRecognizer.RecognizeWithConfidence(crop);
                            var columnQuality = RecognitionQualityService.Evaluate(result);
                            Debug.WriteLine($"[Group OCR] {result.Text} | {result.Confidence:P2} | {columnQuality}");

                            if (result.IsEmpty || result.CharacterCount == 0 ||
                                columnQuality == RecognitionQuality.Rejected)
                            {
                                rejected = true;
                                break;
                            }

                            temporary |= columnQuality == RecognitionQuality.Temporary;
                            text.Append(result.Text.Trim());
                            characters.AddRange(result.Characters);
                            int count = 0;
                            foreach (var character in result.Characters)
                                if (!string.IsNullOrWhiteSpace(character.Character))
                                    count++;
                            confidenceSum += result.Confidence * count;
                            characterCount += count;
                            minimumConfidence = Math.Min(minimumConfidence, result.MinConfidence);
                        }

                        if (!rejected && characterCount > 0)
                        {
                            recognition = new RecognitionResult(
                                text.ToString(), confidenceSum / characterCount,
                                minimumConfidence, characters.AsReadOnly());
                            recognizedText = recognition.Text;
                            groupTemporary = temporary;
                        }
                        else
                        {
                            groupRejected = true;
                        }

                        groupTimer.Stop();
                        Debug.WriteLine($"[Group OCR] Columns: {group.Count} | Time: {groupTimer.ElapsedMilliseconds} ms | Text: {recognizedText}");
                        if (!_isCompact)
                            RecognizedTextBlock.Text = groupRejected ? "Diálogo incompleto o de baja confianza" : recognizedText;
                    }
                    else if (!_isCompact)
                    {
                        SelectedTextPreview.Source = null;
                        RecognizedTextBlock.Text = "—";
                    }

                    // Development preview
                    if (!_isCompact)
                    {
                        using (var graphics =
                            System.Drawing.Graphics.FromImage(bitmap))
                        {
                            using var greenPen =
                                new System.Drawing.Pen(
                                    System.Drawing.Color.LimeGreen,
                                    2
                                );

                            using var redPen =
                                new System.Drawing.Pen(
                                    System.Drawing.Color.Red,
                                    3
                                );

                            foreach (var region in regions)
                            {
                                graphics.DrawRectangle(
                                    greenPen,
                                    region.X,
                                    region.Y,
                                    region.Width,
                                    region.Height
                                );
                            }

                            if (selected.HasValue)
                            {
                                var region = selected.Value;

                                graphics.DrawRectangle(
                                    redPen,
                                    region.X,
                                    region.Y,
                                    region.Width,
                                    region.Height
                                );
                            }

                            if (group.Count > 0)
                            {
                                using var bluePen = new System.Drawing.Pen(System.Drawing.Color.DodgerBlue, 3);
                                var bounds = TextGroupService.GetBounds(group);
                                graphics.DrawRectangle(bluePen, bounds.X, bounds.Y, bounds.Width, bounds.Height);
                            }

                            graphics.FillEllipse(
                                System.Drawing.Brushes.Yellow,
                                localX - 3,
                                localY - 3,
                                6,
                                6
                            );
                        }

                        CapturePreview.Source =
                            ConvertToBitmapImage(bitmap);

                        StatusText.Text =
                            $"Detection: {stopwatch.ElapsedMilliseconds} ms" +
                            $" | Regions: {regions.Count}" +
                            $" | Columns: {group.Count}" +
                            $" | Expansions: {detection.ExpansionCount}";
                    }
                }

                // Verify cursor position again before translation.
                var finalPosition = _mouseTracker.GetPosition();

                if (finalPosition.X != position.X ||
                    finalPosition.Y != position.Y)
                {
                    _hasCaptured = false;
                    _lastPosition = finalPosition;
                    _idleTimer.Restart();

                    return;
                }

                if (groupRejected)
                {
                    StatusText.Text = "Diálogo incompleto o de baja confianza";
                    TranslatedTextBlock.Text = string.Empty;
                    return;
                }

                if (!string.IsNullOrWhiteSpace(recognizedText) &&
                    ContainsJapanese(recognizedText))
                {
                    var quality = RecognitionQualityService.Evaluate(recognition);
                    if (groupTemporary && quality == RecognitionQuality.Persistent)
                        quality = RecognitionQuality.Temporary;

                    Debug.WriteLine(
                        $"[Quality] Average: {recognition.Confidence:P2}" +
                        $" | Minimum: {recognition.MinConfidence:P2}" +
                        $" | Decision: {quality}"
                    );

                    if (quality == RecognitionQuality.Rejected)
                    {
                        StatusText.Text = "OCR de baja confianza";
                        TranslatedTextBlock.Text = string.Empty;
                        return;
                    }

                    await TranslateTextAsync(recognizedText, quality);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.ToString());

                if (!_isClosed && _isRunning)
                {
                    StatusText.Text = ex.Message;
                }
            }
        }


        // Asynchronous translation


        private async Task TranslateTextAsync(
            string text,
            RecognitionQuality quality)
        {
            if (!_isRunning ||
                _isClosed ||
                string.IsNullOrWhiteSpace(text) ||
                quality == RecognitionQuality.Rejected)
            {
                return;
            }

            CancelTranslation();

            const string sourceLanguage = "ja";
            const string targetLanguage = "es";

            var stopwatch = Stopwatch.StartNew();

            // LEVEL 1: RAM CACHE
            if (_translationCache.TryGet(
                text,
                sourceLanguage,
                targetLanguage,
                out string ramTranslation))
            {
                stopwatch.Stop();

                TranslatedTextBlock.Text = ramTranslation;
                StatusText.Text = "RAM Cache HIT";

                Debug.WriteLine($"Original: {text}");
                Debug.WriteLine($"Translation: {ramTranslation}");
                Debug.WriteLine("Translation source: RAM CACHE");

                Debug.WriteLine(
                    $"Cache time: {stopwatch.Elapsed.TotalMilliseconds:F3} ms"
                );

                return;
            }

            var cts = new CancellationTokenSource();
            var token = cts.Token;

            _translationCts = cts;

            try
            {
                // LEVEL 2: SQLITE CACHE
                if (_sqliteCache is { } sqlite)
                {
                    string? sqliteTranslation = null;

                    try
                    {
                        stopwatch.Restart();

                        sqliteTranslation = await Task.Run(() =>
                        {
                            return sqlite.TryGet(
                                text,
                                sourceLanguage,
                                targetLanguage,
                                out string cached
                            ) ? cached : null;
                        }, token);

                        stopwatch.Stop();
                    }
                    catch (Exception ex)
                        when (ex is not OperationCanceledException)
                    {
                        Debug.WriteLine($"SQLite read error: {ex}");
                    }

                    if (token.IsCancellationRequested ||
                        !_isRunning ||
                        _isClosed ||
                        _translationCts != cts)
                    {
                        return;
                    }

                    if (sqliteTranslation != null)
                    {
                        // Promote translation to RAM
                        _translationCache.Set(
                            text,
                            sourceLanguage,
                            targetLanguage,
                            sqliteTranslation
                        );

                        TranslatedTextBlock.Text = sqliteTranslation;
                        StatusText.Text = "SQLite Cache HIT";

                        Debug.WriteLine($"Original: {text}");

                        Debug.WriteLine(
                            $"Translation: {sqliteTranslation}"
                        );

                        Debug.WriteLine("Translation source: SQLITE");

                        Debug.WriteLine(
                            $"SQLite time: {stopwatch.Elapsed.TotalMilliseconds:F3} ms"
                        );

                        return;
                    }
                }

                // LEVEL 3: DEEPL API
                if (_translator == null)
                    return;

                Debug.WriteLine("Cache MISS");

                StatusText.Text = "Translating...";

                stopwatch.Restart();

                string translatedText =
                    await _translator.TranslateAsync(
                        text,
                        sourceLanguage,
                        targetLanguage,
                        token
                    );

                stopwatch.Stop();

                if (token.IsCancellationRequested ||
                    !_isRunning ||
                    _isClosed ||
                    _translationCts != cts)
                {
                    return;
                }

                // Save in RAM
                _translationCache.Set(
                    text,
                    sourceLanguage,
                    targetLanguage,
                    translatedText
                );

                // Display immediately
                TranslatedTextBlock.Text = translatedText;

                StatusText.Text =
                    $"DeepL: {stopwatch.ElapsedMilliseconds} ms";

                Debug.WriteLine($"Original: {text}");
                Debug.WriteLine($"Translation: {translatedText}");
                Debug.WriteLine("Translation source: DEEPL API");

                Debug.WriteLine(
                    $"Translation time: {stopwatch.ElapsedMilliseconds} ms"
                );

                // Save in SQLite without blocking the UI
                if (quality == RecognitionQuality.Persistent &&
                    _sqliteCache is { } database)
                {
                    try
                    {
                        await Task.Run(() =>
                        {
                            database.Set(
                                text,
                                sourceLanguage,
                                targetLanguage,
                                translatedText
                            );
                        });

                        Debug.WriteLine("Translation saved to SQLite.");
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"SQLite write error: {ex}");
                    }
                }
            }
            catch (OperationCanceledException)
                when (token.IsCancellationRequested)
            {
                Debug.WriteLine("Translation cancelled.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Translation error: {ex}");

                if (!_isClosed &&
                    _isRunning &&
                    _translationCts == cts)
                {
                    StatusText.Text = ex.Message;
                    TranslatedTextBlock.Text = "Error de traducción";
                }
            }
            finally
            {
                if (_translationCts == cts)
                    _translationCts = null;

                cts.Dispose();
            }
        }



        private void CancelTranslation()
        {
            var cts = _translationCts;

            _translationCts = null;

            cts?.Cancel();
        }

        // Prevent capturing text from our own window
        private bool IsCursorOverGameLingo(
            MouseTracker.POINT position)
        {
            if (!IsVisible ||
                WindowState == WindowState.Minimized)
            {
                return false;
            }

            var localPosition = PointFromScreen(
                new System.Windows.Point(
                    position.X,
                    position.Y
                )
            );

            return localPosition.X >= 0 &&
                   localPosition.Y >= 0 &&
                   localPosition.X <= ActualWidth &&
                   localPosition.Y <= ActualHeight;
        }

        // Japanese character detection
        private static bool ContainsJapanese(string text)
        {
            foreach (char character in text)
            {
                // Hiragana
                if (character >= '\u3040' &&
                    character <= '\u309F')
                    return true;

                // Katakana
                if (character >= '\u30A0' &&
                    character <= '\u30FF')
                    return true;

                // Kanji
                if (character >= '\u4E00' &&
                    character <= '\u9FFF')
                    return true;

                // Half-width Katakana
                if (character >= '\uFF66' &&
                    character <= '\uFF9F')
                    return true;
            }

            return false;
        }

        // Bitmap conversion for development previews
        private static BitmapImage ConvertToBitmapImage(
            System.Drawing.Bitmap bitmap)
        {
            using var stream = new MemoryStream();

            bitmap.Save(
                stream,
                System.Drawing.Imaging.ImageFormat.Png
            );

            stream.Position = 0;

            var image = new BitmapImage();

            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();

            return image;
        }

        private void WindowDrag_MouseLeftButtonDown(
            object sender,
            MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void MinimizeButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void CloseButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            Close();
        }


        // Release resources
        protected override void OnClosed(EventArgs e)
        {
            _isClosed = true;
            _isRunning = false;

            _timer.Stop();
            _timer.Tick -= UpdateMousePosition;

            _idleTimer.Stop();

            CancelTranslation();

            _textRecognizer?.Dispose();
            _textDetector?.Dispose();

            base.OnClosed(e);
        }
    }
}
