using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Sotto.Settings;

public partial class ConfirmWindow : Window
{
    public string? ResultText { get; private set; }

    public ConfirmWindow(string title, string body, string ok, bool light, bool prompt = false, string seed = "", Window? owner = null, bool hideFromCapture = false)
    {
        InitializeComponent();
        TitleLabel.Text = title;
        BodyLabel.Text = body;
        OkButton.Content = ok;
        CancelButton.Visibility = ok == "OK" && !prompt ? Visibility.Collapsed : Visibility.Visible;
        if (prompt)
        {
            NameBox.Visibility = Visibility.Visible;
            NameBox.Text = seed;
            Loaded += (_, _) =>
            {
                NameBox.Focus();
                NameBox.SelectAll();
            };
        }

        Apply(light);
        Loaded += (_, _) => AnimateOpen();
        SourceInitialized += (_, _) =>
        {
            var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            int dark = light ? 0 : 1;
            Native.Win32.DwmSetWindowAttribute(hwnd, Native.Win32.DwmwaUseImmersiveDarkMode, ref dark, sizeof(int));
            int corner = Native.Win32.DwmwcpRound;
            Native.Win32.DwmSetWindowAttribute(hwnd, Native.Win32.DwmwaWindowCornerPreference, ref corner, sizeof(int));
            bool hide = hideFromCapture || owner is SettingsWindow settings && settings.HideFromCapture;
            Native.CaptureAffinity.Apply(hwnd, hide);
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                DialogResult = false;
                e.Handled = true;
            }
        };
    }

    public static bool Ask(Window? owner, string title, string body, string ok, bool light, bool hideFromCapture = false)
    {
        var settings = owner as SettingsWindow;
        settings?.SetModalScrim(true);
        try
        {
            var dialog = new ConfirmWindow(title, body, ok, light, owner: owner, hideFromCapture: hideFromCapture);
            if (owner != null)
                dialog.Owner = owner;
            else
                dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            return dialog.ShowDialog() == true;
        }
        finally
        {
            settings?.SetModalScrim(false);
        }
    }

    public static string? AskName(Window owner, string title, string body, string seed, bool light)
    {
        var settings = owner as SettingsWindow;
        settings?.SetModalScrim(true);
        try
        {
            var dialog = new ConfirmWindow(title, body, "Save", light, true, seed, owner) { Owner = owner };
            return dialog.ShowDialog() == true ? dialog.ResultText : null;
        }
        finally
        {
            settings?.SetModalScrim(false);
        }
    }

    private void AnimateOpen()
    {
        if (!SystemParameters.ClientAreaAnimation)
            return;
        var fadeEase = new CubicEase { EasingMode = EasingMode.EaseOut };
        var spring = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.28 };
        Frame.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)) { EasingFunction = fadeEase });
        DialogScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.95, 1, TimeSpan.FromMilliseconds(190)) { EasingFunction = spring });
        DialogScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.95, 1, TimeSpan.FromMilliseconds(190)) { EasingFunction = spring });
    }

    private void Apply(bool light)
    {
        var palette = light ? ThemePalette.Light : ThemePalette.Dark;
        Resources["DialogHoverBrush"] = new SolidColorBrush(palette.SurfaceHover);
        Resources["DialogBorderBrush"] = new SolidColorBrush(palette.BorderControl);
        Resources["DialogFocusBrush"] = new SolidColorBrush(palette.Accent);
        Background = new SolidColorBrush(palette.Window);
        Foreground = new SolidColorBrush(palette.Text);
        Frame.Background = new SolidColorBrush(palette.Window);
        Frame.BorderBrush = new SolidColorBrush(palette.BorderControl);
        TitleLabel.Foreground = new SolidColorBrush(palette.Text);
        BodyLabel.Foreground = new SolidColorBrush(palette.Secondary);
        NameBox.Background = new SolidColorBrush(palette.Input);
        NameBox.Foreground = new SolidColorBrush(palette.Text);
        NameBox.CaretBrush = new SolidColorBrush(palette.Text);
        CancelButton.Background = new SolidColorBrush(palette.Card);
        CancelButton.Foreground = new SolidColorBrush(palette.Text);
        if (OkButton.Content as string == "Delete")
        {
            OkButton.Background = new SolidColorBrush(palette.DangerSoft);
            OkButton.Foreground = new SolidColorBrush(palette.Danger);
        }
        else
        {
            OkButton.Background = new SolidColorBrush(palette.Done);
            OkButton.Foreground = new SolidColorBrush(palette.DoneText);
        }
    }

    private void OnOk(object sender, RoutedEventArgs e)
    {
        if (NameBox.Visibility == Visibility.Visible)
        {
            string name = NameBox.Text.Trim();
            if (name.Length == 0)
                return;
            ResultText = name;
        }
        DialogResult = true;
    }

    private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;
}
