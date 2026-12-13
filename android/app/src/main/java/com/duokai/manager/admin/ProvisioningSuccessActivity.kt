package com.duokai.manager.admin

import android.content.Intent
import android.os.Bundle
import androidx.activity.ComponentActivity
import com.duokai.manager.MainActivity
import com.duokai.manager.wechat.WeChatInstaller

class ProvisioningSuccessActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        WeChatInstaller.installExistingIntoProfile(this)
        startActivity(
            Intent(this, MainActivity::class.java).apply {
                addFlags(Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_CLEAR_TOP)
            }
        )
        finish()
    }
}
