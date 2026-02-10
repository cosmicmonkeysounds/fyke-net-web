'use client';

import { useState, useCallback, useRef, useMemo } from 'react';
import { Vector3, Vector2 } from 'three';
import { FishState } from '../types';
import { getConfig } from './useConfig';

const generateId = () => Math.random().toString(36).substr(2, 9);

function lerp(a: number, b: number, t: number): number {
  return a + (b - a) * t;
}

function randomRange(min: number, max: number): number {
  return Math.random() * (max - min) + min;
}

export function useFishSpawner() {
  // Create fish pool once with useMemo
  const initialFish = useMemo(() => {
    const fish: FishState[] = [];
    const cfg = getConfig();
    const playArea = cfg.playArea;
    const eelConfig = cfg.fish.eel;
    const minnowConfig = cfg.fish.minnow;

    // Spawn eels - distributed by depth (more at bottom)
    for (let i = 0; i < cfg.fish.eelCount; i++) {
      const depth = Math.pow(Math.random(), 0.5); // Bias toward bottom
      const y = lerp(playArea.waterLineY - 2, playArea.waterLineY - playArea.height + 2, depth);
      const x = randomRange(-playArea.maxSpawnWidth / 2 + 1, playArea.maxSpawnWidth / 2 - 1);
      const z = randomRange(eelConfig.zRange[0], eelConfig.zRange[1]);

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
    for (let i = 0; i < cfg.fish.minnowCount; i++) {
      const depth = Math.pow(Math.random(), 2); // Bias toward top
      const y = lerp(playArea.waterLineY - 1, playArea.waterLineY - playArea.height + 2, depth);
      const x = randomRange(-playArea.maxSpawnWidth / 2 + 1, playArea.maxSpawnWidth / 2 - 1);
      const z = randomRange(minnowConfig.zRange[0], minnowConfig.zRange[1]);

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
    const cfg = getConfig();
    const playArea = cfg.playArea;
    const fishConfig = type === 'eel' ? cfg.fish.eel : cfg.fish.minnow;
    const depth = type === 'eel' ? Math.pow(Math.random(), 0.5) : Math.pow(Math.random(), 2);
    const y = lerp(playArea.waterLineY - 2, playArea.waterLineY - playArea.height + 2, depth);
    const x = randomRange(-playArea.maxSpawnWidth / 2 + 1, playArea.maxSpawnWidth / 2 - 1);
    const z = randomRange(fishConfig.zRange[0], fishConfig.zRange[1]);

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
