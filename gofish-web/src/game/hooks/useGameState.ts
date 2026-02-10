'use client';

import { useState, useCallback, useRef } from 'react';
import { Vector3, Vector2 } from 'three';
import { GameState, HookMode, FishState, ScoreState } from '../types';
import { GAME_CONFIG } from '../constants';

export function useGameState() {
  const [gameState, setGameState] = useState<GameState>(GameState.WAITING);
  const [hookMode, setHookMode] = useState<HookMode>(HookMode.SURFACE);
  const [hookPosition, setHookPosition] = useState<Vector3>(new Vector3(0, GAME_CONFIG.waterLineY, 0));
  const [hookedFish, setHookedFish] = useState<FishState | null>(null);
  const [score, setScore] = useState<ScoreState>({ score: 0, isOnline: false, isLocked: false });
  const [cameraY, setCameraY] = useState<number>(5);
  const [isMouseDown, setIsMouseDown] = useState<boolean>(false);

  const castAnimationRef = useRef<number | null>(null);

  const fetchScore = useCallback(async () => {
    try {
      const response = await fetch(GAME_CONFIG.apiEndpoint);
      if (response.ok) {
        const data = await response.json();
        setScore({
          score: data.score ?? 0,
          isOnline: true,
          isLocked: data.locked ?? false,
        });
      }
    } catch {
      setScore(prev => ({ ...prev, isOnline: false }));
    }
  }, []);

  const addScore = useCallback(async (amount: number = 1) => {
    try {
      const response = await fetch(GAME_CONFIG.apiEndpoint, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ add: amount }),
      });
      if (response.ok) {
        const data = await response.json();
        setScore({
          score: data.score ?? score.score + amount,
          isOnline: true,
          isLocked: false,
        });
      }
    } catch {
      // Fallback to local score increment
      setScore(prev => ({ ...prev, score: prev.score + amount, isOnline: false }));
    }
  }, [score.score]);

  const startCast = useCallback(() => {
    if (gameState !== GameState.WAITING) return;

    setGameState(GameState.CASTING);

    // Cast animation - hook moves off screen then transitions to underwater
    const startX = hookPosition.x;
    const direction = Math.random() > 0.5 ? 1 : -1;
    const targetX = direction * (GAME_CONFIG.playAreaWidth / 2 + 2);
    const duration = 500;
    const startTime = Date.now();

    const animate = () => {
      const elapsed = Date.now() - startTime;
      const t = Math.min(elapsed / duration, 1);
      const eased = 1 - Math.pow(1 - t, 3); // Ease out cubic

      const newX = startX + (targetX - startX) * eased;
      setHookPosition(new Vector3(newX, GAME_CONFIG.waterLineY, 0));

      if (t < 1) {
        castAnimationRef.current = requestAnimationFrame(animate);
      } else {
        // Transition to fishing state
        setGameState(GameState.FISHING);
        setHookMode(HookMode.UNDERWATER_IDLE);
        setHookPosition(new Vector3(0, GAME_CONFIG.waterLineY - 3, 0));
        setCameraY(-5);
      }
    };

    castAnimationRef.current = requestAnimationFrame(animate);
  }, [gameState, hookPosition.x]);

  const returnToWaiting = useCallback(() => {
    setGameState(GameState.WAITING);
    setHookMode(HookMode.SURFACE);
    setHookPosition(new Vector3(0, GAME_CONFIG.waterLineY, 0));
    setCameraY(5);
    setHookedFish(null);
    setIsMouseDown(false);
  }, []);

  const hookFish = useCallback((fish: FishState) => {
    setHookedFish(fish);
    setHookMode(HookMode.UNDERWATER_REELING);
  }, []);

  const releaseFish = useCallback((success: boolean) => {
    if (success) {
      addScore(1);
    }
    setHookedFish(null);
    if (success) {
      returnToWaiting();
    } else {
      setHookMode(HookMode.UNDERWATER_IDLE);
    }
  }, [addScore, returnToWaiting]);

  const updateHookPosition = useCallback((worldPos: Vector3) => {
    setHookPosition(worldPos);
  }, []);

  const setMouseDown = useCallback((down: boolean) => {
    setIsMouseDown(down);
    if (gameState === GameState.FISHING && !hookedFish) {
      setHookMode(down ? HookMode.UNDERWATER_CATCHING : HookMode.UNDERWATER_IDLE);
    }
  }, [gameState, hookedFish]);

  return {
    // State
    gameState,
    hookMode,
    hookPosition,
    hookedFish,
    score,
    cameraY,
    isMouseDown,

    // Actions
    startCast,
    returnToWaiting,
    hookFish,
    releaseFish,
    updateHookPosition,
    setMouseDown,
    fetchScore,
    addScore,
    setCameraY,
  };
}

export type GameStateContext = ReturnType<typeof useGameState>;
