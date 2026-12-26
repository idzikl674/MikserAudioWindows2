using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using NAudio.CoreAudioApi;

namespace MikserAudioWindows;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _timer;
    private readonly Dictionary<string, AudioSessionControl> _sessions = new();
    private bool _refreshing;

    public MainWindow()
    {
        InitializeComponent();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _timer.Tick += (_, _) => RefreshSessions();
        Loaded += (_, _) => RefreshSessions();
        _timer.Start();
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e) => RefreshSessions();

    private void RefreshSessions()
    {
        if (_refreshing || IsAnySliderBeingDragged())
            return;

        _refreshing = true;
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            DeviceText.Text = $"Urządzenie wyjściowe: {device.FriendlyName}";

            var found = new Dictionary<string, AudioSessionControl>();
            var rows = new List<SessionRow>();

            var sessions = device.AudioSessionManager.Sessions;
            for (int i = 0; i < sessions.Count; i++)
            {
                AudioSessionControl session;
                try { session = sessions[i]; }
                catch { continue; }

                try
                {
                    var session2 = new AudioSessionControl2(session);
                    uint pid = session2.ProcessID;
                    string processName = "Nieznana aplikacja";

                    if (pid > 0)
                    {
                        try
                        {
                            using var process = Process.GetProcessById((int)pid);
                            processName = process.ProcessName;
                        }
                        catch { }
                    }

                    string displayName = string.IsNullOrWhiteSpace(session.DisplayName)
                        ? processName
                        : session.DisplayName;

                    if (string.IsNullOrWhiteSpace(displayName))
                        displayName = processName;

                    string key = session2.SessionInstanceIdentifier;
                    if (string.IsNullOrWhiteSpace(key))
                        key = $"{pid}-{i}";

                    found[key] = session;
                    rows.Add(new SessionRow(
                        key,
                        displayName,
                        processName,
                        Math.Clamp(session.SimpleAudioVolume.Volume, 0f, 1f),
                        session.SimpleAudioVolume.Mute));
                }
                catch
                {
                    // Sesja mogła zakończyć się w trakcie odczytu.
                }
            }

            _sessions.Clear();
            foreach (var pair in found)
                _sessions[pair.Key] = pair.Value;

            SessionsPanel.Children.Clear();

            if (rows.Count == 0)
            {
                SessionsPanel.Children.Add(new TextBlock
                {
                    Text = "Nie wykryto jeszcze żadnych sesji audio. Uruchom dźwięk w aplikacji i kliknij Odśwież.",
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = new SolidColorBrush(Color.FromRgb(174, 180, 192)),
                    Margin = new Thickness(4, 18, 4, 4),
                    FontSize = 14
                });
            }
            else
            {
                foreach (var row in rows.OrderBy(r => r.Name))
                    SessionsPanel.Children.Add(CreateSessionCard(row));
            }

            StatusText.Text = $"Wykryte sesje: {rows.Count}  •  Automatyczne odświeżanie co 3 sekundy";
        }
        catch (Exception ex)
        {
            DeviceText.Text = "Nie udało się odczytać urządzenia audio.";
            StatusText.Text = ex.Message;
        }
        finally
        {
            _refreshing = false;
        }
    }

    private Border CreateSessionCard(SessionRow row)
    {
        var title = new TextBlock
        {
            Text = row.Name,
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = 340
        };

        var process = new TextBlock
        {
            Text = row.ProcessName,
            FontSize = 11,
            Foreground = new SolidColorBrush(Color.FromRgb(145, 153, 167)),
            Margin = new Thickness(0, 3, 0, 0)
        };

        var percent = new TextBlock
        {
            Text = $"{(int)Math.Round(row.Volume * 100)}%",
            Width = 42,
            TextAlignment = TextAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = Brushes.White
        };

        var slider = new Slider
        {
            Minimum = 0,
            Maximum = 100,
            Value = row.Volume * 100,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 8, 0),
            IsMoveToPointEnabled = true
        };

        slider.ValueChanged += (_, e) =>
        {
            percent.Text = $"{(int)Math.Round(e.NewValue)}%";
            if (_sessions.TryGetValue(row.Key, out var session))
            {
                try { session.SimpleAudioVolume.Volume = (float)(e.NewValue / 100.0); }
                catch { }
            }
        };

        var mute = new Button
        {
            Content = row.Muted ? "Włącz" : "Wycisz",
            Width = 66,
            Height = 30,
            Background = new SolidColorBrush(Color.FromRgb(48, 54, 67)),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            Margin = new Thickness(8, 0, 0, 0),
            Tag = row.Key
        };

        mute.Click += (_, _) =>
        {
            if (_sessions.TryGetValue(row.Key, out var session))
            {
                try
                {
                    session.SimpleAudioVolume.Mute = !session.SimpleAudioVolume.Mute;
                    RefreshSessions();
                }
                catch { }
            }
        };

        var top = new DockPanel();
        top.Children.Add(title);
        top.Children.Add(process);

        var controls = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 12, 0, 0) };
        DockPanel.SetDock(percent, Dock.Right);
        DockPanel.SetDock(mute, Dock.Right);
        controls.Children.Add(percent);
        controls.Children.Add(mute);
        controls.Children.Add(slider);

        var content = new StackPanel();
        content.Children.Add(top);
        content.Children.Add(controls);

        return new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(34, 38, 48)),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14),
            Margin = new Thickness(0, 0, 0, 10),
            Child = content
        };
    }

    private bool IsAnySliderBeingDragged()
    {
        return FindVisualChildren<Slider>(SessionsPanel).Any(s => s.IsMouseCaptureWithin);
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T typed)
                yield return typed;

            foreach (var descendant in FindVisualChildren<T>(child))
                yield return descendant;
        }
    }

    private sealed record SessionRow(string Key, string Name, string ProcessName, float Volume, bool Muted);
}
