package com.mogumo.catcursor

import android.app.*
import android.content.*
import android.graphics.PixelFormat
import android.net.Uri
import android.os.Build
import android.provider.Settings
import android.view.*
import android.webkit.*
import app.tauri.annotation.Command
import app.tauri.annotation.TauriPlugin
import app.tauri.plugin.*

@TauriPlugin
class OverlayPlugin(private val host: Activity) : Plugin(host) {
    @Command
    fun overlay(invoke: Invoke) {
        val coat = invoke.getArgs().optString("coat")
        val service = Intent(host, PetService::class.java).putExtra("coat",coat)
        when {
            coat.isEmpty() -> host.stopService(service)
            Build.VERSION.SDK_INT < 26 -> return invoke.reject("Android 8 or later required")
            !Settings.canDrawOverlays(host) -> {
                host.startActivity(Intent(Settings.ACTION_MANAGE_OVERLAY_PERMISSION,Uri.parse("package:"+host.packageName)))
                return invoke.reject("Allow display over other apps, then tap Start again.")
            }
            else -> host.startForegroundService(service)
        }
        invoke.resolve()
    }
}

class PetService : Service() {
    private val wm by lazy { getSystemService(WindowManager::class.java) }
    private var view: WebView? = null
    private var moving=false
    private var phase=0
    private val walk=object: Runnable {
        override fun run(){
            val pet=view?:return
            if(!Settings.canDrawOverlays(this@PetService)){stopSelf();return}
            val params=pet.layoutParams as WindowManager.LayoutParams
            if(!moving){
                val limit=(resources.displayMetrics.widthPixels-params.width).coerceAtLeast(0)
                val dest=if(phase%2==0)limit else 0
                val delta=(dest-params.x).coerceIn(-4,4)
                params.x+=delta
                if(delta==0){
                    phase++;walking=false
                    pet.evaluateJavascript("window.pose('sit')",null)
                    pet.postDelayed(this,4000)
                    return
                }
                if(kotlin.math.abs(delta)==4 && !walking) {
                    pet.evaluateJavascript("window.pose('walk')",null)
                    walking=true
                }
                wm.updateViewLayout(pet,params)
            }
            pet.postDelayed(this,32)
        }
    }
    private var walking=false
    override fun onBind(intent:Intent?)=null
    override fun onStartCommand(intent: Intent?,flags:Int,id:Int):Int {
        if(Build.VERSION.SDK_INT<26 || !Settings.canDrawOverlays(this)){stopSelf();return START_NOT_STICKY}
        val channel="cat_overlay"
        getSystemService(NotificationManager::class.java).createNotificationChannel(
            NotificationChannel(channel,"Desktop pet",NotificationManager.IMPORTANCE_LOW))
        val open=PendingIntent.getActivity(this,0,Intent(this,MainActivity::class.java),PendingIntent.FLAG_IMMUTABLE)
        startForeground(78,Notification.Builder(this,channel).setSmallIcon(applicationInfo.icon)
            .setContentTitle("Cat Cursor").setContentText("Open settings to stop the pet").setContentIntent(open).build())
        removePet()
        val size=(112*resources.displayMetrics.density).toInt()
        val params=WindowManager.LayoutParams(size,size,WindowManager.LayoutParams.TYPE_APPLICATION_OVERLAY,
            WindowManager.LayoutParams.FLAG_NOT_FOCUSABLE,PixelFormat.TRANSLUCENT)
        params.gravity=Gravity.TOP or Gravity.LEFT
        params.y=size
        val pet=WebView(this)
        pet.setBackgroundColor(0)
        pet.settings.javaScriptEnabled=true
        pet.settings.allowContentAccess=false
        pet.settings.allowFileAccess=true
        pet.settings.blockNetworkLoads=true
        pet.webViewClient=object:WebViewClient(){
            override fun shouldOverrideUrlLoading(v:WebView,r:WebResourceRequest)=true
            override fun onPageFinished(v:WebView,url:String){walking=false;v.post(walk)}
        }
        var ox=0f;var oy=0f;var drag=false
        val slop=ViewConfiguration.get(this).scaledTouchSlop
        pet.setOnTouchListener { _,e ->
            when(e.actionMasked){
                MotionEvent.ACTION_DOWN->{moving=true;drag=false;ox=e.rawX-params.x;oy=e.rawY-params.y}
                MotionEvent.ACTION_MOVE->{
                    val x=(e.rawX-ox).toInt();val y=(e.rawY-oy).toInt()
                    if(!drag && kotlin.math.abs(x-params.x)+kotlin.math.abs(y-params.y)>slop){
                        drag=true;pet.evaluateJavascript("window.pose('stretch')",null)
                    }
                    if(drag){
                        params.x=x.coerceIn(0,(resources.displayMetrics.widthPixels-size).coerceAtLeast(0))
                        params.y=y.coerceIn(0,(resources.displayMetrics.heightPixels-size).coerceAtLeast(0))
                        wm.updateViewLayout(pet,params)
                    }
                }
                MotionEvent.ACTION_UP,MotionEvent.ACTION_CANCEL->{
                    pet.removeCallbacks(walk)
                    if(!drag && e.actionMasked==MotionEvent.ACTION_UP)pet.evaluateJavascript("window.pose('pawLeft')",null)
                    moving=false;walking=false;pet.postDelayed(walk,500)
                }
            }
            true
        }
        try{wm.addView(pet,params)}catch(e:SecurityException){pet.destroy();stopSelf();return START_NOT_STICKY}
        view=pet
        pet.loadUrl("file:///android_asset/float/index.html?float#"+Uri.encode(intent?.getStringExtra("coat")?:"black"))
        return START_NOT_STICKY
    }
    private fun removePet(){
        view?.let { it.removeCallbacks(walk);wm.removeView(it);it.destroy() }
        view=null
    }
    override fun onDestroy(){removePet();super.onDestroy()}
}
