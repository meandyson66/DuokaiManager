using System.ComponentModel;
using System.Text.Json.Serialization;
namespace TelegramManager;

public enum AppPlatform { Telegram, WeChat }

public record Instance(int Pid, long Started, string Exe);
public class Group : INotifyPropertyChanged {
    public Guid Id {get;set;} = Guid.NewGuid();
    public string Name {get;set;} = "";
    public string Note {get;set;} = "";
    public AppPlatform Platform {get;set;} = AppPlatform.Telegram;
    public Instance? Instance {get;set;}
    [JsonIgnore] public string Status {get;private set;} = "未运行";
    [JsonIgnore] public string PlatformLabel => Platform == AppPlatform.WeChat ? "WX" : "TG";
    public void Update(string status) { Status=status; PropertyChanged?.Invoke(this,new(null)); }
    public event PropertyChangedEventHandler? PropertyChanged;
}
public class Settings {
    public string Client {get;set;} = "";
    public string WeChatClient {get;set;} = "";
    public string ManagedClient {get;set;} = "";
    public string PreviousManagedClient {get;set;} = "";
    public List<Group> Groups {get;set;} = new();
}
