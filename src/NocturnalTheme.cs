using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Identidade visual compartilhada por todas as janelas do Nocturnal.
// WinForms não tem tema escuro nativo consistente: controles como abas,
// progresso e botões precisam ser desenhados/ajustados explicitamente para
// não aparecerem blocos claros do Windows no meio da interface.
public static class NocturnalTheme
{
 public static readonly Color Background = Color.FromArgb(24, 26, 34);
 public static readonly Color Surface = Color.FromArgb(33, 36, 47);
 public static readonly Color SurfaceRaised = Color.FromArgb(40, 44, 57);
 public static readonly Color SurfaceHover = Color.FromArgb(50, 55, 70);
 public static readonly Color Input = Color.FromArgb(18, 20, 27);
 public static readonly Color Border = Color.FromArgb(62, 68, 86);
 public static readonly Color Text = Color.FromArgb(242, 245, 248);
 public static readonly Color Muted = Color.FromArgb(178, 187, 201);
 public static readonly Color Accent = Color.FromArgb(94, 211, 190);
 public static readonly Color AccentDark = Color.FromArgb(22, 112, 101);
 public static readonly Color AccentPressed = Color.FromArgb(16, 88, 80);
 public static readonly Color Violet = Color.FromArgb(139, 124, 246);
 public static readonly Color Success = Color.FromArgb(105, 219, 169);
 public static readonly Color Warning = Color.FromArgb(250, 199, 102);
 public static readonly Color Danger = Color.FromArgb(255, 128, 128);
 public static readonly Color Selection = Color.FromArgb(46, 64, 84);
 public static readonly Color Track = Color.FromArgb(78, 86, 106);

 [DllImport("dwmapi.dll")]
 static extern int DwmSetWindowAttribute(IntPtr handle, int attribute, ref int value, int size);

 public static void Apply(Control root)
 {
  if (root == null) return;
  Form form = root as Form;
  if (form != null)
  {
   AppBrand.Apply(form);
   form.AutoScaleMode = AutoScaleMode.Dpi;
   form.BackColor = Background;
   form.ForeColor = Text;
   form.Font = new Font("Segoe UI", 9.5F);
   form.HandleCreated += delegate { DarkTitleBar(form); };
   if (form.IsHandleCreated) DarkTitleBar(form);
  }
  Style(root);
 }

 static void DarkTitleBar(Form form)
 {
  try
  {
   int enabled = 1;
   // 20 = DWMWA_USE_IMMERSIVE_DARK_MODE nas versões atuais; 19 era usado
   // em builds antigos do Windows 10. Falhar aqui só mantém a barra padrão.
   if (DwmSetWindowAttribute(form.Handle, 20, ref enabled, 4) != 0)
    DwmSetWindowAttribute(form.Handle, 19, ref enabled, 4);
  }
  catch { }
 }

 public static void Style(Control control)
 {
  if (control == null) return;

  if (control is Form || control is UserControl || control is TabPage)
  {
   control.BackColor = Background;
   control.ForeColor = Text;
  }
  else if (control is Panel || control is TableLayoutPanel || control is FlowLayoutPanel || control is SplitContainer)
  {
   // Painéis de prévia de vídeo continuam pretos; os demais seguem a superfície.
   if (control.BackColor != Color.Black) control.BackColor = Surface;
   control.ForeColor = Text;
  }
  else if (control is Label)
  {
   if (((Label)control).BorderStyle == BorderStyle.None) control.BackColor = Color.Transparent;
   if (control.ForeColor == SystemColors.ControlText || control.ForeColor == Color.Black)
    control.ForeColor = Text;
  }
  else if (control is TextBox)
  {
   TextBox box = (TextBox)control;
   box.BackColor = Input;
   box.ForeColor = Text;
   box.BorderStyle = BorderStyle.FixedSingle;
  }
  else if (control is ComboBox)
  {
   ComboBox combo = (ComboBox)control;
   combo.BackColor = Input;
   combo.ForeColor = Text;
   combo.FlatStyle = FlatStyle.Flat;
  }
  else if (control is NumericUpDown)
  {
   NumericUpDown number = (NumericUpDown)control;
   number.BackColor = Input;
   number.ForeColor = Text;
   number.BorderStyle = BorderStyle.FixedSingle;
  }
  else if (control is CheckBox)
  {
   CheckBox check = (CheckBox)control;
   check.BackColor = Color.Transparent;
   check.ForeColor = Text;
   check.FlatStyle = FlatStyle.Flat;
   check.FlatAppearance.BorderColor = Border;
   check.FlatAppearance.CheckedBackColor = AccentDark;
  }
  else if (control is Button)
  {
   StyleButton((Button)control, (control.Tag as string) == "primary");
  }
  else if (control is TrackBar)
  {
   control.BackColor = Surface;
   control.ForeColor = Accent;
  }
  else if (control is TreeView)
  {
   TreeView tree = (TreeView)control;
   tree.BackColor = Color.FromArgb(20, 22, 30);
   tree.ForeColor = Text;
   tree.BorderStyle = BorderStyle.None;
   tree.LineColor = Border;
  }
  else if (control is DataGridView)
  {
   StyleGrid((DataGridView)control);
  }
  else if (control is TabControl)
  {
   control.BackColor = Background;
   control.ForeColor = Text;
  }
  else
  {
   control.ForeColor = Text;
  }

  if (control.Font == null || control.Font.Name == "Microsoft Sans Serif")
   control.Font = new Font("Segoe UI", 9.5F);

  foreach (Control child in control.Controls) Style(child);
 }

