using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using SharpDX.DirectInput;

public class MainWindow : Window
{
    const string Blue = "#1f7aff", Muted = "#9aa3b8", Green = "#35d07f", White = "#ffffff";
    static readonly string[] Names = { "Главная", "Калибровка", "Информация", "Диагностика (AI)",
                                       "Помощь в играх", "Настройки", "О программе" };
    static readonly string[] Icons = { "\uE80F", "\uE81D", "\uE946", "\uE9D9", "\uE7FC", "\uE713", "\uE897" };
    static readonly Dictionary<string, string> Tips = new()
    {
        ["Euro Truck Simulator 2"] = "Выберите свой руль в настройках управления и начните с нулевой нелинейности.",
        ["American Truck Simulator"] = "Угол поворота в программе руля и в игре не должны конфликтовать.",
        ["Assetto Corsa"] = "Задайте 900° в драйвере. Если обратная связь «упирается», уменьшите Gain.",
        ["City Car Driving"] = "Пройдите настройку руля в игре и отдельно назначьте сцепление."
    };

    readonly DirectInput input = new DirectInput();
    readonly ContentControl page = new ContentControl();
    readonly List<RadioButton> menu = new();
    readonly TextBlock badge = Text("Руль не подключен", 15, Green, true);
    readonly TextBlock badgeSub = Text("Подключите устройство", 12, Muted);
    readonly ListBox log = new ListBox { Height = 66, Background = Brushes.Transparent,
        BorderThickness = new Thickness(0), Foreground = Paint(Muted) };
    List<DeviceInstance> devices = new();
    int current;

    [STAThread]
    static void Main() => new Application().Run(new MainWindow());

    public MainWindow()
    {
        Title = "DriverService";
        Width = 1220; Height = 820; MinWidth = 1080; MinHeight = 700;
        Background = Paint("#0f1420");
        FontFamily = new FontFamily("Segoe UI");
        var root = new DockPanel();
        Content = root;

        var side = new StackPanel { Width = 215, Background = Paint("#121827") };
        root.Children.Add(Place(side, System.Windows.Controls.Dock.Left));
        for (int i = 0; i < Names.Length; i++)
        {
            int index = i;
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(Glyph(Icons[i], 20, White));
            row.Children.Add(Text("   " + Names[i], 14, White));
            var item = new RadioButton { Content = row, Height = 48, Margin = new Thickness(10, 8, 10, 0),
                Cursor = Cursors.Hand, Template = Rounded(typeof(RadioButton), true) };
            item.Checked += (_, _) => { current = index; Render(); };
            menu.Add(item);
            side.Children.Add(item);
        }

        var main = new DockPanel { Margin = new Thickness(16, 12, 16, 12) };
        root.Children.Add(main);

        var header = new DockPanel { Margin = new Thickness(6, 0, 6, 8) };
        main.Children.Add(Place(header, System.Windows.Controls.Dock.Top));
        var status = Row(Glyph("\uE73E", 26, Green), Stack(badge, badgeSub));
        header.Children.Add(Place(new Border { Child = status, Background = Paint("#173229"),
            CornerRadius = new CornerRadius(28), Padding = new Thickness(20, 8, 26, 8),
            VerticalAlignment = VerticalAlignment.Center }, System.Windows.Controls.Dock.Right));
        header.Children.Add(Row(Wheel(76, Blue),
            Stack(Text("DriverService", 34, "#4d9fff", true), Text("Твой руль. Под контролем.", 16, Muted))));

        var clear = Button("Очистить логи", () => log.Items.Clear(), false);
        clear.HorizontalAlignment = HorizontalAlignment.Right;
        main.Children.Add(Place(Card("\uE8A5", "Активность и логи", log, clear), System.Windows.Controls.Dock.Bottom));
        page.Width = 970; // карточки масштабируются под окно, без прокрутки
        main.Children.Add(new Viewbox { Child = page, VerticalAlignment = VerticalAlignment.Top });

        menu[0].IsChecked = true;
        Log("Программа запущена");
        Scan();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        timer.Tick += (_, _) => Scan();
        timer.Start();
    }

    void Log(string text) => log.Items.Insert(0, $"✔  {DateTime.Now:dd.MM.yyyy HH:mm}   {text}");

