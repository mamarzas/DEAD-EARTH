// No URL, provider, credentials, storage or match client ships in the Field player.
export const availability = Object.freeze({ state: 'unavailable', label: 'COMING SOON' } as const)
export type Presence = 'idle' | 'connecting' | 'lobby' | 'searching' | 'playing' | 'lost' | 'closed'
export type Member = Readonly<{ id: string; nickname: string; ready: boolean }>
export type Roster = Readonly<{ sessionId: string; revision: number; members: readonly Member[] }>
export type InputFrame = Readonly<{
  sequence: number
  walkX: number
  walkZ: number
  look: number
  fire: boolean
}>
export type Snapshot = Readonly<{
  tick: number
  sessionId: string
  players: readonly { id: string; x: number; z: number; yaw: number; health: number }[]
}>
export interface Service {
  connect(signal: AbortSignal): Promise<Member>
  join(lobbyId: string, signal: AbortSignal): Promise<Roster>
  requestMatch(signal: AbortSignal): Promise<void>
  submit(intent: InputFrame): void
  subscribe(onSnapshot: (s: Snapshot) => void, onDisconnect: (reason: string) => void): () => void
  close(): Promise<void>
}