 public static void StyleButton(Button button, bool primary)
 {
  if (button == null) return;
  button.Tag = primary ? "primary" : "secondary";
  button.FlatStyle = FlatStyle.Flat;
  button.UseVisualStyleBackColor = false;
  button.Cursor = Cursors.Hand;
  button.Font = new Font("Segoe UI", 9.5F, primary ? FontStyle.Bold : FontStyle.Regular);
  button.BackColor = primary ? AccentDark : SurfaceRaised;
  button.ForeColor = primary ? Color.White : Text;
  button.FlatAppearance.BorderSize = 1;
  button.FlatAppearance.BorderColor = primary ? Accent : Border;
  button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(28, 132, 119) : SurfaceHover;
  button.FlatAppearance.MouseDownBackColor = primary ? AccentPressed : Selection;
  if (button.Height < 32) button.Height = 32;
 }

 public static Button CreateButton(string text, int x, int y, int width, bool primary)
 {
  Button button = new Button { Text = text, Left = x, Top = y, Width = width, Height = 34, Tag = primary ? "primary" : "secondary" };
  StyleButton(button, primary);
  return button;
 }

 public static void StyleGrid(DataGridView grid)
 {
  if (grid == null) return;
  grid.BackgroundColor = Surface;
  grid.GridColor = Border;
  grid.BorderStyle = BorderStyle.None;
  grid.EnableHeadersVisualStyles = false;
  grid.RowHeadersVisible = false;
  grid.DefaultCellStyle.BackColor = Surface;
  grid.DefaultCellStyle.ForeColor = Text;
  grid.DefaultCellStyle.SelectionBackColor = Selection;
  grid.DefaultCellStyle.SelectionForeColor = Color.White;
  grid.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
  grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(38, 42, 54);
  grid.AlternatingRowsDefaultCellStyle.ForeColor = Text;
  grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = Selection;
  grid.AlternatingRowsDefaultCellStyle.SelectionForeColor = Color.White;
  grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(18, 20, 27);
  grid.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
  grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
  grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
  grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(18, 20, 27);
  grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Muted;
 }

 public static Color StatusColor(string status)
 {
  string value = (status ?? "").ToLowerInvariant();
  if (value.Contains("conclu")) return Success;
  if (value.Contains("erro") || value.Contains("falha")) return Danger;
  if (value.Contains("paus") || value.Contains("fila") || value.Contains("aguard")) return Warning;
  if (value.Contains("baix") || value.Contains("conect") || value.Contains("mídia") || value.Contains("midia")) return Accent;
  return Muted;
 }

 public static void RoundedRectangle(Graphics graphics, Rectangle bounds, int radius, Color fill, Color border)
 {
  if (bounds.Width <= 0 || bounds.Height <= 0) return;
  using (GraphicsPath path = RoundedPath(bounds, radius))
  {
   using (SolidBrush brush = new SolidBrush(fill)) graphics.FillPath(brush, path);
   using (Pen pen = new Pen(border)) graphics.DrawPath(pen, path);
  }
 }

 static GraphicsPath RoundedPath(Rectangle bounds, int radius)
 {
  int diameter = Math.Max(2, radius * 2);
  GraphicsPath path = new GraphicsPath();
  path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
  path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
  path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
  path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
  path.CloseFigure();
  return path;
 }
}

// Abas desenhadas manualmente: o TabControl padrão mantém faixa clara mesmo
// quando BackColor/ForeColor são alterados.
public class DarkTabControl : TabControl
{
 public DarkTabControl()
 {
  // UserPaint é o que elimina a faixa branca: sem ele o Windows desenha o
  // fundo da área das abas com o tema claro, ignorando BackColor/OnPaint.
  SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
           ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
  DrawMode = TabDrawMode.OwnerDrawFixed;
  SizeMode = TabSizeMode.Fixed;
  ItemSize = new Size(150, 34);
  Padding = new Point(16, 7);
  BackColor = NocturnalTheme.Background;
  ForeColor = NocturnalTheme.Text;
  Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
 }

