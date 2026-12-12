using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;
namespace TelegramManager;
public partial class MainWindow : Window {
    readonly MainViewModel vm;
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(2)};
    readonly ClientCatalog clients;
    readonly WeChatCatalog weChatClients;
    bool busy;
    bool clientReady;
    bool weChatReady;
    public MainWindow(Manager service)
    {
        InitializeComponent();
        DataContext = vm = new(service);
        clients = new(service);
        weChatClients = new(service);
        timer.Tick += (_, _) => { if (!busy) vm.Refresh(); };
        timer.Start();
        Loaded += async (_, _) => await Run(async () => { await DetectClient(); await DetectWeChat(); });
        Closing += (_, e) => { if (busy) e.Cancel = true; };
        Closed += (_, _) => timer.Stop();
    }

    async Task DetectClient()
    {
        vm.ClientStatus("正在检测官方 Telegram 客户端…");
        try
        {
            var path = await Task.Run(clients.Detect);
            if (path != null && path != vm.Service.Config.Client)
                vm.Service.BindClient(path);
            ShowClient(path);
        }
        catch
        {
            ShowClient(null);
            throw;
        }
    }

    async Task DetectWeChat()
    {
        vm.WeChatStatus("正在检测微信客户端…");
        try
        {
            var path = await Task.Run(weChatClients.Detect);
            if (path != null && path != vm.Service.Config.WeChatClient)
                vm.Service.BindWeChatClient(path);
            ShowWeChat(path);
        }
        catch
        {
            ShowWeChat(null);
            throw;
        }
    }

    void ShowClient(string? path)
    {
        clientReady = path != null;
        DownloadButton.Visibility = clientReady ? Visibility.Collapsed : Visibility.Visible;
        vm.ClientStatus(path == null ? "未找到官方 Telegram 客户端" :
            "已识别官方 Telegram Desktop " + ClientCatalog.GetVersion(path).ToString(3));
    }

    void ShowWeChat(string? path)
    {
        weChatReady = path != null;
        vm.WeChatStatus(path == null ? "未找到微信客户端（支持 WeChat / Weixin 多开）" :
            "已识别微信 " + Path.GetFileName(path) + " " + WeChatCatalog.GetVersion(path).ToString(3));
    }

    void Advanced(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = (Button)sender };
        var currentPath = new MenuItem { Header = clientReady ? vm.Service.Config.Client : "尚未绑定 Telegram", IsEnabled = false };
        var select = new MenuItem { Header = "手动选择官方 Telegram.exe" };
        select.Click += SelectClient;
        var detect = new MenuItem { Header = "重新检测 Telegram" };
        detect.Click += async (_, _) => await Run(DetectClient);
        var update = new MenuItem { Header = "检查并更新官方 Telegram", IsEnabled = clientReady };
        update.Click += DownloadClient;
        var weChatPath = new MenuItem { Header = weChatReady ? vm.Service.Config.WeChatClient : "尚未绑定微信", IsEnabled = false };
        var selectWeChat = new MenuItem { Header = "手动选择 WeChat.exe / Weixin.exe" };
        selectWeChat.Click += SelectWeChat;
        var detectWeChat = new MenuItem { Header = "重新检测微信" };
        detectWeChat.Click += async (_, _) => await Run(DetectWeChat);
        foreach (var item in new[] { currentPath, select, detect, update, weChatPath, selectWeChat, detectWeChat })
            menu.Items.Add(item);
        menu.IsOpen = true;
    }

    async void DownloadClient(object sender, RoutedEventArgs e) => await Run(async () =>
    {
        string? staged = null;
        bool committed = false;
        ClientProgress.Visibility = Visibility.Visible;
        ClientProgress.IsIndeterminate = true;
        vm.Report("正在从 Telegram 官方渠道下载并验证客户端…");
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(10));
            var progress = new Progress<double?>(value =>
            {
                ClientProgress.IsIndeterminate = value == null;
                ClientProgress.Value = value ?? 0;
            });
            staged = await clients.StageAsync(progress, timeout.Token);
            var current = vm.Service.Config.Client;
            var version = ClientCatalog.GetVersion(staged);
            if (clientReady && File.Exists(current) && ClientCatalog.GetVersion(current) >= version)
            {
                vm.Report("当前客户端已是最新版本");
                return;
            }

            var running = await Task.Run(() => vm.Service.RunningGroups()
                .Where(g => g.Platform == AppPlatform.Telegram).ToArray());
            ClientProgress.Visibility = Visibility.Collapsed;
            if (running.Length > 0)
            {
                if (MessageBox.Show(this,
                    $"需安全关闭 {running.Length} 个运行中的 Telegram 账号实例，然后切换到官方客户端 {version.ToString(3)}。是否继续？",
                    "更新 Telegram", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                {
                    vm.Report("已取消更新");
                    return;
                }
                foreach (var group in running) await vm.Service.Close(group);
            }
            if (vm.Service.RunningGroups().Any(g => g.Platform == AppPlatform.Telegram))
                throw new IOException("仍有 Telegram 实例运行，请退出后重试");
            vm.Service.BindClient(staged, managed: true);
            committed = true;
            ShowClient(staged);
            vm.Report("官方客户端已就绪");
        }
        catch (Exception ex)
        {
            vm.Report("操作未完成，已保留原配置。可重试，或在高级设置中手动导入。 " + ex.Message);
        }
        finally
        {
            ClientProgress.Visibility = Visibility.Collapsed;
            if (!committed && staged != null) clients.Discard(staged);
        }
    });
    async Task Run(Func<Task> action){
        if(busy)return;busy=true;IsEnabled=false;
        try{await action();}catch(Exception ex){vm.Report(ex.Message);}
        finally{busy=false;IsEnabled=true;vm.Refresh();}
    }
    static Group Row(object sender)=>(Group)((FrameworkElement)sender).DataContext;
    async void SelectClient(object sender,RoutedEventArgs e){
        var dialog=new OpenFileDialog{Filter="Telegram Desktop|Telegram.exe"};
        if(dialog.ShowDialog(this)!=true)return;
        await Run(async()=>{await Task.Run(()=>Manager.VerifyClient(dialog.FileName));
            vm.Service.BindClient(dialog.FileName);
            ShowClient(dialog.FileName);
            vm.Report("已保存 Telegram 客户端路径");});
    }
    async void SelectWeChat(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "微信客户端|WeChat.exe;Weixin.exe|可执行文件|*.exe" };
        if (dialog.ShowDialog(this) != true) return;
        await Run(async () =>
        {
            await Task.Run(() => Manager.VerifyWeChatClient(dialog.FileName));
            vm.Service.BindWeChatClient(dialog.FileName);
            ShowWeChat(dialog.FileName);
            vm.Report("已保存微信客户端路径");
        });
    }
    async void StartOne(object sender,RoutedEventArgs e)=>await Batch(new[]{Row(sender)},true);
    async void CloseOne(object sender,RoutedEventArgs e)=>await Batch(new[]{Row(sender)},false);
    async void StartAll(object sender,RoutedEventArgs e)=>await Batch(vm.Groups.ToArray(),true);
    async void CloseAll(object sender,RoutedEventArgs e)=>await Batch(vm.Groups.ToArray(),false);
    async Task Batch(Group[] groups,bool launch)=>await Run(async()=>{
        if (launch)
        {
            if (groups.Any(g => g.Platform == AppPlatform.Telegram) &&
                (!clientReady || !File.Exists(vm.Service.Config.Client)))
                await DetectClient();
            if (groups.Any(g => g.Platform == AppPlatform.WeChat) &&
                (!weChatReady || !File.Exists(vm.Service.Config.WeChatClient)))
                await DetectWeChat();
        }
        List<string> errors=new();
        foreach(var g in groups)
        {
            try
            {
                if (launch)
                {
                    if (g.Platform == AppPlatform.Telegram && !clientReady)
                    {
                        errors.Add(g.Name + "：请点击一键下载 Telegram");
                        continue;
                    }
                    if (g.Platform == AppPlatform.WeChat && !weChatReady)
                    {
                        errors.Add(g.Name + "：请在高级设置中选择微信客户端");
                        continue;
                    }
                    await Task.Run(()=>vm.Service.Launch(g));
                }
                else await vm.Service.Close(g);
            }
            catch(Exception ex){errors.Add(g.Name+"："+ex.Message);}
        }
        vm.Report(errors.Count==0?"操作已处理，请查看实时状态":string.Join(" / ",errors));
    });
    async void OpenOne(object sender,RoutedEventArgs e)=>await Run(()=>{vm.Service.Focus(Row(sender));return Task.CompletedTask;});
    void AddGroup(object sender,RoutedEventArgs e)=>Edit(null);
    void Edit(Group? group){
        var name=new TextBox{Text=group?.Name??"",MaxLength=128};
        var note=new TextBox{Text=group?.Note??"",MaxLength=1000};
        var platform=new ComboBox
        {
            IsEnabled = group == null,
            MaxDropDownHeight = 200,
            SelectedIndex = group?.Platform == AppPlatform.WeChat ? 1 : 0
        };
        platform.Items.Add(new ComboBoxItem { Content = "Telegram", Tag = AppPlatform.Telegram });
        platform.Items.Add(new ComboBoxItem { Content = "微信", Tag = AppPlatform.WeChat });
        var stack=new StackPanel{Margin=new Thickness(20)};
        // SizeToContent.Height makes ComboBox dropdown measure to 0 height; use a fixed height instead.
        var d=new Window{Title=group==null?"新增分组":"编辑分组",Owner=this,Width=400,Height=300,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=stack};
        stack.Children.Add(new TextBlock{Text="平台"});
        platform.Margin=new Thickness(0,5,0,12);
        stack.Children.Add(platform);
        foreach(var pair in new[]{("分组名称",name),("备注",note)}){stack.Children.Add(new TextBlock{Text=pair.Item1});pair.Item2.Margin=new Thickness(0,5,0,12);stack.Children.Add(pair.Item2);}
        var save=new Button{Content="保存",IsDefault=true};stack.Children.Add(save);save.Click+=(_,_)=>{if(name.Text.Trim().Length>0)d.DialogResult=true;else name.Focus();};
        if(d.ShowDialog()!=true)return;
        try{
            var selected = (platform.SelectedItem as ComboBoxItem)?.Tag is AppPlatform p ? p : AppPlatform.Telegram;
            if(group==null)vm.Add(new(){Name=name.Text.Trim(),Note=note.Text.Trim(),Platform=selected});
            else{var old=(group.Name,group.Note);group.Name=name.Text.Trim();group.Note=note.Text.Trim();try{vm.Service.Save();}catch{(group.Name,group.Note)=old;throw;}vm.Refresh();}
            vm.Report("分组已保存");
        }
        catch(Exception ex){vm.Report(ex.Message);}
    }
    void More(object sender,RoutedEventArgs e){
        var group=Row(sender);var menu=new ContextMenu();
        var edit=new MenuItem{Header="编辑名称和备注"};edit.Click+=(_,_)=>Edit(group);menu.Items.Add(edit);
        var remove=new MenuItem{Header="移除分组（保留数据目录）"};remove.Click+=async(_,_)=>{
            if(MessageBox.Show(this,"移除 "+group.Name+"？数据目录将保留。","移除分组",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
            await Run(()=>{vm.Remove(group);vm.Report("已移除分组并保留数据目录");return Task.CompletedTask;});};menu.Items.Add(remove);menu.PlacementTarget=(Button)sender;menu.IsOpen=true;
    }
}
