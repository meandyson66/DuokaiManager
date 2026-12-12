using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
namespace TelegramManager;

public sealed class Manager : IDisposable {
    public readonly string Root;
    readonly FileStream writerLock;
    readonly WeChatMultiOpen weChatMultiOpen = new();
    public Settings Config {get;}
    string ConfigFile => Path.Combine(Root,"settings.json");
    public Manager(string root) {
        Root=Path.GetFullPath(root);
        Directory.CreateDirectory(Root);
        writerLock=new(Path.Combine(Root,"manager.lock"),FileMode.OpenOrCreate,FileAccess.Write,FileShare.None);
        try {
            Config=File.Exists(ConfigFile)?JsonSerializer.Deserialize<Settings>(File.ReadAllText(ConfigFile)) ?? throw new InvalidDataException("配置为空"):new();
            if(Config.Groups.Any(g=>g.Id==Guid.Empty)||Config.Groups.DistinctBy(g=>g.Id).Count()!=Config.Groups.Count)
                throw new InvalidDataException("分组 ID 无效或重复");
        } catch { writerLock.Dispose(); throw; }
    }
    public void Dispose(){
        weChatMultiOpen.Dispose();
        writerLock.Dispose();
    }
    public void Save(){
        string temp=ConfigFile+".tmp";
        File.WriteAllText(temp,JsonSerializer.Serialize(Config,new JsonSerializerOptions{WriteIndented=true}));
        File.Move(temp,ConfigFile,true);
    }
    public void BindClient(string path, bool managed = false)
    {
        var previous = (Config.Client, Config.ManagedClient, Config.PreviousManagedClient);
        Config.Client = path;
        if (managed)
        {
            Config.PreviousManagedClient = Config.ManagedClient;
            Config.ManagedClient = path;
        }
        try { Save(); }
        catch { (Config.Client, Config.ManagedClient, Config.PreviousManagedClient) = previous; throw; }
    }

    public void BindWeChatClient(string path)
    {
        var previous = Config.WeChatClient;
        Config.WeChatClient = path;
        try { Save(); }
        catch { Config.WeChatClient = previous; throw; }
    }

    public Group[] RunningGroups()
    {
        var running = new List<Group>();
        foreach (var group in Config.Groups)
        {
            using var process = Find(group);
            if (process != null) running.Add(group);
        }
        return running.ToArray();
    }

