using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

// Atualização dentro do próprio app (botão Atualizar): consulta a release mais
// recente no GitHub, baixa o instalador Nocturnal-X.Y.exe para a pasta
// temporária com progresso, confere tamanho e SHA256 (quando a release traz
// SHA256SUMS.txt) e só então pergunta "Atualizar agora?". Ao confirmar, abre o
// instalador em modo silencioso (/quiet /reopen /waitpid=<pid>): ele espera
// este processo fechar, instala preservando fila e ferramentas e reabre o
// Nocturnal já atualizado. Nada é executado sem o usuário confirmar, e qualquer
// erro é explicado em português sem travar a janela.
public static class AppUpdater
{
 const string ReleaseApi = "https://api.github.com/repos/yuri434/nocturnal/releases/latest";
 const string DownloadPrefix = "https://github.com/yuri434/nocturnal/releases/download/";

 // Retorna true quando o instalador foi aberto e o app está fechando.
 public static async Task<bool> RunAsync(Form owner, Func<bool> hasActiveDownloads, Action closeApp)
 {
  using (var dialog = new UpdateDialog(hasActiveDownloads, closeApp))
  {
   Task<bool> operation = dialog.StartAsync();
   dialog.ShowDialog(owner);
   return await operation;
  }
 }

 internal class ReleaseInfo
 {
  public string Version;
  public string InstallerName;
  public string InstallerUrl;
  public long InstallerSize;
  public string SumsUrl;
 }

