package com.duokai.manager

import android.app.Activity
import android.content.Intent
import android.os.Bundle
import android.view.View
import android.widget.TextView
import android.widget.Toast
import androidx.activity.ComponentActivity
import androidx.activity.result.contract.ActivityResultContracts
import com.duokai.manager.oem.OemDualAppHelper
import com.duokai.manager.wechat.ProfileHelper
import com.duokai.manager.wechat.WeChatInstaller
import com.google.android.material.button.MaterialButton

class MainActivity : ComponentActivity() {
    private lateinit var profiles: ProfileHelper
    private lateinit var oemHelper: OemDualAppHelper

    private lateinit var personalStatus: TextView
    private lateinit var personalDetail: TextView
    private lateinit var btnPersonal: MaterialButton
    private lateinit var workStatus: TextView
    private lateinit var workDetail: TextView
    private lateinit var btnWork: MaterialButton
    private lateinit var btnWorkSecondary: MaterialButton
    private lateinit var oemBrand: TextView
    private lateinit var oemSummary: TextView
    private lateinit var oemSteps: TextView
    private lateinit var messageView: TextView

    private val provisionLauncher =
        registerForActivityResult(ActivityResultContracts.StartActivityForResult()) { result ->
            if (result.resultCode == Activity.RESULT_OK) {
                toast("正在创建分身空间…")
            } else {
                toast("已取消或无法创建分身空间")
            }
            refresh()
        }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_main)
        profiles = ProfileHelper(this)
        oemHelper = OemDualAppHelper(this)
        bindViews()
        bindClicks()
        renderOem()
        refresh()
    }

    override fun onResume() {
        super.onResume()
        refresh()
    }

    private fun bindViews() {
        personalStatus = findViewById(R.id.personalStatus)
        personalDetail = findViewById(R.id.personalDetail)
        btnPersonal = findViewById(R.id.btnPersonal)
        workStatus = findViewById(R.id.workStatus)
        workDetail = findViewById(R.id.workDetail)
        btnWork = findViewById(R.id.btnWork)
        btnWorkSecondary = findViewById(R.id.btnWorkSecondary)
        oemBrand = findViewById(R.id.oemBrand)
        oemSummary = findViewById(R.id.oemSummary)
        oemSteps = findViewById(R.id.oemSteps)
        messageView = findViewById(R.id.message)
    }

    private fun bindClicks() {
        findViewById<MaterialButton>(R.id.btnRefresh).setOnClickListener { refresh() }
        findViewById<MaterialButton>(R.id.btnOem).setOnClickListener {
            val guide = oemHelper.guide()
            val ok = oemHelper.open(guide)
            messageView.text = if (ok) "已打开 ${guide.brandLabel} 相关设置" else "无法跳转，请按步骤手动设置"
        }
        btnPersonal.setOnClickListener {
            val slot = profiles.personalWeChat()
            if (slot.canLaunch) {
                messageView.text = if (profiles.launch(slot)) "已打开主微信" else "打开失败，请从桌面启动"
            } else {
                WeChatInstaller.openStoreForWeChat(this)
                messageView.text = "请安装官方微信"
            }
        }
        btnWork.setOnClickListener {
            val work = profiles.workWeChat()
            when {
                work.canLaunch -> {
                    messageView.text = if (profiles.launch(work)) "已打开分身微信" else "打开失败，请从桌面启动"
                }
                profiles.hasWorkProfile() -> {
                    val installed = profiles.ensureWeChatInWorkProfile()
                    if (installed) {
                        messageView.text = "已尝试将本机微信装入分身空间"
                        refresh()
                    } else {
                        WeChatInstaller.openStoreForWeChat(this)
                        messageView.text = "请在分身空间安装官方微信后返回刷新"
                    }
                }
                else -> startProvisioning()
            }
        }
        btnWorkSecondary.setOnClickListener { refresh() }
    }

    private fun renderOem() {
        val guide = oemHelper.guide()
        oemBrand.text = guide.brandLabel
        oemSummary.text = guide.summary
        oemSteps.text = guide.steps.mapIndexed { i, step -> "${i + 1}. $step" }.joinToString("\n")
    }

    private fun refresh() {
        val personal = profiles.personalWeChat()
        val work = profiles.workWeChat()
        personalStatus.text = statusLabel(personal.canLaunch, personal.installed)
        personalDetail.text = personal.detail
        btnPersonal.text = if (personal.canLaunch) "打开主微信" else "去安装微信"

        workStatus.text = statusLabel(work.canLaunch, work.installed)
        workDetail.text = work.detail
        btnWork.text = when {
            work.canLaunch -> "打开分身微信"
            profiles.hasWorkProfile() -> "装入 / 安装微信"
            else -> "创建分身空间"
        }
        btnWorkSecondary.visibility =
            if (profiles.hasWorkProfile() && !work.canLaunch) View.VISIBLE else View.GONE

        messageView.text = when {
            profiles.isManagedProfileRunningHere() -> "当前运行在分身空间内"
            work.canLaunch -> "分身微信可用"
            profiles.hasWorkProfile() -> "分身空间已创建，请装入微信"
            else -> "建议先创建系统分身空间（工作资料）"
        }
    }

    private fun statusLabel(canLaunch: Boolean, installed: Boolean): String = when {
        canLaunch -> "可打开"
        installed -> "已安装"
        else -> "未就绪"
    }

    private fun startProvisioning() {
        val intent = if (profiles.canRequestProfile()) profiles.createWorkProfileIntent() else null
        if (intent == null) {
            toast("当前无法创建工作资料，请改用厂商系统双开")
            return
        }
        try {
            provisionLauncher.launch(intent)
        } catch (ex: Exception) {
            toast("系统不支持该创建方式：${ex.message}")
        }
    }

    private fun toast(text: String) {
        Toast.makeText(this, text, Toast.LENGTH_LONG).show()
    }
}
