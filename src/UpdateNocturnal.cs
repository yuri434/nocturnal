using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

// Instalador/atualizador do Nocturnal (Nocturnal-X.Y.exe das releases).
// Funciona como primeira instalação e como atualização: instala em
// %LOCALAPPDATA%\Programs\Nocturnal, cria atalhos na Área de Trabalho e no
// Menu Iniciar, registra o protocolo nocturnal:// e abre o programa ao fim.
// Nunca sai em silêncio: mostra diálogo no início, no fim e em qualquer erro,
// e registra tudo em %LOCALAPPDATA%\Nocturnal\install.log.
class UpdateNocturnal
{
    const string Version = "0.35";
    static string logPath;

    static void Log(string message)
    {
        try
        {
            if (string.IsNullOrEmpty(logPath)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(logPath));
            File.AppendAllText(logPath,
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + Environment.NewLine);
        }
        catch { }
    }

    static string LocalAppData()
    {
        string path = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!string.IsNullOrEmpty(path)) return path;
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrEmpty(profile)) return Path.Combine(profile, "AppData", "Local");
        return Path.GetTempPath();
    }

    static void Extract(string resource, string destination)
    {
        using (Stream input = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
        {
            if (input == null)
                throw new Exception("Instalador incompleto (recurso \"" + resource + "\" ausente). Baixe o arquivo novamente da página de lançamentos.");
            using (Stream output = File.Create(destination)) input.CopyTo(output);
        }
    }

    static void CreateShortcut(string shortcutPath, string exe, string root)
    {
        Type shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType == null) throw new Exception("WScript.Shell indisponível.");
        object shell = Activator.CreateInstance(shellType);
        try
        {
            object shortcut = shellType.InvokeMember("CreateShortcut",
                BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
            try
            {
                Type type = shortcut.GetType();
                type.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { exe });
                type.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { root });
                type.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut,
                    new object[] { Path.Combine(root, "nocturnal.ico") + ",0" });
                type.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut,
                    new object[] { "Nocturnal - gerenciador de downloads" });
                type.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
            }
            finally { Marshal.ReleaseComObject(shortcut); }
        }
        finally { Marshal.ReleaseComObject(shell); }
    }

    static void RegisterProtocol(string exe, string root)
    {
        using (RegistryKey scheme = Registry.CurrentUser.CreateSubKey(@"Software\Classes\nocturnal"))
        {
            scheme.SetValue("", "URL:Nocturnal download");
            scheme.SetValue("URL Protocol", "");
            using (RegistryKey command = scheme.CreateSubKey(@"shell\open\command"))
                command.SetValue("", "\"" + exe + "\" \"%1\"");
            using (RegistryKey icon = scheme.CreateSubKey("DefaultIcon"))
                icon.SetValue("", "\"" + Path.Combine(root, "nocturnal.ico") + "\",0");
        }
    }

    [STAThread]
    static int Main(string[] args)
    {
        bool quiet = false;
        bool reopen = false;
        int waitPid = 0;
        string rootArg = null;
        foreach (string arg in args)
        {
            if (arg == "/quiet") quiet = true;
            else if (arg == "/reopen") reopen = true;
            else if (arg.StartsWith("/waitpid="))
                int.TryParse(arg.Substring("/waitpid=".Length), out waitPid);
            else if (rootArg == null) rootArg = arg;
        }

        string local = LocalAppData();
        logPath = Path.Combine(local, "Nocturnal", "install.log");
        string root = rootArg != null
            ? Path.GetFullPath(rootArg)
            : Path.Combine(local, "Programs", "Nocturnal");
        string exe = Path.Combine(root, "Nocturnal.exe");
        bool firstInstall = !File.Exists(exe);
        var warnings = new List<string>();

        try
        {
            Application.EnableVisualStyles();
            Log("Instalador " + Version + " iniciado. Destino: " + root +
                (firstInstall ? " (primeira instalação)" : " (atualização)"));

            if (!quiet)
            {
                DialogResult answer = MessageBox.Show(
                    (firstInstall ? "Instalar" : "Atualizar") + " o Nocturnal " + Version + "?\n\n" +
                    "Pasta de instalação:\n" + root + "\n\n" +
                    "Serão criados atalhos na Área de Trabalho e no Menu Iniciar" +
                    (firstInstall ? "." : ", preservando sua fila e as ferramentas baixadas."),
                    "Nocturnal " + Version, MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (answer != DialogResult.Yes)
                {
                    Log("Instalação cancelada pelo usuário.");
                    MessageBox.Show("Instalação cancelada. Nada foi alterado.",
                        "Nocturnal " + Version, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 2;
                }
            }

            // Atualização de dentro do app: espera o Nocturnal fechar (ele
            // pausa os downloads e salva a fila) antes de substituir os arquivos.
            if (waitPid > 0)
            {
                Log("Aguardando o Nocturnal (PID " + waitPid + ") fechar para atualizar.");
                DateTime deadline = DateTime.Now.AddMinutes(5);
                while (DateTime.Now < deadline)
                {
                    bool alive;
                    try
                    {
                        using (Process previous = Process.GetProcessById(waitPid))
                            alive = !previous.HasExited;
                    }
                    catch (ArgumentException) { alive = false; }
                    if (!alive) break;
                    System.Threading.Thread.Sleep(250);
                }
                Log("Processo anterior encerrado; seguindo com a atualização.");
            }

            int self = Process.GetCurrentProcess().Id;
            foreach (Process process in Process.GetProcessesByName("Nocturnal"))
            {
                if (process.Id != self)
                    throw new Exception("Feche o Nocturnal antes de " +
                        (firstInstall ? "instalar" : "atualizar") +
                        ". Seus downloads não serão interrompidos automaticamente.");
            }

            foreach (string resource in new[] { "app", "icon", "photo" })
                using (Stream test = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
                    if (test == null)
                        throw new Exception("Instalador incompleto (recurso \"" + resource +
                            "\" ausente). Baixe o arquivo novamente da página de lançamentos.");

            Directory.CreateDirectory(root);
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" +
                Guid.NewGuid().ToString("N").Substring(0, 6);
            string backup = Path.Combine(root, "backups", stamp);
            bool hasBackup = false;

            string queue = Path.Combine(local, "Nocturnal", "queue.json");
            if (rootArg != null)
            {
                DirectoryInfo parent = Directory.GetParent(root);
                DirectoryInfo grandparent = parent == null ? null : parent.Parent;
                if (grandparent != null)
                    queue = Path.Combine(grandparent.FullName, "Nocturnal", "queue.json");
            }
            if (File.Exists(queue))
            {
                Directory.CreateDirectory(backup);
                File.Copy(queue, Path.Combine(backup, "queue.json"));
                hasBackup = true;
            }
            foreach (string name in new[] { "nocturnal.ico", "nocturnal.png" })
            {
                string old = Path.Combine(root, name);
                if (File.Exists(old))
                {
                    Directory.CreateDirectory(backup);
                    File.Copy(old, Path.Combine(backup, name), true);
                    hasBackup = true;
                }
            }

            string temp = Path.Combine(root, "Nocturnal-update-" + stamp + ".tmp");
            try
            {
                Extract("app", temp);
                if (File.Exists(exe))
                {
                    Directory.CreateDirectory(backup);
                    File.Replace(temp, exe, Path.Combine(backup, "Nocturnal.exe"));
                    hasBackup = true;
                }
                else File.Move(temp, exe);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
            Extract("icon", Path.Combine(root, "nocturnal.ico"));
            Extract("photo", Path.Combine(root, "nocturnal.png"));
            Log("Arquivos instalados em " + root + (hasBackup ? ". Backup: " + backup : "."));

            foreach (Environment.SpecialFolder folder in new[]
                { Environment.SpecialFolder.Desktop, Environment.SpecialFolder.Programs })
            {
                try
                {
                    string dir = Environment.GetFolderPath(folder);
                    if (string.IsNullOrEmpty(dir)) throw new Exception("pasta não encontrada");
                    CreateShortcut(Path.Combine(dir, "Nocturnal.lnk"), exe, root);
                    Log("Atalho criado em " + dir);
                }
                catch (Exception ex)
                {
                    warnings.Add("Não consegui criar o atalho em " + folder + ": " + ex.Message);
                    Log("Falha no atalho " + folder + ": " + ex);
                }
            }

            try
            {
                RegisterProtocol(exe, root);
                Log("Protocolo nocturnal:// registrado.");
            }
            catch (Exception ex)
            {
                warnings.Add("Não consegui registrar a integração com a extensão (nocturnal://): " + ex.Message);
                Log("Falha ao registrar protocolo: " + ex);
            }

            if (!quiet)
            {
                string message = "Nocturnal " + Version + " instalado com sucesso.\n\n" +
                    "Pasta: " + root + "\n" +
                    (warnings.Count == 0 ? "Atalhos criados na Área de Trabalho e no Menu Iniciar.\n" : "") +
                    (hasBackup ? "Backup da versão anterior em:\n" + backup + "\n" : "") +
                    (warnings.Count > 0 ? "\nAvisos:\n- " + string.Join("\n- ", warnings.ToArray()) + "\n" : "") +
                    "\nClique em OK para abrir o Nocturnal agora.";
                MessageBox.Show(message, "Nocturnal " + Version,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            if (!quiet || reopen)
            {
                var start = new ProcessStartInfo(exe) { WorkingDirectory = root, UseShellExecute = true };
                Process app = Process.Start(start);
                if (app == null) throw new Exception("O Windows não conseguiu abrir " + exe + ".");
                if (app.WaitForExit(2000))
                    throw new Exception("O Nocturnal foi instalado, mas fechou logo ao abrir (código " +
                        app.ExitCode + "). Isso costuma ser antivírus ou falta do .NET Framework 4.8. " +
                        "Tente abrir pelo atalho na Área de Trabalho; se continuar, envie o log abaixo.");
                Log("Nocturnal aberto (PID " + app.Id + ").");
            }

            Console.WriteLine("INSTALLED " + exe + "\nLOG " + logPath);
            Log("Instalação concluída com sucesso.");
            return 0;
        }
        catch (Exception ex)
        {
            Log("ERRO: " + ex);
            if (reopen)
            {
                // Atualização de dentro do app: se falhar, tenta reabrir o
                // Nocturnal anterior para o usuário não ficar sem programa.
                try
                {
                    bool running = false;
                    foreach (Process process in Process.GetProcessesByName("Nocturnal"))
                        if (process.Id != Process.GetCurrentProcess().Id) running = true;
                    if (!running && File.Exists(exe))
                    {
                        Process.Start(new ProcessStartInfo(exe)
                            { WorkingDirectory = root, UseShellExecute = true });
                        Log("Nocturnal anterior reaberto após a falha.");
                    }
                }
                catch (Exception reopenError) { Log("Falha ao reabrir o Nocturnal anterior: " + reopenError); }
            }
            if (!quiet || reopen)
            {
                try
                {
                    MessageBox.Show(
                        "Não foi possível concluir a instalação do Nocturnal " + Version + ".\n\n" +
                        "Motivo: " + ex.Message + "\n\n" +
                        "Se o antivírus ou o Windows SmartScreen bloqueou o arquivo, libere o " +
                        "Nocturnal-" + Version + ".exe e tente de novo.\n\n" +
                        "Detalhes registrados em:\n" + logPath,
                        "Instalação não concluída", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch { }
            }
            Console.Error.WriteLine(ex.Message + "\nLOG " + logPath);
            return 1;
        }
    }
}
