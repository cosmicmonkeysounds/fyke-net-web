'use client';

import { useState, useEffect, useCallback, useRef } from 'react';
import { Vector3, Vector2 } from 'three';
import { FishState } from '../types';
import { GAME_CONFIG, EEL_CONFIG, MINNOW_CONFIG } from '../constants';

const generateId = () => Math.random().toString(36).substr(2, 9);

function lerp(a: number, b: number, t: number): number {
  return a + (b - a) * t;
}

function randomRange(min: number, max: number): number {
  return Math.random() * (max - min) + min;
}

export function useFishSpawner() {
  const [fish, setFish] = useState<FishState[]>([]);
  const initialized = useRef(false);

  const spawnFish = useCallback(() => {
    const newFish: FishState[] = [];
    const spawnSamples = 50;

    for (let i = 0; i < spawnSamples; i++) {
      const depth = i / spawnSamples;
      const y = lerp(GAME_CONFIG.waterLineY - 1, GAME_CONFIG.waterLineY - GAME_CONFIG.playAreaHeight, depth);

      // Spawn eels
      const eelDensity = EEL_CONFIG.densityCurve(depth) * EEL_CONFIG.densityMultiplier;
      if (Math.random() < eelDensity) {
        const z = randomRange(EEL_CONFIG.zRange[0], EEL_CONFIG.zRange[1]);
        const x = randomRange(-GAME_CONFIG.playAreaWidth / 2, GAME_CONFIG.playAreaWidth / 2);

        newFish.push({
          id: generateId(),
          position: new Vector3(x, y, z),
          velocity: new Vector2(0, 0),
          targetPosition: null,
          facingRight: Math.random() > 0.5,
          wobblePhase: Math.random() * Math.PI * 2,
          isHooked: false,
          type: 'eel',
          hookPointOffset: new Vector2(randomRange(-0.5, 0.5), randomRange(-0.2, 0.2)),
        });
      }

      // Spawn minnows
      const minnowDensity = MINNOW_CONFIG.densityCurve(depth) * MINNOW_CONFIG.densityMultiplier;
      if (Math.random() < minnowDensity) {
        const z = randomRange(MINNOW_CONFIG.zRange[0], MINNOW_CONFIG.zRange[1]);
        const x = randomRange(-GAME_CONFIG.playAreaWidth / 2, GAME_CONFIG.playAreaWidth / 2);

        newFish.push({
          id: generateId(),
          position: new Vector3(x, y, z),
          velocity: new Vector2(0, 0),
          targetPosition: null,
          facingRight: Math.random() > 0.5,
          wobblePhase: Math.random() * Math.PI * 2,
          isHooked: false,
          type: 'minnow',
          hookPointOffset: new Vector2(0, 0),
        });
      }
    }

    setFish(newFish);
  }, []);

  useEffect(() => {
    if (!initialized.current) {
      initialized.current = true;
      spawnFish();
    }
  }, [spawnFish]);

  const updateFish = useCallback((id: string, updates: Partial<FishState>) => {
    setFish(prev => prev.map(f =>
      f.id === id ? { ...f, ...updates } : f
    ));
  }, []);

  const removeFish = useCallback((id: string) => {
    setFish(prev => prev.filter(f => f.id !== id));
  }, []);

  const getFishById = useCallback((id: string) => {
    return fish.find(f => f.id === id);
  }, [fish]);

  return {
    fish,
    spawnFish,
    updateFish,
    removeFish,
    getFishById,
  };
}
