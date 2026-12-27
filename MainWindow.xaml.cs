using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Management;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using PathShape = System.Windows.Shapes.Path;
using EllipseShape = System.Windows.Shapes.Ellipse;

namespace UltimateOptimization;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<string> activity = new();
    private readonly List<(Button Button, PathShape Icon)> navigation = new();
    private readonly Brush textPrimary = new SolidColorBrush(Color.FromRgb(242, 247, 255));
    private readonly Brush textSecondary = new SolidColorBrush(Color.FromRgb(164, 180, 204));
    private readonly Brush textMuted = new SolidColorBrush(Color.FromRgb(112, 132, 160));
    private readonly Brush accent = new SolidColorBrush(Color.FromRgb(151, 185, 255));
    private readonly Brush accentFill = new SolidColorBrush(Color.FromArgb(54, 117, 153, 235));
    private readonly string tempPath = Path.GetTempPath();
    private WrapPanel? activeCardGroup;
    private ComboBox? processPicker;

    private const string ProcessorSubgroup = "SUB_PROCESSOR";
    private const string EppAlias = "PERFEPP";
    private const string GameBarKey = @"Software\Microsoft\GameBar";
    private const string GameDvrKey = @"Software\Microsoft\Windows\CurrentVersion\GameDVR";
    private const string GameConfigKey = @"System\GameConfigStore";
    private static readonly string ProfileBackupPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "UltimateOptimization", "gaming-profile-backup.json");

    public MainWindow()
    {
        InitializeComponent();
        Icon = CreateWindowIcon();
        LogItems.ItemsSource = activity;
        ContentHost.SizeChanged += (_, _) => UpdateResponsiveCards();

        AddNavigation("Главная", "M3,10 L12,3 21,10 21,20 14,20 14,14 10,14 10,20 3,20 Z", ShowOverview);
        AddNavigation("Игры", "M6,9 C4,9 3,10.5 3,12.5 L4,17 C4.5,19 6.5,19.5 8,18 L10,16 L14,16 L16,18 C17.5,19.5 19.5,19 20,17 L21,12.5 C21,10.5 20,9 18,9 Z M7,12 L10,12 M8.5,10.5 L8.5,13.5 M16,12 L16.1,12 M18,14 L18.1,14", ShowGaming);
        AddNavigation("Процессор", "M8,3 L16,3 L16,7 L21,7 L21,17 L16,17 L16,21 L8,21 L8,17 L3,17 L3,7 L8,7 Z M9,9 L15,9 L15,15 L9,15 Z", ShowCpu);
        AddNavigation("Видеокарта", "M3,6 L21,6 L21,18 L3,18 Z M7,10 L12,10 L12,14 L7,14 Z M15,10 L18,10 M15,14 L18,14", ShowGpu);
        AddNavigation("Память и SSD", "M4,4 L20,4 L20,20 L4,20 Z M8,8 L16,8 L16,16 L8,16 Z M2,8 L4,8 M2,12 L4,12 M2,16 L4,16 M20,8 L22,8 M20,12 L22,12 M20,16 L22,16", ShowMemoryStorage);
        AddNavigation("Сеть", "M12,3 A9,9 0 1 0 12.01,3 M3.5,9 L20.5,9 M3.5,15 L20.5,15 M12,3 C8,7 8,17 12,21 M12,3 C16,7 16,17 12,21", ShowNetwork);
        AddNavigation("Система", "M12,3 L14,5 L17,5 L18,8 L21,10 L20,13 L21,16 L18,18 L17,21 L14,21 L12,23 L10,21 L7,21 L6,18 L3,16 L4,13 L3,10 L6,8 L7,5 L10,5 Z M12,9 A3,3 0 1 0 12.01,9", ShowSystem);

        ShowOverview();
        SelectPageButton("Главная");
        Log("Экспертная панель запущена. Изменения применяются только по твоей команде.");
        SetStatus("Готово к работе", true);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        source?.AddHook(WindowMessageHook);
    }

    private IntPtr WindowMessageHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WmNcHitTest = 0x0084;
        const int HtLeft = 10, HtRight = 11, HtTop = 12, HtTopLeft = 13, HtTopRight = 14;
        const int HtBottom = 15, HtBottomLeft = 16, HtBottomRight = 17;

        if (message != WmNcHitTest || WindowState == WindowState.Maximized)
            return IntPtr.Zero;

        long packed = lParam.ToInt64();
        int screenX = unchecked((short)(packed & 0xFFFF));
        int screenY = unchecked((short)((packed >> 16) & 0xFFFF));
        Point point = PointFromScreen(new Point(screenX, screenY));
        const double grip = 8;

        bool left = point.X <= grip;
        bool right = point.X >= ActualWidth - grip;
        bool top = point.Y <= grip;
        bool bottom = point.Y >= ActualHeight - grip;
        int hit = 0;

        if (top && left) hit = HtTopLeft;
        else if (top && right) hit = HtTopRight;
        else if (bottom && left) hit = HtBottomLeft;
        else if (bottom && right) hit = HtBottomRight;
        else if (left) hit = HtLeft;
        else if (right) hit = HtRight;
        else if (top) hit = HtTop;
        else if (bottom) hit = HtBottom;

        if (hit != 0)
        {
            handled = true;
            return new IntPtr(hit);
        }

        return IntPtr.Zero;
    }

    private ImageSource CreateWindowIcon()
    {
        var visual = new DrawingVisual();
        using (DrawingContext dc = visual.RenderOpen())
        {
            dc.DrawRoundedRectangle(
                new LinearGradientBrush(Color.FromRgb(92, 113, 226), Color.FromRgb(40, 190, 218), 42),
                new Pen(new SolidColorBrush(Color.FromArgb(210, 230, 248, 255)), 1.6),
                new Rect(1, 1, 62, 62), 18, 18);
            dc.DrawEllipse(new RadialGradientBrush(Color.FromArgb(130, 170, 226, 255), Color.FromArgb(0, 72, 115, 255)),
                null, new Point(32, 32), 27, 27);
            Geometry loopA = Geometry.Parse("M 13,33 C 13,17 25,8 39,13 C 54,18 56,36 46,47 C 36,58 18,51 14,39");
            Geometry loopB = Geometry.Parse("M 19,17 C 32,7 51,16 51,31 C 51,46 37,55 25,48 C 14,41 12,27 19,17");
            dc.DrawGeometry(null, new Pen(new LinearGradientBrush(Color.FromRgb(209, 250, 255), Color.FromRgb(91, 214, 255), 35), 5.2)
            { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, loopA);
            dc.DrawGeometry(null, new Pen(new LinearGradientBrush(Color.FromRgb(224, 207, 255), Color.FromRgb(140, 124, 255), 40), 4.2)
            { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, loopB);
            Geometry diamond = Geometry.Parse("M 32,21 L 43,32 L 32,43 L 21,32 Z");
            dc.DrawGeometry(new LinearGradientBrush(Colors.White, Color.FromRgb(202, 241, 255), 35),
                new Pen(new SolidColorBrush(Color.FromArgb(170, 255, 255, 255)), 1), diamond);
        }

        var bitmap = new RenderTargetBitmap(64, 64, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    private void TopBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;
        if (e.ClickCount == 2) { ToggleMaximize(); return; }
        try { DragMove(); } catch (InvalidOperationException) { }
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Maximize_Click(object sender, RoutedEventArgs e) => ToggleMaximize();
    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void AddNavigation(string title, string geometry, Action openPage)
    {
        var icon = new PathShape
        {
            Data = Geometry.Parse(geometry),
            Stroke = textMuted,
            StrokeThickness = 1.65,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Width = 19,
            Height = 19,
            Stretch = Stretch.Uniform,
            Margin = new Thickness(0, 0, 15, 0),
            VerticalAlignment = VerticalAlignment.Center
        };

        var label = new TextBlock
        {
            Text = title,
            Foreground = textSecondary,
            FontSize = 13,
            FontWeight = FontWeights.Medium,
            VerticalAlignment = VerticalAlignment.Center
        };

        var content = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        content.Children.Add(icon);
        content.Children.Add(label);

        var button = new Button
        {
            Style = (Style)FindResource("NavButtonStyle"),
            Content = content,
            ToolTip = title
        };
        button.Click += (_, _) =>
        {
            SelectNavigation(button);
            openPage();
        };
        navigation.Add((button, icon));
        NavHost.Children.Add(button);
    }

    private void SelectNavigation(Button selected)
    {
        foreach (var item in navigation)
        {
            bool isSelected = ReferenceEquals(item.Button, selected);
            item.Button.Background = isSelected ? accentFill : Brushes.Transparent;
            item.Button.Foreground = isSelected ? textPrimary : textSecondary;
            item.Icon.Stroke = isSelected ? accent : textMuted;
            if (item.Button.Content is StackPanel stack && stack.Children.Count > 1 && stack.Children[1] is TextBlock label)
                label.Foreground = isSelected ? textPrimary : textSecondary;
        }
    }

    private void SelectPageButton(string page)
    {
        foreach (var item in navigation)
        {
            if (item.Button.Content is StackPanel stack && stack.Children.Count > 1 &&
                stack.Children[1] is TextBlock label && label.Text == page)
            {
                SelectNavigation(item.Button);
                break;
            }
        }
    }

    private void SetPage(string title, string subtitle)
    {
        PageTitle.Text = title;
        PageSubtitle.Text = subtitle;
        ContentHost.Children.Clear();
        activeCardGroup = null;
        processPicker = null;
    }

    private Border GlassCard(Thickness? padding = null, Thickness? margin = null)
    {
        return new Border
        {
            CornerRadius = new CornerRadius(22),
            Background = new LinearGradientBrush(
                new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb(62, 255, 255, 255), 0),
                    new GradientStop(Color.FromArgb(34, 178, 210, 255), 0.42),
                    new GradientStop(Color.FromArgb(22, 126, 145, 209), 1)
                }, 35),
            BorderBrush = new LinearGradientBrush(
                Color.FromArgb(104, 255, 255, 255),
                Color.FromArgb(42, 138, 178, 255),
                30),
            BorderThickness = new Thickness(1),
            Padding = padding ?? new Thickness(19),
            Margin = margin ?? new Thickness(0, 0, 0, 14),
            Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 22,
                ShadowDepth = 4,
                Opacity = 0.16,
                Color = Colors.Black
            }
        };
    }

    private void SectionHeading(string title, string? detail = null)
    {
        var panel = new StackPanel { Margin = new Thickness(5, 14, 0, 10) };
        panel.Children.Add(new TextBlock
        {
            Text = title.ToUpperInvariant(),
            Foreground = textMuted,
            FontSize = 9,
            FontWeight = FontWeights.Bold
        });
        if (!string.IsNullOrWhiteSpace(detail))
            panel.Children.Add(new TextBlock
            {
                Text = detail,
                Foreground = textSecondary,
                FontSize = 11,
                Margin = new Thickness(0, 4, 0, 0),
                TextWrapping = TextWrapping.Wrap
            });
        ContentHost.Children.Add(panel);
        activeCardGroup = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 0, 0, 2) };
        ContentHost.Children.Add(activeCardGroup);
    }

    private void AddHero()
    {
        var card = GlassCard(new Thickness(24), new Thickness(0, 0, 0, 15));
        card.Width = GetContentWidth();
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });

        var copy = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        copy.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(9),
            Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(54, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(10, 5, 10, 5),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = new TextBlock { Text = "ЭКСПЕРТНАЯ ОПТИМИЗАЦИЯ WINDOWS", Foreground = Brushes.White, FontSize = 8.5, FontWeight = FontWeights.Bold }
        });
        copy.Children.Add(new TextBlock
        {
            Text = "Не магия.\nКонтроль над системой.",
            Foreground = textPrimary,
            FontSize = 28,
            FontWeight = FontWeights.SemiBold,
            LineHeight = 34,
            Margin = new Thickness(0, 12, 0, 7)
        });
        copy.Children.Add(new TextBlock
        {
            Text = "Настройки CPU, GPU, памяти, SSD и игровых процессов. Только конкретные параметры с понятным эффектом и обратным действием.",
            Foreground = new SolidColorBrush(Color.FromRgb(217, 228, 246)),
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 610
        });

        var emblem = new Grid { Width = 116, Height = 116, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        emblem.Children.Add(new EllipseShape
        {
            Width = 112, Height = 112,
            Fill = new RadialGradientBrush(Color.FromArgb(112, 174, 202, 255), Color.FromArgb(0, 132, 171, 235)),
            Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 9 }
        });
        emblem.Children.Add(new EllipseShape
        {
            Width = 86, Height = 86,
            Stroke = new SolidColorBrush(Color.FromArgb(112, 233, 244, 255)),
            StrokeThickness = 1.2,
            Fill = new SolidColorBrush(Color.FromArgb(25, 255, 255, 255))
        });
        var logo = new Grid { Width = 72, Height = 72 };
        logo.Children.Add(new PathShape
        {
            Data = Geometry.Parse("M 11,45 C 8,25 25,12 43,17 C 62,22 67,43 55,58 C 42,73 18,64 13,50"),
            Stroke = new LinearGradientBrush(Color.FromRgb(215, 250, 255), Color.FromRgb(82, 205, 255), 35),
            StrokeThickness = 5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            Fill = Brushes.Transparent
        });
        logo.Children.Add(new PathShape
        {
            Data = Geometry.Parse("M 20,23 C 37,9 62,21 61,40 C 60,58 42,69 26,58 C 12,48 13,31 20,23"),
            Stroke = new LinearGradientBrush(Color.FromRgb(234, 213, 255), Color.FromRgb(144, 126, 255), 45),
            StrokeThickness = 4, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            Fill = Brushes.Transparent
        });
        logo.Children.Add(new PathShape
        {
            Data = Geometry.Parse("M 42,26 L 56,40 L 42,54 L 28,40 Z"),
            Fill = new LinearGradientBrush(Colors.White, Color.FromRgb(190, 235, 255), 45)
        });
        emblem.Children.Add(logo);
        Grid.SetColumn(emblem, 1);
        grid.Children.Add(copy);
        grid.Children.Add(emblem);
        card.Child = grid;
        ContentHost.Children.Add(card);
    }

    private void AddStatCards()
    {
        double width = GetContentWidth();
        int columns = width >= 980 ? 3 : 2;
        double cardWidth = Math.Max(205, (width - 38) / columns);
        var cards = new[]
        {
            StatCard("ПРОЦЕССОР", GetCpuName(), "Определено Windows"),
            StatCard("ВИДЕОКАРТА", GetGpuName(), "Графический адаптер"),
            StatCard("ОПЕРАТИВНАЯ ПАМЯТЬ", GetRam(), "Физическая память")
        };
        foreach (var card in cards)
        {
            card.Width = cardWidth;
            card.Tag = "responsive-stat";
            activeCardGroup?.Children.Add(card);
        }
    }

    private Border StatCard(string label, string value, string detail)
    {
        var card = GlassCard(new Thickness(16), new Thickness(0, 0, 12, 12));
        card.MinHeight = 118;
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = label, Foreground = textMuted, FontSize = 8.5, FontWeight = FontWeights.Bold });
        stack.Children.Add(new TextBlock
        {
            Text = value, Foreground = textPrimary, FontSize = 13.5, FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 11, 0, 4)
        });
        stack.Children.Add(new TextBlock { Text = detail, Foreground = textSecondary, FontSize = 10, TextWrapping = TextWrapping.Wrap });
        card.Child = stack;
        return card;
    }

    private void ShowOverview()
    {
        SetPage("Главная", "Сводка компонентов и быстрый доступ к реальным настройкам.");
        AddHero();
        SectionHeading("Текущая конфигурация", "Данные читаются из Windows; приложение само ничего не меняет.");
        AddStatCards();

        SectionHeading("Состояние ключевых параметров");
        bool? trim = ReadTrimEnabled();
        bool? compression = ReadMemoryCompression();
        int? epp = ReadEpp(out _);
        AddInfoCard("Процессор", "Активная схема: " + GetActivePowerPlan(),
            "EPP по сети питания: " + (epp.HasValue ? epp.Value.ToString(CultureInfo.InvariantCulture) + " / 100" : "не поддерживается или скрыт прошивкой"));
        AddInfoCard("Накопитель", "TRIM: " + (trim == true ? "включён" : trim == false ? "отключён" : "не удалось определить"),
            "Оптимизация тома запускается штатной командой Windows.");
        AddInfoCard("Память", "Сжатие памяти: " + (compression.HasValue ? (compression.Value ? "включено" : "отключено") : "не удалось определить"),
            "Файл подкачки и сжатие памяти не отключаются ради сомнительных твиков.");

        SectionHeading("Что действительно можно настроить");
        AddActionCard("Игровой профиль", "Игровой режим Windows, отключение фоновой записи и умеренное смещение EPP в сторону производительности. Перед применением сохраняется резерв текущих значений.", "НАСТРОИТЬ", () => { SelectPageButton("Игры"); ShowGaming(); });
        AddActionCard("Профиль процессора", "Настрой EPP и приоритет конкретной запущенной игры без опасного режима «Реального времени».", "ОТКРЫТЬ", () => { SelectPageButton("Процессор"); ShowCpu(); });
    }

    private void ShowGaming()
    {
        SetPage("Игры", "Игровые параметры Windows и управляемый профиль для настольного ПК.");
        SectionHeading("Профиль с резервной копией", "Профиль не разгоняет железо и не отключает защиту Windows.");
        AddActionCard("Применить игровой профиль", "Включить Game Mode, выключить фоновую запись клипов Xbox и выставить CPU EPP = 20 (если процессор поддерживает параметр). Активная схема питания не заменяется.", "ПРИМЕНИТЬ", ApplyGamingProfile);
        if (File.Exists(ProfileBackupPath))
            AddActionCard("Вернуть предыдущие значения", "Восстановить настройки Game Mode, фоновой записи и EPP, сохранённые перед последним применением профиля.", "ВОССТАНОВИТЬ", RestoreGamingProfile);

        SectionHeading("Отдельное управление", "Тумблеры меняют реальные параметры текущего пользователя.");
        AddToggleCard("Игровой режим Windows",
            "Windows старается отдавать играм приоритет и ограничивать часть фоновой активности. Обычно его разумно держать включённым.",
            ReadGameMode, SetGameMode);
        AddToggleCard("Фоновая запись игровых клипов",
            "Выключение отключает постоянную запись и повторы Xbox Game Bar. Это уменьшает фоновую работу, но запись клипов работать не будет.",
            ReadGameCapture, SetGameCapture);

        SectionHeading("Параметры графики Windows");
        AddActionCard("Графические предпочтения приложений", "Для GTA, BF и других игр можно назначить «Высокая производительность» и выбрать RTX 5060 для конкретного EXE.", "ОТКРЫТЬ", () => OpenSettings("ms-settings:display-graphics"));
        AddActionCard("Оптимизация оконных игр", "Подходит для совместимых DirectX 10/11 игр в оконном режиме и без рамки; может уменьшить задержку вывода. Для DirectX 12 эффект не гарантируется.", "ОТКРЫТЬ", () => OpenSettings("ms-settings:display-graphics"));
    }

    private void ShowCpu()
    {
        SetPage("Процессор", "Управление энергопредпочтением CPU и приоритетом выбранной игры.");
        SectionHeading("Энергопредпочтение процессора (EPP)", "Меньше значение — Windows сильнее предпочитает производительность; больше — экономию энергии.");
        AddEppCard();

        SectionHeading("Приоритет игрового процесса", "Используй «Выше обычного» только когда игре мешает конкуренция за процессор. Это не добавляет FPS, если упор идёт в видеокарту.");
        AddProcessPriorityCard();

        SectionHeading("Параметры и сведения");
        AddInfoCard("Активная схема питания", GetActivePowerPlan(),
            "EPP меняется только для питания от сети (AC). Текущая схема питания и её остальные параметры сохраняются.");
        AddActionCard("Дополнительные параметры питания", "Открыть классическую панель схем питания Windows для проверки активного плана.", "ОТКРЫТЬ", () => StartProcess("control.exe", "/name Microsoft.PowerOptions"));
    }

    private void ShowGpu()
    {
        SetPage("Видеокарта", "Настройки драйвера NVIDIA и графической подсистемы Windows.");
        SectionHeading("Обнаруженное оборудование");
        AddInfoCard("Графический адаптер", GetGpuName(),
            "Настройки HAGS и предпочтения GPU зависят от драйвера и поддерживаемых возможностей Windows.");
        AddInfoCard("Hardware-Accelerated GPU Scheduling", ReadHagsState(),
            "Не форсирую HAGS через реестр: проверяй доступность в настройках Windows и сравнивай игру с ним включённым и выключенным.");

        SectionHeading("Экспертные настройки GPU");
        AddActionCard("Параметры графики Windows", "Здесь доступны HAGS, VRR, оптимизация оконных игр и выбор высокопроизводительной видеокарты для каждого приложения.", "ОТКРЫТЬ", () => OpenSettings("ms-settings:display-graphics"));
        AddActionCard("Панель управления NVIDIA", "Профили отдельных игр, режим управления электропитанием, ограничение FPS и настройки синхронизации. Меняй профиль конкретной игры, а не все приложения сразу.", "ОТКРЫТЬ", OpenNvidiaControlPanel);
        AddActionCard("Параметры дисплея", "Разрешение, частота обновления, HDR и дополнительные параметры монитора.", "ОТКРЫТЬ", () => OpenSettings("ms-settings:display"));
    }

    private void ShowMemoryStorage()
    {
        SetPage("Память и SSD", "Контроль файла подкачки, сжатия памяти и обслуживания SSD.");
        SectionHeading("Оперативная память");
        bool? compression = ReadMemoryCompression();
        bool? pagefile = ReadAutomaticPagefile();
        AddInfoCard("Сжатие памяти", compression.HasValue ? (compression.Value ? "Включено" : "Отключено") : "Не удалось определить",
            "Если сжатие вручную отключали твикером, его можно вернуть. Не советую выключать эту функцию на системе с 32 ГБ ОЗУ.");
        AddInfoCard("Файл подкачки", pagefile.HasValue ? (pagefile.Value ? "Управляется Windows автоматически" : "Задано вручную") : "Не удалось определить",
            "Для игр не следует отключать файл подкачки полностью: это может приводить к ошибкам выделения памяти и вылетам.");

        if (compression == false)
            AddActionCard("Вернуть сжатие памяти Windows", "Включить штатный механизм Memory Compression. Это не очистка ОЗУ и не обещание дополнительного FPS.", "ВКЛЮЧИТЬ", EnableMemoryCompression);
        if (pagefile == false)
            AddActionCard("Вернуть автоматический файл подкачки", "Windows снова будет самостоятельно определять размер файла подкачки. Для применения потребуется перезагрузка.", "ВОССТАНОВИТЬ", () =>
            {
                if (Confirm("Включить автоматическое управление файлом подкачки Windows? Изменение вступит в силу после перезагрузки."))
                {
                    SetAutomaticPagefile();
                    Log("Автоматическое управление файлом подкачки включено. Перезагрузи компьютер.");
                    SetStatus("Требуется перезагрузка", true);
                }
            });

        SectionHeading("SSD и файловая система");
        bool? trim = ReadTrimEnabled();
        AddInfoCard("TRIM для NTFS", trim == true ? "Включён" : trim == false ? "Отключён" : "Не удалось определить",
            "TRIM сообщает SSD, какие блоки данных больше не используются. Это обслуживание накопителя, а не способ увеличить FPS.");
        if (trim != true)
            AddActionCard("Включить TRIM", "Включить уведомления об удалении для NTFS штатной командой fsutil. Перезагрузка не требуется.", "ВКЛЮЧИТЬ", EnableTrim);
        AddActionCard("Оптимизировать диск C:", "Запустить defrag /O: Windows сама выберет подходящую операцию для типа накопителя (для SSD — штатная оптимизация/TRIM).", "ОПТИМИЗИРОВАТЬ", () => RunShellCommand("defrag.exe", "C: /O", "Оптимизация тома C:"));
    }

    private void ShowNetwork()
    {
        SetPage("Сеть", "Без универсальных «пинг-твиков»: только параметры сетевого адаптера, которые реально поддерживаются.");
        SectionHeading("Receive Side Scaling (RSS)", "RSS распределяет обработку входящего сетевого трафика по нескольким логическим процессорам на совместимых адаптерах. Это полезно для пропускной способности под нагрузкой, но не гарантирует снижение ping.");
        var adapters = GetRssAdapters();
        if (adapters.Count == 0)
        {
            AddInfoCard("RSS", "Совместимые адаптеры не обнаружены или драйвер не предоставляет RSS.",
                "Если используешь Wi-Fi, это может быть ограничение самого адаптера. Ничего автоматически не менялось.");
        }
        else
        {
            foreach (var adapter in adapters)
            {
                AddInfoCard(adapter.Name, adapter.Enabled ? "RSS включён" : "RSS выключен",
                    adapter.Enabled ? "Входящий трафик может распределяться по процессорам." : "Адаптер поддерживает RSS; его можно включить вручную с кратким переподключением.");
                if (!adapter.Enabled)
                    AddActionCard("Включить RSS: " + adapter.Name, "Windows перезапустит этот сетевой адаптер; соединение может пропасть на несколько секунд.", "ВКЛЮЧИТЬ", () => EnableRss(adapter.Name));
            }
        }

        SectionHeading("Чего не трогать без причины");
        AddInfoCard("TCP Auto-Tuning / ECN / Nagle", "Оставлены системные значения Windows.",
            "Их массовое отключение не является универсальной оптимизацией игр и может ухудшить пропускную способность или совместимость.");
    }

    private void ShowSystem()
    {
        SetPage("Система", "Вспомогательные настройки, влияющие на запуск игр и корректность платформы.");
        SectionHeading("Запуск приложений и обновление платформы");
        AddActionCard("Автозагрузка приложений", "Открой список автозагрузки и отключай только те приложения, которые тебе не нужны сразу после входа. Системные драйверы не трогай.", "ОТКРЫТЬ", () => OpenSettings("ms-settings:startupapps"));
        AddActionCard("Обновление Windows", "Проверка актуальных исправлений Windows. После обновлений проверь драйвер видеокарты и AMD Chipset Software.", "ОТКРЫТЬ", () => OpenSettings("ms-settings:windowsupdate"));
        AddActionCard("Драйверы AMD Ryzen 5 5600", "Официальная страница поддержки процессора и драйверов AMD. Для Zen 3 важно использовать актуальный AMD Chipset Software.", "ОТКРЫТЬ", () => OpenUri("https://www.amd.com/en/support/downloads/drivers.html/processors/ryzen/ryzen-5000-series/amd-ryzen-5-5600.html"));
        AddActionCard("Диспетчер задач", "Проверь, кто создаёт фоновую нагрузку во время игры. Для поиска CPU-упора смотри загрузку отдельных логических потоков, а не только общий процент.", "ОТКРЫТЬ", () => StartProcess("taskmgr.exe", ""));

        SectionHeading("Принципы этой панели");
        AddInfoCard("Безопасность", "Не отключаем Defender, обновления, SysMain, планировщик, HPET, таймеры и критичные службы.",
            "Не применяем массово сетевые реестровые твики, очистку standby list и «Realtime priority»: они могут ухудшить стабильность или не дать прироста.");
    }

    private void AddEppCard()
    {
        int? current = ReadEpp(out string queryDetails);
        var card = GlassCard(new Thickness(19, 17, 19, 17));
        card.Width = GetContentWidth();
        card.MinHeight = 188;

        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = "Предпочтение производительности CPU", Foreground = textPrimary, FontSize = 14, FontWeight = FontWeights.SemiBold });
        stack.Children.Add(new TextBlock
        {
            Text = current.HasValue
                ? $"Текущее значение от сети: {current.Value}. Значение 0 сильнее предпочитает производительность, 100 — экономию энергии."
                : "Этот параметр не выставлен текущей прошивкой/планом питания или недоступен. Команда чтения: " + queryDetails,
            Foreground = textSecondary, FontSize = 10.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 13)
        });

        var controls = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var slider = new Slider
        {
            Minimum = 0, Maximum = 100, Value = current ?? 50, Width = 240,
            TickFrequency = 5, IsSnapToTickEnabled = false, IsEnabled = current.HasValue,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0)
        };
        var valueText = new TextBlock
        {
            Text = ((int)Math.Round(slider.Value)).ToString(CultureInfo.InvariantCulture),
            Foreground = accent, FontSize = 13, FontWeight = FontWeights.Bold,
            MinWidth = 30, VerticalAlignment = VerticalAlignment.Center
        };
        slider.ValueChanged += (_, _) => valueText.Text = ((int)Math.Round(slider.Value)).ToString(CultureInfo.InvariantCulture);

        var apply = new Button
        {
            Content = "ПРИМЕНИТЬ", Style = (Style)FindResource("GlassActionButtonStyle"),
            IsEnabled = current.HasValue, Margin = new Thickness(12, 0, 0, 0)
        };
        apply.Click += (_, _) => Execute("Настройка EPP", () => SetEpp((int)Math.Round(slider.Value)));

        controls.Children.Add(slider);
        controls.Children.Add(valueText);
        controls.Children.Add(apply);
        stack.Children.Add(controls);

        var presets = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
        presets.Children.Add(MakeSmallButton("ИГРЫ · 20", () => SetEpp(20), current.HasValue));
        presets.Children.Add(MakeSmallButton("БАЛАНС · 50", () => SetEpp(50), current.HasValue));
        presets.Children.Add(MakeSmallButton("ЭКОНОМИЯ · 80", () => SetEpp(80), current.HasValue));
        stack.Children.Add(presets);
        card.Child = stack;
        ContentHost.Children.Add(card);
    }

    private Button MakeSmallButton(string text, Action action, bool enabled = true)
    {
        var button = new Button
        {
            Content = text, Style = (Style)FindResource("GlassActionButtonStyle"),
            MinWidth = 112, Height = 34, FontSize = 9, Margin = new Thickness(0, 0, 8, 0),
            IsEnabled = enabled
        };
        button.Click += (_, _) => Execute(text, action);
        return button;
    }

    private void AddProcessPriorityCard()
    {
        var card = GlassCard(new Thickness(18, 16, 18, 16));
        card.Width = GetContentWidth();
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = "Выбери запущенную игру или приложение", Foreground = textPrimary, FontSize = 13, FontWeight = FontWeights.SemiBold });
        stack.Children.Add(new TextBlock
        {
            Text = "Изменяется только приоритет выбранного процесса. «Выше обычного» — безопаснее, чем «Высокий» или «Реального времени».",
            Foreground = textSecondary, FontSize = 10.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 5, 0, 10)
        });

        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        processPicker = new ComboBox { MinWidth = 280, MaxWidth = 510, Height = 36, Margin = new Thickness(0, 0, 10, 0), DisplayMemberPath = nameof(ProcessChoice.Caption) };
        RefreshProcessChoices();
        row.Children.Add(processPicker);
        row.Children.Add(MakeSmallButton("ОБНОВИТЬ СПИСОК", RefreshProcessChoices, true));
        stack.Children.Add(row);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        actions.Children.Add(MakeSmallButton("ВЫШЕ ОБЫЧНОГО", () => SetSelectedProcessPriority(ProcessPriorityClass.AboveNormal)));
        actions.Children.Add(MakeSmallButton("ВЕРНУТЬ ОБЫЧНЫЙ", () => SetSelectedProcessPriority(ProcessPriorityClass.Normal)));
        stack.Children.Add(actions);
        card.Child = stack;
        ContentHost.Children.Add(card);
    }

    private void RefreshProcessChoices()
    {
        if (processPicker is null) return;
        var choices = new List<ProcessChoice>();
        foreach (Process process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    string title = process.MainWindowTitle;
                    if (process.Id != Environment.ProcessId && !string.IsNullOrWhiteSpace(title))
                        choices.Add(new ProcessChoice(process.Id, $"{process.ProcessName}  ·  {title}  ·  PID {process.Id}"));
                }
                catch { }
            }
        }

        processPicker.ItemsSource = choices.OrderBy(x => x.Caption, StringComparer.CurrentCultureIgnoreCase).ToList();
        if (choices.Count > 0) processPicker.SelectedIndex = 0;
        Log($"Список оконных процессов обновлён: {choices.Count}.");
    }

    private void SetSelectedProcessPriority(ProcessPriorityClass priority)
    {
        if (processPicker?.SelectedItem is not ProcessChoice selected)
        {
            MessageBox.Show(this, "Сначала выбери запущенную игру или приложение.", "Нет выбранного процесса", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        using var process = Process.GetProcessById(selected.Id);
        process.PriorityClass = priority;
        Log($"Приоритет {process.ProcessName} (PID {selected.Id}) установлен: {priority}.");
        SetStatus("Приоритет процесса изменён", true);
    }

    private void AddToggleCard(string title, string description, Func<bool> readValue, Action<bool> writeValue)
    {
        bool initialValue;
        try { initialValue = readValue(); } catch { initialValue = false; }

        var card = GlassCard(new Thickness(19, 16, 19, 16));
        card.Width = ResponsiveCardWidth();
        card.MinHeight = 112;
        card.Tag = "responsive-card";

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
        textStack.Children.Add(new TextBlock { Text = title, Foreground = textPrimary, FontSize = 13.5, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        textStack.Children.Add(new TextBlock { Text = description, Foreground = textSecondary, FontSize = 10.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
        grid.Children.Add(textStack);

        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var state = new TextBlock
        {
            Text = initialValue ? "ВКЛ." : "ВЫКЛ.", Foreground = initialValue ? accent : textMuted,
            FontSize = 9, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0), MinWidth = 37, TextAlignment = TextAlignment.Right
        };
        var toggle = new ToggleButton
        {
            Style = (Style)FindResource("LiquidToggleStyle"), IsChecked = initialValue,
            VerticalAlignment = VerticalAlignment.Center, ToolTip = "Включить или выключить параметр"
        };

        bool reverting = false;
        RoutedEventHandler changed = (_, _) =>
        {
            if (reverting) return;
            bool desired = toggle.IsChecked == true;
            try
            {
                writeValue(desired);
                state.Text = desired ? "ВКЛ." : "ВЫКЛ.";
                state.Foreground = desired ? accent : textMuted;
                Log($"{title}: {(desired ? "включено" : "выключено")}.");
                SetStatus($"{title}: {(desired ? "включено" : "выключено")}", true);
            }
            catch (Exception ex)
            {
                reverting = true;
                toggle.IsChecked = !desired;
                reverting = false;
                Log($"Не удалось изменить «{title}»: {ex.Message}");
                SetStatus("Не удалось применить настройку", false);
                MessageBox.Show(this, ex.Message, "Не удалось изменить настройку", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        };
        toggle.Checked += changed;
        toggle.Unchecked += changed;
        right.Children.Add(state);
        right.Children.Add(toggle);
        Grid.SetColumn(right, 1);
        grid.Children.Add(right);
        card.Child = grid;
        AddCardToCurrentGroup(card);
    }

    private void AddActionCard(string title, string description, string buttonText, Action action)
    {
        var card = GlassCard(new Thickness(18, 16, 18, 16));
        card.Width = ResponsiveCardWidth();
        card.MinHeight = 150;
        card.Tag = "responsive-card";

        var layout = new Grid();
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var titleLine = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        titleLine.Children.Add(new Border
        {
            Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = accent,
            Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center
        });
        titleLine.Children.Add(new TextBlock { Text = title, Foreground = textPrimary, FontSize = 13.2, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        layout.Children.Add(titleLine);

        var descriptionBlock = new TextBlock
        {
            Text = description, Foreground = textSecondary, FontSize = 10.5,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(18, 9, 3, 14),
            VerticalAlignment = VerticalAlignment.Top
        };
        Grid.SetRow(descriptionBlock, 1);
        layout.Children.Add(descriptionBlock);

        var button = new Button
        {
            Content = buttonText + "   ›", Style = (Style)FindResource("GlassActionButtonStyle"),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
            MinWidth = 126
        };
        button.Click += (_, _) => Execute(title, action);
        Grid.SetRow(button, 2);
        layout.Children.Add(button);
        card.Child = layout;
        AddCardToCurrentGroup(card);
    }

    private void AddInfoCard(string title, string value, string detail)
    {
        var card = GlassCard(new Thickness(17, 15, 17, 15));
        card.Width = ResponsiveCardWidth();
        card.MinHeight = 112;
        card.Tag = "responsive-card";
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = title.ToUpperInvariant(), Foreground = textMuted, FontSize = 8.5, FontWeight = FontWeights.Bold });
        stack.Children.Add(new TextBlock { Text = value, Foreground = textPrimary, FontSize = 12.5, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 9, 0, 3) });
        stack.Children.Add(new TextBlock { Text = detail, Foreground = textSecondary, FontSize = 10, TextWrapping = TextWrapping.Wrap });
        card.Child = stack;
        AddCardToCurrentGroup(card);
    }

    private void AddCardToCurrentGroup(UIElement card)
    {
        if (activeCardGroup is not null) activeCardGroup.Children.Add(card);
        else ContentHost.Children.Add(card);
    }

    private double GetContentWidth()
    {
        double width = ContentHost.ActualWidth;
        if (width < 400) width = Math.Max(720, ActualWidth - 340);
        return width;
    }

    private double ResponsiveCardWidth()
    {
        double width = GetContentWidth();
        return width >= 760 ? Math.Max(320, (width - 34) / 2) : Math.Max(300, width - 12);
    }

    private void UpdateResponsiveCards()
    {
        double width = GetContentWidth();
        double actionWidth = width >= 760 ? Math.Max(320, (width - 34) / 2) : Math.Max(300, width - 12);
        double statWidth = Math.Max(205, (width - 38) / (width >= 980 ? 3 : 2));
        foreach (UIElement element in ContentHost.Children)
        {
            if (element is WrapPanel group)
            {
                foreach (UIElement child in group.Children)
                {
                    if (child is FrameworkElement card)
                    {
                        if (card.Tag as string == "responsive-card") card.Width = actionWidth;
                        else if (card.Tag as string == "responsive-stat") card.Width = statWidth;
                    }
                }
            }
        }
    }

    private void ApplyGamingProfile()
    {
        if (!Confirm("Применить игровой профиль?\n\n• Game Mode — включить\n• Фоновую запись — выключить\n• CPU EPP — 20 (если поддерживается)\n\nПеред изменением будет сохранена копия текущих параметров."))
            return;

        ProfileBackup? backup = null;
        if (File.Exists(ProfileBackupPath))
        {
            try { backup = JsonSerializer.Deserialize<ProfileBackup>(File.ReadAllText(ProfileBackupPath)); }
            catch { }
        }
        if (backup is null)
        {
            backup = new ProfileBackup
            {
                GameMode = ReadGameMode(),
                Capture = ReadGameCapture(),
                Epp = ReadEpp(out _)
            };
            Directory.CreateDirectory(Path.GetDirectoryName(ProfileBackupPath)!);
            File.WriteAllText(ProfileBackupPath, JsonSerializer.Serialize(backup, new JsonSerializerOptions { WriteIndented = true }));
        }

        try
        {
            SetGameMode(true);
            SetGameCapture(false);
            if (ReadEpp(out _).HasValue) SetEpp(20);
            Log("Игровой профиль применён. Резерв исходных значений сохранён.");
            SetStatus("Игровой профиль применён", true);
            ShowGaming();
            SelectPageButton("Игры");
        }
        catch
        {
            try
            {
                SetGameMode(backup.GameMode);
                SetGameCapture(backup.Capture);
                if (backup.Epp.HasValue) SetEpp(backup.Epp.Value);
            }
            catch { }
            throw;
        }
    }

    private void RestoreGamingProfile()
    {
        if (!File.Exists(ProfileBackupPath))
        {
            MessageBox.Show(this, "Резервная копия настроек не найдена.", "Восстановление", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var backup = JsonSerializer.Deserialize<ProfileBackup>(File.ReadAllText(ProfileBackupPath));
        if (backup is null) throw new InvalidOperationException("Не удалось прочитать резервную копию.");
        if (!Confirm("Вернуть параметры, которые были активны до применения игрового профиля?"))
            return;

        SetGameMode(backup.GameMode);
        SetGameCapture(backup.Capture);
        if (backup.Epp.HasValue) SetEpp(backup.Epp.Value);
        File.Delete(ProfileBackupPath);
        Log("Предыдущие игровые параметры восстановлены.");
        SetStatus("Настройки восстановлены", true);
        ShowGaming();
        SelectPageButton("Игры");
    }

    private bool ReadGameMode()
    {
        using var key = Registry.CurrentUser.OpenSubKey(GameBarKey);
        return Convert.ToInt32(key?.GetValue("AutoGameModeEnabled", 1) ?? 1) != 0;
    }

    private void SetGameMode(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(GameBarKey);
        key!.SetValue("AutoGameModeEnabled", enabled ? 1 : 0, RegistryValueKind.DWord);
        key.SetValue("AllowAutoGameMode", enabled ? 1 : 0, RegistryValueKind.DWord);
    }

    private bool ReadGameCapture()
    {
        using var dvr = Registry.CurrentUser.OpenSubKey(GameDvrKey);
        using var config = Registry.CurrentUser.OpenSubKey(GameConfigKey);
        bool appCapture = Convert.ToInt32(dvr?.GetValue("AppCaptureEnabled", 1) ?? 1) != 0;
        bool gameDvr = Convert.ToInt32(config?.GetValue("GameDVR_Enabled", 1) ?? 1) != 0;
        return appCapture && gameDvr;
    }

    private void SetGameCapture(bool enabled)
    {
        using (var dvr = Registry.CurrentUser.CreateSubKey(GameDvrKey))
            dvr!.SetValue("AppCaptureEnabled", enabled ? 1 : 0, RegistryValueKind.DWord);
        using (var config = Registry.CurrentUser.CreateSubKey(GameConfigKey))
            config!.SetValue("GameDVR_Enabled", enabled ? 1 : 0, RegistryValueKind.DWord);
    }

    private int? ReadEpp(out string detail)
    {
        CommandResult result = RunCapture("powercfg.exe", "/query", "SCHEME_CURRENT", ProcessorSubgroup, EppAlias);
        detail = string.IsNullOrWhiteSpace(result.Output) ? result.Error : result.Output.Trim();
        if (result.ExitCode != 0) return null;

        MatchCollection matches = Regex.Matches(result.Output, @"0x([0-9a-fA-F]{1,8})");
        if (matches.Count < 2) return null;
        string acHex = matches[matches.Count - 2].Groups[1].Value;
        if (!int.TryParse(acHex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int value) || value is < 0 or > 100)
            return null;
        return value;
    }

    private void SetEpp(int value)
    {
        if (value is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(value));
        CommandResult set = RunCapture("powercfg.exe", "/setacvalueindex", "SCHEME_CURRENT", ProcessorSubgroup, EppAlias, value.ToString(CultureInfo.InvariantCulture));
        if (set.ExitCode != 0)
            throw new InvalidOperationException("Windows не смогла изменить EPP. Возможно, процессор или активная схема питания не поддерживает этот параметр.\n" + set.Output + set.Error);

        CommandResult activate = RunCapture("powercfg.exe", "/setactive", "SCHEME_CURRENT");
        if (activate.ExitCode != 0)
            throw new InvalidOperationException("Значение EPP записано, но Windows не смогла повторно активировать схему питания.\n" + activate.Output + activate.Error);

        Log($"CPU EPP от сети установлен: {value}/100.");
        SetStatus($"CPU EPP: {value}/100", true);
    }

    private string GetActivePowerPlan()
    {
        CommandResult result = RunCapture("powercfg.exe", "/getactivescheme");
        string output = (result.Output + " " + result.Error).Trim();
        return string.IsNullOrWhiteSpace(output) ? "Не удалось определить" : output;
    }

    private bool? ReadTrimEnabled()
    {
        CommandResult result = RunCapture("fsutil.exe", "behavior", "query", "DisableDeleteNotify");
        Match match = Regex.Match(result.Output, @"NTFS\s+DisableDeleteNotify\s*=\s*(\d+)", RegexOptions.IgnoreCase);
        if (!match.Success) return null;
        return match.Groups[1].Value == "0";
    }

    private void EnableTrim()
    {
        CommandResult result = RunCapture("fsutil.exe", "behavior", "set", "DisableDeleteNotify", "0");
        if (result.ExitCode != 0)
            throw new InvalidOperationException("Не удалось включить TRIM.\n" + result.Output + result.Error);
        Log("TRIM для NTFS включён.");
        SetStatus("TRIM включён", true);
        ShowMemoryStorage();
    }

    private bool? ReadAutomaticPagefile()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT AutomaticManagedPagefile FROM Win32_ComputerSystem");
            foreach (ManagementObject item in searcher.Get())
                return Convert.ToBoolean(item["AutomaticManagedPagefile"]);
        }
        catch { }
        return null;
    }

    private void SetAutomaticPagefile()
    {
        using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_ComputerSystem");
        foreach (ManagementObject item in searcher.Get())
        {
            using (item)
            {
                item["AutomaticManagedPagefile"] = true;
                item.Put();
            }
        }
    }

    private bool? ReadMemoryCompression()
    {
        string output = RunPowerShellOutput("$ErrorActionPreference='SilentlyContinue'; $m=Get-MMAgent; if($null -ne $m){ [string]$m.MemoryCompression }");
        string value = output.Trim().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? "";
        return bool.TryParse(value, out bool enabled) ? enabled : null;
    }

    private void EnableMemoryCompression()
    {
        string output = RunPowerShellOutput("$ErrorActionPreference='Stop'; Enable-MMAgent -MemoryCompression; 'Memory compression enabled'");
        if (!output.Contains("enabled", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Windows не подтвердила включение сжатия памяти.\n" + output);
        Log("Сжатие памяти Windows включено.");
        SetStatus("Сжатие памяти включено", true);
        ShowMemoryStorage();
    }

    private string ReadHagsState()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers");
            object? value = key?.GetValue("HwSchMode");
            if (value is null) return "Не задано явно (решает Windows/драйвер)";
            int mode = Convert.ToInt32(value);
            return mode == 2 ? "Включено" : mode == 1 ? "Отключено" : "Значение " + mode;
        }
        catch { return "Не удалось прочитать"; }
    }

    private List<RssAdapter> GetRssAdapters()
    {
        string output = RunPowerShellOutput(
            "$ErrorActionPreference='SilentlyContinue'; " +
            "$items=Get-NetAdapterRss -ErrorAction SilentlyContinue; " +
            "if($null -eq $items){ 'RSS_NONE' } else { foreach($item in $items){ Write-Output ($item.Name + '|' + [string]$item.Enabled) } }");
        var adapters = new List<RssAdapter>();
        foreach (string line in output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            int divider = line.LastIndexOf('|');
            if (divider <= 0) continue;
            string name = line[..divider].Trim();
            if (bool.TryParse(line[(divider + 1)..].Trim(), out bool enabled))
                adapters.Add(new RssAdapter(name, enabled));
        }
        return adapters;
    }

    private void EnableRss(string adapterName)
    {
        if (!Confirm($"Включить RSS на адаптере «{adapterName}»?\n\nWindows перезапустит сетевой адаптер, соединение может кратковременно пропасть."))
            return;
        string escaped = adapterName.Replace("'", "''", StringComparison.Ordinal);
        string script = "$ErrorActionPreference='Stop'; Enable-NetAdapterRss -Name '" + escaped + "' -Confirm:$false; 'RSS enabled'";
        string output = RunPowerShellOutput(script);
        if (!output.Contains("RSS enabled", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("PowerShell не подтвердила включение RSS.\n" + output);
        Log("RSS включён на адаптере: " + adapterName);
        SetStatus("RSS включён", true);
        ShowNetwork();
    }

    private void ApplyVisualProfileNotUsed() { }

    private void OpenNvidiaControlPanel()
    {
        try
        {
            Process.Start(new ProcessStartInfo("nvcplui.exe") { UseShellExecute = true });
            Log("Открыта панель управления NVIDIA.");
        }
        catch
        {
            OpenSettings("ms-settings:display-graphics");
            Log("Панель NVIDIA не найдена; открыты настройки графики Windows.");
        }
    }

    private void OpenSettings(string uri) => OpenUri(uri);

    private void OpenUri(string uri)
    {
        Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
        Log("Открыты системные настройки.");
    }

    private void StartProcess(string executable, string arguments)
    {
        Process.Start(new ProcessStartInfo(executable, arguments) { UseShellExecute = true });
        Log("Запущено: " + executable + ".");
    }

    private void RunShellCommand(string executable, string arguments, string label)
    {
        Process.Start(new ProcessStartInfo(executable, arguments) { UseShellExecute = true });
        Log(label + ": команда запущена в отдельном окне.");
        SetStatus(label + ": выполняется", true);
    }

    private static string RunPowerShellOutput(string script)
    {
        string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
        CommandResult result = RunCapture("powershell.exe", "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-EncodedCommand", encoded);
        return result.ExitCode == 0 ? result.Output : result.Output + Environment.NewLine + result.Error;
    }

    private static CommandResult RunCapture(string executable, params string[] arguments)
    {
        try
        {
            var info = new ProcessStartInfo
            {
                FileName = executable,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            foreach (string argument in arguments) info.ArgumentList.Add(argument);

            using var process = new Process { StartInfo = info };
            if (!process.Start()) return new CommandResult(-1, "", "Процесс не запустился.");
            Task<string> stdout = process.StandardOutput.ReadToEndAsync();
            Task<string> stderr = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(20000))
            {
                try { process.Kill(true); } catch { }
                return new CommandResult(-1, "", "Превышено время ожидания команды.");
            }
            Task.WaitAll(stdout, stderr);
            return new CommandResult(process.ExitCode, stdout.Result, stderr.Result);
        }
        catch (Exception ex)
        {
            return new CommandResult(-1, "", ex.Message);
        }
    }

    private static string GetCpuName()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            return key?.GetValue("ProcessorNameString")?.ToString()?.Trim() ?? Environment.ProcessorCount + " логических потоков";
        }
        catch { return Environment.ProcessorCount + " логических потоков"; }
    }

    private static string GetGpuName()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController");
            var names = new List<string>();
            foreach (ManagementObject item in searcher.Get())
            {
                using (item)
                {
                    string name = item["Name"]?.ToString() ?? "";
                    if (!string.IsNullOrWhiteSpace(name) && !name.Contains("Microsoft Basic", StringComparison.OrdinalIgnoreCase))
                        names.Add(name.Trim());
                }
            }
            return names.Count == 0 ? "Не удалось определить" : string.Join(" / ", names.Distinct());
        }
        catch { return "Не удалось определить"; }
    }

    private static string GetRam()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem");
            foreach (ManagementObject item in searcher.Get())
            {
                using (item)
                    return (Convert.ToDouble(item["TotalPhysicalMemory"]) / 1073741824d).ToString("0.0", CultureInfo.InvariantCulture) + " ГБ";
            }
        }
        catch { }
        return "Не удалось определить";
    }

    private static string RunMemoryDetail()
    {
        return "Windows управляет использованием физической памяти и файлом подкачки.";
    }

    private static string EscapePowerShell(string value) => value.Replace("'", "''", StringComparison.Ordinal);

    private void Execute(string label, Action action)
    {
        try { action(); }
        catch (Exception ex)
        {
            Log($"{label}: ошибка — {ex.Message}");
            SetStatus($"Ошибка: {label}", false);
            MessageBox.Show(this, ex.Message, "Ошибка выполнения", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private bool Confirm(string message)
    {
        return MessageBox.Show(this, message, "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
    }

    private static string GetWindowsVersion()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            string product = key?.GetValue("ProductName")?.ToString() ?? "Windows";
            string display = key?.GetValue("DisplayVersion")?.ToString() ?? "";
            return string.IsNullOrWhiteSpace(display) ? product : product + " · " + display;
        }
        catch { return Environment.OSVersion.VersionString; }
    }

    private void Log(string message)
    {
        activity.Insert(0, DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "   " + message);
        while (activity.Count > 4) activity.RemoveAt(activity.Count - 1);
    }

    private void SetStatus(string message, bool successful)
    {
        StatusText.Text = message;
        StatusDot.Fill = successful
            ? new SolidColorBrush(Color.FromRgb(121, 215, 181))
            : new SolidColorBrush(Color.FromRgb(255, 170, 130));
    }

    private sealed record CommandResult(int ExitCode, string Output, string Error);
    private sealed record ProcessChoice(int Id, string Caption);
    private sealed record RssAdapter(string Name, bool Enabled);

    private sealed class ProfileBackup
    {
        public bool GameMode { get; set; }
        public bool Capture { get; set; }
        public int? Epp { get; set; }
    }
}