    void Scan()
    {
        var found = input.GetDevices(DeviceClass.GameControl, DeviceEnumerationFlags.AttachedOnly)
            .OrderByDescending(Devices.IsWheel).ToList();
        if (found.Select(d => d.InstanceGuid).SequenceEqual(devices.Select(d => d.InstanceGuid))) return;
        devices = found;
        bool any = found.Count > 0;
        badge.Text = any ? (Devices.IsWheel(found[0]) ? "Руль подключен" : "Найдено устройство") : "Руль не подключен";
        badgeSub.Text = any ? "Готов к работе" : "Подключите устройство";
        Log(any ? "Подключено: " + found[0].ProductName : "Устройства не найдены");
        Render();
        if (any) FetchPicture(found[0]);
    }

    async void FetchPicture(DeviceInstance device)
    {
        var (vid, pid) = Devices.Ids(device);
        if (!await Library.DownloadAsync(vid, pid)) return;
        Log("Загружена картинка руля из библиотеки");
        Render();
    }

    void Render() => page.Content = current switch
    {
        0 => Home(),
        1 => Calibration(),
        2 => Info(true),
        3 => Diagnostics(),
        4 => Help(),
        5 => Card("\uE713", "Настройки", Text("Здесь будут мёртвые зоны, профили и автозапуск.", 14, Muted)),
        _ => Card("\uE897", "О программе", Text("DriverService 1.0. Твой руль. Под контролем.", 14, Muted))
    };

    UIElement Home()
    {
        var grid = new UniformGrid { Columns = 2 };
        grid.Children.Add(Info(false));
        grid.Children.Add(Calibration());
        grid.Children.Add(Diagnostics());
        grid.Children.Add(Help());
        return grid;
    }

    Border Info(bool full)
    {
        string text = "Бренд: —\nМодель: —\nСтатус: не подключен";
        string picture = "wheel.png"; // общая картинка
        if (devices.Count > 0)
        {
            var (vid, pid) = Devices.Ids(devices[0]);
            picture = Library.Find(vid, pid) ?? picture;
            text = $"Бренд: {Devices.Brand(vid)}\nМодель: {devices[0].ProductName}\nСтатус: OK\nVID/PID: {vid:X4}/{pid:X4}";
        }
        var body = Row(Picture(picture, Wheel(130, "#56607a")), Text(text, 15, White, false, 230));
        return full ? Card("\uE946", "Информация о руле", body)
                    : Card("\uE946", "Информация о руле", body, Button("Подробнее →", () => menu[2].IsChecked = true, false));
    }

    Border Calibration()
    {
        var steps = Text("Максимальная точность и комфорт управления.\n\n✔ Центровка руля\n✔ Проверка диапазона\n✔ Настройка чувствительности", 14, Muted, false, 240);
        var dial = new Grid();
        dial.Children.Add(new Ellipse { Width = 150, Height = 150, Stroke = Paint(Blue), StrokeThickness = 3,
            StrokeDashArray = new DoubleCollection { 20, 4 } });
        dial.Children.Add(Wheel(96, "#56607a"));
        return Card("\uE81D", "Калибровка руля", Row(steps, dial),
            Button("▶  Начать калибровку", () => { menu[1].IsChecked = true; Log("Калибровка появится на шаге 4"); }));
    }

    Border Diagnostics()
    {
        var note = Text("Искусственный интеллект поможет найти проблемы и даст рекомендации.", 14, Muted, false, 220);
        return Card("\uE9D9", "Диагностика с AI", Row(note, Picture("robot.png", Robot(), 190, 180)),
            Button("✦  Запустить проверку", () => Log("Диагностика появится на шаге 6")));
    }

    Border Help()
    {
        var tip = Text("Выберите игру, чтобы увидеть совет.", 13, Muted);
        tip.Height = 40; // фиксированная высота, чтобы карточки не прыгали
        var list = new StackPanel();
        foreach (var game in Tips)
        {
            var b = Button(game.Key + "   →", () => tip.Text = "💡 " + game.Value, false);
            b.Height = 30; b.Margin = new Thickness(0, 3, 0, 0);
            list.Children.Add(b);
        }
        list.Children.Add(tip);
        return Card("\uE7FC", "Помощь в играх", list);
    }

