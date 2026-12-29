export const sound=(prefs:{Sound:boolean,Volume:number,Walk:boolean,Run:boolean,Left:boolean,Right:boolean,Both:boolean})=>{
 let audio:AudioContext
 return (key:'Walk'|'Run'|'Left'|'Right'|'Both')=>{
  if(!prefs.Sound||!prefs[key]||!prefs.Volume)return
  audio??=new AudioContext()
  if(audio.state==='suspended')audio.resume()
  const osc=audio.createOscillator(),gain=audio.createGain(),t=audio.currentTime
  const walk=key==='Walk'||key==='Run'
  osc.frequency.setValueAtTime(walk?190:340,t)
  osc.frequency.exponentialRampToValueAtTime(walk?380:85,t+.043)
  osc.frequency.exponentialRampToValueAtTime(95,t+.088)
  gain.gain.setValueAtTime(0,t)
  gain.gain.linearRampToValueAtTime(prefs.Volume*(walk?.001:.002),t+.006)
  gain.gain.exponentialRampToValueAtTime(.0001,t+.095)
  osc.connect(gain).connect(audio.destination);osc.start();osc.stop(t+.1)
 }
}

export const cues:Record<string,'Walk'|'Run'|'Left'|'Right'|'Both'>={walk:'Walk',run:'Run',pawLeft:'Left',pawRight:'Right',pawBoth:'Both'}
