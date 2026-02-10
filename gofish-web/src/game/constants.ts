import { GameConfig, FishConfig } from './types';

export const GAME_CONFIG: GameConfig = {
  waterLineY: 0,
  playAreaWidth: 20,
  playAreaHeight: 30,
  hookCatchRadius: 0.8,
  hookFollowSpeed: 15,
  hookCatchingFollowSpeed: 12,
  hookReelingFollowSpeed: 8,
  cameraPanSpeed: 10,
  apiEndpoint: 'https://johnjaniganmills.ca/eels/score_api.php',
};

export const EEL_CONFIG: FishConfig = {
  speed: 3,
  wobbleAmplitude: 0.8,
  wobbleFrequency: 2,
  progressCountRange: [2, 4],
  progressAmountRange: [0.2, 0.4],
  waitChance: 0.8,
  waitDurationRange: [0.3, 1.0],
  yVariationRange: [-1, 1],
  zRange: [3, 6],
  spriteHeight: 1.5,
  densityCurve: (depth: number) => 0.2 + depth * 0.8, // More eels at bottom
  densityMultiplier: 1.0,
};

export const MINNOW_CONFIG: FishConfig = {
  speed: 5,
  wobbleAmplitude: 0.3,
  wobbleFrequency: 5,
  progressCountRange: [3, 5],
  progressAmountRange: [0.3, 0.5],
  waitChance: 0.5,
  waitDurationRange: [0.2, 0.6],
  yVariationRange: [-0.5, 0.5],
  zRange: [5, 8],
  spriteHeight: 0.5,
  densityCurve: (depth: number) => 1.0 - depth * 0.7, // More minnows at top
  densityMultiplier: 1.5,
};

export const COLORS = {
  water: '#1a4a6e',
  waterDeep: '#0d2840',
  sky: '#87ceeb',
  hook: '#808080',
  hookActive: '#c0c0c0',
  line: '#222222',
  eel: '#7cb342',
  eelLight: '#9ccc65',
  minnow: '#64b5f6',
  minnowLight: '#90caf9',
};
