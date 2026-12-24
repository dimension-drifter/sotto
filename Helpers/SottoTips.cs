using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Sotto.Controls;
using Sotto.Native;

namespace Sotto.Helpers;

internal static class SottoTips
{
    public static void Attach(FrameworkElement element, string title, string sentence, string? shortcut = null)
    {
        element.ToolTip = Build(title, sentence, shortcut);
        ToolTipService.SetInitialShowDelay(element, 350);
        ToolTipService.SetBetweenShowDelay(element, 700);
        ToolTipService.SetPlacement(element, PlacementMode.Top);
        ToolTipService.SetVerticalOffset(element, -8);
        ToolTipService.SetShowDuration(element, 8000);
        ToolTipService.SetHasDropShadow(element, false);
    }

    public static ToolTip Build(string title, string sentence, string? shortcut = null)
    {
        var titleRow = new DockPanel { LastChildFill = true };
        if (!string.IsNullOrWhiteSpace(shortcut))
        {
            var cap = new KeycapBadge
            {
                Margin = new Thickness(8, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Content = new TextBlock
                {
                    Text = shortcut,
                    FontFamily = (FontFamily)Application.Current.FindResource("Font.Mono"),
                    FontSize = 10.5,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            DockPanel.SetDock(cap, Dock.Right);
            titleRow.Children.Add(cap);
        }

        titleRow.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        });

        var stack = new StackPanel { MaxWidth = 220 };
        stack.Children.Add(titleRow);
        stack.Children.Add(new TextBlock
        {
            Text = sentence,
            FontSize = 11.5,
            Opacity = 0.72,
            Margin = new Thickness(0, 3, 0, 0),
            TextWrapping = TextWrapping.Wrap
        });

        var tip = new ToolTip
        {
            Content = stack,
            Style = Application.Current.TryFindResource("SottoToolTip") as Style
        };
        tip.SetResourceReference(Control.ForegroundProperty, "Studio.Ink");
        return tip;
    }

    public static void Register()
    {
        EventManager.RegisterClassHandler(typeof(ToolTip), ToolTip.OpenedEvent, new RoutedEventHandler(OnOpened));
    }

    private static void OnOpened(object sender, RoutedEventArgs e)
    {
        if (sender is not ToolTip tip)
            return;

        tip.HasDropShadow = false;
        var hwnd = (PresentationSource.FromVisual(tip) as HwndSource)?.Handle ?? IntPtr.Zero;
        if (hwnd != IntPtr.Zero)
            CaptureAffinity.Apply(hwnd, true);

        if (!SystemParameters.ClientAreaAnimation)
        {
            tip.Opacity = 1;
            return;
        }

        var shift = tip.RenderTransform as TranslateTransform ?? new TranslateTransform();
        tip.RenderTransform = shift;
        tip.Opacity = 0;
        shift.Y = 4;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        tip.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(110)) { EasingFunction = ease });
        shift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(4, 0, TimeSpan.FromMilliseconds(110)) { EasingFunction = ease });
    }
}