 internal static HttpClient CreateClient(TimeSpan timeout)
 {
  try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12 | (SecurityProtocolType)12288; } catch { } // TLS 1.2 + 1.3
  var client = new HttpClient();
  client.Timeout = timeout;
  client.DefaultRequestHeaders.UserAgent.ParseAdd("Nocturnal/" + MainForm.CurrentVersion + " (+https://github.com/yuri434/nocturnal)");
  client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
  return client;
 }

 internal static async Task<ReleaseInfo> FetchLatestAsync(CancellationToken ct)
 {
  string json;
  using (var client = CreateClient(TimeSpan.FromSeconds(20)))
  using (var response = await client.GetAsync(ReleaseApi, ct))
  {
   if (!response.IsSuccessStatusCode)
    throw new Exception("O GitHub respondeu HTTP " + (int)response.StatusCode + " ao verificar atualizações. Tente novamente mais tarde.");
   json = await response.Content.ReadAsStringAsync();
  }
  var data = new JavaScriptSerializer { MaxJsonLength = 4 * 1024 * 1024 }
   .Deserialize<Dictionary<string, object>>(json);
  object tagValue;
  string tag = data != null && data.TryGetValue("tag_name", out tagValue) ? tagValue as string : null;
  if (string.IsNullOrWhiteSpace(tag))
   throw new Exception("Resposta inesperada do GitHub ao verificar atualizações. Tente novamente mais tarde.");
  var info = new ReleaseInfo { Version = NormalizeVersion(tag) };
  info.InstallerName = "Nocturnal-" + info.Version + ".exe";
  object assetsValue;
  var assets = data.TryGetValue("assets", out assetsValue) ? assetsValue as IEnumerable : null;
  if (assets != null)
  {
   foreach (object entry in assets)
   {
    var asset = entry as Dictionary<string, object>;
    if (asset == null) continue;
    object nameValue, urlValue, sizeValue;
    string name = asset.TryGetValue("name", out nameValue) ? nameValue as string : null;
    string url = asset.TryGetValue("browser_download_url", out urlValue) ? urlValue as string : null;
    if (name == null || url == null || !url.StartsWith(DownloadPrefix, StringComparison.Ordinal)) continue;
    if (string.Equals(name, info.InstallerName, StringComparison.OrdinalIgnoreCase))
    {
     info.InstallerUrl = url;
     info.InstallerSize = asset.TryGetValue("size", out sizeValue) && sizeValue != null
      ? Convert.ToInt64(sizeValue) : 0;
    }
    else if (string.Equals(name, "SHA256SUMS.txt", StringComparison.OrdinalIgnoreCase))
    {
     info.SumsUrl = url;
    }
   }
  }
  return info;
 }

 // Baixa o SHA256SUMS.txt da release (quando existe) e devolve o hash esperado
 // do instalador, ou null se a release não traz o arquivo.
 internal static async Task<string> FetchExpectedHashAsync(ReleaseInfo info, CancellationToken ct)
 {
  if (info.SumsUrl == null) return null;
  string text;
  using (var client = CreateClient(TimeSpan.FromSeconds(20)))
  using (var response = await client.GetAsync(info.SumsUrl, ct))
  {
   if (!response.IsSuccessStatusCode)
    throw new Exception("Não consegui baixar a lista de verificação (SHA256SUMS.txt) da atualização. Nada foi instalado; tente novamente.");
   text = await response.Content.ReadAsStringAsync();
  }
  foreach (string line in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
  {
   string[] parts = line.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
   if (parts.Length < 2) continue;
   string file = parts[parts.Length - 1].TrimStart('*');
   if (string.Equals(Path.GetFileName(file), info.InstallerName, StringComparison.OrdinalIgnoreCase))
    return parts[0].Trim().ToLowerInvariant();
  }
  throw new Exception("A lista de verificação da atualização não contém " + info.InstallerName + ". Nada foi instalado; tente novamente mais tarde.");
 }

 internal static string ComputeSha256(string path)
 {
  using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
  using (var sha = SHA256.Create())
  {
   byte[] hash = sha.ComputeHash(stream);
   return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
  }
 }

 internal static void Verify(string path, ReleaseInfo info, string expectedHash)
 {
  var file = new FileInfo(path);
  if (!file.Exists || file.Length == 0)
   throw new Exception("O instalador baixado está vazio. Nada foi instalado; tente novamente.");
  if (info.InstallerSize > 0 && file.Length != info.InstallerSize)
   throw new Exception("O instalador baixado está incompleto (tamanho diferente do publicado). Nada foi instalado; tente novamente.");
  if (expectedHash != null && !string.Equals(ComputeSha256(path), expectedHash, StringComparison.OrdinalIgnoreCase))
   throw new Exception("A verificação de segurança (SHA256) do instalador falhou. O arquivo foi descartado e nada foi instalado; tente novamente.");
 }

 internal static string NormalizeVersion(string tag)
 {
  var parts = VersionParts(tag);
  int count = parts.Length;
  while (count > 2 && parts[count - 1] == 0) count--;
  return string.Join(".", parts.Take(count).Select(x => x.ToString()).ToArray());
 }

 internal static int CompareVersion(string a, string b)
 {
  int[] x = VersionParts(a), y = VersionParts(b);
  for (int i = 0; i < Math.Max(x.Length, y.Length); i++)
  {
   int d = (i < x.Length ? x[i] : 0) - (i < y.Length ? y[i] : 0);
   if (d != 0) return d;
  }
  return 0;
 }

 static int[] VersionParts(string version)
 {
  var parts = (version ?? "").Trim().TrimStart('v', 'V').Split('.');
  var result = new int[parts.Length];
  for (int i = 0; i < parts.Length; i++)
  {
   int n = 0;
   foreach (char c in parts[i])
   {
    if (c < '0' || c > '9') break;
    n = n * 10 + (c - '0');
   }
   result[i] = n;
  }
  return result;
 }
}

public class UpdateDialog : Form
{
 readonly Func<bool> hasActiveDownloads;
 readonly Action closeApp;
 Label message, status;
 DarkProgressBar progress;
 Button primaryButton, closeButton;
 CancellationTokenSource cancellation;
 bool busy, launching;
 string installerPath, latestVersion;

