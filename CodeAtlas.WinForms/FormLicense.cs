namespace CodeAtlas.WinForms; 
public partial class FormLicense : Form {
    public FormLicense() {
        InitializeComponent();
        LoadLicenseText();
    }
    private void BtnClose_Click(object sender, EventArgs e) => Close();

    private void LoadLicenseText() {
        try {
            var licensePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LICENSE");
            string licenseText = File.ReadAllText(licensePath);

            txtLicense.Text = licenseText;
        } catch (Exception ex) {
            txtLicense.Text = "ライセンスの読み込み中にエラーが発生しました。" + Environment.NewLine + ex.Message;
        }
    }
}