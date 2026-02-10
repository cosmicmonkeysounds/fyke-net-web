import { Vector3, Vector2 } from 'three';

export enum GameState {
  WAITING = 'waiting',
  CASTING = 'casting',
  FISHING = 'fishing',
}

export enum HookMode {
  SURFACE = 'surface',
  UNDERWATER_IDLE = 'underwater_idle',
  UNDERWATER_CATCHING = 'underwater_catching',
  UNDERWATER_REELING = 'underwater_reeling',
}

export interface FishState {
  id: string;
  position: Vector3;
  velocity: Vector2;
  targetPosition: Vector2 | null;
  facingRight: boolean;
  wobblePhase: number;
  isHooked: boolean;
  type: 'eel' | 'minnow';
  hookPointOffset: Vector2;
}

export interface FishConfig {
  speed: number;
  wobbleAmplitude: number;
  wobbleFrequency: number;
  progressCountRange: [number, number];
  progressAmountRange: [number, number];
  waitChance: number;
  waitDurationRange: [number, number];
  yVariationRange: [number, number];
  zRange: [number, number];
  spriteHeight: number;
  densityCurve: (depth: number) => number;
  densityMultiplier: number;
}

export interface GameConfig {
  waterLineY: number;
  playAreaWidth: number;
  playAreaHeight: number;
  hookCatchRadius: number;
  hookFollowSpeed: number;
  hookCatchingFollowSpeed: number;
  hookReelingFollowSpeed: number;
  cameraPanSpeed: number;
  apiEndpoint: string;
}

export interface ScoreState {
  score: number;
  isOnline: boolean;
  isLocked: boolean;
}
