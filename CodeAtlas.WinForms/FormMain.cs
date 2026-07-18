using CodeAtlas.Core.Models;
using CodeAtlas.Core.Services;
using CodeAtlas.WinForms.Models;
using CodeAtlas.WinForms.Services;
using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace CodeAtlas.WinForms;

public partial class FormMain : Form {
    private readonly AnalyzerApplicationService _service = new();
    private readonly SolutionProjectPreviewService _projectPreviewService = new();
    private readonly AutomaticSnapshotDiffPolicy _snapshotDiffPolicy = new();

    public FormMain() {
        InitializeComponent();
        InitializeScreen();
        ApplyVisualStyle();
        LoadUserSettings();
    }


    private void ApplyVisualStyle() {
        var accent = Color.FromArgb(79, 70, 229);
        var accentHover = Color.FromArgb(67, 56, 202);
        var neutralBorder = Color.FromArgb(203, 213, 225);
        var neutralHover = Color.FromArgb(241, 245, 249);

        BackColor = Color.FromArgb(248, 250, 252);
        mainLayout.BackColor = BackColor;

        headerPanel.Paint += PaintHeaderGradient;
        headerPanel.Resize += (_, _) => headerPanel.Invalidate();
        actionPanel.Paint += PaintActionPanelBorder;

        ConfigurePrimaryButton(btnRun, accent, accentHover);

        foreach (var button in new[] {
            btnBrowseSolution,
            btnBrowseOutputDirectory,
            btnReloadProjects,
            btnSelectAllProjects,
            btnClearProjectSelection,
            btnOpenOutput
        }) {
            ConfigureSecondaryButton(button, neutralBorder, neutralHover);
        }

        txtSolutionPath.BackColor = Color.White;
        txtOutputDirectory.BackColor = Color.White;
        txtAdditionalReviewRequirements.BackColor = Color.White;
        txtLog.BorderStyle = BorderStyle.None;

        foreach (var input in new Control[] {
            txtSolutionPath,
            txtOutputDirectory,
            txtAdditionalReviewRequirements,
            cmbProjectExportScope,
            cmbZipOutputMode,
            numMaxCharsPerChunk,
            checkedListBoxProjects
        }) {
            input.BackColor = Color.FromArgb(252, 253, 255);
        }

        cmbProjectExportScope.FlatStyle = FlatStyle.Flat;
        cmbZipOutputMode.FlatStyle = FlatStyle.Flat;
        checkedListBoxProjects.BorderStyle = BorderStyle.FixedSingle;
        DoubleBuffered = true;
    }

    private static void ConfigurePrimaryButton(Button button, Color backColor, Color hoverColor) {
        button.UseVisualStyleBackColor = false;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = hoverColor;
        button.FlatAppearance.MouseDownBackColor = Color.FromArgb(22, 74, 177);
        button.BackColor = backColor;
        button.ForeColor = Color.White;
        button.Cursor = Cursors.Hand;
        ApplyRoundedButton(button, 8);
    }

    private static void ConfigureSecondaryButton(Button button, Color borderColor, Color hoverColor) {
        button.UseVisualStyleBackColor = false;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = borderColor;
        button.FlatAppearance.MouseOverBackColor = hoverColor;
        button.FlatAppearance.MouseDownBackColor = Color.FromArgb(224, 230, 238);
        button.BackColor = Color.White;
        button.ForeColor = Color.FromArgb(48, 61, 78);
        button.Cursor = Cursors.Hand;
        ApplyRoundedButton(button, 7);
    }

    private static void ApplyRoundedButton(Button button, int radius) {
        void UpdateRegion() =>
            ModernGeometry.ApplyRoundedRegion(button, radius);

        button.Resize += (_, _) => UpdateRegion();
        UpdateRegion();
    }

    private void PaintHeaderGradient(object? sender, PaintEventArgs e) {
        using var gradient = new LinearGradientBrush(
            headerPanel.ClientRectangle,
            Color.FromArgb(15, 23, 42),
            Color.FromArgb(30, 58, 95),
            LinearGradientMode.Horizontal);
        e.Graphics.FillRectangle(gradient, headerPanel.ClientRectangle);
    }

    private void PaintActionPanelBorder(object? sender, PaintEventArgs e) {
        using var pen = new Pen(Color.FromArgb(226, 232, 240));
        e.Graphics.DrawLine(pen, 0, 0, actionPanel.Width, 0);
    }

