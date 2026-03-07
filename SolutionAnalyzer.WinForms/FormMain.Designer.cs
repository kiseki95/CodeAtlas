namespace SolutionAnalyzer.WinForms {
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
            btnRun = new Button();
            menuStrip1 = new MenuStrip();
            fILEToolStripMenuItem = new ToolStripMenuItem();
            btnExit = new ToolStripMenuItem();
            ツールToolStripMenuItem = new ToolStripMenuItem();
            ヘルプToolStripMenuItem = new ToolStripMenuItem();
            label1 = new Label();
            txtSolutionPath = new TextBox();
            btnBrowseSolution = new Button();
            txtOutputDirectory = new TextBox();
            label2 = new Label();
            btnBrowseOutputDirectory = new Button();
            txtLog = new TextBox();
            statusStrip1 = new StatusStrip();
            toolStripProgressBar1 = new ToolStripProgressBar();
            lblStatus = new ToolStripStatusLabel();
            groupBox1 = new GroupBox();
            groupBox2 = new GroupBox();
            numMaxCharsPerChunk = new NumericUpDown();
            checkBox2 = new CheckBox();
            chkMaskSecrets = new CheckBox();
            chkUseGitIgnore = new CheckBox();
            label3 = new Label();
            menuStrip1.SuspendLayout();
            statusStrip1.SuspendLayout();
            groupBox1.SuspendLayout();
            groupBox2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)numMaxCharsPerChunk).BeginInit();
            SuspendLayout();
            // 
            // btnRun
            // 
            btnRun.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnRun.Location = new Point(807, 659);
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
            menuStrip1.Items.AddRange(new ToolStripItem[] { fILEToolStripMenuItem, ツールToolStripMenuItem, ヘルプToolStripMenuItem });
            menuStrip1.Location = new Point(0, 0);
            menuStrip1.Name = "menuStrip1";
            menuStrip1.Size = new Size(960, 33);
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
            btnExit.Size = new Size(270, 34);
            btnExit.Text = "終了";
            btnExit.Click += BtnExit_Click;
            // 
            // ツールToolStripMenuItem
            // 
            ツールToolStripMenuItem.Name = "ツールToolStripMenuItem";
            ツールToolStripMenuItem.Size = new Size(68, 29);
            ツールToolStripMenuItem.Text = "ツール";
            // 
            // ヘルプToolStripMenuItem
            // 
            ヘルプToolStripMenuItem.Name = "ヘルプToolStripMenuItem";
            ヘルプToolStripMenuItem.Size = new Size(72, 29);
            ヘルプToolStripMenuItem.Text = "ヘルプ";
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
            txtSolutionPath.Font = new Font("Meiryo UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 128);
            txtSolutionPath.Location = new Point(138, 29);
            txtSolutionPath.Name = "txtSolutionPath";
            txtSolutionPath.Size = new Size(584, 38);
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
            txtOutputDirectory.Font = new Font("Meiryo UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 128);
            txtOutputDirectory.Location = new Point(138, 82);
            txtOutputDirectory.Name = "txtOutputDirectory";
            txtOutputDirectory.Size = new Size(584, 38);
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
            txtLog.Font = new Font("Meiryo UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 128);
            txtLog.Location = new Point(12, 330);
            txtLog.Multiline = true;
            txtLog.Name = "txtLog";
            txtLog.ReadOnly = true;
            txtLog.Size = new Size(931, 323);
            txtLog.TabIndex = 9;
            // 
            // statusStrip1
            // 
            statusStrip1.ImageScalingSize = new Size(24, 24);
            statusStrip1.Items.AddRange(new ToolStripItem[] { toolStripProgressBar1, lblStatus });
            statusStrip1.Location = new Point(0, 717);
            statusStrip1.Name = "statusStrip1";
            statusStrip1.Size = new Size(960, 32);
            statusStrip1.TabIndex = 10;
            statusStrip1.Text = "statusStrip1";
            // 
            // toolStripProgressBar1
            // 
            toolStripProgressBar1.Name = "toolStripProgressBar1";
            toolStripProgressBar1.Size = new Size(100, 24);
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
            groupBox1.Size = new Size(931, 142);
            groupBox1.TabIndex = 11;
            groupBox1.TabStop = false;
            groupBox1.Text = "パスの入力";
            // 
            // groupBox2
            // 
            groupBox2.Controls.Add(chkUseGitIgnore);
            groupBox2.Controls.Add(numMaxCharsPerChunk);
            groupBox2.Controls.Add(checkBox2);
            groupBox2.Controls.Add(chkMaskSecrets);
            groupBox2.Location = new Point(12, 194);
            groupBox2.Name = "groupBox2";
            groupBox2.Size = new Size(931, 84);
            groupBox2.TabIndex = 12;
            groupBox2.TabStop = false;
            groupBox2.Text = "オプション(任意)";
            // 
            // numMaxCharsPerChunk
            // 
            numMaxCharsPerChunk.Increment = new decimal(new int[] { 100, 0, 0, 0 });
            numMaxCharsPerChunk.Location = new Point(566, 40);
            numMaxCharsPerChunk.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
            numMaxCharsPerChunk.Minimum = new decimal(new int[] { 1000, 0, 0, 0 });
            numMaxCharsPerChunk.Name = "numMaxCharsPerChunk";
            numMaxCharsPerChunk.Size = new Size(109, 30);
            numMaxCharsPerChunk.TabIndex = 2;
            numMaxCharsPerChunk.ThousandsSeparator = true;
            numMaxCharsPerChunk.Value = new decimal(new int[] { 1000, 0, 0, 0 });
            // 
            // checkBox2
            // 
            checkBox2.AutoSize = true;
            checkBox2.Location = new Point(392, 41);
            checkBox2.Name = "checkBox2";
            checkBox2.Size = new Size(177, 27);
            checkBox2.TabIndex = 1;
            checkBox2.Text = "最大チャンク文字数";
            checkBox2.UseVisualStyleBackColor = true;
            // 
            // chkMaskSecrets
            // 
            chkMaskSecrets.AutoSize = true;
            chkMaskSecrets.Location = new Point(193, 41);
            chkMaskSecrets.Name = "chkMaskSecrets";
            chkMaskSecrets.Size = new Size(193, 27);
            chkMaskSecrets.TabIndex = 0;
            chkMaskSecrets.Text = "秘匿情報のマスキング";
            chkMaskSecrets.UseVisualStyleBackColor = true;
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
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new Point(12, 304);
            label3.Name = "label3";
            label3.Size = new Size(73, 23);
            label3.TabIndex = 13;
            label3.Text = "解析ログ";
            // 
            // FormMain
            // 
            AutoScaleDimensions = new SizeF(11F, 23F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(960, 749);
            Controls.Add(label3);
            Controls.Add(groupBox2);
            Controls.Add(groupBox1);
            Controls.Add(statusStrip1);
            Controls.Add(txtLog);
            Controls.Add(btnRun);
            Controls.Add(menuStrip1);
            Font = new Font("Meiryo UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 128);
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            MainMenuStrip = menuStrip1;
            Name = "FormMain";
            ShowIcon = false;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "ソリューション解析ツール";
            menuStrip1.ResumeLayout(false);
            menuStrip1.PerformLayout();
            statusStrip1.ResumeLayout(false);
            statusStrip1.PerformLayout();
            groupBox1.ResumeLayout(false);
            groupBox1.PerformLayout();
            groupBox2.ResumeLayout(false);
            groupBox2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)numMaxCharsPerChunk).EndInit();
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
        private ToolStripMenuItem ツールToolStripMenuItem;
        private ToolStripMenuItem ヘルプToolStripMenuItem;
        private Button btnBrowseOutputDirectory;
        private TextBox txtLog;
        private StatusStrip statusStrip1;
        private ToolStripProgressBar toolStripProgressBar1;
        private ToolStripStatusLabel lblStatus;
        private GroupBox groupBox1;
        private GroupBox groupBox2;
        private NumericUpDown numMaxCharsPerChunk;
        private CheckBox checkBox2;
        private CheckBox chkMaskSecrets;
        private CheckBox chkUseGitIgnore;
        private Label label3;
    }
}
