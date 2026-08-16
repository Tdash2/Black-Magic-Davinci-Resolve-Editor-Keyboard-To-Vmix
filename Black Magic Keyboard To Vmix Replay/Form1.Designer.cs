namespace Black_Magic_Keyboard_To_Vmix_Replay
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            lblStatus = new Label();
            lstMappings = new ListBox();
            label1 = new Label();
            txtLog = new TextBox();
            label2 = new Label();
            menuStrip1 = new MenuStrip();
            mapKeysToolStripMenuItem = new ToolStripMenuItem();
            debuggingToolStripMenuItem = new ToolStripMenuItem();
            turnDebuggingOnToolStripMenuItem = new ToolStripMenuItem();
            turnDebuggingOFFToolStripMenuItem = new ToolStripMenuItem();
            helpToolStripMenuItem = new ToolStripMenuItem();
            menuStrip1.SuspendLayout();
            SuspendLayout();
            // 
            // lblStatus
            // 
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(12, 37);
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(49, 20);
            lblStatus.TabIndex = 0;
            lblStatus.Text = "Status";
            // 
            // lstMappings
            // 
            lstMappings.FormattingEnabled = true;
            lstMappings.Location = new Point(12, 93);
            lstMappings.Name = "lstMappings";
            lstMappings.Size = new Size(1296, 344);
            lstMappings.TabIndex = 2;
            lstMappings.DoubleClick += LstMappings_DoubleClick;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(12, 70);
            label1.Name = "label1";
            label1.Size = new Size(100, 20);
            label1.TabIndex = 3;
            label1.Text = "Key Mapping:";
            // 
            // txtLog
            // 
            txtLog.Location = new Point(12, 473);
            txtLog.Multiline = true;
            txtLog.Name = "txtLog";
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.Size = new Size(1296, 251);
            txtLog.TabIndex = 4;
            txtLog.Visible = false;
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(12, 450);
            label2.Name = "label2";
            label2.Size = new Size(67, 20);
            label2.TabIndex = 5;
            label2.Text = "Logging:";
            label2.Visible = false;
            // 
            // menuStrip1
            // 
            menuStrip1.BackColor = SystemColors.AppWorkspace;
            menuStrip1.ImageScalingSize = new Size(20, 20);
            menuStrip1.Items.AddRange(new ToolStripItem[] { mapKeysToolStripMenuItem, debuggingToolStripMenuItem, helpToolStripMenuItem });
            menuStrip1.Location = new Point(0, 0);
            menuStrip1.Name = "menuStrip1";
            menuStrip1.Size = new Size(1320, 28);
            menuStrip1.TabIndex = 7;
            menuStrip1.Text = "menuStrip1";
            // 
            // mapKeysToolStripMenuItem
            // 
            mapKeysToolStripMenuItem.Name = "mapKeysToolStripMenuItem";
            mapKeysToolStripMenuItem.Size = new Size(87, 24);
            mapKeysToolStripMenuItem.Text = "Map Keys";
            mapKeysToolStripMenuItem.Click += BtnLearn_Click;
            // 
            // debuggingToolStripMenuItem
            // 
            debuggingToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { turnDebuggingOnToolStripMenuItem, turnDebuggingOFFToolStripMenuItem });
            debuggingToolStripMenuItem.Name = "debuggingToolStripMenuItem";
            debuggingToolStripMenuItem.Size = new Size(98, 24);
            debuggingToolStripMenuItem.Text = "Debugging";
            // 
            // turnDebuggingOnToolStripMenuItem
            // 
            turnDebuggingOnToolStripMenuItem.Name = "turnDebuggingOnToolStripMenuItem";
            turnDebuggingOnToolStripMenuItem.Size = new Size(225, 26);
            turnDebuggingOnToolStripMenuItem.Text = "Turn Debugging On";
            turnDebuggingOnToolStripMenuItem.Click += turnDebuggingOnToolStripMenuItem_Click;
            // 
            // turnDebuggingOFFToolStripMenuItem
            // 
            turnDebuggingOFFToolStripMenuItem.Name = "turnDebuggingOFFToolStripMenuItem";
            turnDebuggingOFFToolStripMenuItem.Size = new Size(225, 26);
            turnDebuggingOFFToolStripMenuItem.Text = "Turn Debugging Off";
            turnDebuggingOFFToolStripMenuItem.Click += turnDebuggingOFFToolStripMenuItem_Click;
            // 
            // helpToolStripMenuItem
            // 
            helpToolStripMenuItem.Name = "helpToolStripMenuItem";
            helpToolStripMenuItem.Size = new Size(55, 24);
            helpToolStripMenuItem.Text = "Help";
            helpToolStripMenuItem.Click += helpToolStripMenuItem_Click;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1320, 444);
            Controls.Add(label2);
            Controls.Add(txtLog);
            Controls.Add(label1);
            Controls.Add(lstMappings);
            Controls.Add(lblStatus);
            Controls.Add(menuStrip1);
            Icon = (Icon)resources.GetObject("$this.Icon");
            MainMenuStrip = menuStrip1;
            Name = "Form1";
            Text = "Blackmagic Keyboard to vMix";
            menuStrip1.ResumeLayout(false);
            menuStrip1.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion



        private Label lblStatus;
        private ListBox lstMappings;
        private Label label1;
        private TextBox txtLog;
        private Label label2;
        private MenuStrip menuStrip1;
        private ToolStripMenuItem mapKeysToolStripMenuItem;
        private ToolStripMenuItem debuggingToolStripMenuItem;
        private ToolStripMenuItem turnDebuggingOnToolStripMenuItem;
        private ToolStripMenuItem turnDebuggingOFFToolStripMenuItem;
        private ToolStripMenuItem helpToolStripMenuItem;
    }
}
