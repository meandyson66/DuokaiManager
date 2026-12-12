using System.IO;
using System.Runtime.InteropServices;

namespace TelegramManager;

/// <summary>
/// Enables concurrent WeChat / Weixin desktop processes by pre-creating the
/// single-instance mutexes with a deny-Everyone DACL. The manager process must
/// keep the handles alive for the session.
/// </summary>
public sealed class WeChatMultiOpen : IDisposable
{
    static readonly string[] MutexNames =
    [
        "_WeChat_App_Instance_Identity_Mutex_Name",  // WeChat 3.x
        "XWeChat_App_Instance_Identity_Mutex_Name", // Weixin / WeChat 4.x
    ];

    readonly List<IntPtr> held = new();
    bool enabled;

    public void EnsureEnabled()
    {
        if (enabled) return;
        try
        {
            foreach (var name in MutexNames)
                held.Add(CreateDenyMutex(name));
            enabled = true;
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    static IntPtr CreateDenyMutex(string name)
    {
        var handle = CreateMutexW(IntPtr.Zero, false, name);
        if (handle == IntPtr.Zero)
        {
            var createError = Marshal.GetLastWin32Error();
            throw new IOException(createError == 5
                ? "无法启用微信多开：请先完全退出已打开的微信/Weixin，再从本管理器启动。"
                : "无法创建微信多开互斥体：" + name + "（" + createError + "）");
        }

        IntPtr everyone = IntPtr.Zero;
        try
        {
            var world = new SidIdentifierAuthority { Value = [0, 0, 0, 0, 0, 1] };
            if (!AllocateAndInitializeSid(ref world, 1, 0, 0, 0, 0, 0, 0, 0, 0, out everyone))
                throw new IOException("无法初始化 Everyone SID（" + Marshal.GetLastWin32Error() + "）");

            var aclBuffer = new byte[4096];
            if (!InitializeAcl(aclBuffer, aclBuffer.Length, 2 /* ACL_REVISION */))
                throw new IOException("无法初始化 ACL（" + Marshal.GetLastWin32Error() + "）");
            if (!AddAccessDeniedAce(aclBuffer, 2, 0x1F0001 /* MUTEX_ALL_ACCESS */, everyone))
                throw new IOException("无法写入拒绝 ACE（" + Marshal.GetLastWin32Error() + "）");

            var status = SetSecurityInfo(handle, 6 /* SE_KERNEL_OBJECT */, 4 /* DACL_SECURITY_INFORMATION */,
                IntPtr.Zero, IntPtr.Zero, aclBuffer, IntPtr.Zero);
            if (status != 0)
                throw new IOException(status == 5
                    ? "无法启用微信多开：请先完全退出已打开的微信/Weixin（含托盘），再从本管理器启动。"
                    : "无法配置微信多开互斥体权限：" + name + "（" + status + "）");
            return handle;
        }
        catch
        {
            CloseHandle(handle);
            throw;
        }
        finally
        {
            if (everyone != IntPtr.Zero) FreeSid(everyone);
        }
    }

    public void Dispose()
    {
        foreach (var handle in held)
            if (handle != IntPtr.Zero) CloseHandle(handle);
        held.Clear();
        enabled = false;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct SidIdentifierAuthority
    {
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)]
        public byte[] Value;
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern IntPtr CreateMutexW(IntPtr attributes, bool initialOwner, string name);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool CloseHandle(IntPtr handle);

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool AllocateAndInitializeSid(ref SidIdentifierAuthority authority, byte count,
        int s0, int s1, int s2, int s3, int s4, int s5, int s6, int s7, out IntPtr sid);

    [DllImport("advapi32.dll")]
    static extern IntPtr FreeSid(IntPtr sid);

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool InitializeAcl(byte[] acl, int length, int revision);

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool AddAccessDeniedAce(byte[] acl, int revision, int accessMask, IntPtr sid);

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern uint SetSecurityInfo(IntPtr handle, int objectType, int securityInfo,
        IntPtr owner, IntPtr group, byte[]? dacl, IntPtr sacl);
}
