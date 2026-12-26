using System.Diagnostics;
using System.Drawing;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using Microsoft.Win32;

namespace InternetWatchdog;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new WatchdogForm(args.Contains("--minimized", StringComparer.OrdinalIgnoreCase)));
    }
}

internal sealed class WatchdogForm : Form
{
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 1000 };
    private readonly NotifyIcon tray = new();
    private readonly Label overall = new();
    private readonly Label router = new();
    private readonly Label internet = new();
    private readonly Label adapter = new();
    private readonly Label failures = new();
    private readonly Label recoveries = new();
    private readonly Label lastEvent = new();
    private readonly Button toggle = new();
    private readonly Button openLog = new();
    private readonly CheckBox startup = new();
    private readonly string dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "InternetWatchdog");
    private string LogPath => Path.Combine(dataDir, "watchdog.log");
    private int failedChecks;
    private int recoveryCount;
    private DateTime lastRecovery = DateTime.MinValue;
    private bool checking;
    private bool monitoring = true;
    private bool closing;
    private bool recoveryAttemptedForOutage;
    private bool? lastInternetState;
    private bool? lastRouterState;
    private static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(2) };
    private string currentAdapter = "—";
    private string currentGateway = "—";
    private const int FailureThreshold = 3;

    public WatchdogForm(bool startMinimized)
    {
        Directory.CreateDirectory(dataDir);
        Text = "Internet Watchdog";
        MinimumSize = new Size(620, 480);
        Size = new Size(760, 570);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(17, 19, 26);
        ForeColor = Color.FromArgb(235, 238, 245);
        Font = new Font("Segoe UI", 10F);
        BuildUi();
        SetupTray();
        startup.Checked = IsStartupEnabled();
        startup.CheckedChanged += Startup_CheckedChanged;
        toggle.Click += (_, _) => { monitoring = !monitoring; toggle.Text = monitoring ? "Pausa monitoraggio" : "Riprendi monitoraggio"; Log(monitoring ? "Monitoraggio ripreso." : "Monitoraggio messo in pausa."); };
        openLog.Click += (_, _) => { if (File.Exists(LogPath)) Process.Start(new ProcessStartInfo("notepad.exe", LogPath) { UseShellExecute = true }); else Log("Registro aperto: nessun evento precedente."); };
        timer.Tick += async (_, _) => await CheckConnectionAsync();
        timer.Start();
        Log("Internet Watchdog avviato.");
        if (startMinimized) Shown += (_, _) => Hide();
        UpdateDashboard("Avvio monitoraggio", Color.Silver, "In attesa del primo controllo...");
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(26), ColumnCount = 1, RowCount = 7, BackColor = BackColor };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 1));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 130));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 75));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        Controls.Add(root);

        var header = new Panel { Dock = DockStyle.Fill };
        var brand = MakeLabel("◈  INTERNET WATCHDOG", 15, FontStyle.Bold, Color.FromArgb(235, 238, 245)); brand.Dock = DockStyle.Left; brand.Width = 350;
        var live = MakeLabel("●  MONITORAGGIO", 9, FontStyle.Bold, Color.FromArgb(91, 220, 151)); live.Dock = DockStyle.Right; live.TextAlign = ContentAlignment.MiddleRight; live.Width = 180;
        header.Controls.Add(brand); header.Controls.Add(live); root.Controls.Add(header, 0, 0);

        var hero = new Panel { Dock = DockStyle.Fill };
        overall.Text = "Controllo in corso"; overall.Font = new Font("Segoe UI", 27, FontStyle.Bold); overall.ForeColor = Color.White; overall.AutoSize = true; overall.Location = new Point(0, 5);
        var sub = MakeLabel("Verifica router e accesso a Internet ogni secondo", 10, FontStyle.Regular, Color.FromArgb(153, 161, 178)); sub.Location = new Point(3, 54); sub.AutoSize = true;
        hero.Controls.Add(overall); hero.Controls.Add(sub); root.Controls.Add(hero, 0, 1);
        var line = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(48, 53, 66), Height = 1 }; root.Controls.Add(line, 0, 2);

        var cards = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(0, 12, 0, 6) };
        cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        cards.RowStyles.Add(new RowStyle(SizeType.Percent, 50)); cards.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        router.Text = "Router  ·  In attesa"; internet.Text = "Internet  ·  In attesa"; adapter.Text = "Scheda  ·  Ricerca..."; failures.Text = "Controlli falliti  ·  0/3";
        AddCard(cards, router, 0, 0); AddCard(cards, internet, 1, 0); AddCard(cards, adapter, 0, 1); AddCard(cards, failures, 1, 1); root.Controls.Add(cards, 0, 3);

        var stats = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 8, 0, 4) };
        stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        recoveries.Text = "0"; lastEvent.Text = "Ultimo evento: nessuno";
        AddStat(stats, "RIPRISTINI ESEGUITI", recoveries, 0); AddStat(stats, "ATTIVITÀ RECENTE", lastEvent, 1); root.Controls.Add(stats, 0, 4);

        var options = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 8, 0, 0) };
        startup.Text = "Avvia con Windows"; startup.ForeColor = Color.FromArgb(210, 216, 228); startup.AutoSize = true; startup.Margin = new Padding(0, 9, 22, 0);
        options.Controls.Add(startup); options.Controls.Add(new Label { Text = "I ripristini automatici possono richiedere conferma UAC di Windows.", ForeColor = Color.FromArgb(139, 148, 166), AutoSize = true, Margin = new Padding(0, 11, 0, 0), Font = new Font("Segoe UI", 8.5f) }); root.Controls.Add(options, 0, 5);

        var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 8, 0, 0) };
        StyleButton(toggle, "Pausa monitoraggio"); StyleButton(openLog, "Apri registro"); footer.Controls.Add(toggle); footer.Controls.Add(openLog); root.Controls.Add(footer, 0, 6);
    }

    private static Label MakeLabel(string text, float size, FontStyle style, Color color) => new() { Text = text, Font = new Font("Segoe UI", size, style), ForeColor = color, AutoSize = true };
    private static void AddCard(TableLayoutPanel panel, Label label, int col, int row)
    {
        var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(29, 33, 44), Margin = new Padding(0, 0, 10, 10), Padding = new Padding(14) };
        label.Font = new Font("Segoe UI", 10, FontStyle.Bold); label.ForeColor = Color.FromArgb(211, 217, 229); label.Dock = DockStyle.Fill; label.TextAlign = ContentAlignment.MiddleLeft;
        card.Controls.Add(label); panel.Controls.Add(card, col, row);
    }
    private static void AddStat(TableLayoutPanel panel, string title, Label value, int col)
    {
        var p = new Panel { Dock = DockStyle.Fill };
        var t = MakeLabel(title, 8, FontStyle.Bold, Color.FromArgb(133, 143, 162)); t.Location = new Point(0, 0);
        value.Location = new Point(0, 22); value.Font = new Font("Segoe UI", col == 0 ? 20 : 9, FontStyle.Bold); value.ForeColor = Color.White; value.AutoSize = true;
        p.Controls.Add(t); p.Controls.Add(value); panel.Controls.Add(p, col, 0);
    }
    private static void StyleButton(Button b, string text)
    {
        b.Text = text; b.AutoSize = true; b.Height = 36; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Color.FromArgb(65, 73, 91); b.BackColor = Color.FromArgb(35, 40, 53); b.ForeColor = Color.White; b.Padding = new Padding(10, 0, 10, 0); b.Margin = new Padding(8, 0, 0, 0); b.Cursor = Cursors.Hand;
    }

    private void SetupTray()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Apri Internet Watchdog", null, (_, _) => ShowWindow());
        menu.Items.Add("Pausa / riprendi", null, (_, _) => { monitoring = !monitoring; toggle.Text = monitoring ? "Pausa monitoraggio" : "Riprendi monitoraggio"; });
        menu.Items.Add("Apri registro", null, (_, _) => openLog.PerformClick());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Esci", null, (_, _) => { closing = true; tray.Visible = false; Application.Exit(); });
        tray.Icon = SystemIcons.Shield; tray.Text = "Internet Watchdog"; tray.ContextMenuStrip = menu; tray.Visible = true;
        tray.DoubleClick += (_, _) => ShowWindow();
    }
    private void ShowWindow() { Show(); WindowState = FormWindowState.Normal; Activate(); }
    protected override void OnResize(EventArgs e) { base.OnResize(e); if (WindowState == FormWindowState.Minimized) Hide(); }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!closing && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); tray.ShowBalloonTip(1500, "Internet Watchdog", "Resto attivo nell'area di notifica.", ToolTipIcon.Info); return; }
        timer.Stop(); tray.Visible = false; tray.Dispose(); base.OnFormClosing(e);
    }

    private async Task CheckConnectionAsync()
    {
        if (!monitoring || checking) return;
        checking = true;
        try
        {
            var route = FindDefaultRoute();
            if (route is null)
            {
                RegisterFailure("Nessuna route IPv4 predefinita trovata", false);
                return;
            }
            currentAdapter = route.Value.Adapter;
            currentGateway = route.Value.Gateway;
            adapter.Text = $"Scheda  ·  {currentAdapter}";
            bool routerOk = await PingHost(currentGateway, 700);
            bool internetOk = await HttpsInternetTestAsync();
            router.Text = routerOk ? "Router  ·  Raggiungibile" : "Router  ·  Ping non disponibile";
            internet.Text = internetOk ? "Internet  ·  Raggiungibile" : "Internet  ·  Non raggiungibile";
            if (lastRouterState != routerOk) { lastRouterState = routerOk; Log(routerOk ? "Router raggiungibile." : "Router non risponde al ping (dato informativo)." ); }
            if (internetOk)
            {
                if (lastInternetState == false || failedChecks > 0 || recoveryAttemptedForOutage) Log("Connessione Internet ripristinata.");
                lastInternetState = true;
                failedChecks = 0;
                recoveryAttemptedForOutage = false; // Riabilita un solo tentativo per la prossima interruzione.
                failures.Text = "Controlli falliti  ·  0/3";
                UpdateDashboard("Connesso", Color.FromArgb(91, 220, 151), routerOk ? "Router e Internet raggiungibili" : "Internet OK · ping router non disponibile");
            }
            else
            {
                lastInternetState = false;
                RegisterFailure("Accesso Internet non raggiungibile via HTTPS", routerOk);
            }
        }
        catch (Exception ex) { Log("Errore durante il controllo: " + ex.Message); UpdateDashboard("Errore di controllo", Color.Orange, "Consulta il registro eventi"); }
        finally { checking = false; }
    }

    private void RegisterFailure(string reason, bool routerReachable)
    {
        failedChecks++;
        failures.Text = $"Controlli falliti  ·  {failedChecks}/{FailureThreshold}";
        UpdateDashboard("Connessione instabile", Color.FromArgb(245, 180, 75), reason);
        if (failedChecks == 1) { Log($"{reason}. Verifico ancora prima di intervenire."); tray.ShowBalloonTip(2500, "Internet Watchdog", "Possibile interruzione Internet rilevata.", ToolTipIcon.Warning); }
        if (failedChecks >= FailureThreshold && !recoveryAttemptedForOutage)
        {
            recoveryAttemptedForOutage = true;
            _ = RecoverAdapterAsync(currentAdapter);
        }
    }

    private async Task RecoverAdapterAsync(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name == "—") { Log("Ripristino saltato: nome scheda non disponibile."); return; }
        lastRecovery = DateTime.Now;
        failedChecks = 0;
        failures.Text = "Controlli falliti  ·  0/3 (tentativo eseguito)";
        Log($"Unico tentativo di ripristino per questa interruzione: scheda '{name}'. Windows potrebbe mostrare una richiesta UAC.");
        tray.ShowBalloonTip(3000, "Internet Watchdog", "Connessione assente: provo a riavviare la scheda di rete.", ToolTipIcon.Warning);
        try
        {
            string escaped = name.Replace("'", "''");
            string command = $"Disable-NetAdapter -Name '{escaped}' -Confirm:$false -ErrorAction Stop; Start-Sleep -Seconds 2; Enable-NetAdapter -Name '{escaped}' -Confirm:$false -ErrorAction Stop";
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(command));
            var psi = new ProcessStartInfo("powershell.exe") { UseShellExecute = true, Verb = "runas", Arguments = "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + encoded, WindowStyle = ProcessWindowStyle.Hidden };
            using var process = Process.Start(psi);
            if (process is null) throw new InvalidOperationException("Impossibile avviare PowerShell elevato.");
            await process.WaitForExitAsync();
            if (process.ExitCode != 0) throw new InvalidOperationException($"PowerShell ha restituito codice {process.ExitCode}.");
            recoveryCount++; recoveries.Text = recoveryCount.ToString();
            Log($"Comando di ripristino completato per '{name}'. Attendo il ritorno di Internet.");
            UpdateDashboard("Scheda riavviata", Color.FromArgb(91, 177, 235), "Unico tentativo effettuato · attendo Internet...");
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            Log("Ripristino annullato: richiesta UAC rifiutata."); UpdateDashboard("Ripristino annullato", Color.Orange, "Autorizzazione amministratore non concessa");
        }
        catch (Exception ex) { Log("Ripristino non riuscito: " + ex.Message); UpdateDashboard("Ripristino non riuscito", Color.OrangeRed, "Consulta il registro eventi"); }
    }

    private static (string Adapter, string Gateway)? FindDefaultRoute()
    {
        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback))
        {
            var gateway = ni.GetIPProperties().GatewayAddresses.Select(g => g.Address).FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !a.Equals(System.Net.IPAddress.Any));
            if (gateway is not null) return (ni.Name, gateway.ToString());
        }
        return null;
    }
    private static async Task<bool> PingHost(string host, int timeout)
    {
        try { using var ping = new Ping(); var result = await ping.SendPingAsync(host, timeout); return result.Status == IPStatus.Success; }
        catch { return false; }
    }
    private static async Task<bool> HttpsInternetTestAsync()
    {
        string[] urls =
        {
            "https://www.msftconnecttest.com/connecttest.txt",
            "https://connectivitycheck.gstatic.com/generate_204",
            "https://www.cloudflare.com/cdn-cgi/trace"
        };
        foreach (string url in urls)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
                if ((int)response.StatusCode >= 200 && (int)response.StatusCode < 400) return true;
            }
            catch { /* Prova il successivo endpoint indipendente. */ }
        }
        return false;
    }
    private void UpdateDashboard(string title, Color color, string detail)
    {
        overall.Text = title; overall.ForeColor = color; tray.Text = "Internet Watchdog - " + title;
        tray.Icon = title == "Connesso" ? SystemIcons.Shield : SystemIcons.Warning;
        lastEvent.Text = detail.Length > 42 ? detail[..42] + "…" : detail;
    }
    private void Log(string message)
    {
        Directory.CreateDirectory(dataDir);
        File.AppendAllText(LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}", Encoding.UTF8);
        lastEvent.Text = message.Length > 42 ? message[..42] + "…" : message;
    }
    private void Startup_CheckedChanged(object? sender, EventArgs e) => SetStartup(startup.Checked);

    private static string StartupName => "InternetWatchdog";
    private static string ExePath => Environment.ProcessPath ?? Assembly.GetExecutingAssembly().Location;
    private bool IsStartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false);
        return key?.GetValue(StartupName) is string;
    }
    private void SetStartup(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true) ?? Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            if (enabled) key.SetValue(StartupName, $"\\"{ExePath}\\" --minimized");\n            else key.DeleteValue(StartupName, false);
            Log(enabled ? "Avvio automatico con Windows attivato." : "Avvio automatico con Windows disattivato.");
        }
        catch (Exception ex) { MessageBox.Show("Non riesco a modificare l'avvio automatico: " + ex.Message, "Internet Watchdog", MessageBoxButtons.OK, MessageBoxIcon.Error); startup.CheckedChanged -= Startup_CheckedChanged; startup.Checked = !enabled; startup.CheckedChanged += Startup_CheckedChanged; }
    }
}