 protected override void OnSelectedIndexChanged(EventArgs e)
 {
  base.OnSelectedIndexChanged(e);
  Invalidate();
 }

 protected override void OnPaint(PaintEventArgs e)
 {
  e.Graphics.Clear(NocturnalTheme.Background);
  e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
  Rectangle page = DisplayRectangle;
  page.Inflate(3, 3);
  using (SolidBrush brush = new SolidBrush(NocturnalTheme.Background))
   e.Graphics.FillRectangle(brush, page);
  using (Pen pen = new Pen(NocturnalTheme.Border))
   e.Graphics.DrawRectangle(pen, page.X, page.Y, Math.Max(1, page.Width - 1), Math.Max(1, page.Height - 1));
  for (int i = 0; i < TabPages.Count; i++) DrawTab(e.Graphics, i);
 }

 void DrawTab(Graphics graphics, int index)
 {
  bool selected = index == SelectedIndex;
  Rectangle bounds = GetTabRect(index);
  bounds.Inflate(-2, -2);
  NocturnalTheme.RoundedRectangle(
   graphics,
   bounds,
   7,
   selected ? NocturnalTheme.AccentDark : NocturnalTheme.SurfaceRaised,
   selected ? NocturnalTheme.Accent : NocturnalTheme.Border);
  TextRenderer.DrawText(
   graphics,
   TabPages[index].Text,
   Font,
   bounds,
   selected ? Color.White : NocturnalTheme.Muted,
   TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
 }
}

// Progresso desenhado manualmente para manter trilha escura e preenchimento
// no acento do Nocturnal, inclusive no modo marquee das ferramentas.
public class DarkProgressBar : ProgressBar
{
 readonly Timer marqueeTimer = new Timer();
 int marqueeOffset;

 public DarkProgressBar()
 {
  SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
           ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
  BackColor = NocturnalTheme.Input;
  ForeColor = NocturnalTheme.Accent;
  Minimum = 0;
  Maximum = 100;
  marqueeTimer.Interval = 45;
  marqueeTimer.Tick += delegate
  {
   marqueeOffset = (marqueeOffset + 8) % Math.Max(1, Width + 90);
   Invalidate();
  };
 }

 protected override void OnHandleCreated(EventArgs e)
 {
  base.OnHandleCreated(e);
  UpdateMarquee();
 }

 protected override void OnVisibleChanged(EventArgs e)
 {
  base.OnVisibleChanged(e);
  UpdateMarquee();
 }

 void UpdateMarquee()
 {
  if (Style == ProgressBarStyle.Marquee && Visible && IsHandleCreated) marqueeTimer.Start();
  else marqueeTimer.Stop();
 }

 public new ProgressBarStyle Style
 {
  get { return base.Style; }
  set { base.Style = value; UpdateMarquee(); Invalidate(); }
 }

 public new int Value
 {
  get { return base.Value; }
  set { base.Value = Math.Max(Minimum, Math.Min(Maximum, value)); Invalidate(); }
 }

 protected override void OnPaint(PaintEventArgs e)
 {
  e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
  Rectangle bounds = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
  NocturnalTheme.RoundedRectangle(e.Graphics, bounds, Math.Min(7, bounds.Height / 2),
   NocturnalTheme.Track, NocturnalTheme.Border);

  Rectangle fill = Rectangle.Inflate(bounds, -2, -2);
  if (fill.Width <= 0 || fill.Height <= 0) return;
  e.Graphics.SetClip(fill);
  if (Style == ProgressBarStyle.Marquee)
  {
   int segment = Math.Max(45, fill.Width / 4);
   int x = fill.Left - segment + marqueeOffset;
   using (LinearGradientBrush brush = new LinearGradientBrush(
    new Rectangle(x, fill.Top, segment, fill.Height),
    Color.Transparent, NocturnalTheme.Accent, LinearGradientMode.Horizontal))
    e.Graphics.FillRectangle(brush, x, fill.Top, segment, fill.Height);
  }
  else
  {
   double ratio = Maximum <= Minimum ? 0 : (double)(Value - Minimum) / (Maximum - Minimum);
   int width = (int)Math.Round(fill.Width * Math.Max(0, Math.Min(1, ratio)));
   if (width > 0)
    using (LinearGradientBrush brush = new LinearGradientBrush(
     new Rectangle(fill.Left, fill.Top, Math.Max(1, width), fill.Height),
     NocturnalTheme.Violet, NocturnalTheme.Accent, LinearGradientMode.Horizontal))
     e.Graphics.FillRectangle(brush, fill.Left, fill.Top, width, fill.Height);
  }
  e.Graphics.ResetClip();
 }

 protected override void Dispose(bool disposing)
 {
  if (disposing) marqueeTimer.Dispose();
  base.Dispose(disposing);
 }
}
