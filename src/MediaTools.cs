using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

// Ferramentas de mídia (yt-dlp, ffmpeg, ffprobe, deno) vivem na pasta tools ao lado
// do Nocturnal.exe. Quem instala pela primeira vez não tem essa pasta, e antes
// isso virava o erro cru do Windows "O sistema não pode encontrar o arquivo
// especificado". Agora o Nocturnal explica em português e oferece baixar as
// ferramentas das fontes oficiais, sempre com confirmação do usuário antes de
// baixar ou executar qualquer binário.
public static class MediaTools
{
 public static string ToolsDir
 {
  get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tools"); }
 }

 public static readonly string[] All = { "yt-dlp.exe", "ffmpeg.exe", "ffprobe.exe", "deno.exe" };

 const string YtDlpUrl = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe";
 const string FfmpegZipUrl = "https://github.com/yt-dlp/FFmpeg-Builds/releases/download/latest/ffmpeg-master-latest-win64-gpl.zip";
 const string DenoZipUrl = "https://github.com/denoland/deno/releases/latest/download/deno-x86_64-pc-windows-msvc.zip";

 public static List<string> Missing(IEnumerable<string> needed)
 {
  var missing = new List<string>();
  foreach (string toolName in needed)
  {
   string toolPath = Path.Combine(ToolsDir, toolName);
   if (!File.Exists(toolPath) || new FileInfo(toolPath).Length == 0) missing.Add(toolName);
  }
  return missing;
 }

 public static string MissingMessage(List<string> missing)
 {
  return "Faltam ferramentas de mídia do Nocturnal: " + string.Join(", ", missing.ToArray()) + ".\n"
   + "Elas ficam na pasta tools, ao lado do Nocturnal.exe, e são necessárias para baixar vídeo/MP3, converter e recortar.\n"
   + "Use Opções → Baixar/atualizar ferramentas para instalá-las automaticamente.";
 }

 // Garante as ferramentas pedidas. Se faltar alguma, mostra o diálogo com a
 // explicação e a oferta de download; retorna true só se, ao final, todos os
 // arquivos existirem. Nunca baixa nem executa nada sem o usuário confirmar.
 public static async Task<bool> EnsureAsync(IWin32Window owner, params string[] needed)
 {
  if (Missing(needed).Count == 0) return true;
  using (var dialog = new MediaToolsDialog(needed, false))
  {
   dialog.ShowDialog(owner);
  }
  return Missing(needed).Count == 0;
 }

 // Entrada do menu Opções/Ferramentas: baixa ou atualiza as três ferramentas.
 public static void ShowManager(IWin32Window owner)
 {
  using (var dialog = new MediaToolsDialog(All, true))
  {
   dialog.ShowDialog(owner);
  }
 }

