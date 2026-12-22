using System;
using System.Diagnostics;
using System.IO;

// Login do navegador para sites que pedem verificação (ex.: YouTube com
// "Sign in to confirm you're not a bot"). Desligado por padrão: só passa
// --cookies-from-browser ao yt-dlp se o usuário ativar em Opções e escolher
// o navegador. Nenhum cookie é lido ou guardado pelo Nocturnal; quem lê é o
// yt-dlp, na hora do download, direto do perfil do navegador escolhido.
public static class BrowserLogin
{
 public static readonly string[] Browsers = { "chrome", "edge", "firefox", "brave", "opera" };
 public static readonly string[] BrowserNames = { "Google Chrome", "Microsoft Edge", "Mozilla Firefox", "Brave", "Opera" };

 static string Config
 {
  get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nocturnal", "browser-login.txt"); }
 }

 // Retorna o navegador escolhido ("chrome", "edge"...) ou "" se desligado.
 public static string Load()
 {
  try
  {
   string value = File.ReadAllText(Config).Trim().ToLowerInvariant();
   foreach (string browser in Browsers) if (value == browser) return browser;
  }
  catch { }
  return "";
 }

 public static void Store(string browser)
 {
  string value = "";
  foreach (string known in Browsers) if (browser == known) value = known;
  Directory.CreateDirectory(Path.GetDirectoryName(Config));
  File.WriteAllText(Config, value);
 }

 public static bool Enabled { get { return Load().Length > 0; } }

 public static string DisplayName(string browser)
 {
  for (int i = 0; i < Browsers.Length; i++) if (Browsers[i] == browser) return BrowserNames[i];
  return browser;
 }

 // Trecho de argumentos do yt-dlp, vazio quando a opção está desligada.
 public static string Arguments()
 {
  string browser = Load();
  return browser.Length == 0 ? "" : "--cookies-from-browser " + browser + " ";
 }

 // Runtime JavaScript (deno) que o yt-dlp exige para o YouTube e outros
 // sites; vazio se o deno.exe ainda não estiver na pasta tools.
 public static string JsRuntimeArguments(string tools)
 {
  string deno = Path.Combine(tools, "deno.exe");
  return File.Exists(deno) ? "--js-runtimes " + Engine.Quote("deno:" + deno) + " " : "";
 }
 // O Chrome trava o banco de cookies enquanto está aberto e o yt-dlp falha
 // com "Could not copy Chrome cookie database". Avisar antes de baixar
 // evita o erro; o Firefox não tem esse problema na prática.
 public static bool ChromeSelectedAndRunning()
 {
  if (Load() != "chrome") return false;
  try
  {
   Process[] running = Process.GetProcessesByName("chrome");
   bool any = running.Length > 0;
   foreach (Process process in running) process.Dispose();
   return any;
  }
  catch { return false; }
 }
}
