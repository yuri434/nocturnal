using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

public class DarkColors:ProfessionalColorTable {
 static Color C(int r,int g,int b){return Color.FromArgb(r,g,b);}
 public override Color ToolStripDropDownBackground{get{return C(40,44,57);}}
 public override Color ImageMarginGradientBegin{get{return C(40,44,57);}}
 public override Color ImageMarginGradientMiddle{get{return ImageMarginGradientBegin;}}
 public override Color ImageMarginGradientEnd{get{return ImageMarginGradientBegin;}}
 public override Color MenuBorder{get{return C(58,63,78);}}
 public override Color MenuItemSelected{get{return C(52,57,70);}}
 public override Color MenuItemSelectedGradientBegin{get{return MenuItemSelected;}}
 public override Color MenuItemSelectedGradientEnd{get{return MenuItemSelected;}}
 public override Color MenuItemPressedGradientBegin{get{return C(43,47,59);}}
 public override Color MenuItemPressedGradientEnd{get{return MenuItemPressedGradientBegin;}}
 public override Color MenuItemBorder{get{return C(94,178,164);}}
 public override Color MenuStripGradientBegin{get{return C(24,26,34);}}
 public override Color MenuStripGradientEnd{get{return C(24,26,34);}}
 public override Color ToolStripGradientBegin{get{return C(33,36,47);}}
 public override Color ToolStripGradientMiddle{get{return C(40,44,57);}}
 public override Color ToolStripGradientEnd{get{return C(24,26,34);}}
 public override Color ToolStripBorder{get{return C(52,56,68);}}
 public override Color ButtonSelectedGradientBegin{get{return C(66,74,94);}}
 public override Color ButtonSelectedGradientMiddle{get{return C(58,65,82);}}
 public override Color ButtonSelectedGradientEnd{get{return C(58,65,82);}}
 public override Color ButtonSelectedBorder{get{return C(94,178,164);}}
 public override Color ButtonPressedGradientBegin{get{return C(38,92,110);}}
 public override Color ButtonPressedGradientMiddle{get{return C(38,92,110);}}
 public override Color ButtonPressedGradientEnd{get{return C(34,82,98);}}
 public override Color ButtonPressedBorder{get{return C(126,203,188);}}
 public override Color SeparatorDark{get{return C(58,63,78);}}
 public override Color SeparatorLight{get{return C(33,36,47);}}
 public override Color StatusStripGradientBegin{get{return C(33,36,47);}}
 public override Color StatusStripGradientEnd{get{return C(33,36,47);}}
}
public class ClassicGrid:DataGridView{
 public ClassicGrid(){DoubleBuffered=true;}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);int y=ColumnHeadersHeight+1;foreach(DataGridViewRow r in Rows)if(r.Visible){Rectangle rect=GetRowDisplayRectangle(r.Index,false);if(rect.Height>0)y=Math.Max(y,rect.Bottom);}int bottom=ClientSize.Height-(HorizontalScrollBar.Visible?HorizontalScrollBar.Height:0);using(var pen=new Pen(GridColor)){for(int line=y;line<bottom;line+=RowTemplate.Height)e.Graphics.DrawLine(pen,0,line,ClientSize.Width,line);foreach(DataGridViewColumn c in Columns){Rectangle r=GetColumnDisplayRectangle(c.Index,false);if(r.Width>0)e.Graphics.DrawLine(pen,r.Right-1,y,r.Right-1,bottom);}}bool any=false;foreach(DataGridViewRow r in Rows)if(r.Visible){any=true;break;}if(!any&&ClientSize.Height>ColumnHeadersHeight+80){var area=new Rectangle(0,ColumnHeadersHeight,ClientSize.Width,ClientSize.Height-ColumnHeadersHeight);using(var big=new Font("Segoe UI",14,FontStyle.Bold))TextRenderer.DrawText(e.Graphics,"Nenhum download aqui ainda",big,new Rectangle(area.X,area.Y+area.Height/2-44,area.Width,30),NocturnalTheme.Muted,TextFormatFlags.HorizontalCenter);using(var small=new Font("Segoe UI",10))TextRenderer.DrawText(e.Graphics,"Clique em Adicionar ou cole um link para começar.",small,new Rectangle(area.X,area.Y+area.Height/2-10,area.Width,24),NocturnalTheme.Muted,TextFormatFlags.HorizontalCenter);}}
 protected override void OnCellPainting(DataGridViewCellPaintingEventArgs e){
  if(e.RowIndex<0||e.ColumnIndex!=2){base.OnCellPainting(e);return;}
  e.PaintBackground(e.CellBounds,true);
  string text=Convert.ToString(e.FormattedValue)??"—";
  double percent;
  if(text=="Completo")percent=100;
  else if(!double.TryParse(text.Replace("%","").Trim(),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out percent))percent=0;
  percent=Math.Max(0,Math.Min(100,percent));
  Rectangle track=new Rectangle(e.CellBounds.Left+8,e.CellBounds.Bottom-12,Math.Max(10,e.CellBounds.Width-16),7);
  e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
  NocturnalTheme.RoundedRectangle(e.Graphics,track,3,NocturnalTheme.Track,NocturnalTheme.Border);
  int fill=(int)Math.Round((track.Width-2)*percent/100.0);
  if(fill>0)using(var brush=new LinearGradientBrush(new Rectangle(track.Left+1,track.Top+1,Math.Max(1,fill),Math.Max(1,track.Height-2)),NocturnalTheme.Violet,NocturnalTheme.Accent,LinearGradientMode.Horizontal))e.Graphics.FillRectangle(brush,track.Left+1,track.Top+1,fill,track.Height-2);
  Rectangle label=new Rectangle(e.CellBounds.Left+6,e.CellBounds.Top+2,e.CellBounds.Width-12,e.CellBounds.Height-13);
  TextRenderer.DrawText(e.Graphics,text,e.CellStyle.Font,label,e.CellStyle.ForeColor,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
  e.Handled=true;
 }
}
public class MainForm:Form {
 readonly Dictionary<Job,TransferWindow> progressWindows=new Dictionary<Job,TransferWindow>();readonly List<Job> jobs=new List<Job>();readonly Dictionary<Job,DataGridViewRow> rows=new Dictionary<Job,DataGridViewRow>();readonly Dictionary<Job,long> sampled=new Dictionary<Job,long>();readonly Dictionary<Job,double> rates=new Dictionary<Job,double>();readonly List<Task> transfers=new List<Task>();
 readonly ClassicGrid grid=new ClassicGrid();readonly TreeView tree=new TreeView();readonly ToolStrip strip=new ToolStrip();readonly ToolStripStatusLabel status=new ToolStripStatusLabel();readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();readonly Stopwatch watch=Stopwatch.StartNew();
 readonly string state=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Nocturnal","queue.json");
 string root=CategoryFolders.LoadRoot(),filter="Todos os downloads";int maximum=QueueOptions.LoadMaximum(),ticks;bool stopped,closing,allowClose,adding,preview;string initial;
 ToolStripButton startButton,pauseButton,removeButton,detailsButton,updateButton;bool checkingUpdate;
 public const string CurrentVersion="0.33";
 static readonly Color Accent=NocturnalTheme.Accent;static readonly Font GridBoldFont=new Font("Segoe UI",9.5F,FontStyle.Bold);ConverterWindow converterWindow;TabControl workspaceTabs;TabPage clipTab;VideoClipPanel clipPanel;
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int v,int n);
 public MainForm(string url):this(url,false){}
 public MainForm(string url,bool isPreview){preview=isPreview;initial=url;Text="Nocturnal "+CurrentVersion+" — Baixar, clipar e converter";ClientSize=new Size(1120,650);MinimumSize=new Size(1020,560);StartPosition=FormStartPosition.CenterScreen;NocturnalTheme.Apply(this);
  var menu=new MenuStrip{Dock=DockStyle.Top,BackColor=BackColor,ForeColor=ForeColor,Padding=new Padding(8,3,0,3),Renderer=new ToolStripProfessionalRenderer(new DarkColors())};
  var tasks=new ToolStripMenuItem("Tarefas");tasks.DropDownItems.Add(Item("Adicionar novo download…",()=>AddDialog(null),Keys.Control|Keys.N));tasks.DropDownItems.Add(Item("Abrir pasta de downloads",()=>OpenRoot(),Keys.None));tasks.DropDownItems.Add(new ToolStripSeparator());tasks.DropDownItems.Add(Item("Sair",()=>Close(),Keys.Alt|Keys.F4));menu.Items.Add(tasks);
  var downloads=new ToolStripMenuItem("Downloads");downloads.DropDownItems.Add(Item("Iniciar selecionado",()=>StartSelected(),Keys.Control|Keys.R));downloads.DropDownItems.Add(Item("Pausar selecionado",()=>PauseSelected(),Keys.Control|Keys.P));downloads.DropDownItems.Add(Item("Progresso",()=>Details(),Keys.None));downloads.DropDownItems.Add(new ToolStripSeparator());downloads.DropDownItems.Add(Item("Iniciar fila",()=>StartQueue(),Keys.None));downloads.DropDownItems.Add(Item("Parar fila",()=>StopQueue(),Keys.None));downloads.DropDownItems.Add(Item("Excluir da lista",()=>RemoveSelected(),Keys.Delete));menu.Items.Add(downloads);
  var view=new ToolStripMenuItem("Visualizar");view.DropDownItems.Add(Item("Todos os downloads",()=>SelectFilter("Todos os downloads"),Keys.None));view.DropDownItems.Add(Item("Incompletos",()=>SelectFilter("Incompletos"),Keys.None));view.DropDownItems.Add(Item("Completos",()=>SelectFilter("Completos"),Keys.None));menu.Items.Add(view);var toolsMenu=new ToolStripMenuItem("Ferramentas");toolsMenu.DropDownItems.Add(Item("Converter vídeo e áudio…",()=>OpenConverter(),Keys.Control|Keys.K));toolsMenu.DropDownItems.Add(Item("Recortar vídeo local…",()=>OpenClip(),Keys.Control|Keys.Shift|Keys.K));toolsMenu.DropDownItems.Add(new ToolStripSeparator());toolsMenu.DropDownItems.Add(Item("Baixar/atualizar ferramentas…",()=>MediaTools.ShowManager(this),Keys.None));menu.Items.Add(toolsMenu);
  var options=new ToolStripMenuItem("Opções");options.DropDownItems.Add(Item("Fila e downloads simultâneos…",()=>Options(),Keys.None));options.DropDownItems.Add(Item("Pasta de destino…",()=>ChooseRoot(),Keys.None));options.DropDownItems.Add(new ToolStripSeparator());options.DropDownItems.Add(Item("Baixar/atualizar ferramentas…",()=>MediaTools.ShowManager(this),Keys.None));options.DropDownItems.Add(Item("Verificar atualizações…",()=>CheckForUpdates(),Keys.None));menu.Items.Add(options);menu.Items.Add(Item("Ajuda",()=>MessageBox.Show(this,"Nocturnal "+CurrentVersion+"\n\nCtrl+N: novo download\nDuplo clique: progresso e limite de velocidade\nMP3 e resolução: janela Adicionar\nBotão Atualizar: verifica se há versão nova no GitHub\n\nNovos downloads são separados por tipo em subpastas.\nA extensão Firefox continua usando nocturnal://.\nSem animações, banners ou fontes externas.","Ajuda"),Keys.F1));MainMenuStrip=menu;
  var header=new TableLayoutPanel{Dock=DockStyle.Top,Height=68,BackColor=NocturnalTheme.Surface,Padding=new Padding(14,8,14,8),ColumnCount=3,RowCount=1};header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,54));header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
  var logoBox=new PictureBox{Image=AppBrand.LogoBitmap(),SizeMode=PictureBoxSizeMode.Zoom,Width=48,Height=48,Margin=new Padding(0,2,10,2)};header.Controls.Add(logoBox,0,0);
  var titleBox=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty};titleBox.RowStyles.Add(new RowStyle(SizeType.Absolute,30));titleBox.RowStyles.Add(new RowStyle(SizeType.Absolute,20));titleBox.Controls.Add(new Label{Text="Nocturnal",Font=new Font("Segoe UI",18,FontStyle.Bold),ForeColor=NocturnalTheme.Text,AutoSize=true,Margin=Padding.Empty},0,0);titleBox.Controls.Add(new Label{Text="Baixar, clipar e converter sem complicação",Font=new Font("Segoe UI",9.5F),ForeColor=NocturnalTheme.Muted,AutoSize=true,Margin=Padding.Empty},0,1);header.Controls.Add(titleBox,1,0);
  var versionLabel=new Label{Text="v"+CurrentVersion,Font=new Font("Segoe UI",10,FontStyle.Bold),ForeColor=NocturnalTheme.Accent,BackColor=NocturnalTheme.Input,BorderStyle=BorderStyle.FixedSingle,TextAlign=ContentAlignment.MiddleCenter,Width=64,Height=30,Anchor=AnchorStyles.Right,Margin=new Padding(0,10,0,10)};header.Controls.Add(versionLabel,2,0);
  strip.Dock=DockStyle.Top;strip.GripStyle=ToolStripGripStyle.Hidden;strip.AutoSize=false;strip.Height=94;strip.BackColor=NocturnalTheme.Background;strip.ForeColor=ForeColor;strip.Font=new Font("Segoe UI",9);strip.Renderer=new ToolStripProfessionalRenderer(new DarkColors());strip.ImageScalingSize=new Size(34,34);strip.Padding=new Padding(10,6,10,6);
  var addButton=ActionButton("Adicionar",0,()=>AddDialog(null));addButton.Width=92;addButton.BackColor=NocturnalTheme.AccentDark;addButton.ForeColor=Color.White;addButton.Font=new Font("Segoe UI",10,FontStyle.Bold);addButton.ToolTipText="Adicionar novo download (Ctrl+N)";startButton=ActionButton("Iniciar",1,()=>StartSelected());pauseButton=ActionButton("Parar",2,()=>PauseSelected());ActionButton("Parar todos",3,()=>StopQueue());strip.Items.Add(Sep());removeButton=ActionButton("Excluir",4,()=>RemoveSelected());detailsButton=ActionButton("Progresso",5,()=>Details());strip.Items.Add(Sep());ActionButton("Opções",6,()=>Options());ActionButton("Iniciar fila",7,()=>StartQueue());ActionButton("Parar fila",8,()=>StopQueue());ActionButton("Abrir pasta",9,()=>OpenSelected());ActionButton("Converter",10,()=>OpenConverter());strip.Items.Add(Sep());updateButton=ActionButton("Atualizar",11,()=>CheckForUpdates());updateButton.Width=82;updateButton.BackColor=NocturnalTheme.SurfaceRaised;updateButton.ForeColor=Accent;updateButton.Font=new Font("Segoe UI",9.5F,FontStyle.Bold);updateButton.ToolTipText="Verificar se há uma versão nova do Nocturnal";
  // SplitContainer nasce com ~150px de largura: definir Panel2MinSize grande
  // antes de dar tamanho real ao controle estoura SplitterDistance e derruba
  // a abertura. Tamanho primeiro, mínimos seguros depois, distância por último.
  var split=new SplitContainer{Dock=DockStyle.Fill,SplitterWidth=8,BackColor=NocturnalTheme.Background,FixedPanel=FixedPanel.Panel1};
  split.Size=new Size(1120,420);split.Panel1MinSize=160;split.Panel2MinSize=480;split.SplitterDistance=205;split.Panel1.BackColor=NocturnalTheme.Surface;split.Panel2.BackColor=NocturnalTheme.Surface;split.Panel1.Padding=new Padding(10);split.Panel2.Padding=new Padding(10);tree.Dock=DockStyle.Fill;tree.BackColor=Color.FromArgb(20,22,30);tree.ForeColor=ForeColor;tree.Font=new Font("Segoe UI",9.5F);tree.BorderStyle=BorderStyle.None;tree.HideSelection=false;tree.FullRowSelect=true;tree.ItemHeight=34;tree.Indent=18;tree.ShowLines=false;tree.LineColor=NocturnalTheme.Border;tree.DrawMode=TreeViewDrawMode.OwnerDrawText;tree.DrawNode+=delegate(object sender,DrawTreeNodeEventArgs e){bool selected=(e.State&TreeNodeStates.Selected)!=0;Rectangle bounds=new Rectangle(0,e.Bounds.Top,tree.ClientSize.Width,e.Bounds.Height);using(var brush=new SolidBrush(selected?NocturnalTheme.Selection:tree.BackColor))e.Graphics.FillRectangle(brush,bounds);if(selected)using(var brush=new SolidBrush(NocturnalTheme.Accent))e.Graphics.FillRectangle(brush,0,bounds.Top,4,bounds.Height);TextRenderer.DrawText(e.Graphics,e.Node.Text,tree.Font,new Rectangle(e.Bounds.Left+8,e.Bounds.Top,Math.Max(10,bounds.Width-e.Bounds.Left-12),bounds.Height),selected?Color.White:NocturnalTheme.Text,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);};var all=tree.Nodes.Add("Todos os downloads");foreach(string name in new[]{"Compactados","Documentos","Música","Programas","Vídeos","Outros"})all.Nodes.Add(name);tree.Nodes.Add("Incompletos");tree.Nodes.Add("Completos");all.Expand();tree.SelectedNode=all;tree.AfterSelect+=delegate{filter=tree.SelectedNode.Text;RefreshRows();};split.Panel1.Controls.Add(tree);
  grid.Dock=DockStyle.Fill;NocturnalTheme.StyleGrid(grid);grid.ReadOnly=true;grid.AllowUserToAddRows=false;grid.AllowUserToDeleteRows=false;grid.AllowUserToResizeRows=false;grid.RowHeadersVisible=false;grid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;grid.MultiSelect=true;grid.RowTemplate.Height=36;grid.Font=new Font("Segoe UI",9.5F);grid.EnableHeadersVisualStyles=false;grid.BorderStyle=BorderStyle.None;grid.ColumnHeadersHeight=38;grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.None;
  string[] titles={"Nome do arquivo","Tamanho","Progresso","Tempo restante","Taxa de transferência","Estado","Tipo"};int[] widths={240,86,104,104,128,112,92};for(int i=0;i<titles.Length;i++){int n=grid.Columns.Add("col"+i,titles[i]);grid.Columns[n].Width=widths[i];grid.Columns[n].SortMode=DataGridViewColumnSortMode.NotSortable;}grid.Columns[0].AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;grid.Columns[0].MinimumWidth=150;
  grid.CellDoubleClick+=delegate(object sender,DataGridViewCellEventArgs e){if(e.RowIndex>=0)Safe(Details);};grid.SelectionChanged+=delegate{UpdateActions();};grid.CellMouseDown+=delegate(object sender,DataGridViewCellMouseEventArgs e){if(e.Button==MouseButtons.Right&&e.RowIndex>=0&&!grid.Rows[e.RowIndex].Selected){grid.ClearSelection();grid.Rows[e.RowIndex].Selected=true;grid.CurrentCell=grid.Rows[e.RowIndex].Cells[0];}};
  var context=new ContextMenuStrip{BackColor=NocturnalTheme.SurfaceRaised,ForeColor=ForeColor,Renderer=new ToolStripProfessionalRenderer(new DarkColors())};context.Items.Add(Item("Iniciar / continuar",()=>StartSelected(),Keys.None));context.Items.Add(Item("Pausar",()=>PauseSelected(),Keys.None));context.Items.Add(Item("Progresso e limite de velocidade",()=>Details(),Keys.None));context.Items.Add(Item("Abrir pasta",()=>OpenSelected(),Keys.None));context.Items.Add(Item("Converter arquivo…",()=>OpenConverter(),Keys.None));context.Items.Add(Item("Recortar arquivo…",()=>OpenClip(),Keys.None));context.Items.Add(Item("Excluir da lista",()=>RemoveSelected(),Keys.None));grid.ContextMenuStrip=context;split.Panel2.Controls.Add(grid);
  var bottom=new StatusStrip{BackColor=NocturnalTheme.Surface,ForeColor=NocturnalTheme.Text,Font=new Font("Segoe UI",9.5F),SizingGrip=false,Padding=new Padding(12,5,12,5),Renderer=new ToolStripProfessionalRenderer(new DarkColors())};status.Spring=true;status.TextAlign=ContentAlignment.MiddleLeft;status.ForeColor=NocturnalTheme.Text;bottom.Items.Add(status);bottom.Items.Add(new ToolStripStatusLabel("Nocturnal "+CurrentVersion){ForeColor=Accent,Font=new Font("Segoe UI",9.5F,FontStyle.Bold)});workspaceTabs=new DarkTabControl{Dock=DockStyle.Fill};workspaceTabs.ItemSize=new Size(170,36);var downloadTab=new TabPage("Downloads"){BackColor=BackColor,Font=new Font("Segoe UI",9),Padding=new Padding(0)};downloadTab.Controls.Add(split);clipTab=new TabPage("Recortar vídeo"){BackColor=BackColor,Font=new Font("Segoe UI",9)};workspaceTabs.TabPages.Add(downloadTab);workspaceTabs.TabPages.Add(clipTab);workspaceTabs.SelectedIndexChanged+=delegate{if(workspaceTabs.SelectedTab==clipTab)EnsureClip();else if(clipPanel!=null)clipPanel.PausePreview();};Controls.Add(workspaceTabs);Controls.Add(strip);Controls.Add(header);Controls.Add(menu);Controls.Add(bottom);NocturnalTheme.Style(this);header.BackColor=NocturnalTheme.Surface;strip.BackColor=NocturnalTheme.Background;
  if(!preview)LoadQueue();RefreshRows();timer.Interval=750;timer.Tick+=delegate{RefreshRows();Schedule();ReadIncoming();if(++ticks%8==0)Save();};if(!preview)timer.Start();Shown+=delegate{try{int dark=1;DwmSetWindowAttribute(Handle,20,ref dark,4);}catch{}if(!preview&&!string.IsNullOrEmpty(initial))BeginInvoke((Action)(()=>Safe(()=>AddDialog(initial))));};FormClosing+=HandleClosing;FormClosed+=delegate{timer.Dispose();foreach(ToolStripItem item in strip.Items)if(item.Image!=null)item.Image.Dispose();};
 }
 ToolStripMenuItem Item(string label,Action action,Keys keys){var item=new ToolStripMenuItem(label){ForeColor=ForeColor,ShortcutKeys=keys,Padding=new Padding(6,3,6,3)};item.Click+=delegate{Safe(action);};return item;}
 ToolStripSeparator Sep(){return new ToolStripSeparator{Margin=new Padding(4,8,4,8)};}
 ToolStripButton ActionButton(string label,int glyph,Action action){var b=new ToolStripButton(label){Image=Glyph(glyph),TextImageRelation=TextImageRelation.ImageAboveText,AutoSize=false,Size=new Size(72,80),Margin=new Padding(2,2,2,2),ForeColor=ForeColor,ToolTipText=label};b.Click+=delegate{Safe(action);};strip.Items.Add(b);return b;}
 static Bitmap Glyph(int id){var b=new Bitmap(32,32);using(var g=Graphics.FromImage(b)){g.SmoothingMode=SmoothingMode.AntiAlias;Color[] colors={Color.White,Color.FromArgb(196,204,218),Color.FromArgb(196,204,218),Color.FromArgb(196,204,218),Color.FromArgb(232,150,150),Color.FromArgb(196,204,218),Color.FromArgb(196,204,218),Color.FromArgb(196,204,218),Color.FromArgb(196,204,218),Color.FromArgb(196,204,218),Color.FromArgb(183,168,245),Color.FromArgb(126,203,188)};using(var p=new Pen(colors[id],2.2F){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){if(id==11){g.DrawArc(p,4,4,24,24,120,300);g.DrawLines(p,new[]{new Point(24,2),new Point(28,9),new Point(20,9)});g.DrawLine(p,16,11,16,22);g.DrawLines(p,new[]{new Point(11,17),new Point(16,22),new Point(21,17)});}else if(id==10){g.DrawArc(p,3,3,25,25,205,145);g.DrawArc(p,3,3,25,25,25,145);g.DrawLines(p,new[]{new Point(21,3),new Point(28,6),new Point(25,13)});g.DrawLines(p,new[]{new Point(10,29),new Point(3,26),new Point(6,19)});}else if(id==0){g.DrawLine(p,16,3,16,29);g.DrawLine(p,3,16,29,16);}else if(id==1||id==2){g.DrawEllipse(p,2,2,28,28);if(id==1){g.DrawLine(p,16,7,16,24);g.DrawLines(p,new[]{new Point(9,17),new Point(16,24),new Point(23,17)});}else g.DrawRectangle(p,11,11,10,10);}else if(id==4){g.DrawRectangle(p,8,8,17,22);g.DrawLine(p,5,6,28,6);g.DrawLine(p,12,2,21,2);g.DrawLine(p,13,12,13,25);g.DrawLine(p,20,12,20,25);}else if(id==5){g.DrawRectangle(p,4,3,24,27);g.DrawLines(p,new[]{new Point(8,23),new Point(13,16),new Point(18,20),new Point(25,9)});}else if(id==6){g.DrawEllipse(p,4,4,24,24);g.DrawEllipse(p,11,11,10,10);for(int i=0;i<8;i++){double a=i*Math.PI/4;g.DrawLine(p,(float)(16+12*Math.Cos(a)),(float)(16+12*Math.Sin(a)),(float)(16+16*Math.Cos(a)),(float)(16+16*Math.Sin(a)));}}else if(id==9){g.DrawLines(p,new[]{new Point(2,27),new Point(2,7),new Point(13,7),new Point(16,11),new Point(30,11),new Point(27,27),new Point(2,27)});}else{g.DrawRectangle(p,4,3,18,24);g.DrawRectangle(p,9,8,18,23);if(id==7)g.DrawLines(p,new[]{new Point(13,20),new Point(18,26),new Point(24,18)});else{g.DrawLine(p,14,15,14,25);g.DrawLine(p,21,15,21,25);}}}}return b;}
 void Safe(Action action){try{action();}catch(Exception ex){MessageBox.Show(this,ex.Message,"Nocturnal",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
 // Botão Atualizar: consulta a release mais recente no GitHub e, havendo versão
 // nova, abre o download do atualizador no navegador. Nunca baixa nem executa
 // binário automaticamente: o usuário vê a página da release e o atualizador
 // exige fechar o Nocturnal antes de instalar, então executar daqui falharia.
 async void CheckForUpdates(){
  if(checkingUpdate||closing||IsDisposed)return;
  checkingUpdate=true;updateButton.Enabled=false;updateButton.Text="Verificando";
  try{
   try{ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12|(SecurityProtocolType)12288;}catch{} // TLS 1.2 + 1.3
   string json;
   using(var client=new HttpClient()){
    client.Timeout=TimeSpan.FromSeconds(15);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Nocturnal/"+CurrentVersion+" (+https://github.com/yuri434/nocturnal)");
    client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    json=await client.GetStringAsync("https://api.github.com/repos/yuri434/nocturnal/releases/latest");
   }
   if(IsDisposed)return;
   var data=new JavaScriptSerializer{MaxJsonLength=4*1024*1024}.Deserialize<Dictionary<string,object>>(json);
   object tagValue;string tag=data!=null&&data.TryGetValue("tag_name",out tagValue)?tagValue as string:null;
   if(string.IsNullOrWhiteSpace(tag))throw new Exception("Resposta inesperada do GitHub (sem tag_name).");
   string latest=NormalizeVersion(tag);
   if(CompareVersion(latest,CurrentVersion)<=0){
    MessageBox.Show(this,"Você já está na versão mais recente do Nocturnal ("+CurrentVersion+").","Atualizar",MessageBoxButtons.OK,MessageBoxIcon.Information);
    return;
   }
   string url=FindUpdateAsset(data,latest)??"https://github.com/yuri434/nocturnal/releases/latest";
   DialogResult answer=MessageBox.Show(this,"Há uma nova versão do Nocturnal: "+latest+" (você está na "+CurrentVersion+").\n\nDeseja abrir o download do atualizador no navegador?\nDepois de baixar, feche o Nocturnal e execute o arquivo Nocturnal-"+latest+".exe; ele cria backup e preserva a fila e as ferramentas.","Atualização disponível",MessageBoxButtons.YesNo,MessageBoxIcon.Information);
   if(answer==DialogResult.Yes)Process.Start(url);
  }catch(Exception ex){
   if(!IsDisposed)MessageBox.Show(this,"Não foi possível verificar atualizações agora.\nConfira sua conexão com a internet e tente de novo.\n\nDetalhe: "+ex.Message,"Atualizar",MessageBoxButtons.OK,MessageBoxIcon.Warning);
  }finally{
   checkingUpdate=false;
   if(!IsDisposed&&updateButton!=null){updateButton.Enabled=true;updateButton.Text="Atualizar";}
  }
 }
 static string FindUpdateAsset(Dictionary<string,object> data,string latest){
  object assetsValue;var assets=data!=null&&data.TryGetValue("assets",out assetsValue)?assetsValue as System.Collections.IEnumerable:null;
  if(assets==null)return null;
  string fallback=null;
  foreach(object entry in assets){
   var asset=entry as Dictionary<string,object>;if(asset==null)continue;
   object nameValue,urlValue;
   string name=asset.TryGetValue("name",out nameValue)?nameValue as string:null;
   string url=asset.TryGetValue("browser_download_url",out urlValue)?urlValue as string:null;
   if(name==null||url==null||!url.StartsWith("https://github.com/yuri434/nocturnal/releases/download/",StringComparison.Ordinal))continue;
   if(string.Equals(name,"Nocturnal-"+latest+".exe",StringComparison.OrdinalIgnoreCase))return url;
   if(fallback==null&&name.StartsWith("Nocturnal-",StringComparison.OrdinalIgnoreCase)&&name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))fallback=url;
  }
  return fallback;
 }
 static string NormalizeVersion(string tag){
  var parts=VersionParts(tag);int count=parts.Length;
  while(count>2&&parts[count-1]==0)count--;
  return string.Join(".",parts.Take(count).Select(x=>x.ToString()).ToArray());
 }
 static int CompareVersion(string a,string b){
  int[] x=VersionParts(a),y=VersionParts(b);
  for(int i=0;i<Math.Max(x.Length,y.Length);i++){int d=(i<x.Length?x[i]:0)-(i<y.Length?y[i]:0);if(d!=0)return d;}
  return 0;
 }
 static int[] VersionParts(string version){
  var parts=(version??"").Trim().TrimStart('v','V').Split('.');var result=new int[parts.Length];
  for(int i=0;i<parts.Length;i++){int n=0;foreach(char c in parts[i]){if(c<'0'||c>'9')break;n=n*10+(c-'0');}result[i]=n;}
  return result;
 }
 IEnumerable<Job> Selected(){return grid.SelectedRows.Cast<DataGridViewRow>().Select(x=>x.Tag as Job).Where(x=>x!=null).ToArray();}
 void UpdateActions(){var selection=Selected().ToList();startButton.Enabled=selection.Any(x=>!x.Running&&x.Status!="Concluído");pauseButton.Enabled=selection.Any(x=>x.Running||x.Status=="Na fila");removeButton.Enabled=selection.Count>0&&selection.All(x=>!x.Running);detailsButton.Enabled=selection.Count==1;}
 void SelectFilter(string name){foreach(TreeNode n in tree.Nodes){if(n.Text==name){tree.SelectedNode=n;return;}}}
 bool Matches(Job j){if(filter=="Todos os downloads")return true;if(filter=="Completos")return j.Status=="Concluído";if(filter=="Incompletos")return j.Status!="Concluído";return CategoryFolders.Category(j.Path,j.Video,j.AudioOnly)==filter;}
 void AddRow(Job j){int n=grid.Rows.Add();var r=grid.Rows[n];r.Tag=j;rows[j]=r;}
 void RefreshRows(){double seconds=Math.Max(.1,watch.Elapsed.TotalSeconds);watch.Restart();double total=0;if(grid.CurrentCell!=null&&!Matches((Job)grid.CurrentCell.OwningRow.Tag))grid.CurrentCell=null;foreach(Job j in jobs){long old;sampled.TryGetValue(j,out old);double rate=j.Running&&!j.Video?Math.Max(0,j.Done-old)/seconds:0;sampled[j]=j.Done;rates[j]=rate;total+=rate;DataGridViewRow row=rows[j];string progress=j.Size>0?(Math.Min(100,100.0*j.Done/j.Size).ToString("0.00")+" %"):TransferWindow.Bytes(j.Done);if(j.Video){var match=System.Text.RegularExpressions.Regex.Match(j.Status,@"\d+(?:\.\d+)?%");progress=match.Success?match.Value:"—";}if(j.Status=="Concluído")progress="Completo";string eta=rate>0&&j.Size>j.Done?TimeSpan.FromSeconds(Math.Min(315360000,(j.Size-j.Done)/rate)).ToString(@"hh\:mm\:ss"):"—";object[] values={j.Name,j.Size>0?TransferWindow.Bytes(j.Size):"—",progress,eta,rate>0?TransferWindow.Bytes(rate)+"/s":"—",j.Status.StartsWith("[download]")?"Baixando mídia":j.Status,CategoryFolders.Category(j.Path,j.Video,j.AudioOnly)};for(int i=0;i<values.Length;i++)if(!Equals(row.Cells[i].Value,values[i]))row.Cells[i].Value=values[i];row.Cells[5].ToolTipText=j.Error;row.Cells[5].Style.ForeColor=NocturnalTheme.StatusColor(Convert.ToString(values[5]));row.Cells[5].Style.Font=GridBoldFont;row.Cells[2].Style.ForeColor=j.Status=="Concluído"?NocturnalTheme.Success:NocturnalTheme.Accent;row.Cells[0].Style.Font=GridBoldFont;row.Visible=Matches(j);}
  status.Text=jobs.Count+" downloads   |   "+jobs.Count(j=>j.Running)+" ativos   |   "+TransferWindow.Bytes(total)+"/s (arquivos)   |   "+(stopped?"Fila parada":"Fila ativa")+"   |   "+root;UpdateActions();}
 void StartSelected(){foreach(Job j in Selected())if(!j.Running&&j.Status!="Concluído"){j.Status="Na fila";j.Error="";}stopped=false;Save();Schedule();RefreshRows();}
 void Pause(Job j){if(j.Running){j.Status="Pausando";try{j.Cancel.Cancel();}catch(ObjectDisposedException){}}else if(j.Status=="Na fila")j.Status="Pausado";}
 void PauseSelected(){foreach(Job j in Selected())Pause(j);Save();RefreshRows();}
 void StartQueue(){stopped=false;foreach(Job j in jobs)if(!j.Running&&j.Status=="Pausado")j.Status="Na fila";Save();Schedule();RefreshRows();}
 void StopQueue(){stopped=true;foreach(Job j in jobs)Pause(j);Save();RefreshRows();}
 void RemoveSelected(){var selection=Selected().ToList();if(selection.Any(j=>j.Running))throw new Exception("Pause e aguarde antes de excluir da lista.");foreach(Job j in selection){TransferWindow window;if(progressWindows.TryGetValue(j,out window))window.Close();grid.Rows.Remove(rows[j]);rows.Remove(j);jobs.Remove(j);sampled.Remove(j);rates.Remove(j);}Save();RefreshRows();}
 void Details(){Job j=Selected().FirstOrDefault();if(j!=null)ShowProgress(j);}
 void ShowProgress(Job j){TransferWindow existing;if(progressWindows.TryGetValue(j,out existing)&&!existing.IsDisposed){if(existing.WindowState==FormWindowState.Minimized)existing.WindowState=FormWindowState.Normal;existing.Activate();return;}var window=new TransferWindow(j,delegate{if(j.Running)Pause(j);else if(j.Status!="Concluído"){j.Status="Na fila";j.Error="";stopped=false;}Save();Schedule();},Save);progressWindows[j]=window;window.FormClosed+=delegate{progressWindows.Remove(j);};window.Show(this);}
 void Options(){using(var d=new QueueOptions(maximum,stopped))if(d.ShowDialog(this)==DialogResult.OK){maximum=d.Maximum;stopped=d.Stopped;QueueOptions.Store(maximum);BrowserLogin.Store(d.BrowserLoginChoice);if(stopped)foreach(Job j in jobs)Pause(j);Save();Schedule();RefreshRows();}}
 void ChooseRoot(){using(var d=new FolderBrowserDialog{SelectedPath=root,Description="Pasta base; novos downloads serão organizados em subpastas por tipo."})if(d.ShowDialog(this)==DialogResult.OK){root=d.SelectedPath;CategoryFolders.SaveRoot(root);RefreshRows();}}
 void EnsureClip(){if(clipPanel==null){clipPanel=new VideoClipPanel();clipTab.Controls.Add(clipPanel);}}
 void OpenClip(){workspaceTabs.SelectedTab=clipTab;EnsureClip();Job selected=Selected().FirstOrDefault();if(selected!=null&&selected.Status=="Concluído"&&File.Exists(selected.Path))clipPanel.OpenFile(selected.Path);}
 void OpenConverter(){if(converterWindow!=null&&!converterWindow.IsDisposed){converterWindow.Activate();return;}Job selected=Selected().FirstOrDefault();string path=selected!=null&&selected.Status=="Concluído"&&File.Exists(selected.Path)?selected.Path:null;converterWindow=new ConverterWindow(path);converterWindow.Show(this);}
 void OpenRoot(){Directory.CreateDirectory(root);Process.Start("explorer.exe",Engine.Quote(root));}
 void OpenSelected(){Job j=Selected().FirstOrDefault();string folder=j==null?root:Path.GetDirectoryName(j.Path);Directory.CreateDirectory(folder);Process.Start("explorer.exe",Engine.Quote(folder));}
 void AddDialog(string url){if(adding||closing)return;adding=true;try{using(var d=new AddTransferDialog(url,root)){if(d.ShowDialog(this)!=DialogResult.OK)return;Job job=d.Result;if(jobs.Any(x=>string.Equals(x.Path,job.Path,StringComparison.OrdinalIgnoreCase)))throw new Exception("Este destino já está na fila.");jobs.Add(job);AddRow(job);grid.ClearSelection();rows[job].Selected=true;Save();Schedule();RefreshRows();ShowProgress(job);}}finally{adding=false;}}
 void ReadIncoming(){if(adding||closing)return;string dir=Path.Combine(Path.GetDirectoryName(state),"incoming");if(!Directory.Exists(dir))return;string path=Directory.GetFiles(dir,"*.txt").FirstOrDefault();if(path==null)return;try{string url=File.ReadAllText(path).Trim();Engine.Validate(url);File.Delete(path);if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;Activate();Safe(()=>AddDialog(url));}catch(Exception ex){try{File.Delete(path);}catch{}status.Text="Link recebido inválido e descartado: "+ex.Message;}}
 void Schedule(){if(closing||preview||stopped)return;int available=maximum-jobs.Count(j=>j.Running);foreach(Job j in jobs.Where(j=>!j.Running&&j.Status=="Na fila").Take(Math.Max(0,available)).ToList()){Task task=Run(j);transfers.Add(task);}transfers.RemoveAll(t=>t.IsCompleted);}
 async Task Run(Job j){j.Running=true;j.Cancel=new CancellationTokenSource();j.Status="Conectando";if(!preview&&!closing)ShowProgress(j);try{if(j.Video){if(!await MediaTools.EnsureAsync(this,MediaTools.All))throw new FileNotFoundException(MediaTools.MissingMessage(MediaTools.Missing(MediaTools.All)));j.Cancel.Token.ThrowIfCancellationRequested();await Engine.Video(j,j.Cancel.Token);}else{j.Status="Baixando";await Engine.Download(j,j.Cancel.Token);}j.Status="Concluído";j.Error="";}catch(OperationCanceledException){j.Status="Pausado";}catch(Exception ex){j.Status=j.Cancel.IsCancellationRequested?"Pausado":"Erro";j.Error=(j.Clip?"Falha ao baixar o trecho escolhido. Confira os tempos e se o site permite recorte. O vídeo completo não será baixado como alternativa automática.\n\n":"")+DownloadErrors.Describe(ex,j.Video);if(!closing&&!IsDisposed)BeginInvoke((Action)(()=>{if(!IsDisposed)ShowProgress(j);}));}finally{j.Running=false;j.Cancel.Dispose();if(!IsDisposed){Save();RefreshRows();}}}
 void LoadQueue(){if(!File.Exists(state))return;try{var loaded=new JavaScriptSerializer().Deserialize<List<Job>>(File.ReadAllText(state));if(loaded!=null)foreach(Job j in loaded){if(string.IsNullOrEmpty(j.Path)||string.IsNullOrEmpty(j.Url))continue;j.Running=false;j.Status=j.Status??"Pausado";j.Error=j.Error??"";j.Name=j.Name??Path.GetFileName(j.Path);j.ConnectionDone=new long[8];j.ConnectionState=new string[8];j.Gate=new BandwidthGate();if(j.Status!="Concluído")j.Status="Pausado";jobs.Add(j);AddRow(j);}}catch(Exception ex){MessageBox.Show(this,"Não foi possível ler a fila. Ela não será sobrescrita nesta sessão.\n"+ex.Message,"Fila preservada");preview=true;}}
 void Save(){if(preview)return;try{Directory.CreateDirectory(Path.GetDirectoryName(state));string temp=state+".tmp";File.WriteAllText(temp,new JavaScriptSerializer{MaxJsonLength=int.MaxValue}.Serialize(jobs));if(File.Exists(state))File.Replace(temp,state,null);else File.Move(temp,state);}catch(Exception ex){status.Text="Não foi possível salvar a fila: "+ex.Message;}}
 async void HandleClosing(object sender,FormClosingEventArgs e){if(allowClose)return;e.Cancel=true;if(closing)return;closing=true;await Task.Yield();timer.Stop();foreach(Job j in jobs)Pause(j);Enabled=false;try{if(converterWindow!=null&&!converterWindow.IsDisposed)await converterWindow.CloseSafely();if(clipPanel!=null)await clipPanel.CloseSafely();await Task.WhenAll(transfers.ToArray());Save();}finally{if(!IsDisposed){allowClose=true;Close();}}}
 public void PreviewData(){foreach(var j in new[]{new Job{Name="documento.pdf",Path="documento.pdf",Url="https://example.test/documento.pdf",Status="Concluído",Size=6281450,Done=6281450},new Job{Name="video.mp4",Path="video.mp4",Url="https://example.test/video.mp4",Size=12800000000,Done=1390000000,Status="Pausado",Video=true},new Job{Name="musica.mp3",Path="musica.mp3",Url="https://example.test/music",AudioOnly=true,Video=true,Status="Na fila"}}){jobs.Add(j);AddRow(j);}RefreshRows();}
}

public class AddTransferDialog:Form {
 public Job Result;TextBox url,clipStart,clipEnd;CheckBox clip;ComboBox mode,quality;string root;bool videoSuggested,naming;CancellationTokenSource nameCancellation;Button downloadButton;Label nameStatus;
 public AddTransferDialog(string initial,string folder){root=folder;Text="Adicionar novo download";ClientSize=new Size(620,356);MinimumSize=new Size(620,356);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;StartPosition=FormStartPosition.CenterParent;TransferWindow.Style(this);Controls.Add(new Label{Text="Endereço:",Left=16,Top=19,Width=90});url=new TextBox{Left=110,Top=14,Width=492,Height=30};Controls.Add(url);Controls.Add(new Label{Text="Baixar como:",Left=16,Top=62,Width=90});mode=new ComboBox{Left=110,Top=58,Width=220,Height=30,DropDownStyle=ComboBoxStyle.DropDownList};mode.Items.AddRange(new object[]{"Arquivo original","Vídeo MP4","Áudio MP3"});Controls.Add(mode);quality=new ComboBox{Left=345,Top=58,Width=257,Height=30,DropDownStyle=ComboBoxStyle.DropDownList};Controls.Add(quality);mode.SelectedIndexChanged+=delegate{quality.Items.Clear();if(mode.SelectedIndex==2)quality.Items.AddRange(new object[]{"320 kbps","256 kbps","192 kbps","128 kbps"});else quality.Items.AddRange(new object[]{"Melhor disponível","2160p / 4K","1440p","1080p","720p","480p","360p"});quality.SelectedIndex=0;quality.Enabled=mode.SelectedIndex!=0;if(clip!=null){clip.Enabled=mode.SelectedIndex!=0;if(!clip.Enabled)clip.Checked=false;}};mode.SelectedIndex=0;url.Text=initial??"";if(!string.IsNullOrEmpty(initial)&&Engine.IsVideoPage(initial)){mode.SelectedIndex=1;videoSuggested=true;}url.TextChanged+=delegate{if(!videoSuggested&&Engine.IsVideoPage(url.Text.Trim())){mode.SelectedIndex=1;videoSuggested=true;}};
 clip=new CheckBox{Text="Baixar somente um trecho",Left=16,Top=103,Width=300,Enabled=mode.SelectedIndex!=0};Controls.Add(clip);
 Controls.Add(new Label{Text="Início:",Left=16,Top=142,Width=50});clipStart=new TextBox{Left=70,Top=136,Width=140,Height=30,Text="00:00",Enabled=false};Controls.Add(clipStart);Controls.Add(new Label{Text="Fim:",Left=230,Top=142,Width=40});clipEnd=new TextBox{Left=280,Top=136,Width=140,Height=30,Text="00:30",Enabled=false};Controls.Add(clipEnd);clip.CheckedChanged+=delegate{clipStart.Enabled=clipEnd.Enabled=clip.Checked;};Controls.Add(new Label{Text="Ex.: 01:20 até 01:50 = clipe de 30 segundos. Use HH:MM:SS para horas.\nO recorte depende do site e é indicado para vídeos gravados, não lives.",Left=16,Top=174,Width=558,Height=43});Controls.Add(new Label{Text="Destino sugerido por tipo: Música, Vídeos, Documentos, Compactados,\nProgramas ou Outros. Você pode mudar a pasta na próxima janela.",Left=16,Top=220,Width=556,Height=32});nameStatus=new Label{Text="O nome será sugerido automaticamente; você pode editar ao salvar.",Left=16,Top=255,Width=555,Height=25};Controls.Add(nameStatus);var ok=downloadButton=TransferWindow.PrimaryButton("Baixar…",380,306,112);ok.Click+=async delegate{if(naming)return;try{await AcceptDownload();}catch(OperationCanceledException){}catch(Exception ex){if(!IsDisposed)MessageBox.Show(this,ex.Message,"Nocturnal");}};FormClosing+=delegate{if(nameCancellation!=null)nameCancellation.Cancel();};var cancel=TransferWindow.Button("Cancelar",502,306,100);cancel.DialogResult=DialogResult.Cancel;Controls.Add(ok);Controls.Add(cancel);AcceptButton=ok;CancelButton=cancel;TransferWindow.FinishStyle(this);
 }
 async Task AcceptDownload(){string link=url.Text.Trim();Engine.Validate(link);bool audio=mode.SelectedIndex==2,video=mode.SelectedIndex!=0;double start=0,end=0;if(clip.Checked){start=ClipRange.Parse(clipStart.Text);end=ClipRange.Parse(clipEnd.Text);ClipRange.Validate(new Job{Video=video,Clip=true,ClipStart=start,ClipEnd=end});}string filename;nameCancellation=new CancellationTokenSource();naming=true;url.Enabled=mode.Enabled=quality.Enabled=clip.Enabled=clipStart.Enabled=clipEnd.Enabled=downloadButton.Enabled=false;nameStatus.Text="Buscando o nome original…";try{filename=await DownloadNames.Suggest(link,video,audio,clip.Checked,start,end,nameCancellation.Token);}finally{naming=false;nameCancellation.Dispose();nameCancellation=null;if(!IsDisposed){url.Enabled=mode.Enabled=downloadButton.Enabled=true;quality.Enabled=clip.Enabled=mode.SelectedIndex!=0;clipStart.Enabled=clipEnd.Enabled=clip.Checked;nameStatus.Text="O nome será sugerido automaticamente; você pode editar ao salvar.";}}if(IsDisposed)return;string folder=CategoryFolders.Destination(root,filename,video,audio);Directory.CreateDirectory(folder);filename=DownloadNames.Unique(folder,filename);using(var save=new SaveFileDialog{Title="Salvar em "+CategoryFolders.Category(filename,video,audio),InitialDirectory=folder,FileName=filename,Filter=audio?"Áudio MP3|*.mp3":video?"Vídeo MP4|*.mp4":"Todos os arquivos|*.*",DefaultExt=audio?"mp3":video?"mp4":"",OverwritePrompt=true}){if(save.ShowDialog(this)!=DialogResult.OK)return;string path=video?Path.ChangeExtension(save.FileName,audio?"mp3":"mp4"):save.FileName;if(File.Exists(path))throw new Exception("Escolha um nome novo; arquivos existentes serão preservados.");Result=new Job{Url=link,Path=path,Name=Path.GetFileName(path),Video=video,AudioOnly=audio,Clip=clip.Checked,ClipStart=start,ClipEnd=end,AudioKbps=audio?new[]{320,256,192,128}[quality.SelectedIndex]:320,MaxHeight=video&&!audio?new[]{0,2160,1440,1080,720,480,360}[quality.SelectedIndex]:0};DialogResult=DialogResult.OK;Close();}}
}