    static Border Card(string icon, string title, UIElement body, UIElement footer = null)
    {
        var stack = Stack(Row(Glyph(icon, 24, "#4d9fff"), Text(title, 18, White, true)), body);
        if (footer != null) stack.Children.Add(footer);
        return new Border { Child = stack, Margin = new Thickness(6), Padding = new Thickness(18, 12, 18, 12),
            Background = Paint("#171e2e"), BorderBrush = Paint("#263149"), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14) };
    }

    static Button Button(string text, Action click, bool primary = true)
    {
        var b = new Button { Content = text, Height = 36, Padding = new Thickness(18, 0, 18, 0),
            Margin = new Thickness(0, 8, 0, 0), Foreground = Brushes.White, Cursor = Cursors.Hand,
            Background = Paint(primary ? Blue : "#222c42"), Template = Rounded(typeof(Button), false) };
        b.Click += (_, _) => click();
        return b;
    }

    // Скруглённый шаблон для кнопок и пунктов меню
    static ControlTemplate Rounded(Type type, bool isMenu)
    {
        var border = new FrameworkElementFactory(typeof(Border), "bg");
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        border.SetValue(Border.BackgroundProperty,
            isMenu ? (object)Brushes.Transparent : new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.PaddingProperty, new Thickness(14, 0, 14, 0));
        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        content.SetValue(HorizontalAlignmentProperty, isMenu ? HorizontalAlignment.Left : HorizontalAlignment.Center);
        border.AppendChild(content);
        var template = new ControlTemplate(type) { VisualTree = border };
        var hover = new Trigger { Property = IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(OpacityProperty, 0.8));
        template.Triggers.Add(hover);
        if (isMenu)
        {
            var on = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
            on.Setters.Add(new Setter(Border.BackgroundProperty, Paint("#1d4f99"), "bg"));
            template.Triggers.Add(on);
        }
        return template;
    }

    static Viewbox Wheel(double size, string color)
    {
        var c = new Canvas { Width = 100, Height = 100 };
        c.Children.Add(new Ellipse { Width = 100, Height = 100, Stroke = Paint(color), StrokeThickness = 11 });
        foreach (var (x, y) in new[] { (8, 45), (92, 45), (50, 94) })
            c.Children.Add(new Line { X1 = 50, Y1 = 52, X2 = x, Y2 = y, Stroke = Paint(color), StrokeThickness = 9 });
        Put(c, new Ellipse { Width = 30, Height = 30, Fill = Paint(color) }, 35, 37);
        return new Viewbox { Width = size, Height = size, Child = c };
    }

    static Canvas Robot()
    {
        var c = new Canvas { Width = 110, Height = 120 };
        Put(c, new Rectangle { Width = 90, Height = 66, RadiusX = 30, RadiusY = 30, Fill = Paint("#e8eefc") }, 10, 8);
        Put(c, new Rectangle { Width = 68, Height = 40, RadiusX = 18, RadiusY = 18, Fill = Paint("#101828") }, 21, 21);
        Put(c, new Ellipse { Width = 13, Height = 15, Fill = Paint("#38c6ff") }, 36, 32);
        Put(c, new Ellipse { Width = 13, Height = 15, Fill = Paint("#38c6ff") }, 61, 32);
        Put(c, new Rectangle { Width = 56, Height = 40, RadiusX = 18, RadiusY = 18, Fill = Paint("#c9d4ee") }, 27, 77);
        return c;
    }

    static void Put(Canvas c, UIElement e, double x, double y)
    {
        Canvas.SetLeft(e, x); Canvas.SetTop(e, y);
        c.Children.Add(e);
    }

    // Если в папке images есть картинка, показываем её вместо рисунка
    static FrameworkElement Picture(string name, FrameworkElement fallback, double width = 150, double height = 130)
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "images", name);
        return System.IO.File.Exists(path)
            ? new Image { Source = Load(path), Width = width, Height = height }
            : fallback;
    }

    // Читаем картинку целиком, чтобы файл не оставался занят
    static BitmapImage Load(string path)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
        image.UriSource = new Uri(path);
        image.EndInit();
        return image;
    }

    static T Place<T>(T element, Dock side) where T : UIElement
    {
        DockPanel.SetDock(element, side);
        return element;
    }

    static StackPanel Stack(params UIElement[] items)
    {
        var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        foreach (var i in items) p.Children.Add(i);
        return p;
    }

    static StackPanel Row(params FrameworkElement[] items)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 4) };
        foreach (var i in items) { i.Margin = new Thickness(0, 0, 16, 0); p.Children.Add(i); }
        return p;
    }

    static TextBlock Text(string text, double size, string color, bool bold = false, double width = double.NaN) => new TextBlock
    {
        Text = text, FontSize = size, Foreground = Paint(color), Width = width, TextWrapping = TextWrapping.Wrap,
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center
    };

    static TextBlock Glyph(string code, double size, string color)
    {
        var t = Text(code, size, color);
        t.FontFamily = new FontFamily("Segoe MDL2 Assets");
        return t;
    }

    static SolidColorBrush Paint(string hex) => (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
}
