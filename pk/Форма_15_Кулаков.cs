using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;
using QRCoder;

namespace Kontur
{
    public class MainForm : Form
    {
        private readonly PictureBox picLogo = new PictureBox();
        private static readonly string HistoryPath = Path.Combine(AppContext.BaseDirectory, "history.txt");
        private static readonly string JournalPath = Path.Combine(AppContext.BaseDirectory, "journal.txt");

        private static readonly Color BgColor = Color.FromArgb(241, 245, 249);
        private static readonly Color CardBorder = Color.FromArgb(226, 232, 240);
        private static readonly Color HeaderBg = Color.FromArgb(15, 23, 42);

        private readonly TextBox txtEmployee = new TextBox();
        private readonly TextBox txtWork = new TextBox();
        private readonly TextBox txtVolume = new TextBox();
        private readonly TextBox txtNote = new TextBox();
        private readonly RoundedButton btnCalc = new RoundedButton();
        private readonly RoundedButton btnClear = new RoundedButton();
        private readonly RoundedButton btnTransfer = new RoundedButton();
        private readonly Label lblResult = new Label();
        private readonly Panel pnlResult = new Panel();
        private readonly TextBox txtHistory = new TextBox();

        //Панель передачи QR
        private readonly Panel pnlTransfer = new Panel();
        private readonly PictureBox picQr = new PictureBox();
        private readonly Label lblQrCaption = new Label();
        private readonly RoundedButton btnStopTransfer = new RoundedButton();
        private readonly System.Windows.Forms.Timer qrTimer = new System.Windows.Forms.Timer();

        private readonly List<string> _history = new List<string>();
        private readonly List<string> _qrChunks = new List<string>();
        private int _qrIndex;
        private Color _resultAccent = Color.FromArgb(148, 163, 184);

        public MainForm()
        {
            Text = "Строительная компания «Контур» — расчёт смет";
            Font = new Font("Times New Roman", 10f);
            BackColor = BgColor;
            ClientSize = new Size(720, 780);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;

            try { txtEmployee.Text = Environment.UserName ?? ""; } catch { txtEmployee.Text = ""; }

            //ШАПКА
            var header = new Panel { Dock = DockStyle.Top, Height = 110, BackColor = HeaderBg };

            var lblTitle = new Label
            {
                Text = "Строительная компания «Контур»",
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(84, 14)
            };

            var lblSubtitle = new Label
            {
                Text = "Расчёт строки сметы · История запросов · Журнал работы",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoSize = true,
                Location = new Point(86, 46)
            };
            var lblDesc = new Label
            {
                Text = "Сметчику нужно посчитать одну работу на объекте: название, объём и обычные это работы или высотные",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoSize = true,
                Location = new Point(86, 64)
            };

            var picLogo = new PictureBox
            {
                Size = new Size(48, 48),
                SizeMode = PictureBoxSizeMode.Zoom,
                Location = new Point(24, 20)
            };

            string iconPath = Path.Combine(AppContext.BaseDirectory, "icon.png");
            if (!File.Exists(iconPath))
            iconPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "icon.png");

            if (File.Exists(iconPath))
            {
                picLogo.Image = Image.FromFile(iconPath);
                try { Icon = new Icon(iconPath); } catch { }
            }

            header.Controls.Add(picLogo);
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSubtitle);
            header.Controls.Add(lblDesc);
            
