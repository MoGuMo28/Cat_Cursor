import { sounds, pets, soundPacks } from '../resources'
export const sound = (prefs: {
  coat: string
  Sound: boolean
  Volume: number
  Walk: boolean
  Run: boolean
  Left: boolean
  Right: boolean
  Both: boolean
}) => {
  let audio: AudioContext
  return (key: 'Walk' | 'Run' | 'Left' | 'Right' | 'Both') => {
    if (!prefs.Sound || !prefs[key] || !prefs.Volume) return
    audio ??= new AudioContext()
    if (audio.state === 'suspended') audio.resume()
    const osc = audio.createOscillator(),
      gain = audio.createGain(),
      t = audio.currentTime
    const walk = key === 'Walk' || key === 'Run'
    const pack = soundPacks.resolve(pets.resolve(prefs.coat, 'black').sounds, 'classic')
    const hz = pack.tones?.[key] ?? (walk ? pack.stepHz : pack.pawHz)
    osc.frequency.setValueAtTime(hz, t)
    osc.frequency.exponentialRampToValueAtTime(walk ? 380 : 85, t + 0.043)
    osc.frequency.exponentialRampToValueAtTime(95, t + 0.088)
    gain.gain.setValueAtTime(0, t)
    gain.gain.linearRampToValueAtTime(prefs.Volume * (walk ? 0.001 : 0.002), t + 0.006)
    gain.gain.exponentialRampToValueAtTime(0.0001, t + 0.095)
    osc.connect(gain).connect(audio.destination)
    osc.start()
    osc.stop(t + 0.1)
  }
}

export const cues = sounds.cues as Record<string, Parameters<ReturnType<typeof sound>>[0]>
