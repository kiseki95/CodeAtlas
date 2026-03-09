using CodeAtlas.Core.Models;
using CodeAtlas.Core.Services;
using CodeAtlas.WinForms.Services;
using System.Diagnostics;

namespace CodeAtlas.WinForms;

public partial class FormMain : Form {
    private readonly AnalyzerApplicationService _service = new();
    public FormMain() {
        InitializeComponent();
        InitializeScreen();
        LoadUserSettings();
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

        chkOpenAfterZip.Checked = false;

        lblStatus.Text = "待機中";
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
        return new AnalyzerRunRequest {
            SolutionPath = txtSolutionPath.Text.Trim(),
            OutputDirectory = txtOutputDirectory.Text.Trim(),
            AdditionalReviewRequirements = string.IsNullOrWhiteSpace(txtAdditionalReviewRequirements.Text)
                ? null
                : txtAdditionalReviewRequirements.Text.Trim(),
            UseGitIgnore = chkUseGitIgnore.Checked,
            MaskSecrets = chkMaskSecrets.Checked,
            MaxCharsPerChunk = (int)numMaxCharsPerChunk.Value,
            ZipOutputMode = GetSelectedZipOutputMode()
        };
    }

    private void AppendLog(string message) {
        if (InvokeRequired) {
            BeginInvoke(() => AppendLog(message));
            return;
        }
        txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
    }

    private void ToggleUi(bool enabled) {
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
        btnRun.Enabled = enabled;
    }

    private async void btnRun_Click(object sender, EventArgs e) {
        ToggleUi(false);
        txtLog.Clear();

        try {
            toolStripProgressBar.Value = 0;
            lblStatus.Text = "開始準備中";

            SaveUserSettings();

            var sw = Stopwatch.StartNew();
            sw.Start();

            var request = BuildRequest();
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

        } catch (Exception ex) {
            lblStatus.Text = "エラー";
            AppendLog(ex.ToString());
            MessageBox.Show(this, ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
        } finally {
            ToggleUi(true);
        }
    }

    private void btnBrowseSolution_Click(object sender, EventArgs e) {
        var defaultRepo = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "source",
            "repos");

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
}