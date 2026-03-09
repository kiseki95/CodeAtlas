namespace CodeAtlas.WinForms {
    partial class FormAbout {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblAppName;
        private System.Windows.Forms.Label lblVersion;
        private System.Windows.Forms.Label lblDescription;
        private System.Windows.Forms.Label lblCopyright;
        private System.Windows.Forms.Button btnLicense;
        private System.Windows.Forms.Button btnGitHub;
        private System.Windows.Forms.Button btnClose;

        protected override void Dispose(bool disposing) {
            if (disposing && (components != null)) {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        private void InitializeComponent() {
            lblAppName = new Label();
            lblVersion = new Label();
            lblDescription = new Label();
            lblCopyright = new Label();
            btnLicense = new Button();
            btnGitHub = new Button();
            btnClose = new Button();
            pictureBox1 = new PictureBox();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).BeginInit();
            SuspendLayout();
            // 
            // lblAppName
            // 
            lblAppName.AutoSize = true;
            lblAppName.Font = new Font("Yu Gothic UI", 16F, FontStyle.Bold);
            lblAppName.Location = new Point(98, 31);
            lblAppName.Margin = new Padding(4, 0, 4, 0);
            lblAppName.Name = "lblAppName";
            lblAppName.Size = new Size(166, 45);
            lblAppName.TabIndex = 0;
            lblAppName.Text = "CodeAtlas";
            // 
            // lblVersion
            // 
            lblVersion.AutoSize = true;
            lblVersion.Location = new Point(105, 90);
            lblVersion.Margin = new Padding(4, 0, 4, 0);
            lblVersion.Name = "lblVersion";
            lblVersion.Size = new Size(113, 25);
            lblVersion.TabIndex = 1;
            lblVersion.Text = "Version 1.0.0";
            // 
            // lblDescription
            // 
            lblDescription.AutoSize = true;
            lblDescription.Location = new Point(105, 130);
            lblDescription.Margin = new Padding(4, 0, 4, 0);
            lblDescription.Name = "lblDescription";
            lblDescription.Size = new Size(192, 25);
            lblDescription.TabIndex = 2;
            lblDescription.Text = "AIコードレビュー準備ツール";
            // 
            // lblCopyright
            // 
            lblCopyright.AutoSize = true;
            lblCopyright.Location = new Point(105, 170);
            lblCopyright.Margin = new Padding(4, 0, 4, 0);
            lblCopyright.Name = "lblCopyright";
            lblCopyright.Size = new Size(117, 25);
            lblCopyright.TabIndex = 3;
            lblCopyright.Text = "© 2026 kisek";
            // 
            // btnLicense
            // 
            btnLicense.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnLicense.Location = new Point(39, 238);
            btnLicense.Margin = new Padding(4, 4, 4, 4);
            btnLicense.Name = "btnLicense";
            btnLicense.Size = new Size(150, 40);
            btnLicense.TabIndex = 4;
            btnLicense.Text = "ライセンス";
            btnLicense.UseVisualStyleBackColor = true;
            btnLicense.Click += btnLicense_Click;
            // 
            // btnGitHub
            // 
            btnGitHub.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnGitHub.Location = new Point(196, 238);
            btnGitHub.Margin = new Padding(4, 4, 4, 4);
            btnGitHub.Name = "btnGitHub";
            btnGitHub.Size = new Size(150, 40);
            btnGitHub.TabIndex = 5;
            btnGitHub.Text = "GitHub";
            btnGitHub.UseVisualStyleBackColor = true;
            btnGitHub.Click += btnGitHub_Click;
            // 
            // btnClose
            // 
            btnClose.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnClose.Location = new Point(391, 238);
            btnClose.Margin = new Padding(4, 4, 4, 4);
            btnClose.Name = "btnClose";
            btnClose.Size = new Size(118, 40);
            btnClose.TabIndex = 6;
            btnClose.Text = "閉じる";
            btnClose.UseVisualStyleBackColor = true;
            btnClose.Click += btnClose_Click;
            // 
            // pictureBox1
            // 
            pictureBox1.Image = Properties.Resources.CodeAtlas;
            pictureBox1.Location = new Point(12, 12);
            pictureBox1.Name = "pictureBox1";
            pictureBox1.Size = new Size(79, 75);
            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox1.TabIndex = 7;
            pictureBox1.TabStop = false;
            // 
            // FormAbout
            // 
            AutoScaleDimensions = new SizeF(10F, 25F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(538, 305);
            Controls.Add(pictureBox1);
            Controls.Add(btnClose);
            Controls.Add(btnGitHub);
            Controls.Add(btnLicense);
            Controls.Add(lblCopyright);
            Controls.Add(lblDescription);
            Controls.Add(lblVersion);
            Controls.Add(lblAppName);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            Margin = new Padding(4, 4, 4, 4);
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "FormAbout";
            StartPosition = FormStartPosition.CenterParent;
            Text = "バージョン情報";
            ((System.ComponentModel.ISupportInitialize)pictureBox1).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        private PictureBox pictureBox1;
    }
}