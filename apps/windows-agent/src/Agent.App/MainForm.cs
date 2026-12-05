using System.Diagnostics;
using MyWorkstation.Agent.Core.Engine;
using MyWorkstation.Agent.Core.Planning;
using MyWorkstation.Agent.Core.Prerequisites;
using MyWorkstation.Agent.Core.Profiles;
using MyWorkstation.Agent.Core.Reporting;
using MyWorkstation.Agent.Core.Tasks;
using MyWorkstation.Agent.Infrastructure;

namespace MyWorkstation.Agent.App;

/// <summary>
/// Single-window wizard: Open Profile → validation → system check → plan → confirmation → progress → report.
/// All logic lives in Agent.Core; this form only displays state and forwards user decisions.
/// </summary>
public sealed class MainForm : Form
{
    private readonly AgentHost _host = new();
    private InstallationPlan? _plan;
    private ProfileLoadResult? _load;
    private string? _profilePath;
    private RunRecord? _run;
    private InstallationEngine? _engine;
    private FileRunLogger? _logger;
    private bool _running;
    private bool _prereqReady;
    private bool _prereqBusy;
    private bool _startupDone;
    private PrereqService? _prereq;
    private PrereqResult? _prereqResult;
    private CancellationTokenSource? _prereqCts;
    private readonly string? _initialProfile;

