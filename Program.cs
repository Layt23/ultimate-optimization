using System.Diagnostics;
using System.Management;
using System.Security.Principal;
using Microsoft.Win32;

namespace UltimateOptimization;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

sealed class MainForm : Form
{
    readonly Color bg = Color.FromArgb(14, 17, 24);
    readonly Color sidebar = Color.FromArgb(19, 23, 32);
    readonly Color surface = Color.FromArgb(25, 30, 42);
    readonly Color surface2 = Color.FromArgb(32, 39, 54);
    readonly Color accent = Color.FromArgb(105, 130, 255);
    readonly Color muted = Color.FromArgb(151, 161, 181);
    readonly FlowLayoutPanel actions = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.FromArgb(14, 17, 24), Padding = new Padding(2, 8, 12, 8) };
    readonly RichTextBox log = new() { Dock = DockStyle.Fill, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Color.FromArgb(18, 22, 31), ForeColor = Color.FromArgb(195, 205, 222), Font = new Font("Consolas", 9.5f), DetectUrls = false, HideSelection = false };
    readonly Label status = new() { Text = "●  Готов к работе", ForeColor = Color.FromArgb(105, 210, 155), AutoSize = true, Font = new Font("Segoe UI", 9.5f) };
    readonly Label pageTitle = new() { Text = "Обзор", ForeColor = Color.White, Font = new Font("Segoe UI", 22, FontStyle.Bold), AutoSize = true };
    readonly Label pageSubtitle = new() { Text = "Состояние компьютера и быстрые действия", ForeColor = Color.FromArgb(151, 161, 181), Font = new Font("Segoe UI", 9.5f), AutoSize = true };
    readonly string temp = Path.GetTempPath();
    readonly FlowLayoutPanel nav = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.FromArgb(19, 23, 32), Padding = new Padding(14, 8, 14, 8) };
    string currentPage = "Обзор";

    public MainForm()
    {
        Text = "Ultimate Optimization";
        Size = new Size(1180, 780);
        MinimumSize = new Size(980, 650);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = bg; ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);
        DoubleBuffered = true;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = bg };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 226));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var side = new Panel { Dock = DockStyle.Fill, BackColor = sidebar, Padding = new Padding(0) };
        root.Controls.Add(side, 0, 0);
        side.Controls.Add(nav);
        var brand = new Panel { Dock = DockStyle.Top, Height = 112, BackColor = sidebar, Padding = new Padding(20, 20, 10, 10) };
        side.Controls.Add(brand);
        var mark = new Label { Text = "U", Font = new Font("Segoe UI", 22, FontStyle.Bold), ForeColor = Color.White, BackColor = accent, TextAlign = ContentAlignment.MiddleCenter, Size = new Size(48, 48), Location = new Point(18, 22) };
        brand.Controls.Add(mark);
        brand.Controls.Add(new Label { Text = "ULTIMATE", Font = new Font("Segoe UI", 13, FontStyle.Bold), ForeColor = Color.White, AutoSize = true, Location = new Point(77, 24) });
        brand.Controls.Add(new Label { Text = "OPTIMIZATION", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = muted, AutoSize = true, Location = new Point(78, 47) });
        var navHeader = new Label { Text = "РАЗДЕЛЫ", ForeColor = Color.FromArgb(105, 116, 139), Font = new Font("Segoe UI", 8, FontStyle.Bold), AutoSize = true, Padding = new Padding(7, 10, 0, 7) };
        nav.Controls.Add(navHeader);
        AddNav("⌂", "Обзор", ShowOverview);
        AddNav("▣", "Gaming", ShowGaming);
        AddNav("⚙", "System", ShowSystem);
        AddNav("⌁", "Network", ShowNetwork);
        AddNav("✦", "Clean", ShowClean);
        AddNav("▤", "Diagnostics", ShowDiagnostics);
        AddNav("⚒", "Advanced", ShowAdvanced);
        var sideFoot = new Label { Text = "WINDOWS 11  •  x64\nVersion 0.1", ForeColor = Color.FromArgb(105, 116, 139), Font = new Font("Segoe UI", 8), Dock = DockStyle.Bottom, Height = 48, TextAlign = ContentAlignment.MiddleCenter };
        side.Controls.Add(sideFoot);

        var main = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(28, 22, 28, 20), RowCount = 3, ColumnCount = 1, BackColor = bg };
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
        root.Controls.Add(main, 1, 0);

        var header = new Panel { Dock = DockStyle.Fill, BackColor = bg };
        header.Controls.Add(pageTitle);
        pageTitle.Location = new Point(0, 2);
        header.Controls.Add(pageSubtitle);
        pageSubtitle.Location = new Point(2, 43);
        var topRight = new Label { Text = "●  SYSTEM READY", ForeColor = Color.FromArgb(105, 210, 155), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        header.Controls.Add(topRight);
        header.Resize += (_, _) => topRight.Location = new Point(Math.Max(0, header.Width - topRight.Width - 4), 14);
        main.Controls.Add(header, 0, 0);

        var actionCard = MakeCard();
        actionCard.Padding = new Padding(18, 14, 12, 8);
        actionCard.Controls.Add(actions);
        var actionLabel = new Label { Text = "ИНСТРУМЕНТЫ И ДЕЙСТВИЯ", ForeColor = muted, Font = new Font("Segoe UI", 8, FontStyle.Bold), Dock = DockStyle.Top, Height = 23 };
        actionCard.Controls.Add(actionLabel);
        actionLabel.BringToFront();
        main.Controls.Add(actionCard, 0, 1);

        var logCard = MakeCard();
        logCard.Padding = new Padding(18, 13, 18, 13);
        var logTitle = new Label { Text = "ЖУРНАЛ ОПЕРАЦИЙ", ForeColor = muted, Font = new Font("Segoe UI", 8, FontStyle.Bold), Dock = DockStyle.Top, Height = 25 };
        logCard.Controls.Add(log);
        logCard.Controls.Add(logTitle);
        logTitle.BringToFront();
        main.Controls.Add(logCard, 0, 2);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 27, BackColor = bg };
        footer.Controls.Add(status);
        status.Location = new Point(2, 4);
        main.Controls.Add(footer, 0, 2);
        logCard.Controls.Remove(log);
        var logLayout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, BackColor = Color.Transparent };
        logLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
        logLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        logLayout.Controls.Add(logTitle, 0, 0);
        logLayout.Controls.Add(log, 0, 1);
        logCard.Controls.Add(logLayout);
        logTitle.BringToFront();

        Write("Ultimate Optimization запущен. Выбери раздел слева.");
        ShowOverview();
    }

    Panel MakeCard() => new() { Dock = DockStyle.Fill, BackColor = surface, Margin = new Padding(0, 0, 0, 12) };

    void AddNav(string glyph, string title, Action action)
    {
        var b = new Button { Text = glyph + "     " + title, Width = 194, Height = 44, FlatStyle = FlatStyle.Flat, BackColor = sidebar, ForeColor = muted, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 0, 0), Margin = new Padding(0, 2, 0, 3), Cursor = Cursors.Hand, Font = new Font("Segoe UI", 10, FontStyle.Regular) };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = surface2;
        b.Click += (_, _) => { foreach (Control c in nav.Controls) if (c is Button n) { n.BackColor = sidebar; n.ForeColor = muted; } b.BackColor = Color.FromArgb(39, 48, 72); b.ForeColor = Color.White; action(); };
        nav.Controls.Add(b);
    }

    void Reset(string title, string description)
    {
        currentPage = title;
        pageTitle.Text = title;
        pageSubtitle.Text = description;
        log.Clear();
        actions.Controls.Clear();
        Write(title.ToUpperInvariant());
        Write(new string('─', 55));
        Write(description);
        Write("");
    }

    void Write(string s)
    {
        if (log.IsDisposed) return;
        log.AppendText($"[{DateTime.Now:HH:mm:ss}] {s}{Environment.NewLine}");
        log.SelectionStart = log.TextLength;
        log.ScrollToCaret();
    }

    void SetStatus(string s, bool ok = true) { status.Text = (ok ? "●  " : "●  ") + s; status.ForeColor = ok ? Color.FromArgb(105, 210, 155) : Color.FromArgb(255, 170, 105); }

    void ShowOverview()
    {
        Reset("Обзор", "Состояние компьютера и быстрые действия.");
        AddInfo("ОПЕРАЦИОННАЯ СИСТЕМА", Environment.OSVersion.ToString());
        AddInfo("АРХИТЕКТУРА", Environment.Is64BitOperatingSystem ? "64-bit Windows" : "32-bit Windows");
        AddInfo("ПРОЦЕССОРЫ", $"{Environment.ProcessorCount} логических");
        AddInfo("ОПЕРАТИВНАЯ ПАМЯТЬ", GetRam());
        AddInfo("ПРАВА АДМИНИСТРАТОРА", IsAdmin() ? "Доступ подтверждён" : "Не запущено от администратора");
        AddButton("Открыть диспетчер задач", "Посмотреть нагрузку CPU, GPU, памяти и процессов", () => Process.Start("taskmgr.exe"));
        AddButton("Открыть параметры Windows", "Быстрый переход к системным настройкам", () => Process.Start(new ProcessStartInfo("ms-settings:") { UseShellExecute = true }));
    }

    void AddInfo(string title, string value)
    {
        var card = new Panel { Width = Math.Max(500, actions.ClientSize.Width - 28), Height = 58, BackColor = surface2, Margin = new Padding(0, 0, 0, 7), Padding = new Padding(12) };
        card.Controls.Add(new Label { Text = title, ForeColor = muted, Font = new Font("Segoe UI", 7.5f, FontStyle.Bold), Location = new Point(12, 7), AutoSize = true });
        card.Controls.Add(new Label { Text = value, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold), Location = new Point(12, 27), AutoSize = true });
        actions.Controls.Add(card);
    }

    string GetRam()
    {
        try { using var q = new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem"); foreach (ManagementObject x in q.Get()) return $"{Convert.ToDouble(x["TotalPhysicalMemory"]) / 1073741824:0.0} GB"; } catch { }
        return "недоступно";
    }

    void ShowGaming()
    {
        Reset("Gaming", "Игровой профиль Windows без отключения защиты и критичных служб.");
        AddButton("Включить игровой режим", "Активировать Game Mode для текущего пользователя", () => RunSafe("Game Mode", () => { using var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\GameBar"); k!.SetValue("AutoGameModeEnabled", 1, RegistryValueKind.DWord); k.SetValue("AllowAutoGameMode", 1, RegistryValueKind.DWord); }));
        AddButton("Высокая производительность", "Переключить план питания Windows", () => RunCmd("powercfg", "/setactive SCHEME_MIN"));
        AddButton("Сбалансированный режим", "Вернуть стандартный план питания", () => RunCmd("powercfg", "/setactive SCHEME_BALANCED"));
    }

    void ShowSystem()
    {
        Reset("System", "Штатные параметры Windows и управление системой.");
        AddButton("Включить Game Mode", "Игровой режим Windows", () => RunSafe("Game Mode", () => { using var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\GameBar"); k!.SetValue("AutoGameModeEnabled", 1, RegistryValueKind.DWord); }));
        AddButton("Автозагрузка", "Управление приложениями при запуске Windows", () => Process.Start(new ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true }));
        AddButton("Параметры графики", "Настройки GPU для приложений", () => Process.Start(new ProcessStartInfo("ms-settings:display-advancedgraphics") { UseShellExecute = true }));
        AddButton("Диспетчер задач", "Процессы и производительность", () => Process.Start("taskmgr.exe"));
    }

    void ShowNetwork()
    {
        Reset("Network", "Диагностика и обслуживание сетевого подключения.");
        AddButton("Очистить DNS-кэш", "Удалить локальный кэш DNS Windows", () => RunCmd("ipconfig", "/flushdns"));
        AddButton("Показать конфигурацию сети", "IP-адреса, шлюз и DNS", () => RunCmd("ipconfig", "/all"));
        AddButton("Сбросить Winsock", "Может потребоваться перезагрузка компьютера", () => Confirm("Сброс Winsock может потребовать перезагрузку. Продолжить?", () => RunCmd("netsh", "winsock reset")));
        AddButton("Сетевые параметры", "Открыть настройки сети Windows", () => Process.Start(new ProcessStartInfo("ms-settings:network-status") { UseShellExecute = true }));
    }

    void ShowClean()
    {
        Reset("Clean", "Безопасная очистка пользовательских временных файлов.");
        AddButton("Очистить пользовательскую TEMP", "Занятые системой файлы будут пропущены", () => Confirm("Удалить временные файлы из текущей TEMP-папки?", () => RunSafe("Очистка TEMP", () =>
        {
            int count = 0;
            long bytes = 0;
            try
            {
                foreach (var file in Directory.EnumerateFiles(temp, "*", SearchOption.TopDirectoryOnly))
                {
                    try { var info = new FileInfo(file); bytes += info.Length; info.Delete(); count++; }
                    catch { }
                }
                foreach (var directory in Directory.EnumerateDirectories(temp, "*", SearchOption.TopDirectoryOnly))
                {
                    try { Directory.Delete(directory, true); }
                    catch { }
                }
                Write($"Удалено файлов: {count}; освобождено примерно {bytes / 1048576} MB.");
            }
            catch (Exception ex) { Write("Часть TEMP пропущена: " + ex.Message); }
        })));
        AddButton("TRIM для SSD", "Запустить штатную оптимизацию диска C:", () => RunCmd("defrag", "C: /L"));
        AddButton("Очистка диска Windows", "Открыть встроенную утилиту cleanmgr", () => Process.Start("cleanmgr.exe"));
    }

    void ShowDiagnostics()
    {
        Reset("Diagnostics", "Встроенные инструменты проверки Windows.");
        AddButton("Проверка системных файлов (SFC)", "Поиск и восстановление повреждённых файлов", () => RunCmd("sfc", "/scannow"));
        AddButton("Восстановление образа Windows (DISM)", "Проверка и восстановление системного образа", () => RunCmd("DISM", "/Online /Cleanup-Image /RestoreHealth"));
        AddButton("Отчёт DirectX", "Сохранить dxdiag-report.txt на рабочий стол", () => RunCmd("dxdiag", "/t \"" + Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "dxdiag-report.txt") + "\""));
        AddButton("Сведения о системе", "Открыть msinfo32", () => RunCmd("msinfo32", ""));
    }

    void ShowAdvanced()
    {
        Reset("Advanced", "Расширенные штатные инструменты Windows.");
        AddButton("Создать точку восстановления", "Сохранить точку перед дальнейшими изменениями", () => RunCmd("powershell", "-NoProfile -Command \"Checkpoint-Computer -Description 'Before Ultimate Optimization' -RestorePointType 'MODIFY_SETTINGS'\""));
        AddButton("Службы Windows", "Просмотр системных служб", () => Process.Start("services.msc"));
        AddButton("Просмотр событий", "Журналы ошибок и предупреждений Windows", () => Process.Start("eventvwr.msc"));
        AddButton("Параметры восстановления", "Открыть восстановление Windows", () => Process.Start(new ProcessStartInfo("ms-settings:recovery") { UseShellExecute = true }));
    }

    void AddButton(string title, string description, Action action)
    {
        var card = new Panel { Width = Math.Max(500, actions.ClientSize.Width - 28), Height = 76, BackColor = surface2, Margin = new Padding(0, 0, 0, 9), Padding = new Padding(12) };
        var name = new Label { Text = title, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold), AutoSize = true, Location = new Point(13, 12) };
        var desc = new Label { Text = description, ForeColor = muted, Font = new Font("Segoe UI", 8.5f), AutoSize = true, Location = new Point(14, 39) };
        var b = new Button { Text = "ВЫПОЛНИТЬ  →", Width = 132, Height = 36, BackColor = accent, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8, FontStyle.Bold), Cursor = Cursors.Hand, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        b.FlatAppearance.BorderSize = 0;
        b.Click += (_, _) => { try { action(); } catch (Exception ex) { Write("ОШИБКА: " + ex.Message); SetStatus("Ошибка выполнения", false); } };
        card.Controls.Add(name); card.Controls.Add(desc); card.Controls.Add(b);
        card.Resize += (_, _) => b.Location = new Point(card.Width - b.Width - 13, 19);
        b.Location = new Point(card.Width - b.Width - 13, 19);
        actions.Controls.Add(card);
        Write("• " + title + " — " + description);
    }

    void RunSafe(string name, Action action)
    {
        try { action(); Write(name + ": выполнено."); SetStatus(name + ": готово."); }
        catch (Exception ex) { Write(name + ": " + ex.Message); SetStatus("Ошибка: " + name, false); }
    }

    void RunCmd(string exe, string args)
    {
        RunSafe(exe, () =>
        {
            Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = true, Verb = "runas" });
            Write($"Команда запущена: {exe} {args}");
            Write("Окно команды Windows открыто отдельно; дождись завершения операции.");
        });
    }

    void Confirm(string message, Action yes)
    {
        if (MessageBox.Show(this, message, "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes) yes();
    }

    static bool IsAdmin() => new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
}
