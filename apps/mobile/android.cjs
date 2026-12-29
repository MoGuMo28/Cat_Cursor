const fs=require('node:fs')
const root='src-tauri/gen/android/app/src/main/'
const manifest=root+'AndroidManifest.xml'
const original=fs.readFileSync(manifest,'utf8')
if(!original.includes('.PetService')){
 const updated=original.replace('<application',`<uses-permission android:name="android.permission.SYSTEM_ALERT_WINDOW"/>
    <uses-permission android:name="android.permission.FOREGROUND_SERVICE"/>
    <uses-permission android:name="android.permission.FOREGROUND_SERVICE_SPECIAL_USE"/>
    <application`).replace('</application>',`<service android:name=".PetService" android:exported="false" android:foregroundServiceType="specialUse">
          <property android:name="android.app.PROPERTY_SPECIAL_USE_FGS_SUBTYPE" android:value="User-started interactive floating desktop pet"/>
        </service>
    </application>`)
 if(!updated.includes('.PetService'))throw Error('Unexpected manifest')
 fs.writeFileSync(manifest,updated)
}
fs.copyFileSync('../mobile/Overlay.kt',root+'java/com/mogumo/catcursor/Overlay.kt')
fs.cpSync('../../dist',root+'assets/float',{recursive:true})