    private void InitializeScreen() {
        chkUseGitIgnore.Checked = true;
        chkMaskSecrets.Checked = true;

        numMaxCharsPerChunk.Minimum = 1;
        numMaxCharsPerChunk.Maximum = 1_000_000;
        numMaxCharsPerChunk.Value = 120_000;

        toolStripProgressBar.Minimum = 0;
        toolStripProgressBar.Maximum = 100;
        toolStripProgressBar.Value = 0;
        toolStripProgressBar.Style = ProgressBarStyle.Continuous;

        cmbZipOutputMode.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbZipOutputMode.Items.Clear();
        cmbZipOutputMode.Items.Add("ZIPしない");
        cmbZipOutputMode.Items.Add("出力全体を1つのZIPにする");
        cmbZipOutputMode.SelectedIndex = 0;

        InitializeProjectSelectionArea();

        chkOpenAfterZip.Checked = false;
        lblStatus.Text = "待機中";
    }

    private void InitializeProjectSelectionArea() {
        cmbProjectExportScope.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbProjectExportScope.Items.Clear();
        cmbProjectExportScope.Items.Add(new ProjectExportScopeItem("解析可能なプロジェクトのみ", ProjectExportScope.LoadedProjectsOnly));
        cmbProjectExportScope.Items.Add(new ProjectExportScopeItem("すべてのプロジェクト", ProjectExportScope.AllProjectsInSolution));
        cmbProjectExportScope.Items.Add(new ProjectExportScopeItem("選択したプロジェクトのみ", ProjectExportScope.SelectedProjects));
        cmbProjectExportScope.SelectedIndex = 0;

        checkedListBoxProjects.CheckOnClick = true;
        checkedListBoxProjects.DisplayMember = nameof(ProjectSelectionItem.DisplayText);

        chkIncludeReferencedProjects.Checked = false;
        UpdateProjectSelectionEnabledState();

        cmbProjectExportScope.SelectedIndexChanged += (_, _) => UpdateProjectSelectionEnabledState();
        btnReloadProjects.Click += btnReloadProjects_Click;
        btnSelectAllProjects.Click += btnSelectAllProjects_Click;
        btnClearProjectSelection.Click += btnClearProjectSelection_Click;
    }

    private void LoadUserSettings() {
        var defaultRepo = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "source", "repos");

        var lastSolutionDir = Properties.Settings.Default.LastSolutionDirectory;
        if (!string.IsNullOrWhiteSpace(lastSolutionDir) && Directory.Exists(lastSolutionDir)) {
            txtSolutionPath.Tag = lastSolutionDir;
        } else if (Directory.Exists(defaultRepo)) {
            txtSolutionPath.Tag = defaultRepo;
        }

        var lastOutputDir = Properties.Settings.Default.LastOutputDirectory;
        if (!string.IsNullOrWhiteSpace(lastOutputDir)) {
            txtOutputDirectory.Text = lastOutputDir;
        }

        chkUseGitIgnore.Checked = Properties.Settings.Default.LastUseGitIgnore;
        chkMaskSecrets.Checked = Properties.Settings.Default.LastMaskSecrets;

        var lastMaxChars = Properties.Settings.Default.LastMaxCharsPerChunk;
        if (lastMaxChars > 0) {
            var safeValue = Math.Min((int)numMaxCharsPerChunk.Maximum, Math.Max((int)numMaxCharsPerChunk.Minimum, lastMaxChars));
            numMaxCharsPerChunk.Value = safeValue;
        } else {
            numMaxCharsPerChunk.Value = 120_000;
        }

