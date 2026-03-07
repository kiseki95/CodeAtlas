using SolutionAnalyzer.Core.Models;
using SolutionAnalyzer.Core.Services;
using SolutionAnalyzer.WinForms.Services;

namespace SolutionAnalyzer.WinForms;

public partial class FormMain : Form {
    private readonly AnalyzerApplicationService _service = new();
    public FormMain() {
        InitializeComponent();
    }

    private AnalyzerRunRequest BuildRequest() {
        return new AnalyzerRunRequest {
            SolutionPath = txtSolutionPath.Text.Trim(),
            OutputDirectory = txtOutputDirectory.Text.Trim(),
            //ReviewRequirementsFilePath = string.IsNullOrWhiteSpace(txtReviewRequirementsPath.Text) ? null : txtReviewRequirementsPath.Text.Trim(),
            UseGitIgnore = chkUseGitIgnore.Checked,
            MaskSecrets = chkMaskSecrets.Checked,
            MaxCharsPerChunk = (int)numMaxCharsPerChunk.Value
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
        //txtReviewRequirementsPath.Enabled = enabled;
        //btnBrowseReviewRequirements.Enabled = enabled;
        chkUseGitIgnore.Enabled = enabled;
        chkMaskSecrets.Enabled = enabled;
        numMaxCharsPerChunk.Enabled = enabled;
        btnRun.Enabled = enabled;
    }

    private async void btnRun_Click(object sender, EventArgs e) {
        ToggleUi(false);
        lblStatus.Text = "実行中";
        txtLog.Clear();

        try {
            var request = BuildRequest();
            var logger = new UiLogger(AppendLog);

            var result = await _service.RunAsync(request, logger);

            lblStatus.Text = $"完了: {result.ProjectCount} project(s), {result.OutputFileCount} file(s)";
            AppendLog("正常終了しました。");
        } catch (Exception ex) {
            lblStatus.Text = "エラー";
            AppendLog(ex.ToString());
            MessageBox.Show(this, ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
        } finally {
            ToggleUi(true);
        }
    }

    private void btnBrowseSolution_Click(object sender, EventArgs e) {
        using var dialog = new OpenFileDialog {
            Filter = "Solution (*.sln)|*.sln|All Files (*.*)|*.*",
            Title = "ソリューションファイルを選択"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK) {
            txtSolutionPath.Text = dialog.FileName;

            if (string.IsNullOrWhiteSpace(txtOutputDirectory.Text)) {
                txtOutputDirectory.Text = Path.Combine(
                    Path.GetDirectoryName(dialog.FileName) ?? "",
                    "_llm_dump");
            }
        }
    }

    private void btnBrowseOutputDirectory_Click(object sender, EventArgs e) {
        using var dialog = new FolderBrowserDialog {
            Description = "出力先フォルダを選択"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK) {
            txtOutputDirectory.Text = dialog.SelectedPath;
        }
    }

    private void btnBrowseReviewRequirements_Click(object sender, EventArgs e) {
        using var dialog = new OpenFileDialog {
            Filter = "Markdown/Text (*.md;*.txt)|*.md;*.txt|All Files (*.*)|*.*",
            Title = "AIレビュー要件ファイルを選択"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK) {
            //txtReviewRequirementsPath.Text = dialog.FileName;
        }
    }

    private void btnOpenOutput_Click(object sender, EventArgs e) {
        var path = txtOutputDirectory.Text.Trim();
        if (Directory.Exists(path)) {
            System.Diagnostics.Process.Start("explorer.exe", path);
        } else {
            MessageBox.Show(this, "出力先フォルダが存在しません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void BtnExit_Click(object sender, EventArgs e) => Close();
}