 public UpdateDialog(Func<bool> hasActiveDownloads, Action closeApp)
 {
  this.hasActiveDownloads = hasActiveDownloads;
  this.closeApp = closeApp;
  Text = "Nocturnal — Atualizar";
  ClientSize = new Size(560, 292);
  MinimumSize = new Size(560, 292);
  FormBorderStyle = FormBorderStyle.FixedDialog;
  MaximizeBox = false;
  MinimizeBox = false;
  StartPosition = FormStartPosition.CenterParent;
  TransferWindow.Style(this);

  message = new Label
  {
   Text = "Verificando se há uma versão nova do Nocturnal no GitHub…",
   Left = 18, Top = 16, Width = 524, Height = 92, ForeColor = NocturnalTheme.Muted
  };
  Controls.Add(message);
  progress = new DarkProgressBar { Left = 18, Top = 122, Width = 524, Height = 16, Style = ProgressBarStyle.Marquee };
  Controls.Add(progress);
  status = new Label { Left = 18, Top = 150, Width = 524, Height = 44, Text = "", ForeColor = NocturnalTheme.Accent };
  Controls.Add(status);
  primaryButton = TransferWindow.PrimaryButton("Atualizar agora", 296, 240, 156);
  primaryButton.Visible = false;
  primaryButton.Click += delegate { LaunchInstaller(); };
  Controls.Add(primaryButton);
  closeButton = TransferWindow.Button("Cancelar", 462, 240, 80);
  closeButton.Click += delegate
  {
   if (busy) { cancellation.Cancel(); closeButton.Enabled = false; status.Text = "Cancelando…"; }
   else Close();
  };
  Controls.Add(closeButton);
  CancelButton = closeButton;
  FormClosing += delegate(object sender, FormClosingEventArgs e)
  {
   if (busy && !launching) { e.Cancel = true; if (cancellation != null) cancellation.Cancel(); }
  };
  TransferWindow.FinishStyle(this);
 }

 public async Task<bool> StartAsync()
 {
  busy = true;
  cancellation = new CancellationTokenSource();
  try
  {
   var info = await AppUpdater.FetchLatestAsync(cancellation.Token);
   latestVersion = info.Version;
   if (AppUpdater.CompareVersion(info.Version, MainForm.CurrentVersion) <= 0)
   {
    Finish("Você já está na versão mais recente do Nocturnal (" + MainForm.CurrentVersion + ").",
     "Nenhuma atualização disponível no momento.");
    return false;
   }
   if (info.InstallerUrl == null)
    throw new Exception("A versão " + info.Version + " foi publicada, mas o instalador " + info.InstallerName +
     " ainda não está disponível para download. Tente novamente mais tarde.");

   message.Text = "Há uma nova versão do Nocturnal: " + info.Version +
    " (você está na " + MainForm.CurrentVersion + ").\n" +
    "Baixando o atualizador aqui mesmo, sem abrir o navegador. " +
    "Ele cria backup e preserva sua fila e as ferramentas.";
   status.Text = "Preparando o download…";
   string expectedHash = await AppUpdater.FetchExpectedHashAsync(info, cancellation.Token);

   string dir = Path.Combine(Path.GetTempPath(), "NocturnalUpdate");
   Directory.CreateDirectory(dir);
   installerPath = Path.Combine(dir, info.InstallerName);

   bool cached = false;
   if (File.Exists(installerPath))
   {
    try { AppUpdater.Verify(installerPath, info, expectedHash); cached = true; }
    catch { try { File.Delete(installerPath); } catch { } }
   }
   if (cached)
   {
    status.Text = "Atualizador já baixado e verificado.";
   }
   else
   {
    await DownloadInstallerAsync(info, cancellation.Token);
    status.Text = "Verificando o arquivo baixado…";
    progress.Style = ProgressBarStyle.Marquee;
    await Task.Run(delegate { AppUpdater.Verify(installerPath, info, expectedHash); });
   }

   busy = false;
   progress.Style = ProgressBarStyle.Continuous;
   progress.Value = 100;
   bool active = false;
   try { active = hasActiveDownloads != null && hasActiveDownloads(); } catch { }
   message.Text = "Atualização " + info.Version + " baixada e verificada.\n\n" +
    "Atualizar agora? O Nocturnal fecha, instala a versão nova e reabre sozinho." +
    (active ? "\nDownloads em andamento serão pausados; a fila fica preservada para continuar depois." : "");
   status.Text = expectedHash != null
    ? "Verificação de segurança (SHA256) aprovada."
    : "Tamanho conferido com o publicado no GitHub.";
   primaryButton.Visible = true;
   closeButton.Text = "Depois";
   closeButton.Enabled = true;
   AcceptButton = primaryButton;
   primaryButton.Focus();
   // O resultado é decidido no botão: espera o diálogo fechar.
   while (!IsDisposed && Visible && !launching)
    await Task.Delay(100);
   return launching;
  }
  catch (OperationCanceledException)
  {
   if (cancellation != null && cancellation.IsCancellationRequested)
    Finish("Download da atualização cancelado. Nada foi instalado.",
     "Você pode clicar em Atualizar quando quiser tentar de novo.");
   else
    Finish("A verificação de atualização demorou demais e foi interrompida. Nada foi instalado.",
     "Confira sua conexão com a internet e tente de novo.");
   return false;
  }
  catch (Exception ex)
  {
   Finish("Não foi possível atualizar agora.\n\n" + FriendlyError(ex),
    "Confira sua conexão com a internet e tente de novo.");
   return false;
  }
  finally
  {
   busy = false;
   if (cancellation != null) { cancellation.Dispose(); cancellation = null; }
  }
 }

