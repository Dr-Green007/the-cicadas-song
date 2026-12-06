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
            pictureBox1 = new PictureBox();
            lblTime = new Label();
            lblTitle = new Label();
            btnSave = new Button();
            txtName = new TextBox();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).BeginInit();
            SuspendLayout();
            // 
            // pictureBox1
            // 
            pictureBox1.Image = (Image)resources.GetObject("pictureBox1.Image");
            pictureBox1.Location = new Point(-47, -31);
            pictureBox1.Name = "pictureBox1";
            pictureBox1.Size = new Size(1248, 656);
            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox1.TabIndex = 4;
            pictureBox1.TabStop = false;
            // 
            // lblTime
            // 
            lblTime.AutoSize = true;
            lblTime.Font = new Font("Georgia", 14F);
            lblTime.Location = new Point(435, 179);
            lblTime.Name = "lblTime";
            lblTime.Size = new Size(252, 58);
            lblTime.TabIndex = 5;
            lblTime.Text = "Время прохождения:\r\n          00:00:00";
            // 
            // lblTitle
            // 
            lblTitle.AutoSize = true;
            lblTitle.Font = new Font("Georgia", 22F);
            lblTitle.Location = new Point(404, 123);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(313, 43);
            lblTitle.TabIndex = 6;
            lblTitle.Text = "Игра завершена!";
            // 
            // btnSave
            // 
            btnSave.Font = new Font("Georgia", 14F);
            btnSave.Location = new Point(416, 470);
            btnSave.Name = "btnSave";
            btnSave.Size = new Size(290, 55);
            btnSave.TabIndex = 7;
            btnSave.Text = "Сохранить результат";
            btnSave.UseVisualStyleBackColor = true;
            // 
            // txtName
            // 
            txtName.Location = new Point(470, 399);
            txtName.Name = "txtName";
            txtName.Size = new Size(173, 27);
            txtName.TabIndex = 8;
            // 
            // FormResult
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(30, 30, 40);
            ClientSize = new Size(1144, 607);
            Controls.Add(txtName);
            Controls.Add(btnSave);
            Controls.Add(lblTitle);
            Controls.Add(lblTime);
            Controls.Add(pictureBox1);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            Name = "FormResult";
            StartPosition = FormStartPosition.CenterParent;
            Text = "Результаты прохождения";
            ((System.ComponentModel.ISupportInitialize)pictureBox1).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion
        private PictureBox pictureBox1;
        private Label lblTime;
        private Label lblTitle;
        private Button btnSave;
        private TextBox txtName;
    }
}