package com.duokai.manager.oem

import android.content.Context
import android.content.Intent
import android.net.Uri
import android.os.Build
import android.provider.Settings

data class OemGuide(
    val brandLabel: String,
    val summary: String,
    val steps: List<String>,
    val settingsIntent: Intent?
)

class OemDualAppHelper(private val context: Context) {
    fun guide(): OemGuide {
        val manufacturer = Build.MANUFACTURER.orEmpty().lowercase()
        val brand = Build.BRAND.orEmpty().lowercase()
        val key = "$manufacturer $brand"
        return when {
            key.contains("xiaomi") || key.contains("redmi") || key.contains("poco") -> Xiaomi
            key.contains("huawei") || key.contains("honor") -> Huawei
            key.contains("oppo") || key.contains("realme") || key.contains("oneplus") -> Oppo
            key.contains("vivo") || key.contains("iqoo") -> Vivo
            key.contains("samsung") -> Samsung
            else -> Generic
        }
    }

    fun open(guide: OemGuide): Boolean {
        val intent = guide.settingsIntent ?: return false
        return try {
            context.startActivity(intent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK))
            true
        } catch (_: Exception) {
            try {
                context.startActivity(
                    Intent(Settings.ACTION_SETTINGS).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
                )
                true
            } catch (_: Exception) {
                false
            }
        }
    }

    private val Xiaomi = OemGuide(
        brandLabel = "小米 / Redmi / POCO",
        summary = "系统「双开应用」可再开一份官方微信，风控风险通常低于虚拟分身。",
        steps = listOf(
            "打开 设置 → 应用设置 → 双开应用",
            "找到微信并开启双开",
            "桌面会出现「微信双开」图标，用官方登录第二个账号"
        ),
        settingsIntent = firstWorking(
            component("com.miui.securitycenter", "com.miui.gamebooster.ui.DualAppActivity"),
            component("com.miui.securitycenter", "com.miui.securityspace.ui.activity.PrivateSpaceMainActivity"),
            action("miui.intent.action.APP_CLONE_SETTINGS"),
            action(Settings.ACTION_APPLICATION_SETTINGS)
        )
    )

    private val Huawei = OemGuide(
        brandLabel = "华为 / 荣耀",
        summary = "使用系统「应用分身」创建第二份官方微信。",
        steps = listOf(
            "打开 设置 → 应用和服务 → 应用分身（或搜索「应用分身」）",
            "开启微信分身",
            "在桌面或应用列表打开分身微信并登录"
        ),
        settingsIntent = firstWorking(
            component("com.huawei.android.launcher", "com.huawei.android.launcher.unihome.UniHomeLauncher"),
            action(Settings.ACTION_SETTINGS)
        )
    )

    private val Oppo = OemGuide(
        brandLabel = "OPPO / realme / 一加",
        summary = "ColorOS「应用分身」可双开官方微信。",
        steps = listOf(
            "打开 设置 → 应用 → 应用分身",
            "开启微信",
            "从桌面打开分身图标登录第二账号"
        ),
        settingsIntent = firstWorking(
            component("com.coloros.oppomultiapp", "com.coloros.oppomultiapp.ui.activity.MainActivity"),
            component("com.oplus.multiapp", "com.oplus.multiapp.ui.MainActivity"),
            action(Settings.ACTION_SETTINGS)
        )
    )

    private val Vivo = OemGuide(
        brandLabel = "vivo / iQOO",
        summary = "OriginOS / Funtouch「应用分身」支持微信双开。",
        steps = listOf(
            "打开 设置 → 应用与权限 → 应用分身（或搜索「分身」）",
            "开启微信分身",
            "使用分身图标登录"
        ),
        settingsIntent = firstWorking(
            component("com.vivo.doubleinstance", "com.vivo.doubleinstance.DoubleInstanceActivity"),
            action(Settings.ACTION_SETTINGS)
        )
    )

    private val Samsung = OemGuide(
        brandLabel = "三星",
        summary = "可使用「双开应用」或「安全文件夹」运行第二份官方微信。",
        steps = listOf(
            "设置 → 高级功能 → 双开应用（若有）",
            "或 安全文件夹 内安装官方微信",
            "分别登录不同账号"
        ),
        settingsIntent = firstWorking(
            component("com.samsung.android.applock", "com.samsung.android.applock.AppLockSettingsActivity"),
            action(Settings.ACTION_SETTINGS)
        )
    )

    private val Generic = OemGuide(
        brandLabel = "通用安卓",
        summary = "若系统没有厂商双开，请优先使用本应用创建的「工作资料」分身；也可在系统设置中搜索「双开 / 分身 / 平行空间」。",
        steps = listOf(
            "优先：在多开管理器中创建工作资料并装入微信",
            "或在设置中搜索「双开应用 / 应用分身」",
            "始终安装官方微信，勿使用改包或虚拟引擎"
        ),
        settingsIntent = Intent(Settings.ACTION_SETTINGS)
    )

    private fun component(pkg: String, cls: String): Intent =
        Intent().setClassName(pkg, cls)

    private fun action(name: String): Intent = Intent(name)

    private fun firstWorking(vararg intents: Intent): Intent? {
        for (intent in intents) {
            if (intent.resolveActivity(context.packageManager) != null) return intent
        }
        return Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS).apply {
            data = Uri.fromParts("package", WeChatPackagesSafe, null)
        }
    }

    companion object {
        private const val WeChatPackagesSafe = "com.tencent.mm"
    }
}
