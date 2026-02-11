'use client';

import { useState, useCallback, useRef, useEffect } from 'react';
import { Vector3 } from 'three';
import { GameState, HookMode, FishState, ScoreState } from '../types';
import { getConfig } from './useConfig';

export function useGameState() {
  // Use refs for frequently updated values to avoid re-renders
  const gameStateRef = useRef<GameState>(GameState.WAITING);
  const hookModeRef = useRef<HookMode>(HookMode.SURFACE);
  const hookPositionRef = useRef<Vector3>(new Vector3(0, getConfig().playArea.waterLineY, 0));
  const hookJoltForceRef = useRef<Vector3>(new Vector3(0, 0, 0));
  const hookedFishRef = useRef<FishState | null>(null);
  const isMouseDownRef = useRef<boolean>(false);
  const castAnimationRef = useRef<number | null>(null);

  // Only score needs to trigger UI updates
  const [score, setScore] = useState<ScoreState>({ score: 0, isOnline: false, isLocked: false });

  // Force update trigger for UI state changes (game state, instructions)
  const [, forceUpdate] = useState(0);

  // Stable fetch that won't cause re-renders
  const fetchScoreRef = useRef<(() => Promise<void>) | null>(null);
  fetchScoreRef.current = async () => {
    try {
      const controller = new AbortController();
      const timeoutId = setTimeout(() => controller.abort(), 3000);

      const response = await fetch(getConfig().score.apiEndpoint, {
        signal: controller.signal,
      });
      clearTimeout(timeoutId);

      if (response.ok) {
        const data = await response.json();
        setScore(prev => {
          // Only update if score actually changed
          if (prev.score !== data.score || prev.isOnline !== true) {
            return {
              score: data.score ?? prev.score,
              isOnline: true,
              isLocked: data.locked ?? false,
            };
          }
          return prev;
        });
      }
    } catch {
      // Silently fail - don't update state on error to avoid re-renders
    }
  };

  const fetchScore = useCallback(() => {
    fetchScoreRef.current?.();
  }, []);

  const addScore = useCallback(async (amount: number = 1) => {
    // Optimistically update local score
    setScore(prev => ({ ...prev, score: prev.score + amount }));

    try {
      const response = await fetch(getConfig().score.apiEndpoint, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ add: amount }),
      });
      if (response.ok) {
        const data = await response.json();
        setScore(prev => ({
          ...prev,
          score: data.score ?? prev.score,
          isOnline: true,
        }));
      }
    } catch {
      // Keep optimistic update
    }
  }, []);

  const startCast = useCallback(() => {
    if (gameStateRef.current !== GameState.WAITING) return;

    gameStateRef.current = GameState.CASTING;
    forceUpdate(n => n + 1);

    const startX = hookPositionRef.current.x;
    const direction = Math.random() > 0.5 ? 1 : -1;
    const targetX = direction * (getConfig().playArea.maxSpawnWidth / 2 + 2);
    const duration = 500;
    const startTime = Date.now();

    const animate = () => {
      const elapsed = Date.now() - startTime;
      const t = Math.min(elapsed / duration, 1);
      const eased = 1 - Math.pow(1 - t, 3);

      const newX = startX + (targetX - startX) * eased;
      hookPositionRef.current.set(newX, getConfig().playArea.waterLineY, 0);

      if (t < 1) {
        castAnimationRef.current = requestAnimationFrame(animate);
      } else {
        gameStateRef.current = GameState.FISHING;
        hookModeRef.current = HookMode.UNDERWATER_IDLE;
        hookPositionRef.current.set(0, getConfig().playArea.waterLineY - 3, 0);
        forceUpdate(n => n + 1);
      }
    };

    castAnimationRef.current = requestAnimationFrame(animate);
  }, []);

  const returnToWaiting = useCallback(() => {
    gameStateRef.current = GameState.WAITING;
    hookModeRef.current = HookMode.SURFACE;
    hookPositionRef.current.set(0, getConfig().playArea.waterLineY, 0);
    hookedFishRef.current = null;
    isMouseDownRef.current = false;
    forceUpdate(n => n + 1);
  }, []);

  const hookFish = useCallback((fish: FishState) => {
    hookedFishRef.current = fish;
    hookModeRef.current = HookMode.UNDERWATER_REELING;
    forceUpdate(n => n + 1);
  }, []);

  const releaseFish = useCallback((success: boolean) => {
    if (success) {
      addScore(1);
      returnToWaiting();
    } else {
      hookModeRef.current = HookMode.UNDERWATER_IDLE;
    }
    hookedFishRef.current = null;
    forceUpdate(n => n + 1);
  }, [addScore, returnToWaiting]);

  const updateHookPosition = useCallback((worldPos: Vector3) => {
    hookPositionRef.current.copy(worldPos);
  }, []);

  const setMouseDown = useCallback((down: boolean) => {
    isMouseDownRef.current = down;
    // Hook mode is now self-corrected in Hook.tsx useFrame based on isMouseDownRef
    // This prevents desync issues from missed/spurious pointer events on mobile
  }, []);

  // Trigger countdown to zero (for debug reset)
  const triggerScoreReset = useCallback(() => {
    // Force a re-fetch which will get the new 0 score from server
    // and trigger the countdown animation in ScoreDisplay
    fetchScore();
  }, [fetchScore]);

  // Setup polling interval once
  useEffect(() => {
    fetchScore();
    const interval = setInterval(fetchScore, 5000);
    return () => clearInterval(interval);
  }, [fetchScore]);

  return {
    // State (refs for performance, accessed directly)
    gameState: gameStateRef.current,
    hookMode: hookModeRef.current,
    hookPosition: hookPositionRef.current,
    hookedFish: hookedFishRef.current,
    score,
    isMouseDown: isMouseDownRef.current,

    // Refs for direct access in useFrame
    gameStateRef,
    hookModeRef,
    hookPositionRef,
    hookJoltForceRef,
    hookedFishRef,
    isMouseDownRef,

    // Actions
    startCast,
    returnToWaiting,
    hookFish,
    releaseFish,
    updateHookPosition,
    setMouseDown,
    addScore,
    triggerScoreReset,
  };
}

export type GameStateContext = ReturnType<typeof useGameState>;
