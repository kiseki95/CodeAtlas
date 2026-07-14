namespace CodeAtlas.WinForms {
    partial class FormMain {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing) {
            if (disposing && (components != null)) {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent() {
            components = new System.ComponentModel.Container();
            menuStrip1 = new MenuStrip();
            fILEToolStripMenuItem = new ToolStripMenuItem();
            btnExit = new ToolStripMenuItem();
            licenseToolStripMenuItem = new ToolStripMenuItem();
            aboutToolStripMenuItem = new ToolStripMenuItem();
            headerPanel = new Panel();
            lblHeaderSubtitle = new Label();
            lblHeaderTitle = new Label();
            mainLayout = new TableLayoutPanel();
            pathCard = new Panel();
            pathLayout = new TableLayoutPanel();
            btnBrowseOutputDirectory = new Button();
            txtOutputDirectory = new TextBox();
            label2 = new Label();
            btnBrowseSolution = new Button();
            txtSolutionPath = new TextBox();
            label1 = new Label();
            lblPathHelp = new Label();
            lblPathSection = new Label();
            middleLayout = new TableLayoutPanel();
            groupBoxProjectSelection = new GroupBox();
            projectLayout = new TableLayoutPanel();
            projectHeaderLayout = new TableLayoutPanel();
            cmbProjectExportScope = new ComboBox();
            lblProjectExportScope = new Label();
            chkIncludeReferencedProjects = new CheckBox();
            checkedListBoxProjects = new CheckedListBox();
            projectButtonFlow = new FlowLayoutPanel();
            btnClearProjectSelection = new Button();
            btnSelectAllProjects = new Button();
            btnReloadProjects = new Button();
            optionsCard = new Panel();
            optionsLayout = new TableLayoutPanel();
            lblOptionsHelp = new Label();
            lblOptionsSection = new Label();
            groupBox2 = new GroupBox();
            analysisOptionsLayout = new TableLayoutPanel();
            chkUseGitIgnore = new CheckBox();
            chkMaskSecrets = new CheckBox();
            label4 = new Label();
            numMaxCharsPerChunk = new NumericUpDown();
            groupBox3 = new GroupBox();
            zipOptionsLayout = new TableLayoutPanel();
            cmbZipOutputMode = new ComboBox();
            chkOpenAfterZip = new CheckBox();
            reviewCard = new Panel();
            txtAdditionalReviewRequirements = new TextBox();
            lblReviewHelp = new Label();
            label = new Label();
            logCard = new Panel();
            logLayout = new TableLayoutPanel();
            label3 = new Label();
            lblLogHelp = new Label();
            txtLog = new TextBox();
            actionPanel = new Panel();
            actionLayout = new TableLayoutPanel();
            lblActionHint = new Label();
            btnOpenOutput = new Button();
            btnRun = new Button();
            statusStrip1 = new StatusStrip();
            toolStripProgressBar = new ToolStripProgressBar();
            lblStatus = new ToolStripStatusLabel();
            toolTip1 = new ToolTip(components);
            menuStrip1.SuspendLayout();
            headerPanel.SuspendLayout();
            mainLayout.SuspendLayout();
            pathCard.SuspendLayout();
            pathLayout.SuspendLayout();
            middleLayout.SuspendLayout();
            groupBoxProjectSelection.SuspendLayout();
            projectLayout.SuspendLayout();
            projectHeaderLayout.SuspendLayout();
            projectButtonFlow.SuspendLayout();
            optionsCard.SuspendLayout();
            optionsLayout.SuspendLayout();
            groupBox2.SuspendLayout();
            analysisOptionsLayout.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)numMaxCharsPerChunk).BeginInit();
            groupBox3.SuspendLayout();
            zipOptionsLayout.SuspendLayout();
            reviewCard.SuspendLayout();
            logCard.SuspendLayout();
            logLayout.SuspendLayout();
            actionPanel.SuspendLayout();
            actionLayout.SuspendLayout();
            statusStrip1.SuspendLayout();
            SuspendLayout();
            // 
            // menuStrip1
            // 
            menuStrip1.BackColor = Color.White;
            menuStrip1.ImageScalingSize = new Size(20, 20);
            menuStrip1.Items.AddRange(new ToolStripItem[] { fILEToolStripMenuItem, licenseToolStripMenuItem });
            menuStrip1.Location = new Point(0, 0);
            menuStrip1.Name = "menuStrip1";
            menuStrip1.Padding = new Padding(10, 4, 0, 4);
            menuStrip1.Size = new Size(1184, 37);
            menuStrip1.TabIndex = 0;
            menuStrip1.Text = "menuStrip1";
            // 
            // fILEToolStripMenuItem
            // 
            fILEToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { btnExit });
            fILEToolStripMenuItem.Name = "fILEToolStripMenuItem";
            fILEToolStripMenuItem.Size = new Size(79, 29);
            fILEToolStripMenuItem.Text = "ファイル";
            // 
            // btnExit
            // 
            btnExit.Name = "btnExit";
            btnExit.Size = new Size(150, 34);
            btnExit.Text = "終了";
            btnExit.Click += BtnExit_Click;
            // 
            // licenseToolStripMenuItem
            // 
            licenseToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { aboutToolStripMenuItem });
            licenseToolStripMenuItem.Name = "licenseToolStripMenuItem";
            licenseToolStripMenuItem.Size = new Size(72, 29);
            licenseToolStripMenuItem.Text = "ヘルプ";
            // 
            // aboutToolStripMenuItem
            // 
            aboutToolStripMenuItem.Name = "aboutToolStripMenuItem";
            aboutToolStripMenuItem.Size = new Size(216, 34);
            aboutToolStripMenuItem.Text = "バージョン情報";
            aboutToolStripMenuItem.Click += AboutToolStripMenuItem_Click;
            // 
            // headerPanel
            // 
            headerPanel.BackColor = Color.FromArgb(20, 35, 58);
            headerPanel.Controls.Add(lblHeaderSubtitle);
            headerPanel.Controls.Add(lblHeaderTitle);
            headerPanel.Dock = DockStyle.Top;
            headerPanel.Location = new Point(0, 37);
            headerPanel.Name = "headerPanel";
            headerPanel.Padding = new Padding(28, 14, 28, 12);
            headerPanel.Size = new Size(1184, 78);
            headerPanel.TabIndex = 1;
            // 
            // lblHeaderSubtitle
            // 
            lblHeaderSubtitle.AutoSize = true;
            lblHeaderSubtitle.ForeColor = Color.FromArgb(194, 207, 224);
            lblHeaderSubtitle.Location = new Point(31, 48);
            lblHeaderSubtitle.Name = "lblHeaderSubtitle";
            lblHeaderSubtitle.Size = new Size(447, 25);
            lblHeaderSubtitle.TabIndex = 1;
            lblHeaderSubtitle.Text = "ソリューションを解析し、AIレビュー用パッケージを生成します";
            // 
            // lblHeaderTitle
            // 
            lblHeaderTitle.AutoSize = true;
            lblHeaderTitle.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lblHeaderTitle.ForeColor = Color.White;
            lblHeaderTitle.Location = new Point(27, 11);
            lblHeaderTitle.Name = "lblHeaderTitle";
            lblHeaderTitle.Size = new Size(171, 45);
            lblHeaderTitle.TabIndex = 0;
            lblHeaderTitle.Text = "CodeAtlas";
            // 
            // mainLayout
            // 
            mainLayout.AutoScroll = true;
            mainLayout.BackColor = Color.FromArgb(242, 245, 249);
            mainLayout.ColumnCount = 1;
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            mainLayout.Controls.Add(pathCard, 0, 0);
            mainLayout.Controls.Add(middleLayout, 0, 1);
            mainLayout.Controls.Add(reviewCard, 0, 2);
            mainLayout.Controls.Add(logCard, 0, 3);
            mainLayout.Dock = DockStyle.Fill;
            mainLayout.Location = new Point(0, 115);
            mainLayout.Name = "mainLayout";
            mainLayout.Padding = new Padding(20, 18, 20, 14);
            mainLayout.RowCount = 4;
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 135F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 270F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 110F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            mainLayout.Size = new Size(1184, 753);
            mainLayout.TabIndex = 2;
            // 
            // pathCard
            // 
            pathCard.BackColor = Color.White;
            pathCard.BorderStyle = BorderStyle.FixedSingle;
            pathCard.Controls.Add(pathLayout);
            pathCard.Controls.Add(lblPathHelp);
            pathCard.Controls.Add(lblPathSection);
            pathCard.Dock = DockStyle.Fill;
            pathCard.Location = new Point(23, 21);
            pathCard.Margin = new Padding(3, 3, 3, 10);
            pathCard.MinimumSize = new Size(0, 125);
            pathCard.Name = "pathCard";
            pathCard.Padding = new Padding(18, 14, 18, 14);
            pathCard.Size = new Size(1138, 125);
            pathCard.TabIndex = 0;
            // 
            // pathLayout
            // 
            pathLayout.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            pathLayout.ColumnCount = 3;
            pathLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118F));
            pathLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            pathLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96F));
            pathLayout.Controls.Add(btnBrowseOutputDirectory, 2, 1);
            pathLayout.Controls.Add(txtOutputDirectory, 1, 1);
            pathLayout.Controls.Add(label2, 0, 1);
            pathLayout.Controls.Add(btnBrowseSolution, 2, 0);
            pathLayout.Controls.Add(txtSolutionPath, 1, 0);
            pathLayout.Controls.Add(label1, 0, 0);
            pathLayout.Location = new Point(19, 66);
            pathLayout.Name = "pathLayout";
            pathLayout.RowCount = 2;
            pathLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            pathLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            pathLayout.Size = new Size(1098, 82);
            pathLayout.TabIndex = 2;
            // 
            // btnBrowseOutputDirectory
            // 
            btnBrowseOutputDirectory.Dock = DockStyle.Fill;
            btnBrowseOutputDirectory.Location = new Point(1008, 44);
            btnBrowseOutputDirectory.Margin = new Padding(6, 4, 0, 2);
            btnBrowseOutputDirectory.Name = "btnBrowseOutputDirectory";
            btnBrowseOutputDirectory.Size = new Size(90, 36);
            btnBrowseOutputDirectory.TabIndex = 5;
            btnBrowseOutputDirectory.Text = "参照...";
            toolTip1.SetToolTip(btnBrowseOutputDirectory, "出力先フォルダーを選択します");
            btnBrowseOutputDirectory.UseVisualStyleBackColor = true;
            btnBrowseOutputDirectory.Click += btnBrowseOutputDirectory_Click;
            // 
            // txtOutputDirectory
            // 
            txtOutputDirectory.Dock = DockStyle.Fill;
            txtOutputDirectory.Location = new Point(121, 45);
            txtOutputDirectory.Margin = new Padding(3, 5, 0, 3);
            txtOutputDirectory.Name = "txtOutputDirectory";
            txtOutputDirectory.PlaceholderText = "生成ファイルの出力先フォルダー";
            txtOutputDirectory.Size = new Size(881, 31);
            txtOutputDirectory.TabIndex = 4;
            // 
            // label2
            // 
            label2.Anchor = AnchorStyles.Left;
            label2.AutoSize = true;
            label2.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            label2.ForeColor = Color.FromArgb(48, 61, 78);
            label2.Location = new Point(3, 48);
            label2.Name = "label2";
            label2.Size = new Size(72, 25);
            label2.TabIndex = 3;
            label2.Text = "出力先";
            // 
            // btnBrowseSolution
            // 
            btnBrowseSolution.Dock = DockStyle.Fill;
            btnBrowseSolution.Location = new Point(1008, 2);
            btnBrowseSolution.Margin = new Padding(6, 2, 0, 4);
            btnBrowseSolution.Name = "btnBrowseSolution";
            btnBrowseSolution.Size = new Size(90, 34);
            btnBrowseSolution.TabIndex = 2;
            btnBrowseSolution.Text = "参照...";
            toolTip1.SetToolTip(btnBrowseSolution, "解析対象の .sln ファイルを選択します");
            btnBrowseSolution.UseVisualStyleBackColor = true;
            btnBrowseSolution.Click += btnBrowseSolution_Click;
            // 
            // txtSolutionPath
            // 
            txtSolutionPath.Dock = DockStyle.Fill;
            txtSolutionPath.Location = new Point(121, 5);
            txtSolutionPath.Margin = new Padding(3, 5, 0, 3);
            txtSolutionPath.Name = "txtSolutionPath";
            txtSolutionPath.PlaceholderText = "解析対象のソリューションファイル（.sln）";
            txtSolutionPath.Size = new Size(881, 31);
            txtSolutionPath.TabIndex = 1;
            // 
            // label1
            // 
            label1.Anchor = AnchorStyles.Left;
            label1.AutoSize = true;
            label1.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            label1.ForeColor = Color.FromArgb(48, 61, 78);
            label1.Location = new Point(3, 0);
            label1.Name = "label1";
            label1.Size = new Size(98, 40);
            label1.TabIndex = 0;
            label1.Text = "ソリューション";
            // 
            // lblPathHelp
            // 
            lblPathHelp.AutoSize = true;
            lblPathHelp.ForeColor = Color.FromArgb(105, 118, 136);
            lblPathHelp.Location = new Point(20, 40);
            lblPathHelp.Name = "lblPathHelp";
            lblPathHelp.Size = new Size(558, 25);
            lblPathHelp.TabIndex = 1;
            lblPathHelp.Text = "解析対象と生成物の保存先を指定します。まずここから設定してください。";
            // 
            // lblPathSection
            // 
            lblPathSection.AutoSize = true;
            lblPathSection.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            lblPathSection.ForeColor = Color.FromArgb(31, 49, 73);
            lblPathSection.Location = new Point(18, 12);
            lblPathSection.Name = "lblPathSection";
            lblPathSection.Size = new Size(134, 30);
            lblPathSection.TabIndex = 0;
            lblPathSection.Text = "1  入出力先";
            // 
            // middleLayout
            // 
            middleLayout.ColumnCount = 2;
            middleLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
            middleLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            middleLayout.Controls.Add(groupBoxProjectSelection, 0, 0);
            middleLayout.Controls.Add(optionsCard, 1, 0);
            middleLayout.Dock = DockStyle.Fill;
            middleLayout.Location = new Point(20, 153);
            middleLayout.Margin = new Padding(0);
            middleLayout.MinimumSize = new Size(0, 250);
            middleLayout.Name = "middleLayout";
            middleLayout.RowCount = 1;
            middleLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            middleLayout.Size = new Size(1144, 270);
            middleLayout.TabIndex = 1;
            // 
            // groupBoxProjectSelection
            // 
            groupBoxProjectSelection.BackColor = Color.White;
            groupBoxProjectSelection.Controls.Add(projectLayout);
            groupBoxProjectSelection.Dock = DockStyle.Fill;
            groupBoxProjectSelection.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            groupBoxProjectSelection.ForeColor = Color.FromArgb(31, 49, 73);
            groupBoxProjectSelection.Location = new Point(3, 3);
            groupBoxProjectSelection.Margin = new Padding(3, 3, 7, 10);
            groupBoxProjectSelection.Name = "groupBoxProjectSelection";
            groupBoxProjectSelection.Padding = new Padding(16, 12, 16, 14);
            groupBoxProjectSelection.Size = new Size(699, 257);
            groupBoxProjectSelection.TabIndex = 0;
            groupBoxProjectSelection.TabStop = false;
            groupBoxProjectSelection.Text = "2  対象プロジェクト";
            // 
            // projectLayout
            // 
            projectLayout.ColumnCount = 1;
            projectLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            projectLayout.Controls.Add(projectHeaderLayout, 0, 0);
            projectLayout.Controls.Add(checkedListBoxProjects, 0, 1);
            projectLayout.Controls.Add(projectButtonFlow, 0, 2);
            projectLayout.Dock = DockStyle.Fill;
            projectLayout.Location = new Point(16, 39);
            projectLayout.Name = "projectLayout";
            projectLayout.RowCount = 3;
            projectLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 67F));
            projectLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            projectLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 43F));
            projectLayout.Size = new Size(667, 204);
            projectLayout.TabIndex = 0;
            // 
            // projectHeaderLayout
            // 
            projectHeaderLayout.ColumnCount = 2;
            projectHeaderLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118F));
            projectHeaderLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            projectHeaderLayout.Controls.Add(cmbProjectExportScope, 1, 0);
            projectHeaderLayout.Controls.Add(lblProjectExportScope, 0, 0);
            projectHeaderLayout.Controls.Add(chkIncludeReferencedProjects, 1, 1);
            projectHeaderLayout.Dock = DockStyle.Fill;
            projectHeaderLayout.Location = new Point(0, 0);
            projectHeaderLayout.Margin = new Padding(0);
            projectHeaderLayout.Name = "projectHeaderLayout";
            projectHeaderLayout.RowCount = 2;
            projectHeaderLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            projectHeaderLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 31F));
            projectHeaderLayout.Size = new Size(667, 67);
            projectHeaderLayout.TabIndex = 0;
            // 
            // cmbProjectExportScope
            // 
            cmbProjectExportScope.Dock = DockStyle.Fill;
            cmbProjectExportScope.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbProjectExportScope.Font = new Font("Segoe UI", 9F);
            cmbProjectExportScope.FormattingEnabled = true;
            cmbProjectExportScope.Location = new Point(121, 3);
            cmbProjectExportScope.Name = "cmbProjectExportScope";
            cmbProjectExportScope.Size = new Size(543, 33);
            cmbProjectExportScope.TabIndex = 1;
            // 
            // lblProjectExportScope
            // 
            lblProjectExportScope.Anchor = AnchorStyles.Left;
            lblProjectExportScope.AutoSize = true;
            lblProjectExportScope.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblProjectExportScope.ForeColor = Color.FromArgb(48, 61, 78);
            lblProjectExportScope.Location = new Point(3, 5);
            lblProjectExportScope.Name = "lblProjectExportScope";
            lblProjectExportScope.Size = new Size(92, 25);
            lblProjectExportScope.TabIndex = 0;
            lblProjectExportScope.Text = "出力範囲";
            // 
            // chkIncludeReferencedProjects
            // 
            chkIncludeReferencedProjects.AutoSize = true;
            chkIncludeReferencedProjects.Font = new Font("Segoe UI", 9F);
            chkIncludeReferencedProjects.ForeColor = Color.FromArgb(48, 61, 78);
            chkIncludeReferencedProjects.Location = new Point(121, 39);
            chkIncludeReferencedProjects.Name = "chkIncludeReferencedProjects";
            chkIncludeReferencedProjects.Size = new Size(292, 25);
            chkIncludeReferencedProjects.TabIndex = 2;
            chkIncludeReferencedProjects.Text = "参照プロジェクトも自動的に含める";
            toolTip1.SetToolTip(chkIncludeReferencedProjects, "選択したプロジェクトが参照するプロジェクトも出力対象に含めます");
            chkIncludeReferencedProjects.UseVisualStyleBackColor = true;
            // 
            // checkedListBoxProjects
            // 
            checkedListBoxProjects.BorderStyle = BorderStyle.FixedSingle;
            checkedListBoxProjects.CheckOnClick = true;
            checkedListBoxProjects.Dock = DockStyle.Fill;
            checkedListBoxProjects.Font = new Font("Segoe UI", 9F);
            checkedListBoxProjects.ForeColor = Color.FromArgb(40, 50, 64);
            checkedListBoxProjects.FormattingEnabled = true;
            checkedListBoxProjects.HorizontalScrollbar = true;
            checkedListBoxProjects.IntegralHeight = false;
            checkedListBoxProjects.Location = new Point(3, 70);
            checkedListBoxProjects.Name = "checkedListBoxProjects";
            checkedListBoxProjects.Size = new Size(661, 88);
            checkedListBoxProjects.TabIndex = 3;
            // 
            // projectButtonFlow
            // 
            projectButtonFlow.Controls.Add(btnClearProjectSelection);
            projectButtonFlow.Controls.Add(btnSelectAllProjects);
            projectButtonFlow.Controls.Add(btnReloadProjects);
            projectButtonFlow.Dock = DockStyle.Fill;
            projectButtonFlow.FlowDirection = FlowDirection.RightToLeft;
            projectButtonFlow.Location = new Point(0, 161);
            projectButtonFlow.Margin = new Padding(0);
            projectButtonFlow.Name = "projectButtonFlow";
            projectButtonFlow.Padding = new Padding(0, 5, 0, 0);
            projectButtonFlow.Size = new Size(667, 43);
            projectButtonFlow.TabIndex = 4;
            // 
            // btnClearProjectSelection
            // 
            btnClearProjectSelection.Font = new Font("Segoe UI", 9F);
            btnClearProjectSelection.Location = new Point(565, 8);
            btnClearProjectSelection.Name = "btnClearProjectSelection";
            btnClearProjectSelection.Size = new Size(99, 30);
            btnClearProjectSelection.TabIndex = 2;
            btnClearProjectSelection.Text = "すべて解除";
            btnClearProjectSelection.UseVisualStyleBackColor = true;
            // 
            // btnSelectAllProjects
            // 
            btnSelectAllProjects.Font = new Font("Segoe UI", 9F);
            btnSelectAllProjects.Location = new Point(460, 8);
            btnSelectAllProjects.Name = "btnSelectAllProjects";
            btnSelectAllProjects.Size = new Size(99, 30);
            btnSelectAllProjects.TabIndex = 1;
            btnSelectAllProjects.Text = "すべて選択";
            btnSelectAllProjects.UseVisualStyleBackColor = true;
            // 
            // btnReloadProjects
            // 
            btnReloadProjects.Font = new Font("Segoe UI", 9F);
            btnReloadProjects.Location = new Point(303, 8);
            btnReloadProjects.Name = "btnReloadProjects";
            btnReloadProjects.Size = new Size(151, 30);
            btnReloadProjects.TabIndex = 0;
            btnReloadProjects.Text = "一覧を再読み込み";
            toolTip1.SetToolTip(btnReloadProjects, "現在のソリューションからプロジェクト一覧を再取得します");
            btnReloadProjects.UseVisualStyleBackColor = true;
            // 
            // optionsCard
            // 
            optionsCard.BackColor = Color.White;
            optionsCard.BorderStyle = BorderStyle.FixedSingle;
            optionsCard.Controls.Add(optionsLayout);
            optionsCard.Dock = DockStyle.Fill;
            optionsCard.Location = new Point(712, 3);
            optionsCard.Margin = new Padding(3, 3, 3, 10);
            optionsCard.Name = "optionsCard";
            optionsCard.Padding = new Padding(16, 12, 16, 14);
            optionsCard.Size = new Size(429, 257);
            optionsCard.TabIndex = 1;
            // 
            // optionsLayout
            // 
            optionsLayout.ColumnCount = 1;
            optionsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            optionsLayout.Controls.Add(lblOptionsHelp, 0, 1);
            optionsLayout.Controls.Add(lblOptionsSection, 0, 0);
            optionsLayout.Controls.Add(groupBox2, 0, 2);
            optionsLayout.Controls.Add(groupBox3, 0, 3);
            optionsLayout.Dock = DockStyle.Fill;
            optionsLayout.Location = new Point(16, 12);
            optionsLayout.Name = "optionsLayout";
            optionsLayout.RowCount = 4;
            optionsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            optionsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 35F));
            optionsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 58F));
            optionsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 42F));
            optionsLayout.Size = new Size(395, 229);
            optionsLayout.TabIndex = 0;
            // 
            // lblOptionsHelp
            // 
            lblOptionsHelp.AutoSize = true;
            lblOptionsHelp.ForeColor = Color.FromArgb(105, 118, 136);
            lblOptionsHelp.Location = new Point(3, 30);
            lblOptionsHelp.Name = "lblOptionsHelp";
            lblOptionsHelp.Size = new Size(294, 25);
            lblOptionsHelp.TabIndex = 1;
            lblOptionsHelp.Text = "通常は初期値のままで実行できます。";
            // 
            // lblOptionsSection
            // 
            lblOptionsSection.AutoSize = true;
            lblOptionsSection.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            lblOptionsSection.ForeColor = Color.FromArgb(31, 49, 73);
            lblOptionsSection.Location = new Point(3, 0);
            lblOptionsSection.Name = "lblOptionsSection";
            lblOptionsSection.Size = new Size(174, 30);
            lblOptionsSection.TabIndex = 0;
            lblOptionsSection.Text = "3  出力オプション";
            // 
            // groupBox2
            // 
            groupBox2.Controls.Add(analysisOptionsLayout);
            groupBox2.Dock = DockStyle.Fill;
            groupBox2.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            groupBox2.ForeColor = Color.FromArgb(48, 61, 78);
            groupBox2.Location = new Point(3, 68);
            groupBox2.Name = "groupBox2";
            groupBox2.Padding = new Padding(10, 8, 10, 8);
            groupBox2.Size = new Size(389, 89);
            groupBox2.TabIndex = 2;
            groupBox2.TabStop = false;
            groupBox2.Text = "解析";
            // 
            // analysisOptionsLayout
            // 
            analysisOptionsLayout.ColumnCount = 2;
            analysisOptionsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56F));
            analysisOptionsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44F));
            analysisOptionsLayout.Controls.Add(chkUseGitIgnore, 0, 0);
            analysisOptionsLayout.Controls.Add(chkMaskSecrets, 1, 0);
            analysisOptionsLayout.Controls.Add(label4, 0, 1);
            analysisOptionsLayout.Controls.Add(numMaxCharsPerChunk, 1, 1);
            analysisOptionsLayout.Dock = DockStyle.Fill;
            analysisOptionsLayout.Location = new Point(10, 32);
            analysisOptionsLayout.Name = "analysisOptionsLayout";
            analysisOptionsLayout.RowCount = 2;
            analysisOptionsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            analysisOptionsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            analysisOptionsLayout.Size = new Size(369, 49);
            analysisOptionsLayout.TabIndex = 0;
            // 
            // chkUseGitIgnore
            // 
            chkUseGitIgnore.Anchor = AnchorStyles.Left;
            chkUseGitIgnore.AutoSize = true;
            chkUseGitIgnore.Font = new Font("Segoe UI", 9F);
            chkUseGitIgnore.Location = new Point(3, 3);
            chkUseGitIgnore.Name = "chkUseGitIgnore";
            chkUseGitIgnore.Size = new Size(171, 18);
            chkUseGitIgnore.TabIndex = 0;
            chkUseGitIgnore.Text = ".gitignore を適用";
            toolTip1.SetToolTip(chkUseGitIgnore, ".gitignore に一致するファイルを解析対象から除外します");
            chkUseGitIgnore.UseVisualStyleBackColor = true;
            // 
            // chkMaskSecrets
            // 
            chkMaskSecrets.Anchor = AnchorStyles.Left;
            chkMaskSecrets.AutoSize = true;
            chkMaskSecrets.Font = new Font("Segoe UI", 9F);
            chkMaskSecrets.Location = new Point(209, 3);
            chkMaskSecrets.Name = "chkMaskSecrets";
            chkMaskSecrets.Size = new Size(157, 18);
            chkMaskSecrets.TabIndex = 1;
            chkMaskSecrets.Text = "機密情報をマスク";
            toolTip1.SetToolTip(chkMaskSecrets, "検出したシークレットや接続情報を出力時にマスキングします");
            chkMaskSecrets.UseVisualStyleBackColor = true;
            // 
            // label4
            // 
            label4.Anchor = AnchorStyles.Left;
            label4.AutoSize = true;
            label4.Font = new Font("Segoe UI", 9F);
            label4.Location = new Point(3, 24);
            label4.Name = "label4";
            label4.Size = new Size(162, 25);
            label4.TabIndex = 2;
            label4.Text = "最大チャンク文字数";
            // 
            // numMaxCharsPerChunk
            // 
            numMaxCharsPerChunk.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            numMaxCharsPerChunk.Font = new Font("Segoe UI", 9F);
            numMaxCharsPerChunk.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
            numMaxCharsPerChunk.Location = new Point(209, 27);
            numMaxCharsPerChunk.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
            numMaxCharsPerChunk.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            numMaxCharsPerChunk.Name = "numMaxCharsPerChunk";
            numMaxCharsPerChunk.Size = new Size(157, 31);
            numMaxCharsPerChunk.TabIndex = 3;
            numMaxCharsPerChunk.TextAlign = HorizontalAlignment.Right;
            numMaxCharsPerChunk.ThousandsSeparator = true;
            numMaxCharsPerChunk.Value = new decimal(new int[] { 120000, 0, 0, 0 });
            // 
            // groupBox3
            // 
            groupBox3.Controls.Add(zipOptionsLayout);
            groupBox3.Dock = DockStyle.Fill;
            groupBox3.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            groupBox3.ForeColor = Color.FromArgb(48, 61, 78);
            groupBox3.Location = new Point(3, 163);
            groupBox3.Name = "groupBox3";
            groupBox3.Padding = new Padding(10, 8, 10, 8);
            groupBox3.Size = new Size(389, 63);
            groupBox3.TabIndex = 3;
            groupBox3.TabStop = false;
            groupBox3.Text = "アーカイブ";
            // 
            // zipOptionsLayout
            // 
            zipOptionsLayout.ColumnCount = 2;
            zipOptionsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
            zipOptionsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52F));
            zipOptionsLayout.Controls.Add(cmbZipOutputMode, 0, 0);
            zipOptionsLayout.Controls.Add(chkOpenAfterZip, 1, 0);
            zipOptionsLayout.Dock = DockStyle.Fill;
            zipOptionsLayout.Location = new Point(10, 32);
            zipOptionsLayout.Name = "zipOptionsLayout";
            zipOptionsLayout.RowCount = 1;
            zipOptionsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            zipOptionsLayout.Size = new Size(369, 23);
            zipOptionsLayout.TabIndex = 0;
            // 
            // cmbZipOutputMode
            // 
            cmbZipOutputMode.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            cmbZipOutputMode.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbZipOutputMode.Font = new Font("Segoe UI", 9F);
            cmbZipOutputMode.FormattingEnabled = true;
            cmbZipOutputMode.Location = new Point(3, 3);
            cmbZipOutputMode.Name = "cmbZipOutputMode";
            cmbZipOutputMode.Size = new Size(171, 33);
            cmbZipOutputMode.TabIndex = 0;
            // 
            // chkOpenAfterZip
            // 
            chkOpenAfterZip.Anchor = AnchorStyles.Left;
            chkOpenAfterZip.AutoSize = true;
            chkOpenAfterZip.Font = new Font("Segoe UI", 9F);
            chkOpenAfterZip.Location = new Point(180, 3);
            chkOpenAfterZip.Name = "chkOpenAfterZip";
            chkOpenAfterZip.Size = new Size(186, 17);
            chkOpenAfterZip.TabIndex = 1;
            chkOpenAfterZip.Text = "完了後に保存先を表示";
            chkOpenAfterZip.UseVisualStyleBackColor = true;
            // 
            // reviewCard
            // 
            reviewCard.BackColor = Color.White;
            reviewCard.BorderStyle = BorderStyle.FixedSingle;
            reviewCard.Controls.Add(txtAdditionalReviewRequirements);
            reviewCard.Controls.Add(lblReviewHelp);
            reviewCard.Controls.Add(label);
            reviewCard.Dock = DockStyle.Fill;
            reviewCard.Location = new Point(23, 426);
            reviewCard.Margin = new Padding(3, 3, 3, 8);
            reviewCard.MinimumSize = new Size(0, 100);
            reviewCard.Name = "reviewCard";
            reviewCard.Padding = new Padding(18, 12, 18, 14);
            reviewCard.Size = new Size(1138, 100);
            reviewCard.TabIndex = 2;
            // 
            // txtAdditionalReviewRequirements
            // 
            txtAdditionalReviewRequirements.AcceptsReturn = true;
            txtAdditionalReviewRequirements.AcceptsTab = true;
            txtAdditionalReviewRequirements.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            txtAdditionalReviewRequirements.BorderStyle = BorderStyle.FixedSingle;
            txtAdditionalReviewRequirements.Location = new Point(19, 64);
            txtAdditionalReviewRequirements.Multiline = true;
            txtAdditionalReviewRequirements.Name = "txtAdditionalReviewRequirements";
            txtAdditionalReviewRequirements.PlaceholderText = "例: 例外処理、スレッド安全性、SQLのパフォーマンスを重点的に確認する";
            txtAdditionalReviewRequirements.ScrollBars = ScrollBars.Vertical;
            txtAdditionalReviewRequirements.Size = new Size(1098, 20);
            txtAdditionalReviewRequirements.TabIndex = 2;
            // 
            // lblReviewHelp
            // 
            lblReviewHelp.AutoSize = true;
            lblReviewHelp.ForeColor = Color.FromArgb(105, 118, 136);
            lblReviewHelp.Location = new Point(20, 39);
            lblReviewHelp.Name = "lblReviewHelp";
            lblReviewHelp.Size = new Size(558, 25);
            lblReviewHelp.TabIndex = 1;
            lblReviewHelp.Text = "AIレビューで重点的に確認させたい観点がある場合だけ入力してください。";
            // 
            // label
            // 
            label.AutoSize = true;
            label.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            label.ForeColor = Color.FromArgb(31, 49, 73);
            label.Location = new Point(18, 10);
            label.Name = "label";
            label.Size = new Size(205, 30);
            label.TabIndex = 0;
            label.Text = "4  レビュー追加要件";
            // 
            // logCard
            // 
            logCard.BackColor = Color.White;
            logCard.BorderStyle = BorderStyle.FixedSingle;
            logCard.Controls.Add(logLayout);
            logCard.Dock = DockStyle.Fill;
            logCard.Location = new Point(23, 536);
            logCard.MinimumSize = new Size(0, 180);
            logCard.Name = "logCard";
            logCard.Padding = new Padding(18, 12, 18, 14);
            logCard.Size = new Size(1138, 200);
            logCard.TabIndex = 3;
            // 
            // logLayout
            // 
            logLayout.ColumnCount = 2;
            logLayout.ColumnStyles.Add(new ColumnStyle());
            logLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            logLayout.Controls.Add(label3, 0, 0);
            logLayout.Controls.Add(lblLogHelp, 1, 0);
            logLayout.Controls.Add(txtLog, 0, 1);
            logLayout.Dock = DockStyle.Fill;
            logLayout.Location = new Point(18, 12);
            logLayout.Margin = new Padding(0);
            logLayout.Name = "logLayout";
            logLayout.RowCount = 2;
            logLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            logLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            logLayout.Size = new Size(1100, 172);
            logLayout.TabIndex = 0;
            // 
            // label3
            // 
            label3.Anchor = AnchorStyles.Left;
            label3.AutoSize = true;
            label3.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            label3.ForeColor = Color.FromArgb(31, 49, 73);
            label3.Location = new Point(0, 2);
            label3.Margin = new Padding(0);
            label3.Name = "label3";
            label3.Size = new Size(98, 30);
            label3.TabIndex = 0;
            label3.Text = "実行ログ";
            // 
            // lblLogHelp
            // 
            lblLogHelp.Anchor = AnchorStyles.Left;
            lblLogHelp.AutoSize = true;
            lblLogHelp.ForeColor = Color.FromArgb(105, 118, 136);
            lblLogHelp.Location = new Point(110, 4);
            lblLogHelp.Margin = new Padding(12, 0, 0, 0);
            lblLogHelp.Name = "lblLogHelp";
            lblLogHelp.Size = new Size(420, 25);
            lblLogHelp.TabIndex = 1;
            lblLogHelp.Text = "解析の進捗、警告、出力先をリアルタイムに表示します";
            // 
            // txtLog
            // 
            txtLog.BackColor = Color.FromArgb(24, 30, 41);
            txtLog.BorderStyle = BorderStyle.FixedSingle;
            logLayout.SetColumnSpan(txtLog, 2);
            txtLog.Dock = DockStyle.Fill;
            txtLog.Font = new Font("Cascadia Mono", 9F);
            txtLog.ForeColor = Color.FromArgb(219, 226, 235);
            txtLog.Location = new Point(0, 42);
            txtLog.Margin = new Padding(0, 8, 0, 0);
            txtLog.Multiline = true;
            txtLog.Name = "txtLog";
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Both;
            txtLog.Size = new Size(1100, 130);
            txtLog.TabIndex = 2;
            txtLog.WordWrap = false;
            // 
            // actionPanel
            // 
            actionPanel.BackColor = Color.White;
            actionPanel.Controls.Add(actionLayout);
            actionPanel.Dock = DockStyle.Bottom;
            actionPanel.Location = new Point(0, 868);
            actionPanel.Name = "actionPanel";
            actionPanel.Padding = new Padding(20, 10, 20, 10);
            actionPanel.Size = new Size(1184, 72);
            actionPanel.TabIndex = 3;
            // 
            // actionLayout
            // 
            actionLayout.ColumnCount = 3;
            actionLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            actionLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F));
            actionLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 174F));
            actionLayout.Controls.Add(lblActionHint, 0, 0);
            actionLayout.Controls.Add(btnOpenOutput, 1, 0);
            actionLayout.Controls.Add(btnRun, 2, 0);
            actionLayout.Dock = DockStyle.Fill;
            actionLayout.Location = new Point(20, 10);
            actionLayout.Name = "actionLayout";
            actionLayout.RowCount = 1;
            actionLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            actionLayout.Size = new Size(1144, 52);
            actionLayout.TabIndex = 0;
            // 
            // lblActionHint
            // 
            lblActionHint.Anchor = AnchorStyles.Left;
            lblActionHint.AutoSize = true;
            lblActionHint.ForeColor = Color.FromArgb(91, 104, 122);
            lblActionHint.Location = new Point(3, 13);
            lblActionHint.Name = "lblActionHint";
            lblActionHint.Size = new Size(384, 25);
            lblActionHint.TabIndex = 0;
            lblActionHint.Text = "設定内容を確認してから解析を実行してください。";
            // 
            // btnOpenOutput
            // 
            btnOpenOutput.Dock = DockStyle.Fill;
            btnOpenOutput.Location = new Point(823, 4);
            btnOpenOutput.Margin = new Padding(3, 4, 7, 4);
            btnOpenOutput.Name = "btnOpenOutput";
            btnOpenOutput.Size = new Size(140, 44);
            btnOpenOutput.TabIndex = 1;
            btnOpenOutput.Text = "出力先を開く";
            btnOpenOutput.UseVisualStyleBackColor = true;
            btnOpenOutput.Click += btnOpenOutput_Click;
            // 
            // btnRun
            // 
            btnRun.Dock = DockStyle.Fill;
            btnRun.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            btnRun.Location = new Point(973, 4);
            btnRun.Margin = new Padding(3, 4, 0, 4);
            btnRun.Name = "btnRun";
            btnRun.Size = new Size(171, 44);
            btnRun.TabIndex = 2;
            btnRun.Text = "解析を実行";
            toolTip1.SetToolTip(btnRun, "現在の設定で解析と出力を開始します");
            btnRun.UseVisualStyleBackColor = true;
            btnRun.Click += btnRun_Click;
            // 
            // statusStrip1
            // 
            statusStrip1.BackColor = Color.FromArgb(232, 237, 243);
            statusStrip1.ImageScalingSize = new Size(20, 20);
            statusStrip1.Items.AddRange(new ToolStripItem[] { toolStripProgressBar, lblStatus });
            statusStrip1.Location = new Point(0, 940);
            statusStrip1.Name = "statusStrip1";
            statusStrip1.Padding = new Padding(20, 0, 14, 0);
            statusStrip1.Size = new Size(1184, 30);
            statusStrip1.SizingGrip = false;
            statusStrip1.TabIndex = 4;
            statusStrip1.Text = "statusStrip1";
            // 
            // toolStripProgressBar
            // 
            toolStripProgressBar.Name = "toolStripProgressBar";
            toolStripProgressBar.Size = new Size(220, 22);
            // 
            // lblStatus
            // 
            lblStatus.ForeColor = Color.FromArgb(48, 61, 78);
            lblStatus.Margin = new Padding(12, 3, 0, 2);
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(914, 25);
            lblStatus.Spring = true;
            lblStatus.Text = "待機中";
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // toolTip1
            // 
            toolTip1.AutoPopDelay = 8000;
            toolTip1.InitialDelay = 500;
            toolTip1.ReshowDelay = 100;
            // 
            // FormMain
            // 
            AutoScaleDimensions = new SizeF(10F, 25F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(242, 245, 249);
            ClientSize = new Size(1184, 970);
            Controls.Add(mainLayout);
            Controls.Add(actionPanel);
            Controls.Add(statusStrip1);
            Controls.Add(headerPanel);
            Controls.Add(menuStrip1);
            Font = new Font("Segoe UI", 9F);
            MainMenuStrip = menuStrip1;
            MinimumSize = new Size(1050, 900);
            Name = "FormMain";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "CodeAtlas | AIコードレビュー準備ツール";
            menuStrip1.ResumeLayout(false);
            menuStrip1.PerformLayout();
            headerPanel.ResumeLayout(false);
            headerPanel.PerformLayout();
            mainLayout.ResumeLayout(false);
            pathCard.ResumeLayout(false);
            pathCard.PerformLayout();
            pathLayout.ResumeLayout(false);
            pathLayout.PerformLayout();
            middleLayout.ResumeLayout(false);
            groupBoxProjectSelection.ResumeLayout(false);
            projectLayout.ResumeLayout(false);
            projectHeaderLayout.ResumeLayout(false);
            projectHeaderLayout.PerformLayout();
            projectButtonFlow.ResumeLayout(false);
            optionsCard.ResumeLayout(false);
            optionsLayout.ResumeLayout(false);
            optionsLayout.PerformLayout();
            groupBox2.ResumeLayout(false);
            analysisOptionsLayout.ResumeLayout(false);
            analysisOptionsLayout.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)numMaxCharsPerChunk).EndInit();
            groupBox3.ResumeLayout(false);
            zipOptionsLayout.ResumeLayout(false);
            zipOptionsLayout.PerformLayout();
            reviewCard.ResumeLayout(false);
            reviewCard.PerformLayout();
            logCard.ResumeLayout(false);
            logLayout.ResumeLayout(false);
            logLayout.PerformLayout();
            actionPanel.ResumeLayout(false);
            actionLayout.ResumeLayout(false);
            actionLayout.PerformLayout();
            statusStrip1.ResumeLayout(false);
            statusStrip1.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Button btnRun;
        private MenuStrip menuStrip1;
        private ToolStripMenuItem fILEToolStripMenuItem;
        private ToolStripMenuItem btnExit;
        private Label label1;
        private TextBox txtSolutionPath;
        private Button btnBrowseSolution;
        private TextBox txtOutputDirectory;
        private Label label2;
        private ToolStripMenuItem licenseToolStripMenuItem;
        private Button btnBrowseOutputDirectory;
        private TextBox txtLog;
        private StatusStrip statusStrip1;
        private ToolStripProgressBar toolStripProgressBar;
        private ToolStripStatusLabel lblStatus;
        private GroupBox groupBox2;
        private NumericUpDown numMaxCharsPerChunk;
        private CheckBox chkMaskSecrets;
        private CheckBox chkUseGitIgnore;
        private Label label3;
        private TextBox txtAdditionalReviewRequirements;
        private Label label;
        private Button btnOpenOutput;
        private GroupBox groupBox3;
        private CheckBox chkOpenAfterZip;
        private ComboBox cmbZipOutputMode;
        private Label label4;
        private ToolStripMenuItem aboutToolStripMenuItem;
        private GroupBox groupBoxProjectSelection;
        private Label lblProjectExportScope;
        private ComboBox cmbProjectExportScope;
        private CheckBox chkIncludeReferencedProjects;
        private CheckedListBox checkedListBoxProjects;
        private Button btnReloadProjects;
        private Button btnSelectAllProjects;
        private Button btnClearProjectSelection;
        private Panel headerPanel;
        private Label lblHeaderSubtitle;
        private Label lblHeaderTitle;
        private TableLayoutPanel mainLayout;
        private Panel pathCard;
        private TableLayoutPanel pathLayout;
        private Label lblPathHelp;
        private Label lblPathSection;
        private TableLayoutPanel middleLayout;
        private TableLayoutPanel projectLayout;
        private TableLayoutPanel projectHeaderLayout;
        private FlowLayoutPanel projectButtonFlow;
        private Panel optionsCard;
        private TableLayoutPanel optionsLayout;
        private Label lblOptionsHelp;
        private Label lblOptionsSection;
        private TableLayoutPanel analysisOptionsLayout;
        private TableLayoutPanel zipOptionsLayout;
        private Panel reviewCard;
        private Label lblReviewHelp;
        private Panel logCard;
        private TableLayoutPanel logLayout;
        private Label lblLogHelp;
        private Panel actionPanel;
        private TableLayoutPanel actionLayout;
        private Label lblActionHint;
        private ToolTip toolTip1;
    }
}
