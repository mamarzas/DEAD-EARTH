import { asset } from '../game/state'

export type Glyph =
  | 'Start'
  | 'Resume'
  | 'Chapters'
  | 'Echo'
  | 'Online'
  | 'Settings'
  | 'Credits'
  | 'Exit'
  | 'Sprint'
  | 'Low'
  | 'Jump'
  | 'Fire'
  | 'Scope'
  | 'Reload'
  | 'Kit'
  | 'Journal'
  | 'Pause'
  | 'Interact'
  | 'Marker'
  | 'Save'
  | 'Pack'
  | 'Medic'
  | 'Radio'
  | 'Audio'
  | 'Graphics'
  | 'Language'
  | 'Controls'
  | 'Access'

export function Mark({ name, className = '' }: { name: Glyph; className?: string }) {
  const mask = `url("${asset(`Art/Marks/${name}.png`)}") center/contain no-repeat`
  return <i aria-hidden className={'mark ' + className} style={{ mask, WebkitMask: mask }} />
}
