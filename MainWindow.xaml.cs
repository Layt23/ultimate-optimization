using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Security.Principal;
using System.Text;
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
    private WrapPanel? activeCardGroup;
    private readonly List<(Button Button, PathShape Icon)> navigation = new();
    private readonly Brush glass = new SolidColorBrush(Color.FromArgb(34, 255, 255, 255));
    private readonly Brush glassBorder = new SolidColorBrush(Color.FromArgb(48, 255, 255, 255));
    private readonly Brush textPrimary = new SolidColorBrush(Color.FromRgb(242, 247, 255));
    private readonly Brush textSecondary = new SolidColorBrush(Color.FromRgb(164, 180, 204));
    private readonly Brush textMuted = new SolidColorBrush(Color.FromRgb(112, 132, 160));
    private readonly Brush accent = new SolidColorBrush(Color.FromRgb(151, 185, 255));
    private readonly Brush accentFill = new SolidColorBrush(Color.FromArgb(54, 117, 153, 235));
    private readonly string tempPath = Path.GetTempPath();

    private const string HighPerformancePlan = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
    private const string BalancedPlan = "381b4222-f694-41f0-9685-ff5bb260df2e";

    public MainWindow()
    {
        InitializeComponent();
        Icon = CreateWindowIcon();
        LogItems.ItemsSource = activity;
        ContentHost.SizeChanged += (_, _) => UpdateResponsiveCards();

        AddNavigation("Главная", "M3,10 L12,3 21,10 21,20 14,20 14,14 10,14 10,20 3,20 Z", ShowOverview);
        AddNavigation("Игры", "M6,9 C4,9 3,10.5 3,12.5 L4,17 C4.5,19 6.5,19.5 8,18 L10,16 L14,16 L16,18 C17.5,19.5 19.5,19 20,17 L21,12.5 C21,10.5 20,9 18,9 Z M7,12 L10,12 M8.5,10.5 L8.5,13.5 M16,12 L16.1,12 M18,14 L18.1,14", ShowGaming);
        AddNavigation("Система", "M12,3 L14,5 L17,5 L18,8 L21,10 L20,13 L21,16 L18,18 L17,21 L14,21 L12,23 L10,21 L7,21 L6,18 L3,16 L4,13 L3,10 L6,8 L7,5 L10,5 Z M12,9 A3,3 0 1 0 12.01,9", ShowSystem);
        AddNavigation("Сеть", "M12,3 A9,9 0 1 0 12.01,3 M3.5,9 L20.5,9 M3.5,15 L20.5,15 M12,3 C8,7 8,17 12,21 M12,3 C16,7 16,17 12,21", ShowNetwork);
        AddNavigation("Очистка", "M4,19 L10,13 M8,5 L19,16 M5,8 L16,19 M14,3 L21,10 M3,21 L8,16", ShowClean);
        AddNavigation("Диагностика", "M3,12 L7,12 L10,5 L14,19 L17,12 L21,12", ShowDiagnostics);
        AddNavigation("Инструменты", "M4,6 L20,6 M4,12 L20,12 M4,18 L20,18 M9,3 L9,9 M15,9 L15,15 M7,15 L7,21", ShowAdvanced);

        SelectPageButton("Главная");
        ShowOverview();
        Log("Приложение запущено. Все основные разделы доступны на русском языке.");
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
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(160, 255, 255, 255)), null, new Point(23, 18), 2.2, 2.2);
        }
        var bitmap = new RenderTargetBitmap(64, 64, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    private void TopBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
            return;

        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }

        try { DragMove(); }
        catch (InvalidOperationException) { }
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

    private void SetPage(string title, string subtitle)
    {
        PageTitle.Text = title;
        PageSubtitle.Text = subtitle;
        ContentHost.Children.Clear();
        activeCardGroup = null;
    }

    private Border GlassCard(Thickness? padding = null, Thickness? margin = null)
    {
        return new Border
        {
            CornerRadius = new CornerRadius(23),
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
            Padding = padding ?? new Thickness(20),
            Margin = margin ?? new Thickness(0, 0, 0, 14),
            Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 24,
                ShadowDepth = 5,
                Opacity = 0.18,
                Color = Color.FromRgb(0, 0, 0)
            }
        };
    }

    private TextBlock SectionHeading(string title, string? detail = null)
    {
        var panel = new StackPanel { Margin = new Thickness(5, 14, 0, 10) };
        panel.Children.Add(new TextBlock
        {
            Text = title.ToUpperInvariant(),
            Foreground = textMuted,
            FontSize = 9,
            FontWeight = FontWeights.Bold,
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
        activeCardGroup = new WrapPanel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(0, 0, 0, 2)
        };
        ContentHost.Children.Add(activeCardGroup);
        return (TextBlock)panel.Children[0];
    }

    private void AddHero()
    {
        var card = GlassCard(new Thickness(26), new Thickness(0, 0, 0, 16));
        card.Background = new LinearGradientBrush(
            new GradientStopCollection
            {
                new GradientStop(Color.FromArgb(104, 100, 130, 223), 0),
                new GradientStop(Color.FromArgb(67, 87, 160, 202), 0.55),
                new GradientStop(Color.FromArgb(48, 255, 255, 255), 1)
            }, 15);

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });

        var copy = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var capsule = new Border
        {
            CornerRadius = new CornerRadius(9),
            Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(54, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(10, 5, 10, 5),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = new TextBlock { Text = "УМНЫЕ ИНСТРУМЕНТЫ WINDOWS", Foreground = Brushes.White, FontSize = 8.5, FontWeight = FontWeights.Bold }
        };
        copy.Children.Add(capsule);
        copy.Children.Add(new TextBlock
        {
            Text = "Твой компьютер.\nТвои правила.",
            Foreground = textPrimary,
            FontSize = 30,
            FontWeight = FontWeights.SemiBold,
            LineHeight = 35,
            Margin = new Thickness(0, 13, 0, 7)
        });
        copy.Children.Add(new TextBlock
        {
            Text = "Игровые настройки, обслуживание и диагностика — в одном аккуратном центре управления.",
            Foreground = new SolidColorBrush(Color.FromRgb(217, 228, 246)),
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 610
        });

        var openGaming = new Button
        {
            Content = "НАСТРОИТЬ ИГРЫ  〉",
            Style = (Style)FindResource("GlassActionButtonStyle"),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 19, 0, 0)
        };
        openGaming.Click += (_, _) =>
        {
            SelectPageButton("Игры");
            ShowGaming();
        };
        copy.Children.Add(openGaming);
        grid.Children.Add(copy);

        var emblem = new Grid { Width = 150, Height = 150, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var glow = new EllipseShape
        {
            Width = 146,
            Height = 146,
            Fill = new RadialGradientBrush(Color.FromArgb(112, 174, 202, 255), Color.FromArgb(0, 132, 171, 235)),
            Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 9 }
        };
        emblem.Children.Add(glow);
        var ring = new EllipseShape
        {
            Width = 110,
            Height = 110,
            Stroke = new SolidColorBrush(Color.FromArgb(112, 233, 244, 255)),
            StrokeThickness = 1.2,
            Fill = new SolidColorBrush(Color.FromArgb(25, 255, 255, 255))
        };
        emblem.Children.Add(ring);
        var logo = new Grid { Width = 84, Height = 84 };
        logo.Children.Add(new PathShape
        {
            Data = Geometry.Parse("M 11,45 C 8,25 25,12 43,17 C 62,22 67,43 55,58 C 42,73 18,64 13,50"),
            Stroke = new LinearGradientBrush(Color.FromRgb(215, 250, 255), Color.FromRgb(82, 205, 255), 35),
            StrokeThickness = 6,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Fill = Brushes.Transparent
        });
        logo.Children.Add(new PathShape
        {
            Data = Geometry.Parse("M 20,23 C 37,9 62,21 61,40 C 60,58 42,69 26,58 C 12,48 13,31 20,23"),
            Stroke = new LinearGradientBrush(Color.FromRgb(234, 213, 255), Color.FromRgb(144, 126, 255), 45),
            StrokeThickness = 5,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Fill = Brushes.Transparent
        });
        logo.Children.Add(new PathShape
        {
            Data = Geometry.Parse("M 42,26 L 56,40 L 42,54 L 28,40 Z"),
            Fill = new LinearGradientBrush(Colors.White, Color.FromRgb(190, 235, 255), 45),
            Stroke = new SolidColorBrush(Color.FromArgb(190, 255, 255, 255)),
            StrokeThickness = 1
        });
        logo.Effect = new System.Windows.Media.Effects.DropShadowEffect
        { BlurRadius = 17, ShadowDepth = 0, Opacity = 0.55, Color = Color.FromRgb(135, 205, 255) };
        emblem.Children.Add(logo);
        Grid.SetColumn(emblem, 1);
        grid.Children.Add(emblem);

        card.Child = grid;
        ContentHost.Children.Add(card);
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

    private void AddStatCards()
    {
        double available = GetContentWidth();
        int columns = available >= 980 ? 3 : 2;
        double cardWidth = Math.Max(210, (available - 34) / columns);
        var cards = new[]
        {
            StatCard("ПРОЦЕССОР", GetCpuName(), "Модель процессора"),
            StatCard("ОПЕРАТИВНАЯ ПАМЯТЬ", GetRam(), "Установленная память"),
            StatCard("СИСТЕМА", Environment.Is64BitOperatingSystem ? "Windows · 64 бит" : "Windows · 32 бит", GetWindowsVersion())
        };
        foreach (var card in cards)
        {
            card.Width = cardWidth;
            card.Tag = "responsive-stat";
            card.Margin = new Thickness(0, 0, 12, 12);
            activeCardGroup?.Children.Add(card);
        }
    }

    private Border StatCard(string label, string value, string detail)
    {
        var card = GlassCard(new Thickness(17), new Thickness(0, 0, 12, 12));
        card.MinHeight = 124;
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = label, Foreground = textMuted, FontSize = 8.5, FontWeight = FontWeights.Bold });
        stack.Children.Add(new TextBlock { Text = value, Foreground = textPrimary, FontSize = 14, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 4) });
        stack.Children.Add(new TextBlock { Text = detail, Foreground = textSecondary, FontSize = 10, TextWrapping = TextWrapping.Wrap });
        card.Child = stack;
        return card;
    }

    private void ShowOverview()
    {
        SetPage("Главная", "Сводка системы и быстрый доступ к основным функциям.");
        AddHero();
        SectionHeading("Сведения о компьютере", "Информация считывается из Windows.");
        AddStatCards();

        var info = GlassCard(new Thickness(18));
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = "СОСТОЯНИЕ СИСТЕМЫ", Foreground = textMuted, FontSize = 9, FontWeight = FontWeights.Bold });
        stack.Children.Add(InfoLine("Права администратора", IsAdministrator() ? "Есть" : "Нет — некоторые действия потребуют подтверждения"));
        stack.Children.Add(InfoLine("Версия Windows", GetWindowsVersion()));
        stack.Children.Add(InfoLine("Временная папка", tempPath));
        info.Child = stack;
        ContentHost.Children.Add(info);

        SectionHeading("Быстрый доступ");
        AddActionCard("Диспетчер задач", "Посмотреть загрузку процессора, видеокарты, памяти и процессов.", "ОТКРЫТЬ", () => StartProcess("taskmgr.exe", ""));
        AddActionCard("Параметры Windows", "Перейти к системным настройкам.", "ОТКРЫТЬ", () => OpenSettings("ms-settings:"));
    }

    private UIElement InfoLine(string label, string value)
    {
        var grid = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(new TextBlock { Text = label, Foreground = textMuted, FontSize = 11 });
        var valueBlock = new TextBlock { Text = value, Foreground = textPrimary, FontSize = 11, TextWrapping = TextWrapping.Wrap };
        Grid.SetColumn(valueBlock, 1);
        grid.Children.Add(valueBlock);
        return grid;
    }

    private void ShowGaming()
    {
        SetPage("Игры", "Игровые параметры Windows. Каждый переключатель показывает текущее состояние.");
        SectionHeading("Игровой профиль", "Изменения применяются сразу и могут быть отменены тем же переключателем.");

        AddToggleCard(
            "Игровой режим Windows",
            "Помогает Windows расставлять приоритеты для игр.",
            ReadGameMode,
            SetGameMode);

        AddToggleCard(
            "Фоновая запись игровых клипов",
            "Отключение может уменьшить фоновую нагрузку, но запись клипов Xbox Game Bar перестанет работать.",
            ReadGameCapture,
            SetGameCapture);

        AddToggleCard(
            "План высокой производительности",
            "Переключает схему питания Windows. На ноутбуках может увеличить расход батареи.",
            ReadHighPerformance,
            SetHighPerformance);

        SectionHeading("Игровые инструменты");
        AddActionCard("Параметры графики", "Назначение предпочтительной видеокарты для приложений.", "ОТКРЫТЬ", () => OpenSettings("ms-settings:display-advancedgraphics"));
        AddActionCard("Игровая панель", "Настройки Xbox Game Bar и игровых функций.", "ОТКРЫТЬ", () => OpenSettings("ms-settings:gaming-gamebar"));
    }

    private void ShowSystem()
    {
        SetPage("Система", "Управление запуском, графикой и системными настройками.");
        SectionHeading("Параметры Windows");
        AddActionCard("Автозагрузка приложений", "Отключай ненужные программы, которые стартуют вместе с Windows.", "ОТКРЫТЬ", () => OpenSettings("ms-settings:startupapps"));
        AddActionCard("Параметры графики", "Настройки частоты обновления, HDR и графических предпочтений.", "ОТКРЫТЬ", () => OpenSettings("ms-settings:display-advancedgraphics"));
        AddActionCard("Центр обновления Windows", "Проверка обновлений системы и драйверов.", "ОТКРЫТЬ", () => OpenSettings("ms-settings:windowsupdate"));
        AddActionCard("Диспетчер задач", "Контроль приложений, процессов и производительности.", "ОТКРЫТЬ", () => StartProcess("taskmgr.exe", ""));
        AddActionCard("Сведения о системе", "Подробная информация об оборудовании и компонентах Windows.", "ОТКРЫТЬ", () => StartProcess("msinfo32.exe", ""));
    }

    private void ShowNetwork()
    {
        SetPage("Сеть", "Диагностика и обслуживание сетевого подключения.");
        SectionHeading("Сетевые инструменты");
        AddActionCard("Очистить DNS-кэш", "Удаляет локальные записи DNS. Иногда помогает при проблемах с открытием сайтов.", "ВЫПОЛНИТЬ", () => RunCommand("ipconfig.exe", "/flushdns", "Очистка DNS"));
        AddActionCard("Показать конфигурацию сети", "Откроет подробные сведения об IP-адресах, шлюзе и DNS.", "ПОКАЗАТЬ", () => RunConsoleCommand("ipconfig.exe", "/all", "Сведения о сети"));
        AddActionCard("Сбросить Winsock", "Восстанавливает каталог сетевых интерфейсов. После сброса может понадобиться перезагрузка.", "СБРОСИТЬ", () =>
        {
            if (Confirm("Сбросить Winsock? Это может повлиять на сетевые приложения и потребовать перезагрузку компьютера."))
                RunConsoleCommand("netsh.exe", "winsock reset", "Сброс Winsock");
        });
        AddActionCard("Параметры сети", "Открыть состояние подключения и свойства сети Windows.", "ОТКРЫТЬ", () => OpenSettings("ms-settings:network-status"));
    }

    private void ShowClean()
    {
        SetPage("Очистка", "Аккуратное обслуживание временных файлов и SSD.");
        SectionHeading("Освобождение места");
        AddActionCard("Очистить временные файлы", "Удаляет содержимое пользовательской TEMP-папки. Занятые файлы будут пропущены.", "ОЧИСТИТЬ", () =>
        {
            if (Confirm("Удалить временные файлы текущего пользователя? Личные документы и файлы загрузок не затрагиваются."))
                Execute("Очистка TEMP", CleanTemp);
        });
        AddActionCard("Оптимизировать SSD (TRIM)", "Запускает штатную команду Windows для отправки TRIM на диск C:.", "ЗАПУСТИТЬ", () =>
        {
            if (Confirm("Запустить оптимизацию диска C:? Windows выполнит штатную операцию TRIM."))
                RunCommand("defrag.exe", "C: /L", "Оптимизация SSD");
        });
        AddActionCard("Очистка диска Windows", "Встроенная утилита Windows для поиска временных и системных файлов.", "ОТКРЫТЬ", () => StartProcess("cleanmgr.exe", ""));
    }

    private void ShowDiagnostics()
    {
        SetPage("Диагностика", "Штатные средства проверки и восстановления Windows.");
        SectionHeading("Проверка и восстановление");
        AddActionCard("Проверка системных файлов (SFC)", "Найти и восстановить повреждённые системные файлы.", "ЗАПУСТИТЬ", () => RunConsoleCommand("sfc.exe", "/scannow", "Проверка системных файлов"));
        AddActionCard("Восстановление образа Windows (DISM)", "Проверить и восстановить хранилище компонентов Windows.", "ЗАПУСТИТЬ", () => RunConsoleCommand("DISM.exe", "/Online /Cleanup-Image /RestoreHealth", "Восстановление образа Windows"));
        AddActionCard("Отчёт DirectX", "Сохранить отчёт dxdiag на рабочий стол.", "СОЗДАТЬ", () =>
        {
            string report = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "dxdiag-report.txt");
            RunCommand("dxdiag.exe", "/t \"" + report + "\"", "Создание отчёта DirectX");
        });
        AddActionCard("Просмотр событий", "Открыть журналы Windows для поиска ошибок и предупреждений.", "ОТКРЫТЬ", () => StartProcess("eventvwr.msc", ""));
    }

    private void ShowAdvanced()
    {
        SetPage("Инструменты", "Дополнительные системные средства. Используй их осознанно.");
        SectionHeading("Расширенные инструменты");
        AddActionCard("Создать точку восстановления", "Создать точку перед ручными изменениями системы. В Windows должна быть включена защита системы.", "СОЗДАТЬ", () =>
        {
            if (Confirm("Попробовать создать точку восстановления Windows?"))
                RunConsoleCommand("powershell.exe", "-NoProfile -Command \"Checkpoint-Computer -Description 'Before Ultimate Optimization' -RestorePointType 'MODIFY_SETTINGS'\"", "Точка восстановления");
        });
        AddActionCard("Службы Windows", "Просмотр состояния системных служб. Не отключай неизвестные службы.", "ОТКРЫТЬ", () => StartProcess("services.msc", ""));
        AddActionCard("Планировщик заданий", "Просмотр запланированных задач Windows и приложений.", "ОТКРЫТЬ", () => StartProcess("taskschd.msc", ""));
        AddActionCard("Параметры восстановления", "Встроенные средства восстановления и сброса Windows.", "ОТКРЫТЬ", () => OpenSettings("ms-settings:recovery"));
    }

    private void AddToggleCard(string title, string description, Func<bool> readValue, Action<bool> writeValue)
    {
        bool initialValue;
        try { initialValue = readValue(); }
        catch { initialValue = false; }

        var card = GlassCard(new Thickness(19, 17, 19, 17), new Thickness(0, 0, 14, 14));
        card.Width = ResponsiveCardWidth();
        card.MinHeight = 116;
        card.Tag = "responsive-card";
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 15, 0) };
        textStack.Children.Add(new TextBlock { Text = title, Foreground = textPrimary, FontSize = 13.5, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        textStack.Children.Add(new TextBlock
        {
            Text = description, Foreground = textSecondary, FontSize = 10.5,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0)
        });
        grid.Children.Add(textStack);

        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var state = new TextBlock
        {
            Text = initialValue ? "ВКЛ." : "ВЫКЛ.", Foreground = initialValue ? accent : textMuted,
            FontSize = 9, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 11, 0), MinWidth = 37, TextAlignment = TextAlignment.Right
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
        var card = GlassCard(new Thickness(19, 17, 19, 17), new Thickness(0, 0, 14, 14));
        card.Width = ResponsiveCardWidth();
        card.MinHeight = 158;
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
        titleLine.Children.Add(new TextBlock
        {
            Text = title, Foreground = textPrimary, FontSize = 13.2,
            FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap
        });
        layout.Children.Add(titleLine);

        var descriptionBlock = new TextBlock
        {
            Text = description, Foreground = textSecondary, FontSize = 10.5,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(18, 9, 3, 15),
            VerticalAlignment = VerticalAlignment.Top
        };
        Grid.SetRow(descriptionBlock, 1);
        layout.Children.Add(descriptionBlock);

        var button = new Button
        {
            Content = buttonText + "   ›", Style = (Style)FindResource("GlassActionButtonStyle"),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
            MinWidth = 132
        };
        button.Click += (_, _) => Execute(title, action);
        Grid.SetRow(button, 2);
        layout.Children.Add(button);

        card.Child = layout;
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
        if (width < 400) width = Math.Max(700, ActualWidth - 330);
        return width;
    }

    private double ResponsiveCardWidth()
    {
        double width = GetContentWidth();
        return width >= 740 ? Math.Max(330, (width - 34) / 2) : Math.Max(300, width - 12);
    }

    private void UpdateResponsiveCards()
    {
        double width = GetContentWidth();
        double actionWidth = width >= 740 ? Math.Max(330, (width - 34) / 2) : Math.Max(300, width - 12);
        double statWidth = Math.Max(210, (width - 34) / (width >= 980 ? 3 : 2));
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

    private void Execute(string label, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Log($"{label}: ошибка — {ex.Message}");
            SetStatus($"Ошибка: {label}", false);
            MessageBox.Show(this, ex.Message, "Ошибка выполнения", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void RunCommand(string executable, string arguments, string label)
    {
        var info = new ProcessStartInfo(executable, arguments) { UseShellExecute = true };
        Process.Start(info);
        Log($"{label}: команда запущена.");
        SetStatus($"{label}: запущено", true);
    }

    private void RunConsoleCommand(string executable, string arguments, string label)
    {
        string commandLine = executable + " " + arguments;
        var info = new ProcessStartInfo("cmd.exe", "/k " + commandLine) { UseShellExecute = true };
        Process.Start(info);
        Log($"{label}: открыто отдельное окно командной строки.");
        SetStatus($"{label}: выполняется в отдельном окне", true);
    }

    private void StartProcess(string executable, string arguments)
    {
        Process.Start(new ProcessStartInfo(executable, arguments) { UseShellExecute = true });
        Log($"Открыто: {executable}.");
    }

    private void OpenSettings(string uri)
    {
        Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
        Log("Открыты параметры Windows.");
    }

    private bool Confirm(string message)
    {
        return MessageBox.Show(this, message, "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
    }

    private void CleanTemp()
    {
        int deletedFiles = 0;
        int skippedFiles = 0;
        long bytesFreed = 0;

        foreach (string file in Directory.EnumerateFiles(tempPath, "*", SearchOption.TopDirectoryOnly))
        {
            try
            {
                var info = new FileInfo(file);
                long length = info.Length;
                info.Delete();
                bytesFreed += length;
                deletedFiles++;
            }
            catch { skippedFiles++; }
        }

        foreach (string directory in Directory.EnumerateDirectories(tempPath, "*", SearchOption.TopDirectoryOnly))
        {
            try { Directory.Delete(directory, true); }
            catch { skippedFiles++; }
        }

        Log($"TEMP очищена. Удалено файлов: {deletedFiles}; пропущено занятых элементов: {skippedFiles}; освобождено около {bytesFreed / 1048576} МБ.");
        SetStatus("Очистка временных файлов завершена", true);
    }

    private bool ReadGameMode()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\GameBar");
        return Convert.ToInt32(key?.GetValue("AutoGameModeEnabled", 1) ?? 1) != 0;
    }

    private void SetGameMode(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\GameBar");
        key!.SetValue("AutoGameModeEnabled", enabled ? 1 : 0, RegistryValueKind.DWord);
        key.SetValue("AllowAutoGameMode", enabled ? 1 : 0, RegistryValueKind.DWord);
    }

    private bool ReadGameCapture()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\GameDVR");
        return Convert.ToInt32(key?.GetValue("AppCaptureEnabled", 1) ?? 1) != 0;
    }

    private void SetGameCapture(bool enabled)
    {
        using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\GameDVR"))
            key!.SetValue("AppCaptureEnabled", enabled ? 1 : 0, RegistryValueKind.DWord);
        using (var key = Registry.CurrentUser.CreateSubKey(@"System\GameConfigStore"))
            key!.SetValue("GameDVR_Enabled", enabled ? 1 : 0, RegistryValueKind.DWord);
    }

    private bool ReadHighPerformance()
    {
        string active = CaptureOutput("powercfg.exe", "/getactivescheme");
        return active.Contains(HighPerformancePlan, StringComparison.OrdinalIgnoreCase) ||
               active.Contains("Высокая производительность", StringComparison.OrdinalIgnoreCase) ||
               active.Contains("High performance", StringComparison.OrdinalIgnoreCase) ||
               active.Contains("Ultimate Performance", StringComparison.OrdinalIgnoreCase);
    }

    private void SetHighPerformance(bool enabled)
    {
        string scheme = enabled ? "SCHEME_MIN" : "SCHEME_BALANCED";
        var process = Process.Start(new ProcessStartInfo("powercfg.exe", "/setactive " + scheme) { UseShellExecute = true });
        Log(enabled ? "Выбран план высокой производительности." : "Выбран сбалансированный план питания.");
    }

    private static string CaptureOutput(string executable, string arguments)
    {
        var info = new ProcessStartInfo(executable, arguments)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        using var process = Process.Start(info);
        if (process is null) return string.Empty;
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit(5000);
        return output;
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

    private static string GetRam()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem");
            foreach (ManagementObject item in searcher.Get())
                return (Convert.ToDouble(item["TotalPhysicalMemory"]) / 1073741824d).ToString("0.0") + " ГБ";
        }
        catch { }
        return "Не удалось определить";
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

    private static bool IsAdministrator()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch { return false; }
    }

    private void Log(string message)
    {
        activity.Insert(0, DateTime.Now.ToString("HH:mm:ss") + "   " + message);
        while (activity.Count > 3)
            activity.RemoveAt(activity.Count - 1);
    }

    private void SetStatus(string message, bool successful)
    {
        StatusText.Text = message;
        StatusDot.Fill = successful
            ? new SolidColorBrush(Color.FromRgb(121, 215, 181))
            : new SolidColorBrush(Color.FromRgb(255, 170, 130));
    }
}