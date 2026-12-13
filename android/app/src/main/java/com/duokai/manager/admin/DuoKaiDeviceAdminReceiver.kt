package com.duokai.manager.admin

import android.app.admin.DeviceAdminReceiver
import android.app.admin.DevicePolicyManager
import android.content.ComponentName
import android.content.Context
import android.content.Intent
import android.os.Build
import android.os.UserManager
import android.widget.Toast
import com.duokai.manager.MainActivity
import com.duokai.manager.wechat.WeChatInstaller

class DuoKaiDeviceAdminReceiver : DeviceAdminReceiver() {
    override fun onProfileProvisioningComplete(context: Context, intent: Intent) {
        val dpm = getManager(context)
        val admin = getComponentName(context)
        dpm.setProfileName(admin, "微信分身空间")
        WeChatInstaller.installExistingIntoProfile(context)
        Toast.makeText(context, "分身空间已就绪", Toast.LENGTH_LONG).show()
        val launch = Intent(context, MainActivity::class.java).apply {
            addFlags(Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_CLEAR_TOP)
        }
        context.startActivity(launch)
    }

    companion object {
        fun getComponentName(context: Context): ComponentName =
            ComponentName(context.applicationContext, DuoKaiDeviceAdminReceiver::class.java)

        fun isProfileOwner(context: Context): Boolean {
            val dpm = context.getSystemService(DevicePolicyManager::class.java)
            return dpm.isProfileOwnerApp(context.packageName)
        }

        fun isInsideManagedProfile(context: Context): Boolean {
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.R) {
                return context.getSystemService(UserManager::class.java).isManagedProfile
            }
            return isProfileOwner(context)
        }
    }
}
