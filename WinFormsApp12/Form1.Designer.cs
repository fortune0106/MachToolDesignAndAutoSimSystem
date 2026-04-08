namespace WinFormsApp1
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
            components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            textBox1 = new TextBox();
            button1 = new Button();
            comboBox1 = new ComboBox();
            richTextBox1 = new RichTextBox();
            label1 = new Label();
            comboBox2 = new ComboBox();
            label2 = new Label();
            label3 = new Label();
            richTextBox2 = new RichTextBox();
            tableLayoutPanel1 = new TableLayoutPanel();
            panel2 = new Panel();
            tableLayoutPanel2 = new TableLayoutPanel();
            button6 = new Button();
            textBox3 = new TextBox();
            button5 = new Button();
            button3 = new Button();
            textBox2 = new TextBox();
            tableLayoutPanel6 = new TableLayoutPanel();
            pictureBox2 = new PictureBox();
            textBox4 = new TextBox();
            button2 = new Button();
            tableLayoutPanel5 = new TableLayoutPanel();
            textBox7 = new TextBox();
            pictureBox1 = new PictureBox();
            button9 = new Button();
            label6 = new Label();
            button4 = new Button();
            panel1 = new Panel();
            tableLayoutPanel3 = new TableLayoutPanel();
            button8 = new Button();
            timer1 = new System.Windows.Forms.Timer(components);
            tableLayoutPanel1.SuspendLayout();
            panel2.SuspendLayout();
            tableLayoutPanel2.SuspendLayout();
            tableLayoutPanel6.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)pictureBox2).BeginInit();
            tableLayoutPanel5.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).BeginInit();
            panel1.SuspendLayout();
            tableLayoutPanel3.SuspendLayout();
            SuspendLayout();
            // 
            // textBox1
            // 
            textBox1.BorderStyle = BorderStyle.FixedSingle;
            textBox1.Dock = DockStyle.Fill;
            textBox1.Location = new Point(4, 70);
            textBox1.Margin = new Padding(4);
            textBox1.Multiline = true;
            textBox1.Name = "textBox1";
            textBox1.Size = new Size(428, 25);
            textBox1.TabIndex = 0;
            // 
            // button1
            // 
            button1.BackColor = Color.LightGray;
            button1.Dock = DockStyle.Fill;
            button1.Font = new Font("Microsoft YaHei UI", 10.5F);
            button1.Location = new Point(440, 70);
            button1.Margin = new Padding(4);
            button1.Name = "button1";
            button1.Size = new Size(142, 25);
            button1.TabIndex = 1;
            button1.Text = "几何文件路径";
            button1.UseVisualStyleBackColor = false;
            button1.Click += button1_Click;
            // 
            // comboBox1
            // 
            comboBox1.Dock = DockStyle.Fill;
            comboBox1.DropDownHeight = 200;
            comboBox1.Font = new Font("Microsoft YaHei UI", 10.5F);
            comboBox1.IntegralHeight = false;
            comboBox1.ItemHeight = 20;
            comboBox1.Location = new Point(4, 103);
            comboBox1.Margin = new Padding(4);
            comboBox1.Name = "comboBox1";
            comboBox1.RightToLeft = RightToLeft.No;
            comboBox1.Size = new Size(428, 28);
            comboBox1.TabIndex = 2;
            // 
            // richTextBox1
            // 
            tableLayoutPanel2.SetColumnSpan(richTextBox1, 2);
            richTextBox1.Dock = DockStyle.Fill;
            richTextBox1.Location = new Point(2, 266);
            richTextBox1.Margin = new Padding(2);
            richTextBox1.Name = "richTextBox1";
            richTextBox1.Size = new Size(582, 292);
            richTextBox1.TabIndex = 3;
            richTextBox1.Text = "";
            // 
            // label1
            // 
            label1.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            label1.AutoSize = true;
            label1.Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Regular, GraphicsUnit.Point, 134);
            label1.Location = new Point(4, 235);
            label1.Margin = new Padding(4);
            label1.Name = "label1";
            label1.Size = new Size(107, 25);
            label1.TabIndex = 4;
            label1.Text = "求解日志浏览器";
            label1.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // comboBox2
            // 
            comboBox2.Dock = DockStyle.Fill;
            comboBox2.DropDownHeight = 120;
            comboBox2.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 134);
            comboBox2.IntegralHeight = false;
            comboBox2.ItemHeight = 21;
            comboBox2.Location = new Point(2, 112);
            comboBox2.Margin = new Padding(2);
            comboBox2.Name = "comboBox2";
            comboBox2.RightToLeft = RightToLeft.No;
            comboBox2.Size = new Size(192, 29);
            comboBox2.TabIndex = 2;
            comboBox2.Tag = "";
            comboBox2.SelectedIndexChanged += comboBox2_SelectedIndexChanged;
            // 
            // label2
            // 
            label2.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            label2.AutoSize = true;
            label2.Font = new Font("Microsoft YaHei UI", 10.5F);
            label2.Location = new Point(4, 81);
            label2.Margin = new Padding(4);
            label2.Name = "label2";
            label2.Size = new Size(65, 25);
            label2.TabIndex = 5;
            label2.Text = "机床型号";
            label2.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // label3
            // 
            label3.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            label3.AutoSize = true;
            label3.Font = new Font("Microsoft YaHei UI", 10.5F);
            label3.Location = new Point(4, 147);
            label3.Margin = new Padding(4);
            label3.Name = "label3";
            label3.Size = new Size(93, 25);
            label3.TabIndex = 5;
            label3.Text = "部件名称列表";
            label3.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // richTextBox2
            // 
            richTextBox2.BorderStyle = BorderStyle.FixedSingle;
            richTextBox2.Dock = DockStyle.Fill;
            richTextBox2.Location = new Point(2, 178);
            richTextBox2.Margin = new Padding(2);
            richTextBox2.Name = "richTextBox2";
            richTextBox2.Size = new Size(192, 380);
            richTextBox2.TabIndex = 3;
            richTextBox2.Text = "";
            // 
            // tableLayoutPanel1
            // 
            tableLayoutPanel1.ColumnCount = 2;
            tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200F));
            tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanel1.Controls.Add(panel2, 1, 0);
            tableLayoutPanel1.Controls.Add(panel1, 0, 0);
            tableLayoutPanel1.Dock = DockStyle.Fill;
            tableLayoutPanel1.Location = new Point(0, 0);
            tableLayoutPanel1.Margin = new Padding(2);
            tableLayoutPanel1.Name = "tableLayoutPanel1";
            tableLayoutPanel1.RowCount = 1;
            tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tableLayoutPanel1.Size = new Size(790, 564);
            tableLayoutPanel1.TabIndex = 6;
            // 
            // panel2
            // 
            panel2.Controls.Add(tableLayoutPanel2);
            panel2.Dock = DockStyle.Fill;
            panel2.Location = new Point(202, 2);
            panel2.Margin = new Padding(2);
            panel2.Name = "panel2";
            panel2.Size = new Size(586, 560);
            panel2.TabIndex = 1;
            // 
            // tableLayoutPanel2
            // 
            tableLayoutPanel2.ColumnCount = 2;
            tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F));
            tableLayoutPanel2.Controls.Add(button6, 1, 0);
            tableLayoutPanel2.Controls.Add(textBox3, 0, 0);
            tableLayoutPanel2.Controls.Add(button5, 0, 5);
            tableLayoutPanel2.Controls.Add(button3, 1, 1);
            tableLayoutPanel2.Controls.Add(textBox2, 0, 1);
            tableLayoutPanel2.Controls.Add(richTextBox1, 0, 8);
            tableLayoutPanel2.Controls.Add(label1, 0, 7);
            tableLayoutPanel2.Controls.Add(tableLayoutPanel6, 0, 6);
            tableLayoutPanel2.Controls.Add(button2, 1, 6);
            tableLayoutPanel2.Controls.Add(tableLayoutPanel5, 0, 4);
            tableLayoutPanel2.Controls.Add(button9, 1, 4);
            tableLayoutPanel2.Controls.Add(comboBox1, 0, 3);
            tableLayoutPanel2.Controls.Add(textBox1, 0, 2);
            tableLayoutPanel2.Controls.Add(label6, 1, 3);
            tableLayoutPanel2.Controls.Add(button1, 1, 2);
            tableLayoutPanel2.Controls.Add(button4, 1, 5);
            tableLayoutPanel2.Dock = DockStyle.Fill;
            tableLayoutPanel2.Font = new Font("新宋体", 10.5F);
            tableLayoutPanel2.Location = new Point(0, 0);
            tableLayoutPanel2.Margin = new Padding(2);
            tableLayoutPanel2.Name = "tableLayoutPanel2";
            tableLayoutPanel2.RowCount = 9;
            tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
            tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
            tableLayoutPanel2.Size = new Size(586, 560);
            tableLayoutPanel2.TabIndex = 5;
            // 
            // button6
            // 
            button6.BackColor = Color.LightGray;
            button6.Dock = DockStyle.Fill;
            button6.Font = new Font("Microsoft YaHei UI", 10.5F);
            button6.Location = new Point(440, 4);
            button6.Margin = new Padding(4);
            button6.Name = "button6";
            button6.Size = new Size(142, 25);
            button6.TabIndex = 12;
            button6.Text = "Simdroid目录";
            button6.UseVisualStyleBackColor = false;
            button6.Click += button6_Click;
            // 
            // textBox3
            // 
            textBox3.BorderStyle = BorderStyle.FixedSingle;
            textBox3.Dock = DockStyle.Fill;
            textBox3.Location = new Point(4, 4);
            textBox3.Margin = new Padding(4);
            textBox3.Multiline = true;
            textBox3.Name = "textBox3";
            textBox3.Size = new Size(428, 25);
            textBox3.TabIndex = 11;
            // 
            // button5
            // 
            button5.BackColor = Color.LightGray;
            button5.Dock = DockStyle.Fill;
            button5.Font = new Font("Microsoft YaHei UI", 10.5F);
            button5.Location = new Point(4, 169);
            button5.Margin = new Padding(4);
            button5.Name = "button5";
            button5.Size = new Size(428, 25);
            button5.TabIndex = 7;
            button5.Text = "提交计算";
            button5.UseVisualStyleBackColor = false;
            button5.Click += button5_Click;
            // 
            // button3
            // 
            button3.BackColor = Color.LightGray;
            button3.Dock = DockStyle.Fill;
            button3.Font = new Font("Microsoft YaHei UI", 10.5F);
            button3.Location = new Point(440, 37);
            button3.Margin = new Padding(4);
            button3.Name = "button3";
            button3.Size = new Size(142, 25);
            button3.TabIndex = 6;
            button3.Text = "仿真库路径";
            button3.UseVisualStyleBackColor = false;
            button3.Click += button3_Click;
            // 
            // textBox2
            // 
            textBox2.BorderStyle = BorderStyle.FixedSingle;
            textBox2.Dock = DockStyle.Fill;
            textBox2.Location = new Point(4, 37);
            textBox2.Margin = new Padding(4);
            textBox2.Multiline = true;
            textBox2.Name = "textBox2";
            textBox2.Size = new Size(428, 25);
            textBox2.TabIndex = 5;
            // 
            // tableLayoutPanel6
            // 
            tableLayoutPanel6.ColumnCount = 2;
            tableLayoutPanel6.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanel6.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 25F));
            tableLayoutPanel6.Controls.Add(pictureBox2, 1, 0);
            tableLayoutPanel6.Controls.Add(textBox4, 0, 0);
            tableLayoutPanel6.Dock = DockStyle.Fill;
            tableLayoutPanel6.Location = new Point(0, 198);
            tableLayoutPanel6.Margin = new Padding(0);
            tableLayoutPanel6.Name = "tableLayoutPanel6";
            tableLayoutPanel6.RowCount = 1;
            tableLayoutPanel6.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tableLayoutPanel6.Size = new Size(436, 33);
            tableLayoutPanel6.TabIndex = 14;
            // 
            // pictureBox2
            // 
            pictureBox2.Image = WinFormsApp.Properties.Resources.document;
            pictureBox2.Location = new Point(413, 2);
            pictureBox2.Margin = new Padding(2);
            pictureBox2.Name = "pictureBox2";
            pictureBox2.Size = new Size(21, 29);
            pictureBox2.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox2.TabIndex = 1;
            pictureBox2.TabStop = false;
            pictureBox2.Click += pictureBox2_Click;
            // 
            // textBox4
            // 
            textBox4.BorderStyle = BorderStyle.FixedSingle;
            textBox4.Dock = DockStyle.Fill;
            textBox4.Location = new Point(4, 4);
            textBox4.Margin = new Padding(4);
            textBox4.Multiline = true;
            textBox4.Name = "textBox4";
            textBox4.Size = new Size(403, 25);
            textBox4.TabIndex = 0;
            // 
            // button2
            // 
            button2.BackColor = Color.LightGray;
            button2.Dock = DockStyle.Fill;
            button2.Font = new Font("Microsoft YaHei UI", 10.5F);
            button2.Location = new Point(440, 202);
            button2.Margin = new Padding(4);
            button2.Name = "button2";
            button2.Size = new Size(142, 25);
            button2.TabIndex = 1;
            button2.Text = "查看模型";
            button2.UseVisualStyleBackColor = false;
            button2.Click += button2_Click;
            // 
            // tableLayoutPanel5
            // 
            tableLayoutPanel5.ColumnCount = 2;
            tableLayoutPanel5.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanel5.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 25F));
            tableLayoutPanel5.Controls.Add(textBox7, 0, 0);
            tableLayoutPanel5.Controls.Add(pictureBox1, 1, 0);
            tableLayoutPanel5.Dock = DockStyle.Fill;
            tableLayoutPanel5.Location = new Point(0, 132);
            tableLayoutPanel5.Margin = new Padding(0);
            tableLayoutPanel5.Name = "tableLayoutPanel5";
            tableLayoutPanel5.RowCount = 1;
            tableLayoutPanel5.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tableLayoutPanel5.Size = new Size(436, 33);
            tableLayoutPanel5.TabIndex = 14;
            // 
            // textBox7
            // 
            textBox7.BorderStyle = BorderStyle.FixedSingle;
            textBox7.Dock = DockStyle.Fill;
            textBox7.Location = new Point(4, 4);
            textBox7.Margin = new Padding(4);
            textBox7.Multiline = true;
            textBox7.Name = "textBox7";
            textBox7.Size = new Size(403, 25);
            textBox7.TabIndex = 0;
            // 
            // pictureBox1
            // 
            pictureBox1.Image = WinFormsApp.Properties.Resources.document;
            pictureBox1.Location = new Point(413, 2);
            pictureBox1.Margin = new Padding(2);
            pictureBox1.Name = "pictureBox1";
            pictureBox1.Size = new Size(21, 29);
            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox1.TabIndex = 1;
            pictureBox1.TabStop = false;
            pictureBox1.Click += pictureBox1_Click;
            // 
            // button9
            // 
            button9.BackColor = Color.LightGray;
            button9.Dock = DockStyle.Fill;
            button9.Font = new Font("Microsoft YaHei UI", 10.5F);
            button9.Location = new Point(440, 136);
            button9.Margin = new Padding(4);
            button9.Name = "button9";
            button9.Size = new Size(142, 25);
            button9.TabIndex = 1;
            button9.Text = "配置json";
            button9.UseVisualStyleBackColor = false;
            button9.Click += button9_Click;
            // 
            // label6
            // 
            label6.Anchor = AnchorStyles.Top | AnchorStyles.Bottom;
            label6.AutoSize = true;
            label6.Font = new Font("Microsoft YaHei UI", 10.5F);
            label6.Location = new Point(464, 103);
            label6.Margin = new Padding(4);
            label6.Name = "label6";
            label6.Size = new Size(93, 25);
            label6.TabIndex = 5;
            label6.Text = "仿真分析类型";
            label6.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // button4
            // 
            button4.BackColor = Color.LightGray;
            button4.Dock = DockStyle.Fill;
            button4.Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Regular, GraphicsUnit.Point, 134);
            button4.Location = new Point(438, 167);
            button4.Margin = new Padding(2);
            button4.Name = "button4";
            button4.Size = new Size(146, 29);
            button4.TabIndex = 15;
            button4.Text = "保存到数据库";
            button4.UseVisualStyleBackColor = false;
            button4.Click += button4_Click;
            // 
            // panel1
            // 
            panel1.Controls.Add(tableLayoutPanel3);
            panel1.Dock = DockStyle.Fill;
            panel1.Location = new Point(2, 2);
            panel1.Margin = new Padding(2);
            panel1.Name = "panel1";
            panel1.Size = new Size(196, 560);
            panel1.TabIndex = 0;
            // 
            // tableLayoutPanel3
            // 
            tableLayoutPanel3.ColumnCount = 1;
            tableLayoutPanel3.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanel3.Controls.Add(label2, 0, 2);
            tableLayoutPanel3.Controls.Add(richTextBox2, 0, 5);
            tableLayoutPanel3.Controls.Add(label3, 0, 4);
            tableLayoutPanel3.Controls.Add(comboBox2, 0, 3);
            tableLayoutPanel3.Controls.Add(button8, 0, 0);
            tableLayoutPanel3.Dock = DockStyle.Fill;
            tableLayoutPanel3.Location = new Point(0, 0);
            tableLayoutPanel3.Margin = new Padding(2);
            tableLayoutPanel3.Name = "tableLayoutPanel3";
            tableLayoutPanel3.RowCount = 6;
            tableLayoutPanel3.RowStyles.Add(new RowStyle(SizeType.Absolute, 55F));
            tableLayoutPanel3.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            tableLayoutPanel3.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            tableLayoutPanel3.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            tableLayoutPanel3.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            tableLayoutPanel3.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tableLayoutPanel3.Size = new Size(196, 560);
            tableLayoutPanel3.TabIndex = 6;
            // 
            // button8
            // 
            button8.BackColor = Color.LightGray;
            button8.Dock = DockStyle.Fill;
            button8.Font = new Font("Microsoft YaHei UI", 12F);
            button8.Location = new Point(4, 4);
            button8.Margin = new Padding(4);
            button8.Name = "button8";
            button8.Size = new Size(188, 47);
            button8.TabIndex = 6;
            button8.Text = "使用说明";
            button8.UseVisualStyleBackColor = false;
            button8.Click += button8_Click;
            // 
            // timer1
            // 
            timer1.Interval = 500;
            timer1.Tick += timer1_Tick;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(790, 564);
            Controls.Add(tableLayoutPanel1);
            Icon = (Icon)resources.GetObject("$this.Icon");
            Margin = new Padding(2);
            MinimumSize = new Size(558, 456);
            Name = "Form1";
            Text = "机床模型自动仿真系统(重庆大学和云道智研自研)";
            Load += Form1_Load;
            tableLayoutPanel1.ResumeLayout(false);
            panel2.ResumeLayout(false);
            tableLayoutPanel2.ResumeLayout(false);
            tableLayoutPanel2.PerformLayout();
            tableLayoutPanel6.ResumeLayout(false);
            tableLayoutPanel6.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)pictureBox2).EndInit();
            tableLayoutPanel5.ResumeLayout(false);
            tableLayoutPanel5.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).EndInit();
            panel1.ResumeLayout(false);
            tableLayoutPanel3.ResumeLayout(false);
            tableLayoutPanel3.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private TextBox textBox1;
        private Button button1;
        private ComboBox comboBox1;
        private RichTextBox richTextBox1;
        private Label label1;
        private ComboBox comboBox2;
        private Label label2;
        private Label label3;
        private RichTextBox richTextBox2;
        private TableLayoutPanel tableLayoutPanel1;
        private Panel panel1;
        private Panel panel2;
        private Button button9;
        private TextBox textBox7;
        private Button button2;
        private TableLayoutPanel tableLayoutPanel2;
        private TableLayoutPanel tableLayoutPanel3;
        private Button button3;
        private TextBox textBox2;
        private Button button5;
        private Button button6;
        private TextBox textBox3;
        private Label label6;
        private System.Windows.Forms.Timer timer1;
        private TextBox textBox4;
        private Button button8;
        private TableLayoutPanel tableLayoutPanel5;
        private PictureBox pictureBox1;
        private TableLayoutPanel tableLayoutPanel6;
        private PictureBox pictureBox2;
        private Button button4;
    }
}
