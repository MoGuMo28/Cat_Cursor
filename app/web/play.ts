import {replace} from './library'
export function restFrameLimit(state:string,cap:number){
 const target=state==='lieDown'||state==='sleep'||state==='wake'?60:12
 return Math.min(target,cap||target)
}
export function game(mode,stage,p,renderer,invoke,sound,resume){
 if(mode!=='mobile'&&mode!=='pet')return
 const desktop=mode==='pet'
 const sprite=document.createElement('canvas')
 sprite.width=sprite.height=512
 const draw=renderer(sprite),ctx=stage.getContext('2d')
 let quietSince=0,due=0,previousLimit=0,sent=null,state=''
 let last=0,buttons=0,pos=null,scale=1,next=0,tx=130,ty=160,x,y
 let center=[130,130],touch=null,queue=[],ball={x:60,y:80,a:0}
 const moveBall=(a,b)=>{ball.a+=(a-ball.x)/16;ball.x=a;ball.y=b}
 if(desktop)window.addEventListener('storage',e=>{
  if(e.key==='cat.ball')queue.push(e.newValue?'yarn':'drop')
 })
 if(!desktop){
  stage.onpointerdown=e=>{
   if(touch)return
   resume()
   const a=e.offsetX,b=e.offsetY
   const kind=p['Yarn ball']&&Math.hypot(a-ball.x,b-ball.y)<27?'ball':
    Math.hypot(a-center[0],b-center[1])<68?'pet':'chase'
   touch={id:e.pointerId,a,b,kind};stage.setPointerCapture(e.pointerId)
   if(kind==='chase'){tx=a;ty=b}
  }
  stage.onpointermove=e=>{
   if(e.pointerId!==touch?.id)return
   const a=e.offsetX,b=e.offsetY
   if(touch.kind==='ball')moveBall(a,b)
   if(touch.kind==='pet'&&Math.hypot(a-touch.a,b-touch.b)>7){touch.kind='drag';queue.push('grab')}
   if(touch.kind!=='pet'){tx=a;ty=b}
  }
  stage.onlostpointercapture=e=>{
   if(e.pointerId!==touch?.id)return
   if(touch.kind==='drag')queue.push('drop')
   if(touch.kind==='pet'&&p.Paws&&!touch.cancelled)queue.push('left')
   touch=null;next=performance.now()+1500
  }
  stage.onpointercancel=()=>{if(touch)touch.cancelled=true}
 }
 return async function tick(t){
  const fps=p['FPS limit (0 = auto)']
  if(!desktop&&fps&&last&&t-last<1000/fps-1)return
  const dt=Math.min(80,t-last);last=t
  const offset=desktop?50000:0
  let w=desktop?100000:stage.clientWidth,h=desktop?100000:stage.clientHeight
  if(!w||!h)return
  let draggingBall=false
  const kick=(x,y,yaw,side,scale)=>invoke('kick',{x,y,yaw,side,scale})
  if(desktop){
   const [mx,my,b,dpi,events=[],dragging=false]=await invoke('input',pos!==sent?pos:{x:null,y:null,size:0})
   sent=pos
   draggingBall=dragging
   for(const event of events){
    if(event!=='tap')queue.push(event)
    else if(p.Paws)queue.push('left')
    else await kick(mx,my,0,'left',1.16)
   }
   if(mx+offset!==tx||my+offset!==ty||buttons!==b||queue.length)quietSince=t
   scale=dpi
   tx=mx+offset;ty=my+offset
   if((b^buttons)&4)queue.push((b&4)?'grab':'drop')
   if(p.Paws&&(b&3)!==(buttons&3)&&(b&3))queue.push(['','left','right','both'][b&3])
   buttons=b
  }else{
   if(!touch&&t>next){
    tx=50+Math.random()*Math.max(1,w-100);ty=75+Math.random()*Math.max(1,h-125)
    next=t+2200+Math.random()*8200
   }
   if(stage.width!==w*2||stage.height!==h*2){stage.width=w*2;stage.height=h*2}
  }
  x??=tx;y??=ty
  const dist=Math.hypot(tx-x,ty-y)
  const k=draggingBall||p['Use web motion']||touch?.kind==='drag'?1:Math.min(1,dt/Math.max(1,p['Delay (ms)']),p['Max speed']*dt/1000/Math.max(.01,dist))
  x+=dist<1?tx-x:(tx-x)*k;y+=dist<1?ty-y:(ty-y)*k
  const size=Math.round(256*p.Size*scale/100)
  if(desktop){
   const limit=t-quietSince>1800&&dist<1?restFrameLimit(state,fps):fps
   // Keep the fractional deadline when the refresh rate isn't divisible by the cap.
   if(queue.length||limit!==previousLimit)due=t
   previousLimit=limit
   if(limit&&t<due-1)return
   if(limit)due=Math.max(t+500/limit,due+1000/limit)
  }
  const frame=draw([t,x,y,w,h,size/2.56,p.coat,p['Sit after (s)'],p['Sleep after (s)'],+p.Shake,...queue].join(' '))
  state=frame.state
  replace(sprite,p.coat,frame.index,t)
  queue=[]
  if(desktop&&window.catMacPreview&&frame.hit&&!draggingBall){
   await kick(frame.hit.x-offset,frame.hit.y-offset,frame.yaw,frame.hit.side||'left',p.Size*.0116)
  }
  if(frame.step)sound(frame.state==='run'?'Run':'Walk')
  if(frame.strike)sound(({left:'Left',right:'Right',both:'Both'})[frame.hit.side])
  ctx.clearRect(0,0,stage.width,stage.height)
  if(desktop){
   if(pos?.x!==frame.left-offset||pos?.y!==frame.top-offset||size!==pos?.size)
    pos={x:frame.left-offset,y:frame.top-offset,size}
   ctx.globalAlpha=p.Opacity/100;ctx.drawImage(sprite,0,0,512,512)
  }else{
   center=[frame.left+size/2,frame.top+size*.37]
   ctx.save();ctx.scale(2,2)
   if(p['Yarn ball']){
    ctx.save();ctx.translate(ball.x,ball.y);ctx.rotate(ball.a)
    ctx.beginPath();ctx.arc(0,0,17,0,2*Math.PI);ctx.fillStyle='#eeaf30';ctx.fill();ctx.clip()
    ctx.strokeStyle='#bb7316';ctx.lineWidth=1.8
    for(let i=-3;i<=3;i++){ctx.beginPath();ctx.arc(-18,0,20+4*i,0,7);ctx.stroke()}
    ctx.restore()
   }
   ctx.globalAlpha=p.Opacity/100;ctx.drawImage(sprite,frame.left,frame.top,size,size);ctx.restore()
  }
 }
}
