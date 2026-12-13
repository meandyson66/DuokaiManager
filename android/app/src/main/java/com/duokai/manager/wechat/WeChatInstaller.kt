package com.duokai.manager.wechat

import android.app.admin.DevicePolicyManager
import android.content.Context
import android.content.Intent
import android.net.Uri
import android.os.Build
import android.util.Log
import com.duokai.manager.admin.DuoKaiDeviceAdminReceiver

object WeChatInstaller {
    private const val TAG = "WeChatInstaller"

    fun installExistingIntoProfile(context: Context): Boolean {
        if (!DuoKaiDeviceAdminReceiver.isProfileOwner(context)) {
            Log.i(TAG, "Not profile owner; skip installExistingPackage")
            return false
        }
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.P) return false
        val dpm = context.getSystemService(DevicePolicyManager::class.java)
        val admin = DuoKaiDeviceAdminReceiver.getComponentName(context)
        for (pkg in WeChatPackages.ALL) {
            try {
                if (dpm.installExistingPackage(admin, pkg)) {
                    Log.i(TAG, "Installed existing package into profile: $pkg")
                    return true
                }
            } catch (ex: Exception) {
                Log.w(TAG, "installExistingPackage failed for $pkg", ex)
            }
        }
        return false
    }

    fun openStoreForWeChat(context: Context) {
        val market = Intent(
            Intent.ACTION_VIEW,
            Uri.parse("market://details?id=${WeChatPackages.PRIMARY}")
        ).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
        val web = Intent(
            Intent.ACTION_VIEW,
            Uri.parse("https://weixin.qq.com/")
        ).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
        try {
            context.startActivity(market)
        } catch (_: Exception) {
            context.startActivity(web)
        }
    }
}