            //НИЗ
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 28, BackColor = Color.FromArgb(226, 232, 240) };
            footer.Controls.Add(new Label { Text = "Файлы history.txt и journal.txt создаются автоматически рядом с программой", Font = new Font("Times New Roman", 8.5f), ForeColor = Color.FromArgb(71, 85, 105), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter });

            //ОСНОВА
            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 14, 20, 10), BackColor = BgColor };
            var mainLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = BgColor };
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 212));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            //Карточка ввода
            var inputCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16, 12, 16, 12), Margin = new Padding(0) };
            inputCard.Paint += (s, e) => { using var pen = new Pen(CardBorder, 1f); e.Graphics.DrawRectangle(pen, 0, 0, inputCard.Width - 1, inputCard.Height - 1); };

            var inputGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, BackColor = Color.White };
            inputGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            inputGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 4; i++) inputGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 25));

            inputGrid.Controls.Add(CreateFieldLabel("Сотрудник:"), 0, 0);
            inputGrid.Controls.Add(CreateInputPanel(txtEmployee, "Имя пользователя Windows"), 1, 0);
            inputGrid.Controls.Add(CreateFieldLabel("Работа:"), 0, 1);
            inputGrid.Controls.Add(CreateInputPanel(txtWork, "Например: Кладка"), 1, 1);
            inputGrid.Controls.Add(CreateFieldLabel("Объём:"), 0, 2);
            inputGrid.Controls.Add(CreateInputPanel(txtVolume, "Например: 10"), 1, 2);
            inputGrid.Controls.Add(CreateFieldLabel("Пометка:"), 0, 3);
            inputGrid.Controls.Add(CreateInputPanel(txtNote, "обычно или высотные"), 1, 3);

            inputCard.Controls.Add(inputGrid);
            mainLayout.Controls.Add(inputCard, 0, 0);

            //Кнопки
            var buttonsPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = BgColor, Margin = new Padding(0), Padding = new Padding(0, 10, 0, 10) };

            btnCalc.Text = "Рассчитать"; btnCalc.Size = new Size(150, 40); btnCalc.Margin = new Padding(0);
            btnCalc.NormalColor = Color.FromArgb(37, 99, 235); btnCalc.HoverColor = Color.FromArgb(29, 78, 216); btnCalc.PressedColor = Color.FromArgb(30, 64, 175);
            btnCalc.ForeColor = Color.White; btnCalc.BorderColor = Color.Transparent; btnCalc.Click += (s, e) => OnCalculate();

            btnClear.Text = "Очистить"; btnClear.Size = new Size(120, 40); btnClear.Margin = new Padding(0, 0, 10, 0);
            btnClear.NormalColor = Color.FromArgb(226, 232, 240); btnClear.HoverColor = Color.FromArgb(203, 213, 225); btnClear.PressedColor = Color.FromArgb(148, 163, 184);
            btnClear.ForeColor = Color.FromArgb(30, 41, 59); btnClear.BorderColor = Color.FromArgb(203, 213, 225); btnClear.Click += (s, e) => ClearHistory();

            btnTransfer.Text = "Передать на телефон"; btnTransfer.Size = new Size(190, 40); btnTransfer.Margin = new Padding(0, 0, 10, 0);
            btnTransfer.NormalColor = Color.FromArgb(15, 118, 110); btnTransfer.HoverColor = Color.FromArgb(17, 94, 89); btnTransfer.PressedColor = Color.FromArgb(19, 78, 74);
            btnTransfer.ForeColor = Color.White; btnTransfer.BorderColor = Color.Transparent; btnTransfer.Click += (s, e) => StartTransfer();

            buttonsPanel.Controls.Add(btnCalc);
            buttonsPanel.Controls.Add(btnClear);
            buttonsPanel.Controls.Add(btnTransfer);
            mainLayout.Controls.Add(buttonsPanel, 0, 1);

            //Баннер результата
            pnlResult.Dock = DockStyle.Fill; pnlResult.BackColor = Color.FromArgb(241, 245, 249);
            pnlResult.Margin = new Padding(0, 0, 0, 8); pnlResult.Padding = new Padding(10, 0, 12, 0);
            pnlResult.Paint += (s, e) => { using var brush = new SolidBrush(_resultAccent); e.Graphics.FillRectangle(brush, 0, 0, 5, pnlResult.Height); };
            lblResult.Dock = DockStyle.Fill; lblResult.TextAlign = ContentAlignment.MiddleLeft;
            lblResult.Font = new Font("Times New Roman", 11.5f, FontStyle.Bold); lblResult.ForeColor = Color.FromArgb(100, 116, 139);
            pnlResult.Controls.Add(lblResult);
            mainLayout.Controls.Add(pnlResult, 0, 2);

            //История
            var lblHistory = new Label { Text = "История запросов", Font = new Font("Times New Roman", 10f, FontStyle.Bold), ForeColor = Color.FromArgb(51, 65, 85), Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft, Margin = new Padding(0, 0, 0, 4) };
            mainLayout.Controls.Add(lblHistory, 0, 3);

            var historyCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(8), Margin = new Padding(0) };
            historyCard.Paint += (s, e) => { using var pen = new Pen(Color.FromArgb(203, 213, 225), 1f); e.Graphics.DrawRectangle(pen, 0, 0, historyCard.Width - 1, historyCard.Height - 1); };
            txtHistory.Multiline = true; txtHistory.ReadOnly = true; txtHistory.ScrollBars = ScrollBars.Vertical;
            txtHistory.BorderStyle = BorderStyle.None; txtHistory.BackColor = Color.White; txtHistory.Font = new Font("Consolas", 9.5f); txtHistory.Dock = DockStyle.Fill;
            historyCard.Controls.Add(txtHistory);
            mainLayout.Controls.Add(historyCard, 0, 4);

            body.Controls.Add(mainLayout);

            //Панель QR-передачи (скрыта по умолчанию)
            pnlTransfer.Dock = DockStyle.Fill;
            pnlTransfer.BackColor = Color.White;
            pnlTransfer.Visible = false;

            var lblTransferTitle = new Label { Text = "Передача на телефон (QR-коды)", Font = new Font("Times New Roman", 14f, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42), AutoSize = true, Location = new Point(30, 24) };
            picQr.Size = new Size(320, 320);
            picQr.SizeMode = PictureBoxSizeMode.Zoom;
            picQr.Location = new Point(30, 70);
            lblQrCaption.Font = new Font("Times New Roman", 16f, FontStyle.Bold);
            lblQrCaption.ForeColor = Color.FromArgb(15, 23, 42);
            lblQrCaption.AutoSize = true;
            lblQrCaption.Location = new Point(370, 150);
            btnStopTransfer.Text = "Остановить передачу";
            btnStopTransfer.Size = new Size(200, 42);
            btnStopTransfer.Location = new Point(370, 210);
            btnStopTransfer.NormalColor = Color.FromArgb(220, 38, 38);
            btnStopTransfer.HoverColor = Color.FromArgb(185, 28, 28);
            btnStopTransfer.PressedColor = Color.FromArgb(153, 27, 27);
            btnStopTransfer.ForeColor = Color.White;
            btnStopTransfer.Click += (s, e) => StopTransfer();

            var lblHint = new Label { Text = "Код меняется каждые 2 секунды.\nОдин кусок — одна запись истории или одна строка журнала.", Font = new Font("Times New Roman", 9.5f), ForeColor = Color.FromArgb(71, 85, 105), AutoSize = true, Location = new Point(370, 280) };

            pnlTransfer.Controls.AddRange(new Control[] { lblTransferTitle, picQr, lblQrCaption, btnStopTransfer, lblHint });
            body.Controls.Add(pnlTransfer);
            pnlTransfer.BringToFront();

            qrTimer.Interval = 2000;
            qrTimer.Tick += (s, e) => ShowNextQr();

            Controls.Add(body);
            Controls.Add(footer);
            Controls.Add(header);

            AcceptButton = btnCalc;
            SetResultVisual(null, "");
            LoadHistory();
            UpdateHistoryDisplay();
            Shown += (s, e) => txtWork.Focus();
        }

        private Label CreateFieldLabel(string text) => new Label { Text = text, Font = new Font("Times New Roman", 9.5f), ForeColor = Color.FromArgb(51, 65, 85), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0) };

        private Panel CreateInputPanel(TextBox textBox, string placeholder)
        {
            var panel = new InputBoxPanel(textBox) { Dock = DockStyle.Fill, Margin = new Padding(0, 5, 0, 5) };
            textBox.PlaceholderText = placeholder;
            return panel;
        }

        private void SetResultVisual(bool? accepted, string phrase)
        {
            if (accepted == true) { pnlResult.BackColor = Color.FromArgb(220, 252, 231); _resultAccent = Color.FromArgb(22, 163, 74); lblResult.ForeColor = Color.FromArgb(22, 101, 52); }
            else if (accepted == false) { pnlResult.BackColor = Color.FromArgb(254, 226, 226); _resultAccent = Color.FromArgb(220, 38, 38); lblResult.ForeColor = Color.FromArgb(153, 27, 27); }
            else { pnlResult.BackColor = Color.FromArgb(241, 245, 249); _resultAccent = Color.FromArgb(148, 163, 184); lblResult.ForeColor = Color.FromArgb(100, 116, 139); }
            lblResult.Text = phrase ?? "";
            pnlResult.Invalidate();
        }

        private void OnCalculate()
        {
            CalcResult result = SmetyCalculator.Process(txtWork.Text.Trim(), txtVolume.Text.Trim(), txtNote.Text.Trim(), txtEmployee.Text.Trim());
            SetResultVisual(result.Accepted, result.Phrase);
            if (result.Accepted)
            {
                _history.Add(result.HistoryLine);
                UpdateHistoryDisplay();
            }
        }

        private void ClearHistory()
        {
            _history.Clear();
            UpdateHistoryDisplay();
            try { if (File.Exists(HistoryPath)) File.WriteAllText(HistoryPath, "", Encoding.UTF8); } catch { }
            SmetyCalculator.WriteClearInfo(txtEmployee.Text.Trim());
            SetResultVisual(null, "");
        }

        private void LoadHistory()
        {
            _history.Clear();
            try
            {
                if (File.Exists(HistoryPath))
                    foreach (string line in File.ReadAllLines(HistoryPath, Encoding.UTF8))
                        if (!string.IsNullOrWhiteSpace(line)) _history.Add(line);
            }
            catch { }
        }

        private void UpdateHistoryDisplay()
        {
            if (_history.Count == 0) { txtHistory.Text = "История пуста"; txtHistory.ForeColor = Color.FromArgb(100, 116, 139); }
            else
            {
                txtHistory.Text = string.Join(Environment.NewLine, _history);
                txtHistory.ForeColor = Color.FromArgb(15, 23, 42);
                txtHistory.SelectionStart = txtHistory.Text.Length;
                txtHistory.ScrollToCaret();
            }
        }

        private void StartTransfer()
        {
            _qrChunks.Clear();
            //Собираем записи истории и журнала
            try
            {
                if (File.Exists(HistoryPath))
                    foreach (var l in File.ReadAllLines(HistoryPath, Encoding.UTF8))
                        if (!string.IsNullOrWhiteSpace(l)) _qrChunks.Add("H:" + l);
                if (File.Exists(JournalPath))
                    foreach (var l in File.ReadAllLines(JournalPath, Encoding.UTF8))
                        if (!string.IsNullOrWhiteSpace(l)) _qrChunks.Add("J:" + l);
            }
            catch { }

            if (_qrChunks.Count == 0)
                _qrChunks.Add("H:(нет записей истории)");

            _qrIndex = 0;
            pnlTransfer.Visible = true;
            ShowNextQr();
            qrTimer.Start();
        }

        private void StopTransfer()
        {
            qrTimer.Stop();
            pnlTransfer.Visible = false;
        }

        private void ShowNextQr()
        {
            int total = _qrChunks.Count;
            //0 = start, 1..total = chunks, total+1 = end
            string payload;
            string caption;

            if (_qrIndex == 0)
            {
                payload = $"START|{total}";
                caption = "Начало";
            }
            else if (_qrIndex <= total)
            {
                payload = $"CHUNK|{_qrIndex}|{total}|{_qrChunks[_qrIndex - 1]}";
                caption = $"Кусок {_qrIndex} из {total}";
            }
            else
            {
                payload = $"END|{total}";
                caption = "Конец";
            }

            lblQrCaption.Text = caption;

            using var gen = new QRCodeGenerator();
            using var data = gen.CreateQrCode(payload, QRCodeGenerator.ECCLevel.M);
            using var qr = new PngByteQRCode(data);
            byte[] bytes = qr.GetGraphic(10);
            using var ms = new MemoryStream(bytes);
            picQr.Image?.Dispose();
            picQr.Image = Image.FromStream(ms);

            _qrIndex++;
            if (_qrIndex > total + 1) _qrIndex = 0;
        }
    }

    public class RoundedButton : Button
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public int CornerRadius { get; set; } = 8;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public Color NormalColor { get; set; } = Color.FromArgb(37, 99, 235);
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public Color HoverColor { get; set; } = Color.FromArgb(29, 78, 216);
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public Color PressedColor { get; set; } = Color.FromArgb(30, 64, 175);
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public Color BorderColor { get; set; } = Color.Transparent;
        private bool _hover, _pressed;
        public RoundedButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; BackColor = Color.Transparent; Cursor = Cursors.Hand;
            Font = new Font("Times New Roman", 9.5f, FontStyle.Bold); ForeColor = Color.White; Margin = new Padding(0);
        }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs mevent) { _pressed = true; Invalidate(); base.OnMouseDown(mevent); }
        protected override void OnMouseUp(MouseEventArgs mevent) { _pressed = false; Invalidate(); base.OnMouseUp(mevent); }
        protected override void OnPaint(PaintEventArgs pevent)
        {
            var g = pevent.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Parent?.BackColor ?? Color.White);
            Color bg = _pressed ? PressedColor : (_hover ? HoverColor : NormalColor);
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using var path = CreateRoundedPath(rect, CornerRadius);
            using var brush = new SolidBrush(bg); g.FillPath(brush, path);
            if (BorderColor != Color.Transparent) { using var pen = new Pen(BorderColor, 1.2f); g.DrawPath(pen, path); }
            TextRenderer.DrawText(g, Text, Font, rect, ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        private static GraphicsPath CreateRoundedPath(Rectangle rect, int radius)
        {
            var path = new GraphicsPath(); int d = Math.Min(radius * 2, Math.Min(rect.Width, rect.Height));
            path.AddArc(rect.X, rect.Y, d, d, 180, 90); path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90); path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure(); return path;
        }
    }

    public class InputBoxPanel : Panel
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public Color BorderColor { get; set; } = Color.FromArgb(203, 213, 225);
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public Color FocusColor { get; set; } = Color.FromArgb(37, 99, 235);
        private readonly TextBox _textBox; private bool _focused;
        public InputBoxPanel(TextBox textBox)
        {
            _textBox = textBox; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White; Padding = new Padding(10, 5, 10, 5);
            _textBox.BorderStyle = BorderStyle.None; _textBox.BackColor = Color.White; _textBox.Font = new Font("Times New Roman", 10f); _textBox.Dock = DockStyle.Fill;
            _textBox.Enter += (s, e) => { _focused = true; Invalidate(); };
            _textBox.Leave += (s, e) => { _focused = false; Invalidate(); };
            Controls.Add(_textBox);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(_focused ? FocusColor : BorderColor, _focused ? 1.5f : 1f);
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using var path = CreateRoundedPath(rect, 6); e.Graphics.DrawPath(pen, path);
        }
        private static GraphicsPath CreateRoundedPath(Rectangle rect, int radius)
        {
            var path = new GraphicsPath(); int d = Math.Min(radius * 2, Math.Min(rect.Width, rect.Height));
            path.AddArc(rect.X, rect.Y, d, d, 180, 90); path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90); path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure(); return path;
        }
    }

    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}