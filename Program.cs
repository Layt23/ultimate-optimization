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
    readonly Color bg = Color.FromArgb(17, 19, 25);
    readonly Color panel = Color.FromArgb(27, 30, 39);
    readonly Color accent = Color.FromArgb(105, 130, 255);
    readonly TextBox log = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Color.FromArgb(12, 14, 19), ForeColor = Color.Gainsboro, BorderStyle = BorderStyle.None, Dock = DockStyle.Fill, Font = new Font("Consolas", 9.5f) };
    readonly FlowLayoutPanel actions = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.FromArgb(17, 19, 25), Padding = new Padding(0, 4, 8, 4) };
    readonly Label status = new() { Text = "Готов к работе", ForeColor = Color.LightGreen, AutoSize = true };
    readonly string temp = Path.GetTempPath();

    public MainForm()
    {
        Text = "Ultimate Optimization";
        Size = new Size(1080, 720);
        MinimumSize = new Size(900, 600);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = bg; ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = bg };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(root);
        var side = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(14), BackColor = panel };
        root.Controls.Add(side, 0, 0);
        var brand = new Label { Text = "ULTIMATE\nOPTIMIZATION", Font = new Font("Segoe UI", 17, FontStyle.Bold), ForeColor = Color.White, Height = 82, Width = 185 };
        side.Controls.Add(brand);
        AddNav(side, "Обзор", () => ShowOverview());
        AddNav(side, "Gaming", () => ShowGaming());
        AddNav(side, "System", () => ShowSystem());
        AddNav(side, "Network", () => ShowNetwork());
        AddNav(side, "Clean", () => ShowClean());
        AddNav(side, "Diagnostics", () => ShowDiagnostics());
        AddNav(side, "Advanced", () => ShowAdvanced());
        side.Controls.Add(new Label { Text = "Windows 11 • x64", ForeColor = Color.Gray, Padding = new Padding(4, 20, 0, 0), AutoSize = true });
        var main = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), RowCount = 4, ColumnCount = 1 };
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 220));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        root.Controls.Add(main, 1, 0);
        main.Controls.Add(new Label { Text = "Панель управления", Font = new Font("Segoe UI", 19, FontStyle.Bold), Dock = DockStyle.Fill }, 0, 0);
        main.Controls.Add(actions, 0, 1);
        main.Controls.Add(log, 0, 2);
        main.Controls.Add(status, 0, 3);
        Write("Ultimate Optimization запущен. Выбери раздел слева.");
        ShowOverview();
    }

    void AddNav(Control parent, string text, Action action)
    {
        var b = new Button { Text = text, Width = 185, Height = 43, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(37, 41, 54), ForeColor = Color.White, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 0, 0), Margin = new Padding(0, 5, 0, 5), Cursor = Cursors.Hand };
        b.FlatAppearance.BorderSize = 0; b.Click += (_, _) => action(); parent.Controls.Add(b);
    }

    void Reset(string title, string description)
    {
        log.Clear(); actions.Controls.Clear(); Write(title); Write(new string('─', 55)); Write(description); Write("");
    }
    void Write(string s) => log.AppendText($"[{DateTime.Now:HH:mm:ss}] {s}{Environment.NewLine}");
    void SetStatus(string s, bool ok = true) { status.Text = s; status.ForeColor = ok ? Color.LightGreen : Color.Orange; }
    void AddAction(string title, string desc, Action action)
    {
        Write("• " + title + " — " + desc);
        Write("  Действие доступно через кнопки ниже.");
    }
    void ShowOverview()
    {
        Reset("ОБЗОР СИСТЕМЫ", "Сведения о компьютере и быстрые действия.");
        Write($"ОС: {Environment.OSVersion}");
        Write($"Архитектура: {(Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit")}");
        Write($"Процессоры: {Environment.ProcessorCount} логических");
        Write($"ОЗУ: {GetRam()}");
        Write($"Администратор: {(IsAdmin() ? "Да" : "Нет")}");
        Write($"Временная папка: {temp}");
        Write(""); Write("Выбери раздел слева. Изменения системных параметров выполняются только по нажатию.");
    }
    string GetRam()
    {
        try { using var q = new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem"); foreach (ManagementObject x in q.Get()) return $"{Convert.ToDouble(x["TotalPhysicalMemory"]) / 1073741824:0.0} GB"; } catch { }
        return "недоступно";
    }
    void ShowGaming()
    {
        Reset("GAMING", "Безопасный игровой профиль. Не отключает Defender, обновления, службы безопасности или системные службы.");
        AddAction("Игровой режим Windows", "включить Game Mode для текущего пользователя", () => RunSafe("Включение Game Mode", () => { using var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\GameBar"); k!.SetValue("AutoGameModeEnabled", 1, RegistryValueKind.DWord); k.SetValue("AllowAutoGameMode", 1, RegistryValueKind.DWord); }));
        AddAction("План питания", "переключить на Высокую производительность", () => RunCmd("powercfg", "/setactive SCHEME_MIN"));
        AddAction("Вернуть сбалансированный план", "стандартный режим Windows", () => RunCmd("powercfg", "/setactive SCHEME_BALANCED"));
        AddButton("Включить игровой режим", () => RunSafe("Game Mode", () => { using var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\GameBar"); k!.SetValue("AutoGameModeEnabled", 1, RegistryValueKind.DWord); k.SetValue("AllowAutoGameMode", 1, RegistryValueKind.DWord); }));
        AddButton("Высокая производительность", () => RunCmd("powercfg", "/setactive SCHEME_MIN"));
        AddButton("Сбалансированный режим", () => RunCmd("powercfg", "/setactive SCHEME_BALANCED"));
    }
    void ShowSystem()
    {
        Reset("SYSTEM", "Управление штатными настройками Windows без сомнительных твиков реестра.");
        AddButton("Включить Game Mode", () => RunSafe("Game Mode", () => { using var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\GameBar"); k!.SetValue("AutoGameModeEnabled", 1, RegistryValueKind.DWord); }));
        AddButton("Открыть параметры автозагрузки", () => Process.Start(new ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true }));
        AddButton("Открыть параметры графики", () => Process.Start(new ProcessStartInfo("ms-settings:display-advancedgraphics") { UseShellExecute = true }));
        AddButton("Открыть диспетчер задач", () => Process.Start("taskmgr.exe"));
    }
    void ShowNetwork()
    {
        Reset("NETWORK", "Сетевые команды Windows. DNS Flush безопасен; сброс Winsock требует перезагрузки.");
        AddButton("Очистить DNS-кэш", () => RunCmd("ipconfig", "/flushdns"));
        AddButton("Показать конфигурацию сети", () => RunCmd("ipconfig", "/all"));
        AddButton("Сбросить Winsock", () => Confirm("Сброс Winsock может потребовать перезагрузку. Продолжить?", () => RunCmd("netsh", "winsock reset")));
        AddButton("Открыть сетевые параметры", () => Process.Start(new ProcessStartInfo("ms-settings:network-status") { UseShellExecute = true }));
    }
    void ShowClean()
    {
        Reset("CLEAN", "Удаление только содержимого пользовательской TEMP-папки. Файлы, занятые приложениями, пропускаются.");
        AddButton("Очистить пользовательскую TEMP", () => Confirm("Удалить временные файлы из текущей TEMP-папки?", () => RunSafe("Очистка TEMP", () => { int count = 0; long bytes = 0; foreach (var f in Directory.EnumerateFiles(temp, "*", SearchOption.AllDirectories)) { try { var i = new FileInfo(f); bytes += i.Length; i.Delete(); count++; } catch { } } foreach (var d in Directory.EnumerateDirectories(temp)) { try { Directory.Delete(d, true); } catch { } } Write($"Удалено файлов: {count}; освобождено примерно {bytes / 1048576} MB."); })));
        AddButton("Оптимизировать диски (TRIM для SSD)", () => RunCmd("defrag", "C: /L"));
        AddButton("Открыть очистку диска", () => Process.Start("cleanmgr.exe"));
    }
    void ShowDiagnostics()
    {
        Reset("DIAGNOSTICS", "Встроенные проверки Windows. SFC и DISM могут выполняться продолжительное время.");
        AddButton("Проверить системные файлы (SFC)", () => RunCmd("sfc", "/scannow"));
        AddButton("Проверить образ Windows (DISM)", () => RunCmd("DISM", "/Online /Cleanup-Image /RestoreHealth"));
        AddButton("Отчёт DirectX", () => RunCmd("dxdiag", "/t \"" + Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "dxdiag-report.txt") + "\""));
        AddButton("Сведения о системе", () => RunCmd("msinfo32", ""));
    }
    void ShowAdvanced()
    {
        Reset("ADVANCED", "Расширенные штатные инструменты. Не применяются скрытые или необратимые системные твики.");
        AddButton("Создать точку восстановления", () => RunCmd("powershell", "-NoProfile -Command \"Checkpoint-Computer -Description 'Before Ultimate Optimization' -RestorePointType 'MODIFY_SETTINGS'\""));
        AddButton("Открыть службы Windows", () => Process.Start("services.msc"));
        AddButton("Открыть просмотр событий", () => Process.Start("eventvwr.msc"));
        AddButton("Открыть параметры восстановления", () => Process.Start(new ProcessStartInfo("ms-settings:recovery") { UseShellExecute = true }));
    }
    void AddButton(string text, Action action)
    {
        var b = new Button { Text = "▶  " + text, Width = 620, Height = 42, BackColor = Color.FromArgb(42, 48, 65), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 0, 0), Margin = new Padding(0, 7, 0, 7) };
        b.FlatAppearance.BorderColor = accent; b.Click += (_, _) => { try { action(); } catch (Exception ex) { Write("ОШИБКА: " + ex.Message); SetStatus("Ошибка выполнения", false); } };
        actions.Controls.Add(b);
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