 async Task DownloadInstallerAsync(AppUpdater.ReleaseInfo info, CancellationToken ct)
 {
  string part = installerPath + ".part";
  try
  {
   using (var client = AppUpdater.CreateClient(Timeout.InfiniteTimeSpan))
   using (var response = await client.GetAsync(info.InstallerUrl, HttpCompletionOption.ResponseHeadersRead, ct))
   {
    if (!response.IsSuccessStatusCode)
     throw new Exception("O GitHub respondeu HTTP " + (int)response.StatusCode +
      " ao baixar o atualizador. Tente novamente mais tarde.");
    long total = response.Content.Headers.ContentLength ?? info.InstallerSize;
    using (var input = await response.Content.ReadAsStreamAsync())
    using (var output = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
    {
     var buffer = new byte[81920];
     long done = 0;
     int read;
     while ((read = await input.ReadAsync(buffer, 0, buffer.Length, ct)) > 0)
     {
      await output.WriteAsync(buffer, 0, read, ct);
      done += read;
      if (!IsDisposed)
      {
       if (total > 0)
       {
        progress.Style = ProgressBarStyle.Continuous;
        progress.Value = (int)Math.Max(0, Math.Min(100, 100 * done / total));
        status.Text = "Baixando " + info.InstallerName + " — " +
         TransferWindow.Bytes(done) + " de " + TransferWindow.Bytes(total) +
         " (" + progress.Value + "%)";
       }
       else status.Text = "Baixando " + info.InstallerName + " — " + TransferWindow.Bytes(done);
      }
     }
    }
   }
   if (File.Exists(installerPath)) File.Delete(installerPath);
   File.Move(part, installerPath);
  }
  catch
  {
   try { if (File.Exists(part)) File.Delete(part); } catch { }
   throw;
  }
 }

 void LaunchInstaller()
 {
  if (launching || installerPath == null || !File.Exists(installerPath)) return;
  try
  {
   string installDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(
    Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
   int pid = Process.GetCurrentProcess().Id;
   var start = new ProcessStartInfo(installerPath,
    Engine.Quote(installDir) + " /quiet /reopen /waitpid=" + pid)
   {
    UseShellExecute = true,
    WorkingDirectory = Path.GetDirectoryName(installerPath)
   };
   if (Process.Start(start) == null)
    throw new Exception("O Windows não conseguiu abrir o atualizador.");
   launching = true;
   primaryButton.Enabled = false;
   closeButton.Enabled = false;
   status.Text = "Fechando o Nocturnal para instalar a versão " + latestVersion + "…";
   Close();
   if (closeApp != null) closeApp();
  }
  catch (Exception ex)
  {
   MessageBox.Show(this,
    "Não foi possível iniciar a atualização.\n\n" + FriendlyError(ex) +
    "\n\nO atualizador baixado continua em:\n" + installerPath,
    "Atualizar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
  }
 }

 void Finish(string text, string detail)
 {
  busy = false;
  if (IsDisposed) return;
  message.Text = text;
  status.Text = detail;
  progress.Style = ProgressBarStyle.Continuous;
  progress.Value = 0;
  primaryButton.Visible = false;
  closeButton.Text = "Fechar";
  closeButton.Enabled = true;
  AcceptButton = closeButton;
 }

 static string FriendlyError(Exception ex)
 {
  if (ex is HttpRequestException || ex is WebException)
   return "Falha de conexão ao falar com o GitHub. Detalhe: " + ex.Message;
  if (ex is UnauthorizedAccessException)
   return "O Windows negou acesso à pasta temporária ou ao atualizador (antivírus pode ter bloqueado). Detalhe: " + ex.Message;
  if (ex is IOException)
   return "Erro ao gravar o atualizador no disco. Confira o espaço livre e tente de novo. Detalhe: " + ex.Message;
  return ex.Message;
 }
}
