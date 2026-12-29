const fs=require('node:fs')
for(const file of ['index.html','style.css']) fs.copyFileSync('web/'+file,'dist/'+file)
for(const file of ['Fredoka-Regular.ttf','Fredoka-Bold.ttf','Fredoka-OFL.txt'])fs.copyFileSync('../assets/'+file,'dist/'+file)
fs.copyFileSync('../src/rig.js','dist/rig.js')