    private readonly Button _btnOpen = new() { Text = "Mở Profile…", AutoSize = true };
    private readonly Button _btnResume = new() { Text = "Tiếp tục lần cài dở dang", AutoSize = true, Visible = false };
    private readonly Label _lblProfile = new() { AutoSize = true, Padding = new Padding(8, 8, 0, 0), Text = "Chưa nạp Profile. Xuất Profile JSON từ website My Workstation rồi mở ở đây." };
    private readonly TextBox _txtStatus = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };
    private readonly ListView _list = new() { View = View.Details, FullRowSelect = true, Dock = DockStyle.Fill, GridLines = true };
    private readonly CheckBox _chkAgree = new() { AutoSize = true, Text = "Tôi đã xem danh sách trên và đồng ý điều khoản giấy phép của nhà phát hành cho các ứng dụng sẽ được cài." };
    private readonly Label _lblAdmin = new() { AutoSize = true, ForeColor = Color.DarkGoldenrod };
    private readonly Button _btnInstall = new() { Text = "Cài đặt", AutoSize = true, Enabled = false };
    private readonly Button _btnCancel = new() { Text = "Hủy", AutoSize = true, Enabled = false };
    private readonly ProgressBar _progress = new() { Width = 260, Height = 20 };
    private readonly Label _lblProgress = new() { AutoSize = true, Padding = new Padding(0, 4, 0, 0) };
    private readonly Button _btnStop = new() { Text = "Dừng sau ứng dụng hiện tại", AutoSize = true, Enabled = false };
    private readonly Button _btnRetry = new() { Text = "Thử lại tác vụ lỗi", AutoSize = true, Enabled = false };
    private readonly Button _btnLogs = new() { Text = "Mở thư mục log", AutoSize = true };
    private readonly TextBox _txtLog = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false, Dock = DockStyle.Fill, Font = new Font(FontFamily.GenericMonospace, 8.5f) };

    private readonly Label _lblPrereq = new() { AutoSize = true, MaximumSize = new Size(960, 0), Padding = new Padding(0, 4, 0, 4), Font = new Font("Segoe UI", 10f, FontStyle.Bold), Text = "Bước 1/2 — Chuẩn bị WinGet: đang kiểm tra…" };
    private readonly ProgressBar _prereqBar = new() { Width = 300, Height = 18, Style = ProgressBarStyle.Marquee };
    private readonly Label _lblPrereqDetail = new() { AutoSize = true, MaximumSize = new Size(960, 0), Padding = new Padding(0, 2, 0, 2) };
    private readonly Button _btnPrereqInstall = new() { Text = "Cài WinGet", AutoSize = true, Visible = false };
    private readonly Button _btnPrereqRetry = new() { Text = "Thử lại", AutoSize = true, Visible = false };
    private readonly Button _btnPrereqElevate = new() { Text = "Chạy lại với quyền quản trị", AutoSize = true, Visible = false };
    private readonly Button _btnPrereqCancel = new() { Text = "Hủy", AutoSize = true, Visible = false };
    private readonly Button _btnPrereqLog = new() { Text = "Mở nhật ký", AutoSize = true, Visible = false };

    public MainForm(string? initialProfile)
    {
        _initialProfile = initialProfile;
        Text = $"My Workstation Agent {typeof(MainForm).Assembly.GetName().Version?.ToString(3)} — catalog {_host.Catalog.CatalogVersion}";
        MinimumSize = new Size(900, 640);
        Size = new Size(1040, 760);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);

        _list.Columns.Add("Ứng dụng", 200);
        _list.Columns.Add("Kế hoạch", 150);
        _list.Columns.Add("Admin", 60);
        _list.Columns.Add("Trạng thái", 110);
        _list.Columns.Add("Lần thử", 60);
        _list.Columns.Add("Chi tiết", 420);

        var top = Flow(_btnOpen, _btnResume, _lblProfile);
        var confirm = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        confirm.Controls.AddRange([_chkAgree, _lblAdmin, Flow(_btnInstall, _btnCancel)]);
        var prog = Flow(_progress, _lblProgress, _btnStop, _btnRetry, _btnLogs);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        var prereq = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(6) };
        prereq.Controls.AddRange([_lblPrereq, _prereqBar, _lblPrereqDetail, Flow(_btnPrereqInstall, _btnPrereqRetry, _btnPrereqElevate, _btnPrereqCancel, _btnPrereqLog)]);
        layout.Controls.Add(prereq, 0, 0);
        layout.Controls.Add(top, 0, 1);
        layout.Controls.Add(_txtStatus, 0, 2);
        layout.Controls.Add(_list, 0, 3);
        layout.Controls.Add(confirm, 0, 4);
        layout.Controls.Add(prog, 0, 5);
        layout.Controls.Add(_txtLog, 0, 6);
        Controls.Add(layout);

        _btnOpen.Click += async (_, _) => await OpenProfileDialog();
        _btnResume.Click += async (_, _) => await ResumeAsync();
        _chkAgree.CheckedChanged += (_, _) => UpdateButtons();
        _btnInstall.Click += async (_, _) => await InstallAsync();
        _btnCancel.Click += (_, _) => CancelPlan();
        _btnStop.Click += (_, _) => { _engine?.RequestStop(); _btnStop.Enabled = false; AppendLog("Sẽ dừng sau khi ứng dụng hiện tại cài xong…"); };
        _btnRetry.Click += async (_, _) => await RetryAsync();
        _btnLogs.Click += (_, _) => OpenFolder(_run is null ? _host.DataRoot : _host.Store.RunDirectory(_run.RunId));
        _btnPrereqInstall.Click += async (_, _) => await RunPrereqAsync(checkOnly: false, confirmed: false);
        _btnPrereqRetry.Click += async (_, _) => await RunPrereqAsync(checkOnly: false, confirmed: true);
        _btnPrereqCancel.Click += (_, _) => { _prereqCts?.Cancel(); _btnPrereqCancel.Enabled = false; };
        _btnPrereqLog.Click += (_, _) => OpenFolder(_prereq?.SetupDir ?? Path.Combine(_host.DataRoot, "setup"));
        _btnPrereqElevate.Click += (_, _) => RelaunchAsAdmin();
        FormClosing += OnClosing;
        UpdateButtons();
        // Step 1: prerequisite phase (WinGet). Only after it succeeds is the normal flow unlocked.
        Shown += async (_, _) => await RunPrereqAsync(checkOnly: true, confirmed: false);
    }

    // ───────────────────────── Prerequisite phase (WinGet) ─────────────────────────

    private async Task RunPrereqAsync(bool checkOnly, bool confirmed)
    {
        if (_prereqBusy || _prereqReady) return;
        _prereqBusy = true;
        SetPrereqUi("Bước 1/2 — Chuẩn bị WinGet", checkOnly ? "Đang kiểm tra máy và WinGet…" : "Đang chuẩn bị…", busy: true, canCancel: !checkOnly);
        _prereqCts = new CancellationTokenSource();
        try
        {
            _prereq = new PrereqService();
            _prereq.Log.Line += l => { if (!IsDisposed && IsHandleCreated) BeginInvoke(() => AppendLog(l)); };
            var progress = new Progress<PrereqProgress>(p => OnPrereqProgress(p));
            var result = await Task.Run(() => _prereq.RunAsync(new PrereqOptions(checkOnly, AllowFallback: true), progress, _prereqCts.Token));

            if (result.Status == PrereqStatus.NeedsInstall)
            {
                if (!confirmed)
                {
                    var ask = MessageBox.Show(this,
                        $"Máy chưa có WinGet (App Installer) — Agent cần nó để cài ứng dụng.\n\nAgent sẽ tải App Installer và thư viện đi kèm (khoảng {PrereqPlanner.ApproxDownloadMb} MB) từ GitHub chính thức của Microsoft, kiểm tra chữ ký số Microsoft rồi cài cho tài khoản Windows hiện tại.\n\nTiếp tục?",
                        "My Workstation Agent — Chuẩn bị WinGet", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (ask != DialogResult.Yes) { ShowPrereqOutcome(result); return; }
                }
                SetPrereqUi("Bước 1/2 — Chuẩn bị WinGet", "Đang cài WinGet…", busy: true, canCancel: true);
                result = await Task.Run(() => _prereq.RunAsync(new PrereqOptions(false, true), progress, _prereqCts.Token));
            }
            ShowPrereqOutcome(result);
        }
        catch (Exception ex)
        {
            ShowPrereqOutcome(new PrereqResult(PrereqStatus.Failed, $"Lỗi không mong muốn: {ex.Message}", [], FailureCode: "unexpected", Retryable: true));
        }
        finally { _prereqBusy = false; _prereqCts?.Dispose(); _prereqCts = null; UpdateButtons(); }
    }

    private void OnPrereqProgress(PrereqProgress p)
    {
        _lblPrereqDetail.Text = $"{p.Stage}: {p.Detail}";
        if (p.Fraction is { } f) { _prereqBar.Style = ProgressBarStyle.Continuous; _prereqBar.Value = Math.Clamp((int)(f * 100), 0, 100); }
        else _prereqBar.Style = ProgressBarStyle.Marquee;
    }

    private void SetPrereqUi(string title, string detail, bool busy, bool canCancel)
    {
        _lblPrereq.Text = title;
        _lblPrereq.ForeColor = SystemColors.ControlText;
        _lblPrereqDetail.Text = detail;
        _prereqBar.Visible = busy;
        _prereqBar.Style = ProgressBarStyle.Marquee;
        _btnPrereqInstall.Visible = _btnPrereqRetry.Visible = _btnPrereqElevate.Visible = false;
        _btnPrereqCancel.Visible = canCancel; _btnPrereqCancel.Enabled = canCancel;
        _btnPrereqLog.Visible = _prereq is not null;
    }

    private void ShowPrereqOutcome(PrereqResult r)
    {
        _prereqResult = r;
        _prereqBar.Visible = false;
        _btnPrereqCancel.Visible = false;
        _btnPrereqLog.Visible = true;
        _btnPrereqInstall.Visible = _btnPrereqRetry.Visible = _btnPrereqElevate.Visible = false;
        if (r.IsSuccess)
        {
            _prereqReady = true;
            _host.UseWinGet(r.WinGetPath);
            _lblPrereq.ForeColor = Color.DarkGreen;
            _lblPrereq.Text = $"✔ Bước 1/2 — WinGet sẵn sàng ({r.WinGetVersion}). Có thể chọn Profile và cài ứng dụng.";
            _lblPrereqDetail.Text = r.Status == PrereqStatus.Installed ? "Vừa cài xong App Installer/WinGet." : "";
            if (!_startupDone)
            {
                _startupDone = true;
                CheckUnfinished();
                if (_initialProfile is not null) _ = LoadProfileAsync(_initialProfile);
            }
            return;
        }
        _lblPrereq.ForeColor = r.Status == PrereqStatus.Cancelled ? Color.DarkGoldenrod : Color.Firebrick;
        _lblPrereq.Text = r.Status switch
        {
            PrereqStatus.NeedsInstall => "⊖ Bước 1/2 — Máy chưa có WinGet",
            PrereqStatus.Blocked => "⛔ Bước 1/2 — Không thể chuẩn bị WinGet trên máy này",
            PrereqStatus.Cancelled => "Bước 1/2 — Đã hủy",
            _ => "✖ Bước 1/2 — Cài WinGet chưa thành công",
        };
        _lblPrereqDetail.Text = r.Message + (r.Status == PrereqStatus.Blocked ? "" : "\nCác nút cài ứng dụng sẽ mở khi WinGet sẵn sàng.");
        _btnPrereqInstall.Visible = r.Status == PrereqStatus.NeedsInstall;
        _btnPrereqRetry.Visible = r.Status is PrereqStatus.Failed or PrereqStatus.Cancelled or PrereqStatus.Blocked;
        _btnPrereqRetry.Text = r.Status == PrereqStatus.Blocked ? "Kiểm tra lại" : "Thử lại";
        _btnPrereqElevate.Visible = r.NeedsElevation;
    }

    private void RelaunchAsAdmin()
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (exe is null) return;
            Process.Start(new ProcessStartInfo { FileName = exe, UseShellExecute = true, Verb = "runas" });
            Close();
        }
        catch (System.ComponentModel.Win32Exception) { /* user declined UAC */ }
    }

    private static FlowLayoutPanel Flow(params Control[] cs)
    {
        var f = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        f.Controls.AddRange(cs);
        return f;
    }

    private void CheckUnfinished()
    {
        var unfinished = _host.Store.FindUnfinished();
        if (unfinished is null) return;
        _btnResume.Visible = true;
        _btnResume.Text = $"Tiếp tục lần cài dở dang: {unfinished.ProfileName}";
        SetStatus($"Phát hiện lần cài trước chưa hoàn tất ({unfinished.RunId}). Bấm \"Tiếp tục\" để chạy nốt các ứng dụng còn lại, hoặc mở Profile mới.");
    }

    private async Task OpenProfileDialog()
    {
        using var dlg = new OpenFileDialog { Filter = "My Workstation Profile (*.json)|*.json|Tất cả (*.*)|*.*", Title = "Chọn Profile JSON" };
        if (dlg.ShowDialog(this) == DialogResult.OK) await LoadProfileAsync(dlg.FileName);
    }

    private async Task LoadProfileAsync(string path)
    {
        if (_running) return;
        _plan = null; _run = null; _list.Items.Clear(); _chkAgree.Checked = false;
        _profilePath = path;
        _load = ProfileLoader.LoadFile(path);
        if (!_load.Ok)
        {
            _lblProfile.Text = $"Profile không hợp lệ: {Path.GetFileName(path)}";
            SetStatus("Không thể dùng Profile này:\r\n" + string.Join("\r\n", _load.Errors.Select(e => "• " + e)));
            UpdateButtons();
            return;
        }
        var p = _load.Profile!;
        _lblProfile.Text = $"Profile: {p.Name}  ({p.Items.Count} mục, schema {p.SchemaVersion})";
        SetStatus("Đang kiểm tra hệ thống và ứng dụng đã cài…");
        UseWaitCursor = true;
        try
        {
            var sys = await _host.Inspector.InspectAsync(CancellationToken.None);
            _plan = await _host.Planner.CreatePlanAsync(p, sys, CancellationToken.None, new Progress<string>(m => SetStatus(m)));
            var lines = new List<string> { $"Máy: {sys.OsDescription} (build {sys.OsBuild}), {sys.Architecture}, ổ hệ thống trống {sys.FreeDiskBytes / 1024 / 1024 / 1024} GB, WinGet {sys.WinGetVersion ?? "KHÔNG CÓ"}, mạng {(sys.NetworkAvailable ? "có" : "không")}." };
            lines.AddRange(_plan.Checks.Select(c => $"{(c.Severity == Severity.Blocker ? "⛔" : c.Severity == Severity.Warning ? "⚠" : "ℹ")} {c.Message}"));
            var n = _plan.ToInstall.Count();
            lines.Add(_plan.IsBlocked ? "Không thể cài đặt cho đến khi xử lý các mục ⛔ ở trên." : n == 0 ? "Không có ứng dụng nào cần cài." : $"Sẽ cài {n} ứng dụng. Kiểm tra danh sách rồi xác nhận bên dưới.");
            SetStatus(string.Join("\r\n", lines));
            ShowPlan(_plan);
        }
        finally { UseWaitCursor = false; UpdateButtons(); }
    }

    private void ShowPlan(InstallationPlan plan)
    {
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var e in plan.Entries)
        {
            var item = new ListViewItem([e.DisplayName, ActionLabel(e.Action), e.WillInstall && e.RequiresAdmin ? "Có" : "", e.WillInstall ? "Chờ" : "—", "", e.Reason]) { Tag = e.AppId };
            if (!e.WillInstall) item.ForeColor = Color.DimGray;
            _list.Items.Add(item);
        }
        _list.EndUpdate();
        var admins = plan.ToInstall.Where(e => e.RequiresAdmin).Select(e => e.DisplayName).ToList();
        _lblAdmin.Text = admins.Count > 0 ? $"Cần quyền quản trị (Windows sẽ hiện hộp thoại UAC): {string.Join(", ", admins)}" : "";
    }

    private static string ActionLabel(PlanAction a) => a switch
    {
        PlanAction.Install => "Sẽ cài",
        PlanAction.SkipAlreadyInstalled => "Bỏ qua — đã có",
        PlanAction.SkipNotRequested => "Chỉ tham khảo",
        PlanAction.SkipNotSupported => "Cài thủ công",
        PlanAction.SkipUnknownApp => "Không nhận diện",
        _ => "Không tương thích",
    };

    private async Task InstallAsync()
    {
        if (_plan is null || _load?.Ok != true || !_chkAgree.Checked) return;
        _run = _host.Tasks.CreateRun(_plan, _profilePath!, _load.ContentHash!, agreementsAccepted: true);
        await ExecuteAsync();
    }

    private async Task ResumeAsync()
    {
        var run = _host.Tasks.PrepareResume();
        _btnResume.Visible = false;
        if (run is null) { SetStatus("Không còn lần cài dở dang."); return; }
        _run = run;
        _lblProfile.Text = $"Tiếp tục: {run.ProfileName}";
        _list.Items.Clear();
        foreach (var t in run.Tasks) _list.Items.Add(new ListViewItem([t.DisplayName, "Sẽ cài", "", t.Status.ToString(), (t.RetryCount + 1).ToString(), t.Note ?? ""]) { Tag = t.AppId });
        foreach (var s in run.Skipped) _list.Items.Add(new ListViewItem([s.DisplayName, s.Action, "", "—", "", s.Reason]) { Tag = s.AppId, ForeColor = Color.DimGray });
        await ExecuteAsync();
    }

    private async Task RetryAsync()
    {
        if (_run is null) return;
        var retry = _host.Tasks.PrepareRetry(_run);
        if (retry.Count == 0) { AppendLog("Không có tác vụ nào có thể thử lại (đã hết lượt hoặc lỗi không thể thử lại)."); return; }
        AppendLog($"Thử lại {retry.Count} tác vụ: {string.Join(", ", retry.Select(t => t.DisplayName))}");
        await ExecuteAsync();
    }

    private async Task ExecuteAsync()
    {
        var run = _run!;
        _running = true;
        UpdateButtons();
        _logger = _host.LoggerFor(run);
        _logger.Line += l => BeginInvoke(() => AppendLog(l));
        _engine = _host.EngineFor(_logger);
        _progress.Maximum = Math.Max(1, run.Tasks.Count);
        var progress = new Progress<TaskUpdate>(u =>
        {
            _progress.Value = Math.Min(_progress.Maximum, u.Done);
            _lblProgress.Text = $"{u.Done}/{u.Total} — {u.Task.DisplayName}: {StatusLabel(u.Status)}";
            UpdateRow(u.Task);
        });
        try { await Task.Run(() => _engine.RunAsync(run, progress, CancellationToken.None)); }
        catch (Exception ex) { AppendLog($"Lỗi: {ex.Message}"); }
        finally
        {
            _running = false;
            var report = _host.WriteReport(run);
            SetStatus(RunReport.ToText(run).Replace("\n", "\r\n") + $"\r\nBáo cáo: {report}");
            foreach (var t in run.Tasks) UpdateRow(t);
            UpdateButtons();
        }
    }

    private void UpdateRow(InstallTask t)
    {
        foreach (ListViewItem it in _list.Items)
        {
            if ((string?)it.Tag != t.AppId) continue;
            it.SubItems[3].Text = StatusLabel(t.Status);
            it.SubItems[4].Text = (t.RetryCount + 1).ToString();
            it.SubItems[5].Text = t.Status == TaskState.Failed ? $"{t.ErrorMessage} ({t.ErrorCode}){(t.Retryable && _host.Tasks.CanRetry(t) ? " — có thể thử lại" : "")}" : t.Note ?? it.SubItems[5].Text;
            it.ForeColor = t.Status switch { TaskState.Completed => Color.DarkGreen, TaskState.Failed => Color.Firebrick, TaskState.Running => Color.RoyalBlue, _ => it.ForeColor };
        }
    }

    private static string StatusLabel(TaskState s) => s switch
    {
        TaskState.Pending => "Chờ", TaskState.Checking => "Đang kiểm tra", TaskState.Ready => "Sẵn sàng", TaskState.Running => "Đang cài…",
        TaskState.Completed => "Thành công", TaskState.Failed => "Thất bại", TaskState.Skipped => "Bỏ qua", _ => "Đã hủy",
    };

    private void CancelPlan()
    {
        _plan = null;
        _list.Items.Clear();
        _chkAgree.Checked = false;
        SetStatus("Đã hủy. Không có ứng dụng nào được cài.");
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var canInstall = _prereqReady && !_running && _plan is { IsBlocked: false } && _plan.ToInstall.Any() && _run is null;
        _chkAgree.Enabled = canInstall;
        _btnInstall.Enabled = canInstall && _chkAgree.Checked;
        _btnInstall.Text = _plan is null ? "Cài đặt" : $"Cài đặt {_plan.ToInstall.Count()} ứng dụng";
        _btnCancel.Enabled = canInstall;
        _btnOpen.Enabled = _prereqReady && !_running;
        _btnResume.Enabled = _prereqReady && !_running;
        _btnStop.Enabled = _running;
        _btnRetry.Enabled = !_running && _run is not null && _run.Tasks.Any(_host.Tasks.CanRetry);
    }

    private void OnClosing(object? sender, FormClosingEventArgs e)
    {
        _prereqCts?.Cancel();
        if (!_running) return;
        var r = MessageBox.Show(this, "Đang cài đặt. Đóng Agent bây giờ? Trạng thái đã được lưu — lần mở sau bạn có thể tiếp tục.", "My Workstation Agent", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (r == DialogResult.No) { e.Cancel = true; return; }
        _engine?.RequestStop();
    }

    private void SetStatus(string s) => _txtStatus.Text = s;
    private void AppendLog(string s) => _txtLog.AppendText(s + Environment.NewLine);

    private static void OpenFolder(string dir)
    {
        Directory.CreateDirectory(dir);
        Process.Start(new ProcessStartInfo { FileName = "explorer.exe", ArgumentList = { dir }, UseShellExecute = false });
    }
}