 internal static async Task DownloadAsync(List<string> wanted, IProgress<string> status, IProgress<int> percent, CancellationToken ct)
 {
  Directory.CreateDirectory(ToolsDir);
  try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12 | (SecurityProtocolType)12288; } catch { } // TLS 1.2 + 1.3
  using (var client = new HttpClient())
  {
   client.Timeout = Timeout.InfiniteTimeSpan;
   client.DefaultRequestHeaders.UserAgent.ParseAdd("Nocturnal/" + MainForm.CurrentVersion + " (+https://github.com/yuri434/nocturnal)");
   if (wanted.Contains("yt-dlp.exe"))
   {
    status.Report("Baixando yt-dlp.exe do GitHub oficial (yt-dlp/yt-dlp)…");
    string temp = Path.Combine(ToolsDir, "yt-dlp.exe.download");
    await DownloadFileAsync(client, YtDlpUrl, temp, percent, ct);
    Replace(temp, Path.Combine(ToolsDir, "yt-dlp.exe"));
   }
   if (wanted.Contains("ffmpeg.exe") || wanted.Contains("ffprobe.exe"))
   {
    status.Report("Baixando FFmpeg do GitHub oficial (yt-dlp/FFmpeg-Builds)… pode demorar, o pacote é grande.");
    string zip = Path.Combine(ToolsDir, "ffmpeg.zip.download");
    string extractDir = Path.Combine(ToolsDir, ".ffmpeg-extract");
    try
    {
     await DownloadFileAsync(client, FfmpegZipUrl, zip, percent, ct);
     status.Report("Extraindo ffmpeg.exe e ffprobe.exe…");
     percent.Report(-1);
     await Task.Run(delegate { ExtractTools(zip, extractDir, new[] { "ffmpeg.exe", "ffprobe.exe" }); }, ct);
     foreach (string name in new[] { "ffmpeg.exe", "ffprobe.exe" })
     {
      string source = Path.Combine(extractDir, name);
      if (!File.Exists(source)) throw new Exception("O pacote do FFmpeg não continha " + name + ".");
      Replace(source, Path.Combine(ToolsDir, name));
     }
    }
    finally
    {
     try { if (File.Exists(zip)) File.Delete(zip); } catch { }
     try { if (Directory.Exists(extractDir)) Directory.Delete(extractDir, true); } catch { }
    }
   }
   if (wanted.Contains("deno.exe"))
   {
    status.Report("Baixando deno.exe do GitHub oficial (denoland/deno)… é o runtime JavaScript que o yt-dlp exige para o YouTube.");
    string zip = Path.Combine(ToolsDir, "deno.zip.download");
    string extractDir = Path.Combine(ToolsDir, ".deno-extract");
    try
    {
     await DownloadFileAsync(client, DenoZipUrl, zip, percent, ct);
     status.Report("Extraindo deno.exe…");
     percent.Report(-1);
     await Task.Run(delegate { ExtractTools(zip, extractDir, new[] { "deno.exe" }); }, ct);
     string source = Path.Combine(extractDir, "deno.exe");
     if (!File.Exists(source)) throw new Exception("O pacote do Deno não continha deno.exe.");
     Replace(source, Path.Combine(ToolsDir, "deno.exe"));
    }
    finally
    {
     try { if (File.Exists(zip)) File.Delete(zip); } catch { }
     try { if (Directory.Exists(extractDir)) Directory.Delete(extractDir, true); } catch { }
    }
   }
  }
  // Verificação: os arquivos existem e executam respondendo --version/-version.
  foreach (string name in wanted)
  {
   ct.ThrowIfCancellationRequested();
   status.Report("Verificando " + name + "…");
   percent.Report(-1);
   string version = await Task.Run(delegate { return ProbeVersion(name); }, ct);
   if (version == null)
    throw new Exception(name + " foi baixado, mas não executou corretamente. Apague a pasta tools e tente de novo, ou baixe manualmente conforme o README.");
   status.Report(name + " pronto (" + version + ").");
  }
 }

 static async Task DownloadFileAsync(HttpClient client, string url, string destination, IProgress<int> percent, CancellationToken ct)
 {
  using (var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct))
  {
   if (!response.IsSuccessStatusCode)
    throw new Exception("O servidor respondeu HTTP " + (int)response.StatusCode + " ao baixar " + Path.GetFileName(destination) + ". Tente novamente mais tarde.");
   long total = response.Content.Headers.ContentLength ?? -1;
   using (var input = await response.Content.ReadAsStreamAsync())
   using (var output = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
   {
    var buffer = new byte[81920];
    long done = 0;
    int read;
    while ((read = await input.ReadAsync(buffer, 0, buffer.Length, ct)) > 0)
    {
     await output.WriteAsync(buffer, 0, read, ct);
     done += read;
     percent.Report(total > 0 ? (int)Math.Min(100, 100 * done / total) : -1);
    }
   }
  }
  if (!File.Exists(destination) || new FileInfo(destination).Length == 0)
   throw new Exception("O download de " + Path.GetFileName(destination) + " terminou vazio. Tente novamente.");
 }

 static void ExtractTools(string zipPath, string extractDir, string[] names)
 {
  if (Directory.Exists(extractDir)) Directory.Delete(extractDir, true);
  Directory.CreateDirectory(extractDir);
  using (var archive = ZipFile.OpenRead(zipPath))
  {
   foreach (var entry in archive.Entries)
   {
    string entryName = Path.GetFileName(entry.FullName);
    bool wanted = false;
    foreach (string name in names)
     if (string.Equals(entryName, name, StringComparison.OrdinalIgnoreCase)) wanted = true;
    if (!wanted) continue;
    // Só extrai os executáveis pedidos, pelo nome, sem confiar no caminho do ZIP.
    entry.ExtractToFile(Path.Combine(extractDir, entryName.ToLowerInvariant()), true);
   }
  }
 }

 static void Replace(string source, string destination)
 {
  if (File.Exists(destination)) File.Replace(source, destination, null);
  else File.Move(source, destination);
 }

 static string ProbeVersion(string toolName)
 {
  string exe = Path.Combine(ToolsDir, toolName);
  if (!File.Exists(exe)) return null;
  string args = (toolName == "yt-dlp.exe" || toolName == "deno.exe") ? "--version" : "-version";
  try
  {
   using (var p = new Process())
   {
    p.StartInfo = new ProcessStartInfo(exe, args)
    {
     UseShellExecute = false,
     CreateNoWindow = true,
     RedirectStandardOutput = true,
     RedirectStandardError = true
    };
    p.Start();
    string output = p.StandardOutput.ReadToEnd();
    p.StandardError.ReadToEnd();
    if (!p.WaitForExit(20000)) { try { p.Kill(); } catch { } return null; }
    if (p.ExitCode != 0) return null;
    string[] outputLines = (output ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
    return outputLines.Length > 0 ? outputLines[0].Trim() : "versão não informada";
   }
  }
  catch { return null; }
 }
}

public class MediaToolsDialog : Form
{
 readonly string[] needed;
 readonly bool updateAll;
 Label message, status;
 DarkProgressBar progress;
 Button downloadButton, closeButton;
 CancellationTokenSource cancellation;
 bool busy, finished;

