using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

public class BandwidthGate {
 readonly SemaphoreSlim gate=new SemaphoreSlim(1,1);
 public async Task Wait(int bytes,int kbps,CancellationToken ct){if(kbps<=0)return;await gate.WaitAsync(ct);try{await Task.Delay((int)Math.Ceiling(bytes*1000.0/(kbps*1024.0)),ct);}finally{gate.Release();}}
}

public class QueueOptions:Form {
 NumericUpDown count;CheckBox stop;CheckBox browserLogin;ComboBox browserChoice;
 public int Maximum{get{return (int)count.Value;}} public bool Stopped{get{return stop.Checked;}}
 public string BrowserLoginChoice{get{return browserLogin.Checked?BrowserLogin.Browsers[Math.Max(0,browserChoice.SelectedIndex)]:"";}}
 static string Config{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Nocturnal","queue-limit.txt");}}
 public static int LoadMaximum(){int n;try{if(int.TryParse(File.ReadAllText(Config),out n))return Math.Max(1,Math.Min(8,n));}catch{}return 2;}
 public static void Store(int n){Directory.CreateDirectory(Path.GetDirectoryName(Config));File.WriteAllText(Config,n.ToString());}
 public QueueOptions(int n,bool stopped){Text="Nocturnal / Opções";ClientSize=new Size(460,340);MinimumSize=new Size(460,340);TransferWindow.Style(this);StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;
  Controls.Add(new Label{Text="Downloads simultâneos (1 a 8)",Left=20,Top=22,Width=285});count=new NumericUpDown{Left=330,Top=17,Width=90,Height=30,Minimum=1,Maximum=8,Value=n};Controls.Add(count);
  stop=new CheckBox{Text="Parar fila e pausar downloads ativos",Left=20,Top=67,Width=390,Checked=stopped};Controls.Add(stop);
  Controls.Add(new Label{ForeColor=NocturnalTheme.Muted,Text="Reduzir o limite não interrompe os downloads ativos.\nDesmarque Parar fila para permitir novos downloads.",Left=20,Top=104,Width=400,Height=40});
  string currentBrowser=BrowserLogin.Load();
  browserLogin=new CheckBox{Text="Usar login do navegador para sites que pedem verificação",Left=20,Top=152,Width=420,Checked=currentBrowser.Length>0};Controls.Add(browserLogin);
  browserChoice=new ComboBox{Left=20,Top=180,Width=200,DropDownStyle=ComboBoxStyle.DropDownList};browserChoice.Items.AddRange(BrowserLogin.BrowserNames);browserChoice.SelectedIndex=Math.Max(0,Array.IndexOf(BrowserLogin.Browsers,currentBrowser));browserChoice.Enabled=browserLogin.Checked;browserLogin.CheckedChanged+=delegate{browserChoice.Enabled=browserLogin.Checked;};Controls.Add(browserChoice);
  Controls.Add(new Label{ForeColor=NocturnalTheme.Muted,Text="Para o YouTube e outros sites que bloqueiam com \"confirme que você não é um robô\". O Nocturnal usa a sessão já logada desse navegador; nenhum cookie é guardado pelo programa. Feche o navegador antes de baixar se der erro ao ler a sessão.",Left=20,Top=212,Width=420,Height=58});
  var ok=TransferWindow.PrimaryButton("Aplicar",325,288,105);ok.DialogResult=DialogResult.OK;Controls.Add(ok);AcceptButton=ok;TransferWindow.FinishStyle(this);
 }
}

public class TransferWindow:Form {
 Job job;Action toggle,save;Label info,source,connectionLabel;TextBox errorDetails;DarkProgressBar progress;DataGridView parts;Button pause,details;bool expanded;double mediaPercent;System.Windows.Forms.Timer timer;long previous;Stopwatch clock=Stopwatch.StartNew();
 public static void Style(Control c){NocturnalTheme.Apply(c);}
 public static void FinishStyle(Control c){NocturnalTheme.Style(c);}
 public static Button Button(string text,int x,int y,int w){return NocturnalTheme.CreateButton(text,x,y,w,false);}
 public static Button PrimaryButton(string text,int x,int y,int w){return NocturnalTheme.CreateButton(text,x,y,w,true);}
 public static string Bytes(double n){if(n<0)return "—";string[] u={"B","KB","MB","GB","TB"};int i=0;while(n>=1024&&i<4){n/=1024;i++;}return n.ToString("0.##")+" "+u[i];}
 public TransferWindow(Job j,Action action,Action persist){job=j;toggle=action;save=persist;previous=j.Done;Text=j.Name+" — Nocturnal";ClientSize=new Size(580,292);MinimumSize=new Size(580,292);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=true;ShowInTaskbar=false;StartPosition=FormStartPosition.CenterParent;Style(this);
  var tabs=new DarkTabControl{Dock=DockStyle.Top,Height=198};tabs.ItemSize=new Size(172,34);var main=new TabPage("Progresso do download");Style(main);source=new Label{Dock=DockStyle.Top,Height=30,Padding=new Padding(12,7,12,0),AutoEllipsis=true,ForeColor=NocturnalTheme.Accent,Text=j.Url};info=new Label{Dock=DockStyle.Fill,Padding=new Padding(12,8,12,6),Font=new Font("Segoe UI",10)};main.Controls.Add(info);main.Controls.Add(source);tabs.TabPages.Add(main);
  var limit=new TabPage("Limitar velocidade");Style(limit);limit.Controls.Add(new Label{Text="Limite por download em KB/s (0 = sem limite)",Left=12,Top=12,Width=500});var number=new NumericUpDown{Left=12,Top=42,Width=160,Height=32,Maximum=1048576,Value=Math.Max(0,Math.Min(1048576,j.LimitKBps))};limit.Controls.Add(number);var apply=PrimaryButton("Aplicar",188,40,105);apply.Click+=delegate{job.LimitKBps=(int)number.Value;save();};limit.Controls.Add(apply);limit.Controls.Add(new Label{Text="Arquivos: aplicado durante a transferência.\nVídeo/MP3: aplicado no próximo início ou retomada.\nO limite vale para este download, não para a soma de todos.",Left=12,Top=82,Width=510,Height=65});tabs.TabPages.Add(limit);
  var errors=new TabPage("Detalhes / erro");Style(errors);errorDetails=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.None};errors.Controls.Add(errorDetails);tabs.TabPages.Add(errors);Controls.Add(tabs);
  progress=new DarkProgressBar{Left=14,Top=210,Width=552,Height=16,Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top};Controls.Add(progress);
  details=Button("Mostrar detalhes >>",14,240,170);details.Click+=delegate{expanded=!expanded;parts.Visible=connectionLabel.Visible=expanded;ClientSize=new Size(580,expanded?480:292);MinimumSize=new Size(580,expanded?480:292);details.Text=expanded?"<< Ocultar detalhes":"Mostrar detalhes >>";UpdateInfo();};Controls.Add(details);
  pause=PrimaryButton("Pausar",335,240,112);pause.Click+=delegate{if(job.Status=="Concluído"){try{if(!File.Exists(job.Path))throw new FileNotFoundException("O arquivo não foi encontrado. Ele pode ter sido movido ou excluído.");Process.Start("explorer.exe","/select,"+Engine.Quote(Path.GetFullPath(job.Path)));}catch(Exception ex){MessageBox.Show(this,ex.Message,"Mostrar na pasta",MessageBoxButtons.OK,MessageBoxIcon.Information);}}else{toggle();UpdateInfo();}};Controls.Add(pause);var close=Button("Fechar",459,240,107);close.Anchor=AnchorStyles.Right|AnchorStyles.Top;close.Click+=delegate{Close();};Controls.Add(close);
  connectionLabel=new Label{Text="Posição e progresso do download por conexão",Left=14,Top=292,Width=552,Height=22,Visible=false,Font=new Font("Segoe UI",9.5F,FontStyle.Bold)};Controls.Add(connectionLabel);parts=new DataGridView{Left=14,Top=320,Width=552,Height=142,Visible=false,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,SelectionMode=DataGridViewSelectionMode.FullRowSelect};parts.RowTemplate.Height=28;parts.ColumnHeadersHeight=32;parts.Columns.Add("n","Nº");parts.Columns.Add("bytes","Baixado");parts.Columns.Add("state","Estado");parts.Columns[0].FillWeight=30;Controls.Add(parts);
  FinishStyle(this);timer=new System.Windows.Forms.Timer{Interval=500};timer.Tick+=delegate{UpdateInfo();};timer.Start();FormClosed+=delegate{timer.Dispose();};UpdateInfo();
 }
 void UpdateInfo(){string diagnostic=string.IsNullOrWhiteSpace(job.Error)?"Nenhum erro registrado neste download.":job.Error;if(errorDetails.Text!=diagnostic)errorDetails.Text=diagnostic;double seconds=Math.Max(.1,clock.Elapsed.TotalSeconds),rate=job.Running?Math.Max(0,job.Done-previous)/seconds:0;previous=job.Done;clock.Restart();string eta=rate>0&&job.Size>job.Done?TimeSpan.FromSeconds(Math.Min(315360000,(job.Size-job.Done)/rate)).ToString(@"hh\:mm\:ss"):"—";string state=job.Status.StartsWith("[download]")?"Recebendo mídia":job.Status;
  string size=job.Size>0?Bytes(job.Size):"Ainda não informado",downloaded=Bytes(job.Done),speed=Bytes(rate)+"/s";double percentage=job.Size>0?Math.Max(0,Math.Min(100,100.0*job.Done/job.Size)):0;
  if(job.Video){var match=System.Text.RegularExpressions.Regex.Match(job.Status,@"(\d+(?:\.\d+)?)%");double n;if(match.Success&&double.TryParse(match.Groups[1].Value,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out n))mediaPercent=Math.Min(100,Math.Max(0,n));percentage=mediaPercent;downloaded=mediaPercent.ToString("0.0")+" % da etapa de mídia";var total=System.Text.RegularExpressions.Regex.Match(job.Status,@"\bof\s+~?\s*(\d+(?:\.\d+)?)\s*(KiB|MiB|GiB|TiB|B)");if(total.Success)size=total.Groups[1].Value+" "+total.Groups[2].Value;var transfer=System.Text.RegularExpressions.Regex.Match(job.Status,@"\bat\s+(\S+/s)");speed=job.Running&&transfer.Success?transfer.Groups[1].Value:"—";var remaining=System.Text.RegularExpressions.Regex.Match(job.Status,@"\bETA\s+(\S+)");eta=job.Running&&remaining.Success?remaining.Groups[1].Value:"—";}
  if(job.Status=="Concluído"){percentage=100;if(job.Video)downloaded="Concluído";}info.Text="Estado:                       "+state+"\nTamanho:                   "+size+"\nBaixado:                     "+downloaded+"\nVelocidade:                 "+speed+"\nTempo restante:          "+eta+"\nCapacidade de continuar:   "+(job.Video?"Gerenciada pelo motor de mídia":job.Ranges?"Sim":"Não confirmada");progress.Value=(int)percentage;Text=percentage.ToString("0")+"% "+job.Name+" — Nocturnal";bool completed=job.Status=="Concluído";pause.Text=completed?"Mostrar na pasta":job.Running?"Pausar":"Continuar";pause.Left=completed?285:335;pause.Width=completed?162:112;pause.Enabled=job.Status!="Pausando";
  if(!expanded)return;parts.Rows.Clear();if(job.Video){parts.Rows.Add("—","—","Motor de vídeo/áudio (yt-dlp)");return;}int count=Math.Max(1,Math.Min(8,job.Parts));for(int i=0;i<count;i++){long bytes=job.ConnectionDone!=null&&i<job.ConnectionDone.Length?job.ConnectionDone[i]:0;if(!job.Running&&job.Status!="Concluído"){try{string f=job.Path+".fastget."+i;if(File.Exists(f))bytes=new FileInfo(f).Length;}catch{}}string status=job.Status=="Concluído"?"Concluída":!job.Running?state:job.ConnectionState[i]??"Aguardando";parts.Rows.Add(i+1,Bytes(bytes),status);}
 }
}

