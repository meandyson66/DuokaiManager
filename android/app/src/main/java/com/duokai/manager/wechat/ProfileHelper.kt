package com.duokai.manager.wechat

import android.app.admin.DevicePolicyManager
import android.content.Context
import android.content.Intent
import android.content.pm.LauncherApps
import android.content.pm.PackageManager
import android.os.Process
import android.os.UserHandle
import android.os.UserManager
import com.duokai.manager.admin.DuoKaiDeviceAdminReceiver

data class WeChatSlot(
    val title: String,
    val installed: Boolean,
    val canLaunch: Boolean,
    val detail: String,
    val user: UserHandle? = null,
    val packageName: String? = null
)

class ProfileHelper(private val context: Context) {
    private val userManager = context.getSystemService(UserManager::class.java)
    private val launcherApps = context.getSystemService(LauncherApps::class.java)
    private val packageManager = context.packageManager

    fun workProfile(): UserHandle? {
        val me = Process.myUserHandle()
        return userManager.userProfiles.firstOrNull { it != me }
    }

    fun hasWorkProfile(): Boolean = workProfile() != null

    fun isManagedProfileRunningHere(): Boolean =
        DuoKaiDeviceAdminReceiver.isInsideManagedProfile(context)

    fun personalWeChat(): WeChatSlot {
        val pkg = findInstalledPackage(Process.myUserHandle())
        return if (pkg != null) {
            WeChatSlot(
                title = "主微信",
                installed = true,
                canLaunch = true,
                detail = "已安装官方微信（主空间）",
                user = Process.myUserHandle(),
                packageName = pkg
            )
        } else {
            WeChatSlot(
                title = "主微信",
                installed = false,
                canLaunch = false,
                detail = "主空间尚未安装微信，请先安装官方微信"
            )
        }
    }

    fun workWeChat(): WeChatSlot {
        val work = workProfile()
            ?: return WeChatSlot(
                title = "分身微信",
                installed = false,
                canLaunch = false,
                detail = "尚未创建系统分身空间（工作资料）"
            )
        val pkg = findInstalledPackage(work)
        return if (pkg != null) {
            WeChatSlot(
                title = "分身微信",
                installed = true,
                canLaunch = true,
                detail = "工作资料中的官方微信，可独立登录",
                user = work,
                packageName = pkg
            )
        } else {
            WeChatSlot(
                title = "分身微信",
                installed = false,
                canLaunch = false,
                detail = "分身空间已创建，但尚未装入微信",
                user = work
            )
        }
    }

    fun createWorkProfileIntent(): Intent {
        val intent = Intent(DevicePolicyManager.ACTION_PROVISION_MANAGED_PROFILE)
        intent.putExtra(
            DevicePolicyManager.EXTRA_PROVISIONING_DEVICE_ADMIN_COMPONENT_NAME,
            DuoKaiDeviceAdminReceiver.getComponentName(context)
        )
        intent.putExtra(
            DevicePolicyManager.EXTRA_PROVISIONING_SKIP_ENCRYPTION,
            true
        )
        return intent
    }

    fun canRequestProfile(): Boolean =
        !hasWorkProfile() &&
            Intent(DevicePolicyManager.ACTION_PROVISION_MANAGED_PROFILE)
                .resolveActivity(packageManager) != null

    fun launch(slot: WeChatSlot): Boolean {
        val user = slot.user ?: return false
        val pkg = slot.packageName ?: return false
        val activities = launcherApps.getActivityList(pkg, user)
        val activity = activities.firstOrNull() ?: return false
        launcherApps.startMainActivity(activity.componentName, user, null, null)
        return true
    }

    fun ensureWeChatInWorkProfile(): Boolean {
        if (DuoKaiDeviceAdminReceiver.isProfileOwner(context)) {
            return WeChatInstaller.installExistingIntoProfile(context)
        }
        return false
    }

    private fun findInstalledPackage(user: UserHandle): String? {
        for (pkg in WeChatPackages.ALL) {
            val list = launcherApps.getActivityList(pkg, user)
            if (list.isNotEmpty()) return pkg
            try {
                launcherApps.getApplicationInfo(pkg, 0, user)
                return pkg
            } catch (_: PackageManager.NameNotFoundException) {
            } catch (_: Exception) {
            }
        }
        return null
    }
}
