'use client';

import { useState, useCallback, useRef, useMemo } from 'react';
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

// Pool size - fixed number of fish for performance
const EEL_COUNT = 15;
const MINNOW_COUNT = 20;

export function useFishSpawner() {
  // Create fish pool once with useMemo
  const initialFish = useMemo(() => {
    const fish: FishState[] = [];

    // Spawn eels - distributed by depth (more at bottom)
    for (let i = 0; i < EEL_COUNT; i++) {
      const depth = Math.pow(Math.random(), 0.5); // Bias toward bottom
      const y = lerp(GAME_CONFIG.waterLineY - 2, GAME_CONFIG.waterLineY - GAME_CONFIG.playAreaHeight + 2, depth);
      const x = randomRange(-GAME_CONFIG.playAreaWidth / 2 + 1, GAME_CONFIG.playAreaWidth / 2 - 1);
      const z = randomRange(EEL_CONFIG.zRange[0], EEL_CONFIG.zRange[1]);

      fish.push({
        id: generateId(),
        position: new Vector3(x, y, z),
        velocity: new Vector2(0, 0),
        targetPosition: null,
        facingRight: Math.random() > 0.5,
        wobblePhase: Math.random() * Math.PI * 2,
        isHooked: false,
        type: 'eel',
        hookPointOffset: new Vector2(randomRange(-0.3, 0.3), randomRange(-0.1, 0.1)),
      });
    }

    // Spawn minnows - distributed by depth (more at top)
    for (let i = 0; i < MINNOW_COUNT; i++) {
      const depth = Math.pow(Math.random(), 2); // Bias toward top
      const y = lerp(GAME_CONFIG.waterLineY - 1, GAME_CONFIG.waterLineY - GAME_CONFIG.playAreaHeight + 2, depth);
      const x = randomRange(-GAME_CONFIG.playAreaWidth / 2 + 1, GAME_CONFIG.playAreaWidth / 2 - 1);
      const z = randomRange(MINNOW_CONFIG.zRange[0], MINNOW_CONFIG.zRange[1]);

      fish.push({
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

    return fish;
  }, []);

  const [fish, setFish] = useState<FishState[]>(initialFish);
  const fishRef = useRef<Map<string, FishState>>(new Map());

  // Initialize ref map
  useMemo(() => {
    fishRef.current.clear();
    initialFish.forEach(f => fishRef.current.set(f.id, f));
  }, [initialFish]);

  const updateFish = useCallback((id: string, updates: Partial<FishState>) => {
    const existing = fishRef.current.get(id);
    if (existing) {
      Object.assign(existing, updates);
    }
  }, []);

  const removeFish = useCallback((id: string) => {
    fishRef.current.delete(id);
    setFish(prev => prev.filter(f => f.id !== id));
  }, []);

  const getFishById = useCallback((id: string) => {
    return fishRef.current.get(id);
  }, []);

  const respawnFish = useCallback((type: 'eel' | 'minnow') => {
    const config = type === 'eel' ? EEL_CONFIG : MINNOW_CONFIG;
    const depth = type === 'eel' ? Math.pow(Math.random(), 0.5) : Math.pow(Math.random(), 2);
    const y = lerp(GAME_CONFIG.waterLineY - 2, GAME_CONFIG.waterLineY - GAME_CONFIG.playAreaHeight + 2, depth);
    const x = randomRange(-GAME_CONFIG.playAreaWidth / 2 + 1, GAME_CONFIG.playAreaWidth / 2 - 1);
    const z = randomRange(config.zRange[0], config.zRange[1]);

    const newFish: FishState = {
      id: generateId(),
      position: new Vector3(x, y, z),
      velocity: new Vector2(0, 0),
      targetPosition: null,
      facingRight: Math.random() > 0.5,
      wobblePhase: Math.random() * Math.PI * 2,
      isHooked: false,
      type,
      hookPointOffset: new Vector2(randomRange(-0.3, 0.3), randomRange(-0.1, 0.1)),
    };

    fishRef.current.set(newFish.id, newFish);
    setFish(prev => [...prev, newFish]);
  }, []);

  return {
    fish,
    updateFish,
    removeFish,
    getFishById,
    respawnFish,
  };
}
