'use strict'
const head=require('./whaleHead')
const {Path2D}=require('@napi-rs/canvas')
const ink='#192459',blue='#425fe2',shade='#263ea7',skin='#ffe1cb',white='#fffcfa'
const paths=new Map()
const tau=2*Math.PI
module.exports=function drawGirl(g,v,phase){
  const {pose:p,state:k}=v
  const yaw=p.root.yaw,side=Math.sin(yaw),front=Math.cos(yaw)
  const running=k==='run',moving=running||k==='walk',rolling=k==='roll'
  const wave=Math.sin(phase*tau),spin=k==='loading',dizzy=k==='spinFall'
  const sleep=k==='sleep',stretch=k==='stretch'
  const rest=sleep?1:k==='lieDown'?Math.min(1,phase*2):k==='wake'?Math.max(0,1-phase*2):0
  const sit=k==='sit'||spin||dizzy
  const tap=k.startsWith('paw')
  const reach=leg=>Math.max(0,Math.min(1,(leg.z-18)/22))
  const hit=tap?Math.max(reach(p.legFL),reach(p.legFR)):0
  const stride=running?Math.max(-1,Math.min(1,(p.legFL.z-22)/18)):(p.legFL.z-p.legFR.z)/21
  const lift=running?[Math.min(p.legFL.y,p.legFR.y),Math.min(p.legBL.y,p.legBR.y)]:[p.legFL.y,p.legFR.y]
  const bounce=moving?Math.min(...lift)*.68+Math.abs(stride)*2:wave*.85
  const drop=rest*18+(sit?10:0)+hit*11+(rolling?13:0)
  const hip=-21+drop-bounce
  const lean=side*((running?10:moving?4:0)+hit*7+rest*14)
  function fill(c,outline=ink,w=1.15,path){
    g.fillStyle=c
    if(path)g.fill(path);else g.fill()
    if(outline){g.strokeStyle=outline;g.lineWidth=w;if(path)g.stroke(path);else g.stroke()}
  }
  function shape(d,c,outline,w){
    if(!paths.has(d))paths.set(d,new Path2D(d))
    fill(c,outline,w,paths.get(d))
  }
  function oval(x,y,a,b,c,o=null){
    g.beginPath();g.ellipse(x,y,a,b,0,0,tau);fill(c,o)
  }
  function line(x,y,X,Y,c,w){
    g.beginPath();g.moveTo(x,y);g.lineTo(X,Y);g.lineWidth=w;g.strokeStyle=c;g.stroke()
  }
  function limb(x,y,X,Y,width,c){
    line(x,y,X,Y,white,width+4);line(x,y,X,Y,ink,width+2);line(x,y,X,Y,c,width)
  }
  g.save()
  g.translate(v.x,v.y);g.scale(v.scale,v.scale)
  g.lineJoin=g.lineCap='round'
  oval(0,1,24,4,'rgba(40,34,96,.16)')
  if(rolling){g.translate(0,-42);g.rotate(p.root.pitch*(side<0?-1:1));g.translate(0,42)}
  function leg(sign){
    const foot=sign===1?0:1
    const swing=moving?stride*sign*(running?21:12):0
    const x=sign*((sit?15:8)*front+2+Math.abs(swing)*.10)+side*(swing+(sit?14:0)-rest*24)
    const y=-5-(moving?lift[foot]*.78:0)-(rolling?5:0)+sign*side*1.5
    const X=sign*7*front,Y=hip-5
    const knee=(x+X)*.5+side*(moving?4:2)
    limb(X,Y,knee,(Y+y)/2,7,skin)
    limb(knee,(Y+y)/2,x,y-1,6,skin)
    line(x,y-5,x,y,white,7)
    g.save();g.translate(x,y);g.rotate(moving?side*swing*.018:0);g.scale(side<-.1?-1:1,1)
    shape('M-5 2Q-6 -5 -2 -5Q2 -6 7 -2Q10 2 7 4L-4 4Z',blue)
    shape('M-5 1Q0 2 8 0L8 4L-5 4Z',white,ink,.85)
    line(-1,-3,2,-2,white,1.4)
    g.restore()
  }
  function tail(){
    g.save();g.translate(-side*12-front*front*8,hip-4)
    g.scale(side<0?-1:1,1);g.rotate(.12*wave)
    const d='M3 2Q-7 7 -15 1Q-25 1 -28 -9Q-18 -10 -14 -4Q-14 -14 -6 -15Q-4 -7 -10 -2Q-5 1 2 -5Z'
    shape(d,blue,white,3.8);shape(d,blue)
    g.restore()
  }
  if(front>=0)tail()
  if(!sit||front<0){leg(side>0?1:-1);leg(side>0?-1:1)}
  function arm(sign){
    const leg=sign===1?p.legFL:p.legFR
    const tapSide=tap&&(k==='pawBoth'||k===(sign===1?'pawLeft':'pawRight'))
    const extend=tapSide?reach(leg):stretch?1:0
    const shoulder=lean*.7+sign*13*front
    const swing=moving?-stride*sign*(running?18:11):0
    const x=side*(swing+extend*40)+sign*front*(19-extend*10)+lean*(1-extend)
    const y=hip-5+(moving?-Math.abs(swing)*.28-swing*front*.29:wave)+extend*(stretch?4:7)-rest*13
    const Y=hip-17
    limb(shoulder,Y,x,y,12,blue)
    line(shoulder-2,Y-2,x-2,y-2,'#6887fc',2.4)
    oval(x,y,6,5,shade,ink)
    oval(x+side*2,y+2,4.6,4.2,skin,ink)
    oval(x+side*2+sign*3.5,y+.5,1.7,1.7,skin)
  }
  const far=side>0?1:-1
  if(Math.abs(side)>.58)arm(far)
  g.save();g.translate(0,hip);g.rotate(Math.atan2(lean,25))
  const coat='M-15 -23Q0 -32 15 -23Q25 -6 19 2Q3 9 -18 3Q-25 0 -15 -23Z'
  shape(coat,blue,white,4);shape(coat,blue)
  shape('M-19 -4 Q-5 3 20 -5L18 3Q0 10 -18 4Z',shade,ink,.8)
  if(front>0){
    g.save();g.translate(side*13,0);g.scale(.25+.75*front,1)
    shape('M-12 0 Q-9 -19 0 -19 Q10 -18 12 0 Q0 4 -12 0Z','#e9eeff',null)
    line(0,-20,0,2,ink,2);line(0,-20,0,2,white,1)
    for(const i of [-1,1])line(i*6,-21,i*7,-12,white,1.6)
    g.restore()
  }
  g.restore()
  if(sit&&front>=0){
    for(const i of [-1,1]){
      const x=i*14*front+side*15
      oval(x,-6,6.5,7,white,ink)
      oval(x,-5,5.1,5.6,'#b8c7ef',ink)
      for(const y of [-7,-4])line(x-3,y,x+3,y,'#8094cf',1)
    }
  }
  if(front<0)tail()
  if(Math.abs(side)<=.58)arm(far)
  if(!tap&&!stretch)arm(-far)
  g.save()
  g.translate(lean,hip-38+(rest*11)+(k==='meow'?-3:0))
  g.rotate((dizzy?.25: .05)*wave+(side||1)*(rest*.48+hit*.26))
  head(g,yaw,k,phase)
  g.restore()
  if(tap||stretch){if(k==='pawBoth'||stretch||(far===1?k==='pawLeft':k==='pawRight'))arm(far);arm(-far)}
  if(dizzy||spin||k==='purr360'){
    for(let j=0;j<3;j++){
      const a=phase*tau*2+j*tau/3
      g.save();g.translate(lean+29*Math.cos(a),hip-61+5*Math.sin(a))
      if(k==='purr360')shape('M0 4C-10 -3 -3 -7 0 -3C3 -7 10 -3 0 4','#ff7899',white,1)
      else shape('M0 -5L1.5 -1L5 0L1.5 1L0 5L-1.5 1L-5 0L-1.5 -1Z','#ffca4e','#ae6419',.8)
      g.restore()
    }
  }
  if(sleep||k==='meow'){
    g.font='bold 12px sans-serif';g.fillStyle=ink;g.fillText(sleep?'z Z':'♪',25,hip-49-wave*3)
  }
  g.restore()
}
