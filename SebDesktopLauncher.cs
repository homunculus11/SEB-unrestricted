using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Windows.Forms;

internal static class SebDesktopLauncher
{
    [STAThread]
    private static void Main(string[] args)
    {
        var directory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SafeExamBrowser-App");
        var runtime = Path.Combine(directory, "SafeExamBrowser.exe");
        var quizConfiguration = Path.Combine(directory, "computer-science-practice.seb");
        var bundledServer = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "moodle-test", "installation", "server");

        try
        {
            if (!File.Exists(runtime))
            {
                throw new FileNotFoundException("The Safe Exam Browser application files are missing.", runtime);
            }

            if (args.Length > 1)
            {
                throw new ArgumentException("Open one Moodle exam configuration at a time.");
            }

            var useLocalTest = false;
            var selected = args.Length == 0 ? PromptForExam(out useLocalTest) : args[0];
            if (selected == null)
            {
                return;
            }

            var configuration = useLocalTest ? quizConfiguration : ResolveConfiguration(selected);

            if (Process.GetProcessesByName("SafeExamBrowser").Length != 0)
            {
                throw new InvalidOperationException("Safe Exam Browser is already running. Quit the current session before opening another exam.");
            }

            if (useLocalTest)
            {
                if (!File.Exists(quizConfiguration))
                {
                    throw new FileNotFoundException("The local Moodle quiz configuration is missing.", quizConfiguration);
                }

                EnsureLocalMoodleRunning(bundledServer);
                RefreshQuizConfiguration(directory, bundledServer, quizConfiguration);
            }
            ArchivePreviousCrashLog();

            Process.Start(new ProcessStartInfo
            {
                FileName = runtime,
                WorkingDirectory = directory,
                Arguments = Quote(configuration),
                UseShellExecute = false
            });
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Safe Exam Browser could not start",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static string PromptForExam(out bool useLocalTest)
    {
        useLocalTest = false;
        using (var form = new Form())
        using (var url = new TextBox())
        using (var label = new Label())
        using (var open = new Button())
        using (var local = new Button())
        using (var cancel = new Button())
        {
            form.Text = "Open a Moodle exam in Safe Exam Browser";
            form.Width = 650;
            form.Height = 190;
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.MaximizeBox = false;
            form.MinimizeBox = false;
            form.ShowInTaskbar = true;

            label.Text = "Paste the Moodle quiz page URL or its Safe Exam Browser link:";
            label.Left = 16;
            label.Top = 16;
            label.Width = 600;
            form.Controls.Add(label);

            url.Left = 16;
            url.Top = 44;
            url.Width = 600;
            form.Controls.Add(url);

            open.Text = "Open exam";
            open.Left = 16;
            open.Top = 85;
            open.Width = 120;
            open.DialogResult = DialogResult.OK;
            form.Controls.Add(open);
            form.AcceptButton = open;

            local.Text = "Local test quiz";
            local.Left = 148;
            local.Top = 85;
            local.Width = 120;
            local.DialogResult = DialogResult.Retry;
            form.Controls.Add(local);

            cancel.Text = "Cancel";
            cancel.Left = 496;
            cancel.Top = 85;
            cancel.Width = 120;
            cancel.DialogResult = DialogResult.Cancel;
            form.Controls.Add(cancel);
            form.CancelButton = cancel;

            var result = form.ShowDialog();
            useLocalTest = result == DialogResult.Retry;
            return result == DialogResult.OK ? url.Text.Trim() : useLocalTest ? string.Empty : null;
        }
    }

    private static string ResolveConfiguration(string input)
    {
        if (File.Exists(input) && Path.GetExtension(input).Equals(".seb", StringComparison.OrdinalIgnoreCase))
        {
            return Path.GetFullPath(input);
        }

        Uri uri;
        if (!Uri.TryCreate(input, UriKind.Absolute, out uri) || string.IsNullOrEmpty(uri.Host) ||
            (uri.Scheme != "http" && uri.Scheme != "https" && uri.Scheme != "seb" && uri.Scheme != "sebs"))
        {
            throw new ArgumentException("Enter a Moodle quiz URL, a seb:// or sebs:// link, or an existing .seb file.");
        }

        var scheme = uri.Scheme == "http" ? "seb" : uri.Scheme == "https" ? "sebs" : uri.Scheme;
        const string quizPage = "/mod/quiz/view.php";
        if (uri.AbsolutePath.EndsWith(quizPage, StringComparison.OrdinalIgnoreCase))
        {
            var id = GetPositiveQueryValue(uri.Query, "id");
            if (id == null)
            {
                throw new ArgumentException("The Moodle quiz URL must contain a numeric id parameter.");
            }

            var prefix = uri.AbsolutePath.Substring(0, uri.AbsolutePath.Length - quizPage.Length);
            return scheme + "://" + uri.Authority + prefix + "/mod/quiz/accessrule/seb/config.php?cmid=" + id;
        }

        if (uri.Scheme == "seb" || uri.Scheme == "sebs" ||
            uri.AbsolutePath.EndsWith(".seb", StringComparison.OrdinalIgnoreCase) ||
            uri.AbsolutePath.EndsWith("/mod/quiz/accessrule/seb/config.php", StringComparison.OrdinalIgnoreCase))
        {
            return scheme + "://" + uri.Authority + uri.PathAndQuery;
        }

        throw new ArgumentException("Open a Moodle quiz page ending in /mod/quiz/view.php?id=..., or paste its SEB configuration link.");
    }

    private static string GetPositiveQueryValue(string query, string name)
    {
        foreach (var pair in query.TrimStart('?').Split('&'))
        {
            var parts = pair.Split(new[] { '=' }, 2);
            int value;
            if (parts.Length == 2 && parts[0].Equals(name, StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(Uri.UnescapeDataString(parts[1]), out value) && value > 0)
            {
                return value.ToString();
            }
        }

        return null;
    }

    private static void ArchivePreviousCrashLog()
    {
        // A previous abnormal shutdown leaves a crash report marker. SEB shows
        // a modal crash dialog before loading the exam, often behind Chrome.
        // Keep the report for diagnosis while allowing the new launch to run.
        if (Process.GetProcessesByName("SafeExamBrowser").Length != 0)
        {
            return;
        }

        var applicationData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SafeExamBrowser");
        var crashLog = Path.Combine(applicationData, "Temp", "CrashLog.txt");
        if (!File.Exists(crashLog))
        {
            return;
        }

        var archiveDirectory = Path.Combine(applicationData, "Logs");
        Directory.CreateDirectory(archiveDirectory);
        var archive = Path.Combine(archiveDirectory, "CrashLog-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N") + ".txt");
        File.Move(crashLog, archive);
    }

    private static void RefreshQuizConfiguration(string applicationDirectory, string serverDirectory, string outputPath)
    {
        var php = Path.Combine(serverDirectory, "php", "php.exe");
        var moodleConfig = Path.Combine(serverDirectory, "moodle45", "config.php");
        var exporter = Path.Combine(applicationDirectory, "export_computer_science_seb.php");

        if (!File.Exists(php) || !File.Exists(moodleConfig) || !File.Exists(exporter))
        {
            throw new FileNotFoundException("The local Moodle configuration exporter is missing.");
        }

        using (var process = Process.Start(new ProcessStartInfo
        {
            FileName = php,
            Arguments = string.Join(" ", new[] { exporter, moodleConfig, outputPath }.Select(Quote)),
            WorkingDirectory = serverDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true
        }))
        {
            if (!process.WaitForExit(30000))
            {
                process.Kill();
                throw new TimeoutException("Moodle took too long to update the exam configuration.");
            }

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException("Moodle could not update the exam configuration: " + process.StandardError.ReadToEnd());
            }
        }
    }

