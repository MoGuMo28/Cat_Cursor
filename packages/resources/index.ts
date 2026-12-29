import actions from '../../resources/animations/classic.json'
import sounds from '../../resources/sounds/classic.json'
import theme from '../../resources/themes/classic.json'
import cursors from '../../resources/cursors/classic.json'
import yarn from '../../resources/toys/yarn.json'
import {builtins} from './pets'
export {actions,sounds,theme,cursors,yarn}
export type ResourceKind='pet'|'animation'|'sound'|'theme'|'cursor'|'toy'
export interface Manifest {id:string;version:number;kind:ResourceKind;files?:string[]}
export interface Pet extends Manifest {
 kind:'pet';name:string;renderer:'rig'|'humanoid'|'png'|'sequence'|'gif'|'spritesheet'
 sheetRow:number;crop:number[];actions:string;sounds:string;defaults:Record<string,unknown>
}
export class Catalog<T extends Manifest>{
 private items=new Map<string,T>()
 register(value:T){
  if(!/^[a-zA-Z][\w-]*$/.test(value.id)||value.version!==1||this.items.has(value.id))throw Error('Invalid or duplicate resource '+value.id)
  if(value.files?.some(f=>!/^([\w-]+\/)*[\w-]+\.(png|gif|wav|mp3|ogg)$/i.test(f)))throw Error('Unsupported media path')
  this.items.set(value.id,value)
 }
 resolve(id:string,fallback:string){
  const v=this.items.get(id)??this.items.get(fallback)
  if(!v)throw Error('Missing fallback '+fallback)
  return v
 }
 list(){return [...this.items.values()]}
}
export const pets=new Catalog<Pet>()
for(const pet of builtins){
 if(!['rig','humanoid'].includes(pet.renderer)||pet.crop.length!==3||!pet.name||pet.actions!=='classic'||pet.sounds!==sounds.id)throw Error('Invalid pet '+pet.id)
 pets.register({...pet,kind:'pet',renderer:pet.renderer as Pet['renderer']})
}
export const coats=pets.list().map(p=>p.id)
export const names=pets.list().map(p=>p.name)
export const labels=actions.map(a=>a.label)
export const clips=actions.map(a=>a.id)
