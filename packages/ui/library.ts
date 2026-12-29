import {actions} from '../resources'
const stableKey=(key:string)=>key.replace(/\/(\d+)$/,(_,n)=>'/'+(actions.find(a=>a.legacyIndex===Number(n))?.id??n))
// Store user artwork outside the executable, scoped to the current browser profile.
const db=new Promise<IDBDatabase>((resolve,reject)=>{
 const req=indexedDB.open('cat.assets')
 req.onupgradeneeded=()=>req.result.createObjectStore('clips')
 req.onsuccess=()=>resolve(req.result)
 req.onerror=()=>reject(req.error)
})
const frames=new Map<string,HTMLImageElement[]>()
async function load(){
 const database=await db
 const cursor=database.transaction('clips').objectStore('clips').openCursor()
 const fresh=new Map<string,HTMLImageElement[]>()
 cursor.onsuccess=()=>{
  const row=cursor.result
  if(!row){
   for(const imgs of frames.values())for(const img of imgs)URL.revokeObjectURL(img.src)
   frames.clear();for(const [key,imgs] of fresh)frames.set(key,imgs)
   return
  }
  const id=stableKey(String(row.key))
  if(fresh.has(id)&&row.key!==id){row.continue();return}
  for(const image of fresh.get(id)??[])URL.revokeObjectURL(image.src)
  fresh.set(id,row.value.map((file:Blob)=>{
   const img=new Image();img.src=URL.createObjectURL(file);return img
  }))
  row.continue()
 }
}
load().catch(console.warn)
window.addEventListener('storage',e=>{if(e.key==='cat.asset.time')load()})
export function replace(canvas:HTMLCanvasElement,coat:string,index:string,t:number){
 const imgs=frames.get(coat+'/'+index)
 if(!imgs?.length)return
 const image=imgs[Math.floor(t*16/1000)%imgs.length]
 if(!image.naturalWidth)return
 const ctx=canvas.getContext('2d')!,s=canvas.width
 const factor=s/Math.max(image.naturalWidth,image.naturalHeight)
 const w=image.naturalWidth*factor,h=image.naturalHeight*factor
 ctx.clearRect(0,0,s,s);ctx.drawImage(image,(s-w)/2,(s-h)/2,w,h)
}
export function library(root:HTMLElement,coat:string,index:string,label:string){
 const key=coat+'/'+index
 root.replaceChildren()
 const heading=document.createElement('h3');heading.textContent=label
 const pick=document.createElement('input');pick.type='file';pick.multiple=true;pick.accept='image/png,image/gif'
 const reset=document.createElement('button');reset.textContent='Restore original'
 const note=document.createElement('p');note.textContent='Choose a GIF or a PNG sequence (16 fps).'
 async function update(files:File[]){
  try{
   if(files.length>128||files.reduce((a,f)=>a+f.size,0)>24*1024**2)throw Error('Limit: 128 frames or 24 MB.')
   for(const f of files){
    if(!['image/png','image/gif'].includes(f.type))throw Error('PNG or GIF only.')
    const image=new Image();image.src=URL.createObjectURL(f)
    try{await image.decode();if(Math.max(image.naturalWidth,image.naturalHeight)>2048)throw Error('Maximum dimension: 2048 px.')}
    finally{URL.revokeObjectURL(image.src)}
   }
   const tx=(await db).transaction('clips','readwrite')
   const table=tx.objectStore('clips')
   const legacy=actions.find(a=>a.id===index)?.legacyIndex
   if(legacy!==undefined)table.delete(coat+'/'+legacy)
   if(files.length)table.put(files,key);else table.delete(key)
   tx.oncomplete=()=>{load();localStorage.setItem('cat.asset.time',String(Date.now()));note.textContent=files.length?'Applied':'Restored'}
   tx.onabort=()=>note.textContent='Unable to save this artwork.'
  }catch(e){note.textContent=String(e)}
 }
 pick.onchange=()=>{if(pick.files?.length)update(Array.from(pick.files).sort((a,b)=>a.name.localeCompare(b.name,'en',{numeric:true})))}
 reset.onclick=()=>update([])
 root.append(heading,note,pick,document.createElement('hr'),reset)
}