    private static void EnsureLocalMoodleRunning(string serverDirectory)
    {
        if (MoodleIsReady())
        {
            return;
        }

        var mysql = Path.Combine(serverDirectory, "mysql", "bin", "mysqld.exe");
        var apache = Path.Combine(serverDirectory, "apache", "bin", "httpd.exe");

        if (!File.Exists(mysql) || !File.Exists(apache))
        {
            throw new FileNotFoundException("The local Moodle server files are missing.");
        }

        if (!Process.GetProcessesByName("mysqld").Any())
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = mysql,
                Arguments = "--defaults-file=mysql\\bin\\my.ini --standalone",
                WorkingDirectory = serverDirectory,
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }

        if (!Process.GetProcessesByName("httpd").Any())
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = apache,
                WorkingDirectory = serverDirectory,
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }

        for (var attempt = 0; attempt < 30; attempt++)
        {
            if (MoodleIsReady())
            {
                return;
            }

            Thread.Sleep(1000);
        }

        throw new InvalidOperationException("The local Moodle exam did not become available. Check that ports 80 and 3306 are free, then try again.");
    }

    private static bool MoodleIsReady()
    {
        try
        {
            var request = (HttpWebRequest)WebRequest.Create("http://127.0.0.1/mod/quiz/view.php?id=2");
            request.Timeout = 2000;
            request.ReadWriteTimeout = 2000;
            using (var response = (HttpWebResponse)request.GetResponse())
            {
                return response.StatusCode == HttpStatusCode.OK;
            }
        }
        catch (WebException)
        {
            return false;
        }
    }

    private static string Quote(string argument)
    {
        var quoted = new StringBuilder("\"");
        var backslashes = 0;

        foreach (var character in argument)
        {
            if (character == '\\')
            {
                backslashes++;
            }
            else if (character == '"')
            {
                quoted.Append('\\', backslashes * 2 + 1);
                quoted.Append('"');
                backslashes = 0;
            }
            else
            {
                quoted.Append('\\', backslashes);
                quoted.Append(character);
                backslashes = 0;
            }
        }

        quoted.Append('\\', backslashes * 2);
        quoted.Append('"');
        return quoted.ToString();
    }
}