    public string DirectoryFor(Group g)=>Path.Combine(Root,"profiles",g.Id.ToString("N"));
    public static void VerifyClient(string path){
        if(!File.Exists(path)||!string.Equals(Path.GetFileName(path),"Telegram.exe",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("请选择官方 Telegram.exe");
        VerifySignature(path, microsoft: false, allowedPublishers: ["Telegram FZ-LLC", "Telegram Messenger Inc."]);
    }

    public static void VerifyWeChatClient(string path)
    {
        if (!File.Exists(path)) throw new InvalidDataException("微信客户端不存在");
        var name = Path.GetFileName(path);
        if (!name.Equals("WeChat.exe", StringComparison.OrdinalIgnoreCase) &&
            !name.Equals("Weixin.exe", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("请选择官方 WeChat.exe 或 Weixin.exe");
        VerifySignature(path, microsoft: false, allowedPublishers:
        [
            "Tencent Technology (Shenzhen) Company Limited",
            "Tencent Technology (Shenzhen) Company Ltd.",
            "Tencent",
        ], publisherContains: ["Tencent", "腾讯"]);
    }

    internal static void VerifySignature(string path, bool microsoft, string[]? allowedPublishers = null, string[]? publisherContains = null)
    {
        var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"WindowsPowerShell","v1.0","powershell.exe")){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
        info.Environment["TM_VERIFY_FILE"]=Path.GetFullPath(path);
        info.Environment["TM_VERIFY_PUBLISHER"] = microsoft ? "Microsoft Corporation" : "";
        info.Environment["PSModulePath"]=Path.Combine(Environment.SystemDirectory,"WindowsPowerShell","v1.0","Modules");
        string check;
        if (microsoft)
        {
            check = "$ProgressPreference='SilentlyContinue'; $s=Get-AuthenticodeSignature -LiteralPath $env:TM_VERIFY_FILE; if($null -eq $s.SignerCertificate){exit 1}; $publisher=$s.SignerCertificate.GetNameInfo([System.Security.Cryptography.X509Certificates.X509NameType]::SimpleName,$false); Write-Output ($s.Status.ToString() + ' ' + $publisher); if($s.Status -eq 'Valid' -and $publisher -eq $env:TM_VERIFY_PUBLISHER){exit 0}; exit 1";
        }
        else if (allowedPublishers != null)
        {
            var allowed = string.Join(",", allowedPublishers.Select(p => "'" + p.Replace("'", "''") + "'"));
            var contains = publisherContains == null || publisherContains.Length == 0
                ? "$false"
                : "(" + string.Join(" -or ", publisherContains.Select(p => "$publisher -like '*" + p.Replace("'", "''") + "*'")) + ")";
            check = "$ProgressPreference='SilentlyContinue'; $s=Get-AuthenticodeSignature -LiteralPath $env:TM_VERIFY_FILE; if($null -eq $s.SignerCertificate){exit 1}; $publisher=$s.SignerCertificate.GetNameInfo([System.Security.Cryptography.X509Certificates.X509NameType]::SimpleName,$false); Write-Output ($s.Status.ToString() + ' ' + $publisher); if($s.Status -eq 'Valid' -and ($publisher -in @(" + allowed + ") -or " + contains + ")){exit 0}; exit 1";
        }
        else
        {
            check = "$ProgressPreference='SilentlyContinue'; $s=Get-AuthenticodeSignature -LiteralPath $env:TM_VERIFY_FILE; if($null -eq $s.SignerCertificate){exit 1}; $publisher=$s.SignerCertificate.GetNameInfo([System.Security.Cryptography.X509Certificates.X509NameType]::SimpleName,$false); Write-Output ($s.Status.ToString() + ' ' + $publisher); if($s.Status -eq 'Valid' -and $publisher -in @('Telegram FZ-LLC','Telegram Messenger Inc.')){exit 0}; exit 1";
        }
        foreach(var arg in new[]{"-NoProfile","-NonInteractive","-EncodedCommand",Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(check))})
            info.ArgumentList.Add(arg);
        using var verifier=Process.Start(info)!;
        if (!verifier.WaitForExit(15000))
        {
            try { verifier.Kill(); } catch (InvalidOperationException) { }
            throw new InvalidDataException("官方客户端签名验证超时");
        }
        if (verifier.ExitCode != 0)
            throw new InvalidDataException("官方客户端签名未通过验证 " + verifier.StandardOutput.ReadToEnd().Trim());
    }
    public Process? Find(Group g){
        var id=g.Instance;
        if(id==null)return null;
        Process p;
        try {p=Process.GetProcessById(id.Pid);} catch(ArgumentException){return null;}
        try{
            if(p.StartTime.ToUniversalTime().Ticks==id.Started && string.Equals(p.MainModule?.FileName,id.Exe,StringComparison.OrdinalIgnoreCase)&&!p.HasExited){
                if(g.Platform == AppPlatform.Telegram && !LaunchIdentity.Matches(p,DirectoryFor(g)))
                    throw new IOException("启动参数与分组不匹配，已暂停此分组操作");
                return p;
            }
        } catch(InvalidOperationException){} catch {p.Dispose();throw;}
        p.Dispose();return null;
    }
    public void Launch(Group g){
        using var existing=Find(g);
        if(existing!=null)return;
        if (g.Platform == AppPlatform.WeChat) { LaunchWeChat(g); return; }
        if(string.IsNullOrWhiteSpace(Config.Client))throw new IOException("未找到官方客户端，请先一键下载 Telegram");
        using var clientLock=File.Open(Config.Client,FileMode.Open,FileAccess.Read,FileShare.Read);
        VerifyClient(Config.Client);
        var dir=DirectoryFor(g);
        Directory.CreateDirectory(dir);
        // Only the Telegram -workdir itself must not be a reparse point. Root may be a
        // junction (e.g. redirected to another drive) and that is fine.
        if (File.GetAttributes(dir).HasFlag(FileAttributes.ReparsePoint))
            throw new IOException("数据目录不能是重解析点");
        var info=new ProcessStartInfo(Config.Client){UseShellExecute=false,WorkingDirectory=dir};
        foreach(var arg in new[]{"-many","-noupdate","-workdir",dir})info.ArgumentList.Add(arg);
        using var p=Process.Start(info)??throw new IOException("进程未启动");
        g.Instance=new(p.Id,p.StartTime.ToUniversalTime().Ticks,Path.GetFullPath(Config.Client));
        Save();
    }

    void LaunchWeChat(Group g)
    {
        if (string.IsNullOrWhiteSpace(Config.WeChatClient))
            throw new IOException("未找到微信客户端，请在高级设置中选择 WeChat.exe 或 Weixin.exe");
        using var clientLock = File.Open(Config.WeChatClient, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        VerifyWeChatClient(Config.WeChatClient);
        // WeChat multi-open uses the official install directory and mutex ACL; profile
        // folders are only for manager bookkeeping and are not passed as -workdir.
        Directory.CreateDirectory(DirectoryFor(g));

        weChatMultiOpen.EnsureEnabled();
        var workDir = Path.GetDirectoryName(Config.WeChatClient)!;
        var info = new ProcessStartInfo(Config.WeChatClient)
        {
            UseShellExecute = false,
            WorkingDirectory = workDir
        };
        using var p = Process.Start(info) ?? throw new IOException("微信进程未启动");
        g.Instance = new(p.Id, p.StartTime.ToUniversalTime().Ticks, Path.GetFullPath(Config.WeChatClient));
        Save();
    }
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr hwnd,int cmd);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
    public void Focus(Group g){
        using var p=Find(g)??throw new IOException("实例未运行");
        var hwnd=p.MainWindowHandle;
        if(hwnd==0)throw new IOException("未发现可定位的主窗口");
        ShowWindowAsync(hwnd,IsIconic(hwnd)?9:5);
        if(!SetForegroundWindow(hwnd))throw new IOException("Windows 未允许切换前台");
    }
    public async Task Close(Group g){
        using var p=Find(g);
        if(p==null)return;
        if(!p.CloseMainWindow())throw new IOException("客户端没有可关闭的主窗口，请从该实例的托盘菜单退出");
        using var timeout=new CancellationTokenSource(5000);
        try{await p.WaitForExitAsync(timeout.Token);}catch(OperationCanceledException){throw new IOException("客户端仍在运行，请从该实例的托盘菜单退出");}
        g.Instance=null;Save();
    }
}
