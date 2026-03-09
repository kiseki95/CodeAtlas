namespace CodeAtlas.WinForms {
    partial class FormLicense {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.TextBox txtLicense;
        private System.Windows.Forms.Button btnClose;

        protected override void Dispose(bool disposing) {
            if (disposing && (components != null)) {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        private void InitializeComponent() {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormLicense));
            txtLicense = new TextBox();
            btnClose = new Button();
            SuspendLayout();
            // 
            // txtLicense
            // 
            txtLicense.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            txtLicense.Font = new Font("Consolas", 9F);
            txtLicense.Location = new Point(15, 15);
            txtLicense.Margin = new Padding(4);
            txtLicense.Multiline = true;
            txtLicense.Name = "txtLicense";
            txtLicense.ReadOnly = true;
            txtLicense.ScrollBars = ScrollBars.Vertical;
            txtLicense.Size = new Size(949, 495);
            txtLicense.TabIndex = 0;
            // 
            // btnClose
            // 
            btnClose.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnClose.Location = new Point(871, 525);
            btnClose.Margin = new Padding(4);
            btnClose.Name = "btnClose";
            btnClose.Size = new Size(94, 36);
            btnClose.TabIndex = 1;
            btnClose.Text = "閉じる";
            btnClose.UseVisualStyleBackColor = true;
            btnClose.Click += BtnClose_Click;
            // 
            // FormLicense
            // 
            AutoScaleDimensions = new SizeF(10F, 25F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(980, 576);
            Controls.Add(btnClose);
            Controls.Add(txtLicense);
            Icon = (Icon)resources.GetObject("$this.Icon");
            Margin = new Padding(4);
            MinimumSize = new Size(794, 486);
            Name = "FormLicense";
            StartPosition = FormStartPosition.CenterParent;
            Text = "ライセンス";
            ResumeLayout(false);
            PerformLayout();
        }
    }
}