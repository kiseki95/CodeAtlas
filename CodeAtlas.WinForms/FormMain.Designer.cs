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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormMain));
            btnRun = new Button();
            menuStrip1 = new MenuStrip();
            fILEToolStripMenuItem = new ToolStripMenuItem();
            btnExit = new ToolStripMenuItem();
            licenseToolStripMenuItem = new ToolStripMenuItem();
            aboutToolStripMenuItem = new ToolStripMenuItem();
            label1 = new Label();
            txtSolutionPath = new TextBox();
            btnBrowseSolution = new Button();
            txtOutputDirectory = new TextBox();
            label2 = new Label();
            btnBrowseOutputDirectory = new Button();
            txtLog = new TextBox();
            statusStrip1 = new StatusStrip();
            toolStripProgressBar = new ToolStripProgressBar();
            lblStatus = new ToolStripStatusLabel();
            groupBox1 = new GroupBox();
            groupBox2 = new GroupBox();
            label4 = new Label();
            chkUseGitIgnore = new CheckBox();
            numMaxCharsPerChunk = new NumericUpDown();
            chkMaskSecrets = new CheckBox();
            label3 = new Label();
            txtAdditionalReviewRequirements = new TextBox();
            label = new Label();
            btnOpenOutput = new Button();
            groupBox3 = new GroupBox();
            cmbZipOutputMode = new ComboBox();
            chkOpenAfterZip = new CheckBox();
            menuStrip1.SuspendLayout();
            statusStrip1.SuspendLayout();
            groupBox1.SuspendLayout();
            groupBox2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)numMaxCharsPerChunk).BeginInit();
            groupBox3.SuspendLayout();
            SuspendLayout();
            // 
            // btnRun
            // 
            btnRun.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnRun.Location = new Point(821, 744);
            btnRun.Name = "btnRun";
            btnRun.Size = new Size(136, 55);
            btnRun.TabIndex = 0;
            btnRun.Text = "実行";
            btnRun.UseVisualStyleBackColor = true;
            btnRun.Click += btnRun_Click;
            // 
            // menuStrip1
            // 
            menuStrip1.ImageScalingSize = new Size(24, 24);
            menuStrip1.Items.AddRange(new ToolStripItem[] { fILEToolStripMenuItem, licenseToolStripMenuItem });
            menuStrip1.Location = new Point(0, 0);
            menuStrip1.Name = "menuStrip1";
            menuStrip1.Size = new Size(974, 33);
            menuStrip1.TabIndex = 1;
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
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(17, 38);
            label1.Name = "label1";
            label1.Size = new Size(115, 23);
            label1.TabIndex = 2;
            label1.Text = "slnファイルパス";
            // 
            // txtSolutionPath
            // 
            txtSolutionPath.Font = new Font("Meiryo UI", 9F);
            txtSolutionPath.Location = new Point(138, 29);
            txtSolutionPath.Name = "txtSolutionPath";
            txtSolutionPath.Size = new Size(584, 30);
            txtSolutionPath.TabIndex = 4;
            // 
            // btnBrowseSolution
            // 
            btnBrowseSolution.Location = new Point(737, 29);
            btnBrowseSolution.Name = "btnBrowseSolution";
            btnBrowseSolution.Size = new Size(36, 38);
            btnBrowseSolution.TabIndex = 5;
            btnBrowseSolution.Text = "...";
            btnBrowseSolution.UseVisualStyleBackColor = true;
            btnBrowseSolution.Click += btnBrowseSolution_Click;
            // 
            // txtOutputDirectory
            // 
            txtOutputDirectory.Font = new Font("Meiryo UI", 9F);
            txtOutputDirectory.Location = new Point(138, 82);
            txtOutputDirectory.Name = "txtOutputDirectory";
            txtOutputDirectory.Size = new Size(584, 30);
            txtOutputDirectory.TabIndex = 7;
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(17, 91);
            label2.Name = "label2";
            label2.Size = new Size(64, 23);
            label2.TabIndex = 6;
            label2.Text = "出力先";
            // 
            // btnBrowseOutputDirectory
            // 
            btnBrowseOutputDirectory.Location = new Point(737, 82);
            btnBrowseOutputDirectory.Name = "btnBrowseOutputDirectory";
            btnBrowseOutputDirectory.Size = new Size(36, 38);
            btnBrowseOutputDirectory.TabIndex = 8;
            btnBrowseOutputDirectory.Text = "...";
            btnBrowseOutputDirectory.UseVisualStyleBackColor = true;
            btnBrowseOutputDirectory.Click += btnBrowseOutputDirectory_Click;
            // 
            // txtLog
            // 
            txtLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            txtLog.Font = new Font("Meiryo UI", 10F, FontStyle.Regular, GraphicsUnit.Point, 128);
            txtLog.Location = new Point(12, 561);
            txtLog.Multiline = true;
            txtLog.Name = "txtLog";
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.Size = new Size(945, 177);
            txtLog.TabIndex = 9;
            // 
            // statusStrip1
            // 
            statusStrip1.ImageScalingSize = new Size(24, 24);
            statusStrip1.Items.AddRange(new ToolStripItem[] { toolStripProgressBar, lblStatus });
            statusStrip1.Location = new Point(0, 802);
            statusStrip1.Name = "statusStrip1";
            statusStrip1.Size = new Size(974, 32);
            statusStrip1.TabIndex = 10;
            statusStrip1.Text = "statusStrip1";
            // 
            // toolStripProgressBar
            // 
            toolStripProgressBar.Name = "toolStripProgressBar";
            toolStripProgressBar.Size = new Size(100, 24);
            // 
            // lblStatus
            // 
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(72, 25);
            lblStatus.Text = "Ready...";
            // 
            // groupBox1
            // 
            groupBox1.Controls.Add(label1);
            groupBox1.Controls.Add(txtSolutionPath);
            groupBox1.Controls.Add(btnBrowseSolution);
            groupBox1.Controls.Add(btnBrowseOutputDirectory);
            groupBox1.Controls.Add(label2);
            groupBox1.Controls.Add(txtOutputDirectory);
            groupBox1.Location = new Point(12, 46);
            groupBox1.Name = "groupBox1";
            groupBox1.Size = new Size(945, 142);
            groupBox1.TabIndex = 11;
            groupBox1.TabStop = false;
            groupBox1.Text = "パスの入力";
            // 
            // groupBox2
            // 
            groupBox2.Controls.Add(label4);
            groupBox2.Controls.Add(chkUseGitIgnore);
            groupBox2.Controls.Add(numMaxCharsPerChunk);
            groupBox2.Controls.Add(chkMaskSecrets);
            groupBox2.Location = new Point(12, 194);
            groupBox2.Name = "groupBox2";
            groupBox2.Size = new Size(945, 84);
            groupBox2.TabIndex = 12;
            groupBox2.TabStop = false;
            groupBox2.Text = "オプション(任意)";
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new Point(470, 42);
            label4.Name = "label4";
            label4.Size = new Size(151, 23);
            label4.TabIndex = 4;
            label4.Text = "最大チャンク文字数";
            // 
            // chkUseGitIgnore
            // 
            chkUseGitIgnore.AutoSize = true;
            chkUseGitIgnore.Location = new Point(17, 41);
            chkUseGitIgnore.Name = "chkUseGitIgnore";
            chkUseGitIgnore.Size = new Size(170, 27);
            chkUseGitIgnore.TabIndex = 3;
            chkUseGitIgnore.Text = ".gitignoreを使用";
            chkUseGitIgnore.UseVisualStyleBackColor = true;
            // 
            // numMaxCharsPerChunk
            // 
            numMaxCharsPerChunk.Increment = new decimal(new int[] { 100, 0, 0, 0 });
            numMaxCharsPerChunk.Location = new Point(627, 40);
            numMaxCharsPerChunk.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
            numMaxCharsPerChunk.Minimum = new decimal(new int[] { 1000, 0, 0, 0 });
            numMaxCharsPerChunk.Name = "numMaxCharsPerChunk";
            numMaxCharsPerChunk.Size = new Size(104, 30);
            numMaxCharsPerChunk.TabIndex = 2;
            numMaxCharsPerChunk.ThousandsSeparator = true;
            numMaxCharsPerChunk.Value = new decimal(new int[] { 1000, 0, 0, 0 });
            // 
            // chkMaskSecrets
            // 
            chkMaskSecrets.AutoSize = true;
            chkMaskSecrets.Location = new Point(223, 41);
            chkMaskSecrets.Name = "chkMaskSecrets";
            chkMaskSecrets.Size = new Size(193, 27);
            chkMaskSecrets.TabIndex = 0;
            chkMaskSecrets.Text = "秘匿情報のマスキング";
            chkMaskSecrets.UseVisualStyleBackColor = true;
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new Point(12, 535);
            label3.Name = "label3";
            label3.Size = new Size(73, 23);
            label3.TabIndex = 13;
            label3.Text = "解析ログ";
            // 
            // txtAdditionalReviewRequirements
            // 
            txtAdditionalReviewRequirements.AcceptsReturn = true;
            txtAdditionalReviewRequirements.AcceptsTab = true;
            txtAdditionalReviewRequirements.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtAdditionalReviewRequirements.Font = new Font("Meiryo UI", 10F, FontStyle.Regular, GraphicsUnit.Point, 128);
            txtAdditionalReviewRequirements.Location = new Point(12, 410);
            txtAdditionalReviewRequirements.Multiline = true;
            txtAdditionalReviewRequirements.Name = "txtAdditionalReviewRequirements";
            txtAdditionalReviewRequirements.ScrollBars = ScrollBars.Vertical;
            txtAdditionalReviewRequirements.Size = new Size(945, 122);
            txtAdditionalReviewRequirements.TabIndex = 14;
            // 
            // label
            // 
            label.AutoSize = true;
            label.Location = new Point(12, 374);
            label.Name = "label";
            label.Size = new Size(136, 23);
            label.TabIndex = 15;
            label.Text = "レビュー追加要件";
            // 
            // btnOpenOutput
            // 
            btnOpenOutput.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnOpenOutput.Location = new Point(658, 744);
            btnOpenOutput.Name = "btnOpenOutput";
            btnOpenOutput.Size = new Size(136, 55);
            btnOpenOutput.TabIndex = 16;
            btnOpenOutput.Text = "出力先を開く";
            btnOpenOutput.UseVisualStyleBackColor = true;
            btnOpenOutput.Click += btnOpenOutput_Click;
            // 
            // groupBox3
            // 
            groupBox3.Controls.Add(cmbZipOutputMode);
            groupBox3.Controls.Add(chkOpenAfterZip);
            groupBox3.Location = new Point(12, 287);
            groupBox3.Name = "groupBox3";
            groupBox3.Size = new Size(945, 84);
            groupBox3.TabIndex = 17;
            groupBox3.TabStop = false;
            groupBox3.Text = "Zipオプション";
            // 
            // cmbZipOutputMode
            // 
            cmbZipOutputMode.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbZipOutputMode.FormattingEnabled = true;
            cmbZipOutputMode.Location = new Point(6, 37);
            cmbZipOutputMode.Name = "cmbZipOutputMode";
            cmbZipOutputMode.Size = new Size(256, 31);
            cmbZipOutputMode.TabIndex = 4;
            // 
            // chkOpenAfterZip
            // 
            chkOpenAfterZip.AutoSize = true;
            chkOpenAfterZip.Location = new Point(288, 39);
            chkOpenAfterZip.Name = "chkOpenAfterZip";
            chkOpenAfterZip.Size = new Size(293, 27);
            chkOpenAfterZip.TabIndex = 3;
            chkOpenAfterZip.Text = "作成後にエクスプローラーで表示する";
            chkOpenAfterZip.UseVisualStyleBackColor = true;
            // 
            // FormMain
            // 
            AutoScaleDimensions = new SizeF(11F, 23F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(974, 834);
            Controls.Add(groupBox3);
            Controls.Add(btnOpenOutput);
            Controls.Add(label);
            Controls.Add(txtAdditionalReviewRequirements);
            Controls.Add(label3);
            Controls.Add(groupBox2);
            Controls.Add(groupBox1);
            Controls.Add(statusStrip1);
            Controls.Add(txtLog);
            Controls.Add(btnRun);
            Controls.Add(menuStrip1);
            Font = new Font("Meiryo UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 128);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            Icon = (Icon)resources.GetObject("$this.Icon");
            MainMenuStrip = menuStrip1;
            MaximizeBox = false;
            Name = "FormMain";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "CodeAtlas – AIコードレビュー準備ツール";
            menuStrip1.ResumeLayout(false);
            menuStrip1.PerformLayout();
            statusStrip1.ResumeLayout(false);
            statusStrip1.PerformLayout();
            groupBox1.ResumeLayout(false);
            groupBox1.PerformLayout();
            groupBox2.ResumeLayout(false);
            groupBox2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)numMaxCharsPerChunk).EndInit();
            groupBox3.ResumeLayout(false);
            groupBox3.PerformLayout();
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
        private GroupBox groupBox1;
        private GroupBox groupBox2;
        private NumericUpDown numMaxCharsPerChunk;
        private CheckBox chkMaskSecrets;
        private CheckBox chkUseGitIgnore;
        private Label label3;
        private TextBox txtAdditionalReviewRequirements;
        private Label label;
        private Button btnOpenOutput;
        private GroupBox groupBox3;
        private RadioButton rdoZipPerProject;
        private RadioButton rdoZipSingle;
        private RadioButton radioButton1;
        private CheckBox chkOpenAfterZip;
        private ComboBox cmbZipOutputMode;
        private Label label4;
        private ToolStripMenuItem aboutToolStripMenuItem;
    }
}
