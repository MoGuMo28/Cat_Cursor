'use strict'
// Portable builds place the shared renderer next to this entry point.
const runtime = require('node:fs').existsSync(require('node:path').join(__dirname, 'rig.js'))
  ? './' : '../../packages/engine/runtime/'
require(runtime + 'rig.js')
const drawGirl=require(runtime + 'whaleGirl')
const {createCanvas}=require('@napi-rs/canvas')
const side=require.main===module && Number(process.argv[2]) || 256
const canvas=createCanvas(side,side)
const frame=require(runtime + 'frame')(canvas,drawGirl,process.argv.includes('--test'))
function render(input){
  const {left,top,hit,yaw,index,replay,step}=frame(input)
  const pixels=canvas.data()
  const words=new Uint32Array(pixels.buffer,pixels.byteOffset,pixels.length/4)
  for(let i=0;i<words.length;i++){
    const p=words[i]
    if(p)words[i]=(p&0xff00ff00)|((p&255)<<16)|((p>>>16)&255)
  }
  const header=Buffer.alloc(28)
  header.writeInt32LE(left,0)
  header.writeInt32LE(top,4)
  header.writeInt32LE(hit?Math.round(hit.x):-1,8)
  header.writeInt32LE(hit?Math.round(hit.y):-1,12)
  header.writeFloatLE(yaw,16)
  header.writeInt32LE(hit?({left:1,right:2,both:3}[hit.side]||1):0,20)
  header.writeInt32LE(index|(replay?256:0)|(step?512:0),24)
  return Buffer.concat([header,pixels])
}
if(require.main===module){
  require('readline').createInterface({input:process.stdin}).on('line',line=>process.stdout.write(render(line)))
}
module.exports=render
