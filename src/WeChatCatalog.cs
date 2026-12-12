using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace TelegramManager;

public sealed class WeChatCatalog(Manager manager)
{
    static readonly string[] ExeNames = ["WeChat.exe", "Weixin.exe"];

    public string? Detect()
    {
        Func<IEnumerable<string>>[] sources =
        [
            () => [manager.Config.WeChatClient], RunningPaths,
            RegistryPaths, ShortcutPaths, CommonPaths
        ];
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var source in sources)
        foreach (var candidate in ReadCandidates(source))
        {
            try
            {
                if (!Path.IsPathFullyQualified(candidate)) continue;
                var path = Path.GetFullPath(candidate);
                if (seen.Add(path) && File.Exists(path))
                {
                    Manager.VerifyWeChatClient(path);
                    return path;
                }
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or ArgumentException
                or UnauthorizedAccessException or System.ComponentModel.Win32Exception) { }
        }
        return null;
    }

    static IEnumerable<string> ReadCandidates(Func<IEnumerable<string>> source)
    {
        using var candidates = source().GetEnumerator();
        while (true)
        {
            try { if (!candidates.MoveNext()) break; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            { break; }
            yield return candidates.Current;
        }
    }

    static IEnumerable<string> RunningPaths()
    {
        foreach (var name in new[] { "WeChat", "Weixin" })
        foreach (var process in Process.GetProcessesByName(name))
        {
            string? path = null;
            using (process)
            {
                try { path = process.MainModule?.FileName; }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
            }
            if (path != null) yield return path;
        }
    }

    static IEnumerable<string> RegistryPaths()
    {
        foreach (var hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            using var root = RegistryKey.OpenBaseKey(hive, view);
            foreach (var exe in ExeNames)
            {
                using var app = root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths\" + exe);
                if (app?.GetValue(null) is string registered) yield return registered.Trim('"');
            }

            using var uninstall = root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall");
            foreach (var name in uninstall?.GetSubKeyNames() ?? [])
            {
                using var entry = uninstall!.OpenSubKey(name);
                if (entry?.GetValue("DisplayName") is not string title) continue;
                if (!title.Contains("微信", StringComparison.OrdinalIgnoreCase) &&
                    !title.Contains("WeChat", StringComparison.OrdinalIgnoreCase) &&
                    !title.Contains("Weixin", StringComparison.OrdinalIgnoreCase)) continue;
                if (entry.GetValue("InstallLocation") is string location && !string.IsNullOrWhiteSpace(location))
                {
                    var folder = location.Trim('"');
                    foreach (var exe in ExeNames) yield return Path.Combine(folder, exe);
                }
                if (entry.GetValue("DisplayIcon") is string icon)
                {
                    var path = icon.EndsWith(",0", StringComparison.Ordinal) ? icon[..^2].Trim('"') : icon.Trim('"');
                    yield return path;
                }
            }

            foreach (var relative in new[]
            {
                @"Software\Tencent\WeChat",
                @"Software\Tencent\Weixin",
                @"Software\WOW6432Node\Tencent\WeChat",
                @"Software\WOW6432Node\Tencent\Weixin"
            })
            {
                using var key = root.OpenSubKey(relative);
                if (key?.GetValue("InstallPath") is string install && !string.IsNullOrWhiteSpace(install))
                    foreach (var exe in ExeNames) yield return Path.Combine(install.Trim('"'), exe);
                if (key?.GetValue(null) is string value && value.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    yield return value.Trim('"');
            }
        }
    }

    static IEnumerable<string> ShortcutPaths()
    {
        foreach (var folder in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms,
                     Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory })
        {
            var root = Environment.GetFolderPath(folder);
            if (!Directory.Exists(root)) continue;
            var options = new EnumerationOptions
            {
                RecurseSubdirectories = true, MaxRecursionDepth = 3, IgnoreInaccessible = true,
                AttributesToSkip = FileAttributes.ReparsePoint
            };
            foreach (var pattern in new[] { "*微信*.lnk", "*WeChat*.lnk", "*Weixin*.lnk" })
            foreach (var link in Directory.EnumerateFiles(root, pattern, options))
            {
                var target = ResolveShortcut(link);
                if (target != null) yield return target;
            }
        }
    }

    static string? ResolveShortcut(string link)
    {
        object? shell = null;
        object? shortcut = null;
        try
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null) return null;
            shell = Activator.CreateInstance(type);
            shortcut = ((dynamic)shell!).CreateShortcut(link);
            return (string)((dynamic)shortcut).TargetPath;
        }
        catch (COMException) { return null; }
        finally
        {
            if (shortcut != null) Marshal.ReleaseComObject(shortcut);
            if (shell != null) Marshal.ReleaseComObject(shell);
        }
    }

    static IEnumerable<string> CommonPaths()
    {
        var roots = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        };
        foreach (var root in roots)
        {
            if (root.Length == 0) continue;
            foreach (var relative in new[]
            {
                @"Tencent\WeChat",
                @"Tencent\Weixin",
                @"Programs\Tencent\WeChat",
                @"Programs\Tencent\Weixin",
                @"Tencent\WeChat\WeChat",
                @"Tencent\Weixin\Weixin",
            })
            foreach (var exe in ExeNames)
                yield return Path.Combine(root, relative, exe);

            // Weixin 4.x often nests versioned folders under LocalAppData\Tencent\Weixin
            foreach (var brand in new[] { "WeChat", "Weixin" })
            {
                var brandRoot = Path.Combine(root, "Tencent", brand);
                if (!Directory.Exists(brandRoot)) continue;
                string[] nested = [];
                try { nested = Directory.GetDirectories(brandRoot); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                foreach (var exe in ExeNames)
                {
                    yield return Path.Combine(brandRoot, exe);
                    foreach (var dir in nested)
                        yield return Path.Combine(dir, exe);
                }
            }
        }
    }

    public static Version GetVersion(string path)
    {
        var info = FileVersionInfo.GetVersionInfo(path);
        return new(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart, info.FilePrivatePart);
    }
}
