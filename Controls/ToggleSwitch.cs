using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Sotto.Helpers;

namespace Sotto.Controls;

public sealed class ToggleSwitch : CheckBox
{
    private Border? _track;
    private Ellipse? _thumb;
    private TranslateTransform? _slide;
    private SpringAnimator? _spring;

    public ToggleSwitch()
    {
        Cursor = System.Windows.Input.Cursors.Hand;
        VerticalAlignment = VerticalAlignment.Center;
        Checked += (_, _) => MoveThumb(true);
        Unchecked += (_, _) => MoveThumb(true);
        Loaded += (_, _) => MoveThumb(false);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _track = GetTemplateChild("Track") as Border;
        _thumb = GetTemplateChild("Thumb") as Ellipse;
        _slide = GetTemplateChild("ThumbSlide") as TranslateTransform;
        if (_slide != null)
            _spring = new SpringAnimator(x => _slide.X = x, 480, 35);
        MoveThumb(false);
    }

    private void MoveThumb(bool animate)
    {
        double target = IsChecked == true ? 14 : 0;
        if (_spring == null)
            return;
        if (!animate)
            _spring.Snap(target);
        else
            _spring.AnimateTo(target);

        if (_track == null || _thumb == null)
            return;
        if (IsChecked == true)
        {
            _track.SetResourceReference(Border.BackgroundProperty, "Accent.Tally");
            _thumb.SetResourceReference(Shape.FillProperty, "AccentOnSolidBrush");
        }
        else
        {
            _track.SetResourceReference(Border.BackgroundProperty, "SwitchOffBrush");
            _thumb.SetResourceReference(Shape.FillProperty, "Text.Secondary");
        }
    }
}