        SetSelectedZipOutputMode((ZipOutputMode)Properties.Settings.Default.LastZipOutputMode);
        chkOpenAfterZip.Checked = Properties.Settings.Default.LastOpenAfterZip;
    }

    private void SaveUserSettings() {
        var solutionDir = Path.GetDirectoryName(txtSolutionPath.Text.Trim());
        if (!string.IsNullOrWhiteSpace(solutionDir)) {
            Properties.Settings.Default.LastSolutionDirectory = solutionDir;
        } else if (txtSolutionPath.Tag is string taggedDir && Directory.Exists(taggedDir)) {
            Properties.Settings.Default.LastSolutionDirectory = taggedDir;
        }

        if (!string.IsNullOrWhiteSpace(txtOutputDirectory.Text)) {
            Properties.Settings.Default.LastOutputDirectory = txtOutputDirectory.Text.Trim();
        }

        Properties.Settings.Default.LastUseGitIgnore = chkUseGitIgnore.Checked;
        Properties.Settings.Default.LastMaskSecrets = chkMaskSecrets.Checked;
        Properties.Settings.Default.LastMaxCharsPerChunk = (int)numMaxCharsPerChunk.Value;
        Properties.Settings.Default.LastZipOutputMode = (int)GetSelectedZipOutputMode();
        Properties.Settings.Default.LastOpenAfterZip = chkOpenAfterZip.Checked;

        Properties.Settings.Default.Save();
    }

    private AnalyzerRunRequest BuildRequest() {
        var exportScope = GetSelectedProjectExportScope();

        var selectedProjectPaths = exportScope == ProjectExportScope.SelectedProjects ? GetCheckedProjectPaths() : Array.Empty<string>();

        var outputDirectory = txtOutputDirectory.Text.Trim();

        var snapshotDiffMode = _snapshotDiffPolicy.Resolve(outputDirectory);

        return new AnalyzerRunRequest {
            SolutionPath = txtSolutionPath.Text.Trim(),
            OutputDirectory = outputDirectory,
            AdditionalReviewRequirements = string.IsNullOrWhiteSpace(txtAdditionalReviewRequirements.Text) ? null : txtAdditionalReviewRequirements.Text.Trim(),
            UseGitIgnore = chkUseGitIgnore.Checked,
            MaskSecrets = chkMaskSecrets.Checked,
            MaxCharsPerChunk = (int)numMaxCharsPerChunk.Value,
            ZipOutputMode = GetSelectedZipOutputMode(),
            ProjectExportScope = exportScope,
            SelectedProjectPaths = selectedProjectPaths,
            IncludeReferencedProjects = chkIncludeReferencedProjects.Checked,

            // 初回は通常出力。
            // latest snapshot が存在する2回目以降は自動的に差分出力。
            SnapshotDiffMode = snapshotDiffMode,
            BaselineSnapshotPath = null,
            IncludeChangedFileContent = true,
            IncludeDeletedFileEntries = true,
            RequireBaselineSnapshot = snapshotDiffMode != SnapshotDiffMode.None
        };
    }


    private string[] GetCheckedProjectPaths() {
        return checkedListBoxProjects.CheckedItems.OfType<ProjectSelectionItem>().Where(x => x.Exists).Select(x => x.ProjectPath).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private ProjectExportScope GetSelectedProjectExportScope() {
        return cmbProjectExportScope.SelectedItem is ProjectExportScopeItem item ? item.Scope : ProjectExportScope.LoadedProjectsOnly;
    }

    private void UpdateProjectSelectionEnabledState() {
        var isSelectedMode = GetSelectedProjectExportScope() == ProjectExportScope.SelectedProjects;

        checkedListBoxProjects.Enabled = isSelectedMode;
        btnSelectAllProjects.Enabled = isSelectedMode;
        btnClearProjectSelection.Enabled = isSelectedMode;
        chkIncludeReferencedProjects.Enabled = isSelectedMode;
    }

    private void AppendLog(string message) {
        if (InvokeRequired) {
            BeginInvoke(() => AppendLog(message));
            return;
        }
        txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
    }

    private void ToggleUi(bool enabled) {
        UseWaitCursor = !enabled;
        btnRun.Text = enabled ? "解析を実行" : "実行中...";
        lblActionHint.Text = enabled
            ? "設定内容を確認してから解析を実行してください。"
            : "解析を実行しています。進捗はログとステータス欄で確認できます。";

        txtSolutionPath.Enabled = enabled;
        btnBrowseSolution.Enabled = enabled;
        txtOutputDirectory.Enabled = enabled;
        btnBrowseOutputDirectory.Enabled = enabled;
        txtAdditionalReviewRequirements.Enabled = enabled;
        chkUseGitIgnore.Enabled = enabled;
        chkMaskSecrets.Enabled = enabled;
        numMaxCharsPerChunk.Enabled = enabled;
        cmbZipOutputMode.Enabled = enabled;
        chkOpenAfterZip.Enabled = enabled;
        btnOpenOutput.Enabled = enabled;
        btnRun.Enabled = enabled;

        cmbProjectExportScope.Enabled = enabled;
        btnReloadProjects.Enabled = enabled;

        if (enabled) {
            UpdateProjectSelectionEnabledState();
        } else {
            checkedListBoxProjects.Enabled = false;
            btnSelectAllProjects.Enabled = false;
            btnClearProjectSelection.Enabled = false;
            chkIncludeReferencedProjects.Enabled = false;
        }
    }

    private async void btnRun_Click(object sender, EventArgs e) {
        ToggleUi(false);
        txtLog.Clear();

        try {
            toolStripProgressBar.Value = 0;
            lblStatus.Text = "開始準備中";

            SaveUserSettings();

            var request = BuildRequest();

            if (request.SnapshotDiffMode == SnapshotDiffMode.None) {
                AppendLog("前回スナップショットが存在しないため、通常出力を実行します。");
            } else {
                AppendLog("前回スナップショットとの差分出力を実行します。");
            }

            ValidateProjectSelection(request);

            var sw = Stopwatch.StartNew();
            var logger = new UiLogger(AppendLog);
            var progress = new UiProgress(UpdateProgress);

            var result = await _service.RunAsync(request, logger, progress);
            sw.Stop();

            if (chkOpenAfterZip.Checked) {
                OpenResult(result);
            }

            UpdateProgress($"完了: {result.ProjectCount} project(s), {result.OutputFileCount} file(s)", 100);
            AppendLog("正常終了しました。");
            if (!string.IsNullOrWhiteSpace(result.ZipArchivePath)) {
                AppendLog($"ZIP: {result.ZipArchivePath}");
            }
            AppendLog($"Markdown: {result.MarkdownDirectory}");
            AppendLog($"ReviewPackages: {result.ReviewPackagesDirectory}");
            AppendLog($"Archives: {result.ArchivesDirectory}");
            AppendLog($"Completed in {sw.Elapsed.TotalSeconds:F2} sec");
            if (request.SnapshotDiffMode != SnapshotDiffMode.None) {
                AppendLog($"DiffReview: {result.DiffReviewDirectory}");
            }

            AppendLog($"Metadata: {result.MetadataDirectory}");

        } catch (Exception ex) {
            lblStatus.Text = "エラー";
            AppendLog(ex.ToString());
            MessageBox.Show(this, ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
        } finally {
            ToggleUi(true);
        }
    }

    private static void ValidateProjectSelection(AnalyzerRunRequest request) {
        if (request.ProjectExportScope != ProjectExportScope.SelectedProjects) {
            return;
        }

        if (request.SelectedProjectPaths.Count == 0) {
            throw new InvalidOperationException("選択プロジェクト出力では、対象プロジェクトを1つ以上選択してください。");
        }
    }

    private void btnBrowseSolution_Click(object sender, EventArgs e) {
        var defaultRepo = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "source", "repos");

        var initialDirectory = txtSolutionPath.Tag as string;

        if (string.IsNullOrWhiteSpace(initialDirectory) || !Directory.Exists(initialDirectory)) {
            initialDirectory = !string.IsNullOrWhiteSpace(Properties.Settings.Default.LastSolutionDirectory)
                && Directory.Exists(Properties.Settings.Default.LastSolutionDirectory)
                ? Properties.Settings.Default.LastSolutionDirectory
                : (Directory.Exists(defaultRepo) ? defaultRepo : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        }

        using var dialog = new OpenFileDialog {
            Filter = "Solution (*.sln)|*.sln|All Files (*.*)|*.*",
            Title = "ソリューションファイルを選択",
            InitialDirectory = initialDirectory
        };

        if (dialog.ShowDialog(this) == DialogResult.OK) {
            txtSolutionPath.Text = dialog.FileName;

            var selectedDir = Path.GetDirectoryName(dialog.FileName);
            if (!string.IsNullOrWhiteSpace(selectedDir)) {
                txtSolutionPath.Tag = selectedDir;
                Properties.Settings.Default.LastSolutionDirectory = selectedDir;
                Properties.Settings.Default.Save();
            }

            if (string.IsNullOrWhiteSpace(txtOutputDirectory.Text)) {
                txtOutputDirectory.Text = Path.Combine(selectedDir ?? "", "_llm_dump");
            }

            LoadProjectPreviewFromCurrentSolution();
        }
    }

    private void btnBrowseOutputDirectory_Click(object sender, EventArgs e) {
        var initialDirectory = !string.IsNullOrWhiteSpace(Properties.Settings.Default.LastOutputDirectory) &&
            Directory.Exists(Properties.Settings.Default.LastOutputDirectory)
                ? Properties.Settings.Default.LastOutputDirectory
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        using var dialog = new FolderBrowserDialog {
            Description = "出力先フォルダを選択",
            SelectedPath = initialDirectory
        };

        if (dialog.ShowDialog(this) == DialogResult.OK) {
            txtOutputDirectory.Text = dialog.SelectedPath;
            Properties.Settings.Default.LastOutputDirectory = dialog.SelectedPath;
            Properties.Settings.Default.Save();
        }
    }

    private void btnReloadProjects_Click(object? sender, EventArgs e) => LoadProjectPreviewFromCurrentSolution();

    private void btnSelectAllProjects_Click(object? sender, EventArgs e) => SetAllProjectChecks(true);

    private void btnClearProjectSelection_Click(object? sender, EventArgs e) => SetAllProjectChecks(false);

    private void LoadProjectPreviewFromCurrentSolution() {
        checkedListBoxProjects.Items.Clear();

        var solutionPath = txtSolutionPath.Text.Trim();

        try {
            var projects = _projectPreviewService.LoadProjects(solutionPath);

            foreach (var project in projects) {
                checkedListBoxProjects.Items.Add(project, project.Exists);
            }

        } catch (Exception ex) {
            AppendLog(ex.ToString());
            MessageBox.Show(this, ex.Message, "プロジェクト一覧の読み込みエラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        UpdateProjectSelectionEnabledState();
    }

    private void SetAllProjectChecks(bool isChecked) {
        for (var i = 0; i < checkedListBoxProjects.Items.Count; i++) {
            if (checkedListBoxProjects.Items[i] is ProjectSelectionItem item && !item.Exists) {
                checkedListBoxProjects.SetItemChecked(i, false);
                continue;
            }

            checkedListBoxProjects.SetItemChecked(i, isChecked);
        }
    }

    private void UpdateProgress(string message, int percent) {
        if (InvokeRequired) {
            BeginInvoke(() => UpdateProgress(message, percent));
            return;
        }

        var safePercent = Math.Max(0, Math.Min(100, percent));
        toolStripProgressBar.Value = safePercent;
        lblStatus.Text = message;
    }

    private void BtnExit_Click(object sender, EventArgs e) => Close();

    protected override void OnFormClosing(FormClosingEventArgs e) {
        SaveUserSettings();
        base.OnFormClosing(e);
    }

    private void btnOpenOutput_Click(object sender, EventArgs e) {
        var path = txtOutputDirectory.Text.Trim();
        if (Directory.Exists(path)) {
            Process.Start("explorer.exe", path);
        } else {
            MessageBox.Show(this, "出力先フォルダが存在しません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private ZipOutputMode GetSelectedZipOutputMode() {
        return cmbZipOutputMode.SelectedIndex switch {
            1 => ZipOutputMode.SingleArchive,
            _ => ZipOutputMode.None
        };
    }

    private void SetSelectedZipOutputMode(ZipOutputMode mode) {
        cmbZipOutputMode.SelectedIndex = mode switch {
            ZipOutputMode.SingleArchive => 1,
            _ => 0
        };
    }

    private void OpenResult(AnalyzerRunResult result) {
        if (!string.IsNullOrWhiteSpace(result.ZipArchivePath) && File.Exists(result.ZipArchivePath)) {
            Process.Start(new ProcessStartInfo {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{result.ZipArchivePath}\"",
                UseShellExecute = true
            });
            return;
        }

        if (Directory.Exists(result.OutputDirectory)) {
            Process.Start(new ProcessStartInfo {
                FileName = "explorer.exe",
                Arguments = $"\"{result.OutputDirectory}\"",
                UseShellExecute = true
            });
        }
    }

    private void AboutToolStripMenuItem_Click(object sender, EventArgs e) {
        using var form = new FormAbout();
        form.ShowDialog(this);
    }

    private sealed record ProjectExportScopeItem(string Text, ProjectExportScope Scope) {
        public override string ToString() => Text;
    }
}
