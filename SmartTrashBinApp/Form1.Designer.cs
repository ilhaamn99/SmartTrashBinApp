namespace SmartTrashBinApp
{
    partial class Form1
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
            this.pnlHeader = new System.Windows.Forms.Panel();
            this.lblAppTitle = new System.Windows.Forms.Label();
            this.pnlCapacity = new System.Windows.Forms.Panel();
            this.lblCapacityValue = new System.Windows.Forms.Label();
            this.lblCapacityTitle = new System.Windows.Forms.Label();
            this.pnlDistance = new System.Windows.Forms.Panel();
            this.lblDistanceValue = new System.Windows.Forms.Label();
            this.lblDistanceTitle = new System.Windows.Forms.Label();
            this.pnlStatus = new System.Windows.Forms.Panel();
            this.lblStatusValue = new System.Windows.Forms.Label();
            this.lblStatusTitle = new System.Windows.Forms.Label();
            this.lblLevelTitle = new System.Windows.Forms.Label();
            this.prgCapacity = new System.Windows.Forms.ProgressBar();
            this.pnlSimulation = new System.Windows.Forms.Panel();
            this.btnClearHistory = new System.Windows.Forms.Button();
            this.btnReset = new System.Windows.Forms.Button();
            this.btnSimulate = new System.Windows.Forms.Button();
            this.txtDistance = new System.Windows.Forms.TextBox();
            this.lblSimulationTitle = new System.Windows.Forms.Label();
            this.pnlAlarm = new System.Windows.Forms.Panel();
            this.lblAlarmInfo = new System.Windows.Forms.Label();
            this.lblAlarmValue = new System.Windows.Forms.Label();
            this.lblAlarmTitle = new System.Windows.Forms.Label();
            this.dgvHistory = new System.Windows.Forms.DataGridView();
            this.pnlHeader.SuspendLayout();
            this.pnlCapacity.SuspendLayout();
            this.pnlDistance.SuspendLayout();
            this.pnlStatus.SuspendLayout();
            this.pnlSimulation.SuspendLayout();
            this.pnlAlarm.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvHistory)).BeginInit();
            this.SuspendLayout();
            // 
            // pnlHeader
            // 
            this.pnlHeader.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(13)))), ((int)(((byte)(92)))), ((int)(((byte)(58)))));
            this.pnlHeader.Controls.Add(this.lblAppTitle);
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Location = new System.Drawing.Point(0, 0);
            this.pnlHeader.Name = "pnlHeader";
            this.pnlHeader.Size = new System.Drawing.Size(1335, 75);
            this.pnlHeader.TabIndex = 0;
            // 
            // lblAppTitle
            // 
            this.lblAppTitle.Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblAppTitle.ForeColor = System.Drawing.Color.White;
            this.lblAppTitle.Location = new System.Drawing.Point(25, 20);
            this.lblAppTitle.Name = "lblAppTitle";
            this.lblAppTitle.Size = new System.Drawing.Size(600, 35);
            this.lblAppTitle.TabIndex = 0;
            this.lblAppTitle.Text = "SMART TRASH BIN MONITORING";
            // 
            // pnlCapacity
            // 
            this.pnlCapacity.BackColor = System.Drawing.Color.White;
            this.pnlCapacity.Controls.Add(this.lblCapacityValue);
            this.pnlCapacity.Controls.Add(this.lblCapacityTitle);
            this.pnlCapacity.Location = new System.Drawing.Point(25, 120);
            this.pnlCapacity.Name = "pnlCapacity";
            this.pnlCapacity.Size = new System.Drawing.Size(420, 160);
            this.pnlCapacity.TabIndex = 1;
            this.pnlCapacity.Paint += new System.Windows.Forms.PaintEventHandler(this.pnlCapacity_Paint);
            // 
            // lblCapacityValue
            // 
            this.lblCapacityValue.AutoSize = true;
            this.lblCapacityValue.Font = new System.Drawing.Font("Segoe UI", 28F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblCapacityValue.Location = new System.Drawing.Point(15, 50);
            this.lblCapacityValue.Name = "lblCapacityValue";
            this.lblCapacityValue.Size = new System.Drawing.Size(113, 74);
            this.lblCapacityValue.TabIndex = 1;
            this.lblCapacityValue.Text = "0%";
            this.lblCapacityValue.Click += new System.EventHandler(this.lblCapacityValue_Click);
            // 
            // lblCapacityTitle
            // 
            this.lblCapacityTitle.AutoSize = true;
            this.lblCapacityTitle.Location = new System.Drawing.Point(15, 15);
            this.lblCapacityTitle.Name = "lblCapacityTitle";
            this.lblCapacityTitle.Size = new System.Drawing.Size(170, 20);
            this.lblCapacityTitle.TabIndex = 0;
            this.lblCapacityTitle.Text = "KAPASITAS SAMPAH";
            // 
            // pnlDistance
            // 
            this.pnlDistance.BackColor = System.Drawing.SystemColors.Window;
            this.pnlDistance.Controls.Add(this.lblDistanceValue);
            this.pnlDistance.Controls.Add(this.lblDistanceTitle);
            this.pnlDistance.Location = new System.Drawing.Point(465, 120);
            this.pnlDistance.Name = "pnlDistance";
            this.pnlDistance.Size = new System.Drawing.Size(420, 160);
            this.pnlDistance.TabIndex = 2;
            // 
            // lblDistanceValue
            // 
            this.lblDistanceValue.AutoSize = true;
            this.lblDistanceValue.Font = new System.Drawing.Font("Segoe UI", 28F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblDistanceValue.Location = new System.Drawing.Point(15, 50);
            this.lblDistanceValue.Name = "lblDistanceValue";
            this.lblDistanceValue.Size = new System.Drawing.Size(189, 74);
            this.lblDistanceValue.TabIndex = 1;
            this.lblDistanceValue.Text = "40 cm";
            // 
            // lblDistanceTitle
            // 
            this.lblDistanceTitle.AutoSize = true;
            this.lblDistanceTitle.Location = new System.Drawing.Point(15, 15);
            this.lblDistanceTitle.Name = "lblDistanceTitle";
            this.lblDistanceTitle.Size = new System.Drawing.Size(133, 20);
            this.lblDistanceTitle.TabIndex = 0;
            this.lblDistanceTitle.Text = "JARAK SENSOR";
            // 
            // pnlStatus
            // 
            this.pnlStatus.BackColor = System.Drawing.Color.White;
            this.pnlStatus.Controls.Add(this.lblStatusValue);
            this.pnlStatus.Controls.Add(this.lblStatusTitle);
            this.pnlStatus.Location = new System.Drawing.Point(905, 120);
            this.pnlStatus.Name = "pnlStatus";
            this.pnlStatus.Size = new System.Drawing.Size(420, 160);
            this.pnlStatus.TabIndex = 3;
            // 
            // lblStatusValue
            // 
            this.lblStatusValue.BackColor = System.Drawing.Color.Green;
            this.lblStatusValue.Font = new System.Drawing.Font("Segoe UI", 22F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblStatusValue.Location = new System.Drawing.Point(15, 50);
            this.lblStatusValue.Name = "lblStatusValue";
            this.lblStatusValue.Size = new System.Drawing.Size(380, 60);
            this.lblStatusValue.TabIndex = 4;
            this.lblStatusValue.Text = "NORMAL";
            this.lblStatusValue.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblStatusValue.Click += new System.EventHandler(this.label1_Click);
            // 
            // lblStatusTitle
            // 
            this.lblStatusTitle.AutoSize = true;
            this.lblStatusTitle.Location = new System.Drawing.Point(15, 15);
            this.lblStatusTitle.Name = "lblStatusTitle";
            this.lblStatusTitle.Size = new System.Drawing.Size(211, 20);
            this.lblStatusTitle.TabIndex = 4;
            this.lblStatusTitle.Text = "STATUS TEMPAT SAMPAH";
            this.lblStatusTitle.Click += new System.EventHandler(this.lblStatusTitle_Click);
            // 
            // lblLevelTitle
            // 
            this.lblLevelTitle.AutoSize = true;
            this.lblLevelTitle.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblLevelTitle.Location = new System.Drawing.Point(25, 285);
            this.lblLevelTitle.Name = "lblLevelTitle";
            this.lblLevelTitle.Size = new System.Drawing.Size(261, 32);
            this.lblLevelTitle.TabIndex = 4;
            this.lblLevelTitle.Text = "TINGKAT KETERISIAN";
            // 
            // prgCapacity
            // 
            this.prgCapacity.Location = new System.Drawing.Point(25, 320);
            this.prgCapacity.Name = "prgCapacity";
            this.prgCapacity.Size = new System.Drawing.Size(780, 30);
            this.prgCapacity.TabIndex = 5;
            // 
            // pnlSimulation
            // 
            this.pnlSimulation.BackColor = System.Drawing.Color.White;
            this.pnlSimulation.Controls.Add(this.btnClearHistory);
            this.pnlSimulation.Controls.Add(this.btnReset);
            this.pnlSimulation.Controls.Add(this.btnSimulate);
            this.pnlSimulation.Controls.Add(this.txtDistance);
            this.pnlSimulation.Controls.Add(this.lblSimulationTitle);
            this.pnlSimulation.Location = new System.Drawing.Point(25, 420);
            this.pnlSimulation.Name = "pnlSimulation";
            this.pnlSimulation.Size = new System.Drawing.Size(800, 250);
            this.pnlSimulation.TabIndex = 6;
            // 
            // btnClearHistory
            // 
            this.btnClearHistory.BackColor = System.Drawing.Color.Crimson;
            this.btnClearHistory.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnClearHistory.ForeColor = System.Drawing.Color.White;
            this.btnClearHistory.Location = new System.Drawing.Point(22, 158);
            this.btnClearHistory.Name = "btnClearHistory";
            this.btnClearHistory.Size = new System.Drawing.Size(130, 40);
            this.btnClearHistory.TabIndex = 4;
            this.btnClearHistory.Text = "Hapus Riwayat";
            this.btnClearHistory.UseVisualStyleBackColor = false;
            this.btnClearHistory.Click += new System.EventHandler(this.btnClearHistory_Click);
            // 
            // btnReset
            // 
            this.btnReset.Location = new System.Drawing.Point(210, 100);
            this.btnReset.Name = "btnReset";
            this.btnReset.Size = new System.Drawing.Size(100, 40);
            this.btnReset.TabIndex = 3;
            this.btnReset.Text = "Reset";
            this.btnReset.UseVisualStyleBackColor = true;
            this.btnReset.Click += new System.EventHandler(this.btnReset_Click);
            // 
            // btnSimulate
            // 
            this.btnSimulate.Location = new System.Drawing.Point(15, 100);
            this.btnSimulate.Name = "btnSimulate";
            this.btnSimulate.Size = new System.Drawing.Size(180, 40);
            this.btnSimulate.TabIndex = 2;
            this.btnSimulate.Text = "Jalankan Simulasi";
            this.btnSimulate.UseVisualStyleBackColor = true;
            this.btnSimulate.Click += new System.EventHandler(this.btnSimulate_Click);
            // 
            // txtDistance
            // 
            this.txtDistance.Location = new System.Drawing.Point(220, 50);
            this.txtDistance.Name = "txtDistance";
            this.txtDistance.Size = new System.Drawing.Size(120, 26);
            this.txtDistance.TabIndex = 1;
            // 
            // lblSimulationTitle
            // 
            this.lblSimulationTitle.AutoSize = true;
            this.lblSimulationTitle.Location = new System.Drawing.Point(15, 15);
            this.lblSimulationTitle.Name = "lblSimulationTitle";
            this.lblSimulationTitle.Size = new System.Drawing.Size(158, 20);
            this.lblSimulationTitle.TabIndex = 0;
            this.lblSimulationTitle.Text = "SIMULASI SENSOR";
            // 
            // pnlAlarm
            // 
            this.pnlAlarm.Controls.Add(this.lblAlarmInfo);
            this.pnlAlarm.Controls.Add(this.lblAlarmValue);
            this.pnlAlarm.Controls.Add(this.lblAlarmTitle);
            this.pnlAlarm.Location = new System.Drawing.Point(900, 310);
            this.pnlAlarm.Name = "pnlAlarm";
            this.pnlAlarm.Size = new System.Drawing.Size(425, 360);
            this.pnlAlarm.TabIndex = 7;
            // 
            // lblAlarmInfo
            // 
            this.lblAlarmInfo.Location = new System.Drawing.Point(15, 110);
            this.lblAlarmInfo.Name = "lblAlarmInfo";
            this.lblAlarmInfo.Size = new System.Drawing.Size(240, 50);
            this.lblAlarmInfo.TabIndex = 2;
            this.lblAlarmInfo.Text = "Alarm aktif jika kapasitas minimal 70%";
            // 
            // lblAlarmValue
            // 
            this.lblAlarmValue.AutoSize = true;
            this.lblAlarmValue.BackColor = System.Drawing.Color.Green;
            this.lblAlarmValue.Font = new System.Drawing.Font("Segoe UI", 18F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblAlarmValue.Location = new System.Drawing.Point(15, 60);
            this.lblAlarmValue.Name = "lblAlarmValue";
            this.lblAlarmValue.Size = new System.Drawing.Size(245, 48);
            this.lblAlarmValue.TabIndex = 1;
            this.lblAlarmValue.Text = "ALARM MATI";
            // 
            // lblAlarmTitle
            // 
            this.lblAlarmTitle.AutoSize = true;
            this.lblAlarmTitle.Location = new System.Drawing.Point(15, 15);
            this.lblAlarmTitle.Name = "lblAlarmTitle";
            this.lblAlarmTitle.Size = new System.Drawing.Size(172, 20);
            this.lblAlarmTitle.TabIndex = 0;
            this.lblAlarmTitle.Text = "ALARM MONITORING";
            // 
            // dgvHistory
            // 
            this.dgvHistory.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.dgvHistory.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvHistory.Location = new System.Drawing.Point(22, 620);
            this.dgvHistory.Name = "dgvHistory";
            this.dgvHistory.RowHeadersWidth = 62;
            this.dgvHistory.RowTemplate.Height = 28;
            this.dgvHistory.Size = new System.Drawing.Size(1377, 200);
            this.dgvHistory.TabIndex = 8;
            this.dgvHistory.CellContentClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvHistory_CellContentClick);
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.WhiteSmoke;
            this.ClientSize = new System.Drawing.Size(1335, 749);
            this.Controls.Add(this.dgvHistory);
            this.Controls.Add(this.pnlAlarm);
            this.Controls.Add(this.pnlSimulation);
            this.Controls.Add(this.prgCapacity);
            this.Controls.Add(this.lblLevelTitle);
            this.Controls.Add(this.pnlStatus);
            this.Controls.Add(this.pnlDistance);
            this.Controls.Add(this.pnlCapacity);
            this.Controls.Add(this.pnlHeader);
            this.Name = "Form1";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Smart Trash Bin Monitoring System";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.Load += new System.EventHandler(this.Form1_Load);
            this.pnlHeader.ResumeLayout(false);
            this.pnlCapacity.ResumeLayout(false);
            this.pnlCapacity.PerformLayout();
            this.pnlDistance.ResumeLayout(false);
            this.pnlDistance.PerformLayout();
            this.pnlStatus.ResumeLayout(false);
            this.pnlStatus.PerformLayout();
            this.pnlSimulation.ResumeLayout(false);
            this.pnlSimulation.PerformLayout();
            this.pnlAlarm.ResumeLayout(false);
            this.pnlAlarm.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvHistory)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Panel pnlHeader;
        private System.Windows.Forms.Label lblAppTitle;
        private System.Windows.Forms.Panel pnlCapacity;
        private System.Windows.Forms.Label lblCapacityTitle;
        private System.Windows.Forms.Label lblCapacityValue;
        private System.Windows.Forms.Panel pnlDistance;
        private System.Windows.Forms.Label lblDistanceValue;
        private System.Windows.Forms.Label lblDistanceTitle;
        private System.Windows.Forms.Panel pnlStatus;
        private System.Windows.Forms.Label lblStatusTitle;
        private System.Windows.Forms.Label lblStatusValue;
        private System.Windows.Forms.Label lblLevelTitle;
        private System.Windows.Forms.ProgressBar prgCapacity;
        private System.Windows.Forms.Panel pnlSimulation;
        private System.Windows.Forms.Label lblSimulationTitle;
        private System.Windows.Forms.Button btnSimulate;
        private System.Windows.Forms.TextBox txtDistance;
        private System.Windows.Forms.Button btnReset;
        private System.Windows.Forms.Panel pnlAlarm;
        private System.Windows.Forms.Label lblAlarmValue;
        private System.Windows.Forms.Label lblAlarmTitle;
        private System.Windows.Forms.Label lblAlarmInfo;
        private System.Windows.Forms.DataGridView dgvHistory;
        private System.Windows.Forms.Button btnClearHistory;
    }
}

