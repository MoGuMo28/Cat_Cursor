export function yarn(stage,invoke){
 document.body.className='pet'
 const g=stage.getContext('2d')
 stage.width=stage.height=112
 let angle=0,drag=false,travel=0,x=0
 function draw(){
  g.clearRect(0,0,112,112);g.save();g.translate(56,56);g.rotate(angle)
  g.beginPath();g.arc(0,0,45,0,7);g.fillStyle='#f8bd42';g.fill();g.clip()
  g.lineWidth=4;g.strokeStyle='#cc8216'
  for(let i=-4;i<=4;i++){g.beginPath();g.arc(-40,0,49+10*i,0,7);g.stroke()}
  g.restore()
 }
 stage.onpointerdown=e=>{
  if(e.button!==0)return
  stage.setPointerCapture(e.pointerId);x=e.screenX;drag=true;travel=0
 }
 stage.onpointermove=e=>{
  if(!drag)return
  const dx=e.screenX-x;travel+=Math.abs(dx)+Math.abs(e.movementY)
  if(travel>3){
   if(!localStorage.getItem('cat.ball'))localStorage.setItem('cat.ball','1')
   angle+=dx/23;draw()
   invoke('move_ball',{x:Math.round((e.screenX-28)*devicePixelRatio),y:Math.round((e.screenY-28)*devicePixelRatio)})
  }
  x=e.screenX
 }
 stage.onlostpointercapture=()=>{drag=false;localStorage.removeItem('cat.ball')}
 draw()
}
