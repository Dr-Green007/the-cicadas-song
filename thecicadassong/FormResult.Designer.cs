namespace thecicadassong
{
    partial class FormResult
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormResult));
            lblTime = new Label();
            lblTitle = new Label();
            btnSave = new HudButton();
            txtName = new TextBox();
            SuspendLayout();
            // 
            // lblTime
            // 
            lblTime.AutoSize = true;
            lblTime.Location = new Point(0, 0);
            lblTime.Name = "lblTime";
            lblTime.Size = new Size(167, 15);
            lblTime.TabIndex = 5;
            lblTime.Text = "Время прохождения: 00:00:00";
            // 
            // lblTitle
            // 
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(0, 0);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(100, 15);
            lblTitle.TabIndex = 6;
            lblTitle.Text = "Игра завершена!";
            // 
            // btnSave
            // 
            btnSave.Location = new Point(0, 0);
            btnSave.Name = "btnSave";
            btnSave.Size = new Size(0, 0);
            btnSave.TabIndex = 7;
            btnSave.Text = "Сохранить результат";
            // 
            // txtName
            // 
            txtName.Location = new Point(0, 0);
            txtName.Name = "txtName";
            txtName.Size = new Size(100, 23);
            txtName.TabIndex = 8;
            // 
            // FormResult
            // 
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(40, 10, 24);
            BackgroundImage = (Image)resources.GetObject("$this.BackgroundImage");
            BackgroundImageLayout = ImageLayout.Stretch;
            ClientSize = new Size(640, 366);
            Controls.Add(txtName);
            Controls.Add(btnSave);
            Controls.Add(lblTitle);
            Controls.Add(lblTime);
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            Name = "FormResult";
            StartPosition = FormStartPosition.CenterParent;
            Text = "Результаты прохождения";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion
        private Label lblTime;
        private Label lblTitle;
        private HudButton btnSave;
        private TextBox txtName;
    }
}