 public MediaToolsDialog(string[] needed, bool updateAll)
 {
  this.needed = needed;
  this.updateAll = updateAll;
  Text = "Nocturnal — Ferramentas de mídia";
  ClientSize = new Size(580, 318);
  MinimumSize = new Size(580, 318);
  FormBorderStyle = FormBorderStyle.FixedDialog;
  MaximizeBox = false;
  MinimizeBox = false;
  StartPosition = FormStartPosition.CenterParent;
  TransferWindow.Style(this);

  var missing = MediaTools.Missing(needed);
  string intro;
  if (updateAll)
   intro = "O Nocturnal usa quatro ferramentas livres para baixar vídeo/MP3, converter e recortar:\n"
    + "• yt-dlp.exe — do projeto oficial yt-dlp no GitHub\n"
    + "• ffmpeg.exe e ffprobe.exe — do FFmpeg-Builds oficial no GitHub\n"
    + "• deno.exe — do projeto oficial Deno no GitHub (runtime JavaScript que o YouTube exige)\n\n"
    + (missing.Count == 0
      ? "Todas já estão instaladas na pasta tools. Baixar de novo atualiza para a versão mais recente."
      : "Faltando agora: " + string.Join(", ", missing.ToArray()) + ".")
    + "\nO download do FFmpeg é grande (dezenas de MB) e pode levar alguns minutos.";
  else
   intro = "Para baixar vídeo/MP3, converter ou recortar, o Nocturnal precisa de ferramentas que ainda não estão instaladas:\n\n"
    + "Faltando: " + string.Join(", ", missing.ToArray()) + "\n\n"
    + "Posso baixar automaticamente das fontes oficiais no GitHub (yt-dlp, FFmpeg-Builds e Deno) "
    + "para a pasta tools, ao lado do Nocturnal.exe. O pacote do FFmpeg é grande (dezenas de MB). "
    + "Nada é baixado nem executado sem a sua confirmação.";
  message = new Label { Text = intro, Left = 18, Top = 16, Width = 544, Height = 154, ForeColor = NocturnalTheme.Muted };
  Controls.Add(message);
  progress = new DarkProgressBar { Left = 18, Top = 180, Width = 544, Height = 16, Visible = false };
  Controls.Add(progress);
  status = new Label { Left = 18, Top = 206, Width = 544, Height = 44, Text = "", ForeColor = NocturnalTheme.Accent };
  Controls.Add(status);
  downloadButton = TransferWindow.PrimaryButton(updateAll ? "Baixar/atualizar" : "Baixar ferramentas", 306, 266, 158);
  downloadButton.Click += async delegate { await StartDownload(); };
  Controls.Add(downloadButton);
  closeButton = TransferWindow.Button(updateAll ? "Fechar" : "Agora não", 474, 266, 88);
  closeButton.Click += delegate { if (busy) { cancellation.Cancel(); closeButton.Enabled = false; status.Text = "Cancelando…"; } else Close(); };
  Controls.Add(closeButton);
  AcceptButton = downloadButton;
  CancelButton = closeButton;
  FormClosing += delegate(object sender, FormClosingEventArgs e)
  {
   if (busy) { e.Cancel = true; cancellation.Cancel(); }
  };
  TransferWindow.FinishStyle(this);
 }

 async Task StartDownload()
 {
  if (busy) return;
  busy = true;
  cancellation = new CancellationTokenSource();
  downloadButton.Enabled = false;
  closeButton.Text = "Cancelar";
  progress.Visible = true;
  progress.Style = ProgressBarStyle.Marquee;
  var wanted = new List<string>(updateAll ? MediaTools.All : needed);
  var statusProgress = new Progress<string>(delegate(string text) { if (!IsDisposed) status.Text = text; });
  var percentProgress = new Progress<int>(delegate(int value)
  {
   if (IsDisposed) return;
   if (value < 0) progress.Style = ProgressBarStyle.Marquee;
   else { progress.Style = ProgressBarStyle.Continuous; progress.Value = Math.Max(0, Math.Min(100, value)); }
  });
  try
  {
   await MediaTools.DownloadAsync(wanted, statusProgress, percentProgress, cancellation.Token);
   finished = true;
   progress.Style = ProgressBarStyle.Continuous;
   progress.Value = 100;
   status.Text = "Ferramentas instaladas e verificadas na pasta tools. Já pode baixar vídeo/MP3, converter e recortar.";
   message.Text = "Pronto! yt-dlp, ffmpeg, ffprobe e deno estão na pasta tools, ao lado do Nocturnal.exe.";
   downloadButton.Visible = false;
   closeButton.Text = "Fechar";
   AcceptButton = closeButton;
  }
  catch (OperationCanceledException)
  {
   status.Text = "Download cancelado. Nenhuma ferramenta foi instalada nesta tentativa.";
  }
  catch (Exception ex)
  {
   status.Text = "Não foi possível baixar as ferramentas.\nConfira sua conexão e tente de novo. Detalhe: " + ex.Message;
  }
  finally
  {
   busy = false;
   if (cancellation != null) { cancellation.Dispose(); cancellation = null; }
   if (!IsDisposed)
   {
    closeButton.Enabled = true;
    if (!finished) { downloadButton.Enabled = true; closeButton.Text = updateAll ? "Fechar" : "Agora não"; }
   }
  }
 }
}
