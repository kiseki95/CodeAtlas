using System.Diagnostics;
using System.Reflection;

namespace CodeAtlas.WinForms {
    public partial class FormAbout : Form {
        public FormAbout() {
            InitializeComponent();
            LoadAppInfo();
        }

        private void LoadAppInfo() {
            var asm = Assembly.GetExecutingAssembly();
            var version = asm.GetName().Version?.ToString() ?? "Unknown";

            lblAppName.Text = "CodeAtlas";
            lblVersion.Text = $"Version {version}";
            lblDescription.Text = "AIコードレビュー準備ツール";
            lblCopyright.Text = "© 2026 Kiseki Watanabe";
        }

        private void btnLicense_Click(object sender, EventArgs e) {
            using var form = new FormLicense();
            form.ShowDialog(this);
        }

        private void btnGitHub_Click(object sender, EventArgs e) {
            const string url = "https://github.com/kiseki95/SolutionAnalyzer";

            try {
                Process.Start(new ProcessStartInfo {
                    FileName = url,
                    UseShellExecute = true
                });
            } catch (Exception ex) {
                MessageBox.Show(
                    this,
                    $"GitHubページを開けませんでした。{Environment.NewLine}{ex.Message}",
                    "エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void btnClose_Click(object sender, EventArgs e) => Close();
    }
}