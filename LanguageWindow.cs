using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace DeadlockLauncher
{
    public class LanguageWindow : Window
    {
        public string SelectedLang { get; private set; } = "ru";

        public LanguageWindow()
        {
            Title  = "Deadlock Launcher";
            Width  = 460; Height = 280;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowStyle    = WindowStyle.None;
            AllowsTransparency = true;
            Background     = System.Windows.Media.Brushes.Transparent;
            ResizeMode     = ResizeMode.NoResize;

            var root = new Border
            {
                CornerRadius = new CornerRadius(18),
                Background   = new SolidColorBrush(Color.FromRgb(14, 17, 20)),
                Padding      = new Thickness(48, 36, 48, 36),
                Effect       = new DropShadowEffect { Color = Colors.Black, BlurRadius = 60, ShadowDepth = 0, Opacity = 0.85 }
            };

            var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };

            sp.Children.Add(new TextBlock
            {
                Text = "Deadlock Launcher", Foreground = Brushes.White,
                FontWeight = FontWeights.Black, FontSize = 22,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 8)
            });
            sp.Children.Add(new TextBlock
            {
                Text = "Выберите язык / Choose language",
                Foreground = new SolidColorBrush(Color.FromRgb(136, 152, 168)),
                FontSize = 13,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 30)
            });

            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            var btnRu = MakeBtn("  Русский", Color.FromRgb(200, 80, 10));
            var btnEn = MakeBtn("  English",  Color.FromRgb(40, 80, 140));
            btnRu.Click += (_, _) => { SelectedLang = "ru"; DialogResult = true; };
            btnEn.Click += (_, _) => { SelectedLang = "en"; DialogResult = true; };
            row.Children.Add(btnRu);
            row.Children.Add(new Border { Width = 16 });
            row.Children.Add(btnEn);
            sp.Children.Add(row);

            root.Child = sp;
            Content = root;
        }

        static Button MakeBtn(string text, Color bg)
        {
            var btn = new Button
            {
                Cursor = System.Windows.Input.Cursors.Hand,
                Padding = new Thickness(26, 13, 26, 13),
                Background = new SolidColorBrush(bg),
                BorderThickness = new Thickness(0)
            };
            var t = new ControlTemplate(typeof(Button));
            var f = new FrameworkElementFactory(typeof(Border));
            f.SetValue(Border.BackgroundProperty,   new TemplateBindingExtension(Button.BackgroundProperty));
            f.SetValue(Border.CornerRadiusProperty, new CornerRadius(12));
            f.SetValue(Border.PaddingProperty,      new TemplateBindingExtension(Button.PaddingProperty));
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            f.AppendChild(cp);
            t.VisualTree = f;
            btn.Template = t;
            btn.Content = new TextBlock { Text = text, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White };
            return btn;
        }
    }
}
