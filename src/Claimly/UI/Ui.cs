using System.Windows.Markup;
static class Ui
{
    public const string Bg = "#0E1421", Paper = "#182235", Slate = "#283853", Text = "#F2F6FF", Dim = "#AFC0D9", Mint = "#56E2C3", Red = "#FF9498";
    public static Brush Ink(string c) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(c));
    public static StackPanel Stack(bool row = false) => new() { Orientation = row ? Orientation.Horizontal : Orientation.Vertical };
    public static TextBlock T(string s, double size = 14, string color = Text, bool bold = false) => new() { Text = s, FontSize = size, Foreground = Ink(color), FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 3, 0, 3) };
    public static Border Box(UIElement child, string color = Paper, double pad = 15) => new() { Background = Ink(color), CornerRadius = new CornerRadius(12), Padding = new Thickness(pad), Child = child, Margin = new Thickness(0, 0, 0, 10) };
    public static DockPanel Line(UIElement center, params UIElement[] right)
    {
        var p = new DockPanel();
        foreach (var x in right.Reverse())
        {
            DockPanel.SetDock(x, Dock.Right);
            p.Children.Add(x);
        }
        p.Children.Add(center);
        return p;
    }
    public static void Err(Exception e) => MessageBox.Show(e.GetBaseException().Message, "Claimly", MessageBoxButton.OK, MessageBoxImage.Warning);
    public static bool Ask(string s) => MessageBox.Show(s, "Claimly", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
    public static ControlTemplate Template = (ControlTemplate)XamlReader.Parse("""
 <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button">
 <Border Name="plate" Background="{TemplateBinding Background}" CornerRadius="7" Padding="{TemplateBinding Padding}">
 <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/></Border>
 <ControlTemplate.Triggers>
 <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="plate" Property="Opacity" Value=".76"/></Trigger>
 <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="plate" Property="BorderBrush" Value="White"/><Setter TargetName="plate" Property="BorderThickness" Value="1"/></Trigger>
 <Trigger Property="IsEnabled" Value="False"><Setter TargetName="plate" Property="Opacity" Value=".55"/></Trigger>
 </ControlTemplate.Triggers></ControlTemplate>
 """);
    public static Button B(string title, Action action, string bg = Slate, string fg = Text)
    {
        var b = new Button { Content = title, Background = Ink(bg), Foreground = Ink(bg == Mint ? Bg : fg), FontWeight = FontWeights.SemiBold, Template = Template, Cursor = Cursors.Hand, Padding = new Thickness(14, 9, 14, 9), Margin = new Thickness(5, 3, 0, 3), VerticalAlignment = VerticalAlignment.Center, MinHeight = 36 };
        b.Click += (s, e) => { try { action(); } catch (Exception ex) { Err(ex); } };
        return b;
    }
    public static TextBox Input(string value = "") => new() { Text = value, Background = Ink(Bg), Foreground = Ink(Text), CaretBrush = Ink(Text), BorderBrush = Ink(Slate), BorderThickness = new Thickness(1), Padding = new Thickness(10, 7, 10, 7), VerticalAlignment = VerticalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, Height = 38 };
    public static ComboBox Pick(IEnumerable<string> options, string value) => new() { ItemsSource = options.ToArray(), SelectedItem = value, Height = 36, MinWidth = 110, Padding = new Thickness(9, 5, 7, 5), VerticalContentAlignment = VerticalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    public static string Folder()
    {
        var d = new OpenFolderDialog();
        return d.ShowDialog() == true ? d.FolderName : null;
    }
    public static BitmapImage Bitmap(byte[] bytes, int size)
    {
        var image = new BitmapImage();
        using var ms = new MemoryStream(bytes);
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = ms;
        image.DecodePixelWidth = size;
        image.EndInit();
        image.Freeze();
        return image;
    }
    public static string Avatar(string path)
    {
        if (new FileInfo(path).Length > 12000000)
            throw new Exception("Select an image under 12 MB.");
        var bitmap = Bitmap(File.ReadAllBytes(path), 120);
        if (bitmap.PixelHeight > 1000)
            throw new Exception("Choose a square photo.");
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        return Convert.ToBase64String(ms.ToArray());
    }
    public static Border Face(Account a)
    {
        var t = T(string.IsNullOrWhiteSpace(a.Name) ? "?" : System.Globalization.StringInfo.GetNextTextElement(a.Name).ToUpper(), 18, Bg, true);
        t.HorizontalAlignment = HorizontalAlignment.Center;
        var b = Box(t, a.Color, 0);
        b.Height = b.Width = 46;
        b.CornerRadius = new CornerRadius(24);
        b.Margin = new Thickness(0, 0, 14, 0);
        if (a.Photo != "")
            try
            {
                b.Background = new ImageBrush(Bitmap(Convert.FromBase64String(a.Photo), 100)) { Stretch = Stretch.UniformToFill };
                b.Child = null;
                b.BorderBrush = Ink(a.Color);
                b.BorderThickness = new Thickness(3);
            }
            catch { }
        return b;
    }
}
