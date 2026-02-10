'use client';

import { useRef, useEffect, useCallback, useState } from 'react';
import { Canvas, useFrame, useThree, ThreeEvent } from '@react-three/fiber';
import { Vector3 } from 'three';
import { useGameState } from '../hooks/useGameState';
import { useFishSpawner } from '../hooks/useFishSpawner';
import { Water, WaterSurface, Sky } from './Water';
import { Hook } from './Hook';
import { FishingLine } from './FishingLine';
import { Fish } from './Fish';
import { ScoreDisplay } from './ScoreDisplay';
import { GameState, HookMode, FishState } from '../types';
import { GAME_CONFIG } from '../constants';

function CameraController({ cameraY, hookPosition, gameState }: {
  cameraY: number;
  hookPosition: Vector3;
  gameState: GameState;
}) {
  const { camera } = useThree();
  const targetY = useRef(cameraY);

  useFrame((state, delta) => {
    if (gameState === GameState.FISHING) {
      // Pan camera based on hook position relative to screen
      const normalizedY = (hookPosition.y - camera.position.y) / 10;

      if (normalizedY < -0.25) {
        // Hook near bottom of view, pan down
        targetY.current -= GAME_CONFIG.cameraPanSpeed * delta * 0.5;
      } else if (normalizedY > 0.25) {
        // Hook near top of view, pan up
        targetY.current += GAME_CONFIG.cameraPanSpeed * delta * 0.5;
      }

      // Clamp camera Y
      const minY = GAME_CONFIG.waterLineY - GAME_CONFIG.playAreaHeight + 5;
      const maxY = GAME_CONFIG.waterLineY - 3;
      targetY.current = Math.max(minY, Math.min(maxY, targetY.current));
    } else {
      targetY.current = cameraY;
    }

    // Smooth camera movement
    camera.position.y += (targetY.current - camera.position.y) * 0.05;
    camera.position.z = 10;
    camera.position.x = 0;
  });

  return null;
}

interface HookedFishUpdaterProps {
  hookedFish: FishState | null;
  hookPosition: Vector3;
  getFishById: (id: string) => FishState | undefined;
  updateFish: (id: string, updates: Partial<FishState>) => void;
}

function HookedFishUpdater({ hookedFish, hookPosition, getFishById, updateFish }: HookedFishUpdaterProps) {
  useFrame(() => {
    if (hookedFish && hookedFish.isHooked) {
      const hookedFishData = getFishById(hookedFish.id);
      if (hookedFishData) {
        const newPosition = new Vector3(
          hookPosition.x + hookedFish.hookPointOffset.x,
          hookPosition.y + hookedFish.hookPointOffset.y - 0.3,
          hookedFishData.position.z
        );
        updateFish(hookedFish.id, { position: newPosition });
      }
    }
  });

  return null;
}

function GameContent({
  currentGameState,
  hookMode,
  hookPosition,
  hookedFish,
  cameraY,
  isMouseDown,
  startCast,
  hookFish,
  releaseFish,
  updateHookPosition,
  setMouseDown,
  fish,
  updateFish,
  removeFish,
  getFishById,
}: {
  currentGameState: GameState;
  hookMode: HookMode;
  hookPosition: Vector3;
  hookedFish: FishState | null;
  cameraY: number;
  isMouseDown: boolean;
  startCast: () => void;
  hookFish: (fish: FishState) => void;
  releaseFish: (success: boolean) => void;
  updateHookPosition: (position: Vector3) => void;
  setMouseDown: (down: boolean) => void;
  fish: FishState[];
  updateFish: (id: string, updates: Partial<FishState>) => void;
  removeFish: (id: string) => void;
  getFishById: (id: string) => FishState | undefined;
}) {
  // Handle pointer down (mouse or touch)
  const handlePointerDown = useCallback((e: ThreeEvent<PointerEvent>) => {
    e.stopPropagation();
    setMouseDown(true);

    if (currentGameState === GameState.WAITING) {
      startCast();
    }
  }, [currentGameState, startCast, setMouseDown]);

  // Handle pointer up (mouse or touch)
  const handlePointerUp = useCallback(() => {
    setMouseDown(false);

    if (hookedFish) {
      // Check if hook is above water line
      const success = hookPosition.y >= GAME_CONFIG.waterLineY - 0.5;
      releaseFish(success);

      if (success) {
        // Remove the caught fish
        removeFish(hookedFish.id);
      } else {
        // Eel escapes - update it to not be hooked
        updateFish(hookedFish.id, { isHooked: false });
      }
    }
  }, [hookedFish, hookPosition.y, releaseFish, removeFish, updateFish]);

  // Handle fish being hooked
  const handleFishHooked = useCallback((fishToHook: FishState) => {
    updateFish(fishToHook.id, { isHooked: true });
    hookFish({ ...fishToHook, isHooked: true });
  }, [updateFish, hookFish]);

  const isCatching = hookMode === HookMode.UNDERWATER_CATCHING;

  return (
    <>
      {/* Lighting */}
      <ambientLight intensity={0.6} />
      <directionalLight position={[5, 10, 5]} intensity={0.8} />
      <pointLight position={[0, 5, 5]} intensity={0.4} color="#ffffff" />

      {/* Camera controller */}
      <CameraController
        cameraY={cameraY}
        hookPosition={hookPosition}
        gameState={currentGameState}
      />

      {/* Hooked fish position updater */}
      <HookedFishUpdater
        hookedFish={hookedFish}
        hookPosition={hookPosition}
        getFishById={getFishById}
        updateFish={updateFish}
      />

      {/* Environment */}
      <Sky />
      <Water />
      <WaterSurface />

      {/* Fishing equipment */}
      <FishingLine hookPosition={hookPosition} hookMode={hookMode} />
      <Hook
        position={hookPosition}
        mode={hookMode}
        gameState={currentGameState}
        onPositionUpdate={updateHookPosition}
        isMouseDown={isMouseDown}
      />

      {/* Fish */}
      {fish.map((f) => (
        <Fish
          key={f.id}
          fish={f}
          hookPosition={hookPosition}
          isCatching={isCatching}
          onHooked={handleFishHooked}
          onUpdate={updateFish}
        />
      ))}

      {/* Invisible plane to capture pointer events */}
      <mesh
        position={[0, 0, -1]}
        onPointerDown={handlePointerDown}
        onPointerUp={handlePointerUp}
        onPointerLeave={handlePointerUp}
        onPointerCancel={handlePointerUp}
      >
        <planeGeometry args={[100, 100]} />
        <meshBasicMaterial visible={false} />
      </mesh>
    </>
  );
}

export function GameScene() {
  const gameStateHook = useGameState();
  const fishSpawner = useFishSpawner();
  const [showTitle, setShowTitle] = useState(true);

  const {
    gameState: currentGameState,
    hookMode,
    hookPosition,
    hookedFish,
    score,
    cameraY,
    isMouseDown,
    startCast,
    hookFish,
    releaseFish,
    updateHookPosition,
    setMouseDown,
    fetchScore,
  } = gameStateHook;

  // Fetch score on mount and periodically
  useEffect(() => {
    fetchScore();
    const interval = setInterval(fetchScore, 5000);
    return () => clearInterval(interval);
  }, [fetchScore]);

  // Hide title screen on first interaction
  const handleStart = useCallback(() => {
    setShowTitle(false);
  }, []);

  // Instruction text based on state
  const getInstructions = () => {
    if (currentGameState === GameState.WAITING) {
      return 'Click or tap to cast your line';
    } else if (hookedFish) {
      return 'Pull the eel above the water and release!';
    } else {
      return 'Hold near an eel to hook it';
    }
  };

  return (
    <div className="w-full h-screen relative select-none">
      {/* Title Screen */}
      {showTitle && (
        <div
          className="absolute inset-0 z-20 flex flex-col items-center justify-center bg-gradient-to-b from-sky-500 to-blue-900 cursor-pointer"
          onClick={handleStart}
          onTouchStart={handleStart}
        >
          <h1 className="text-6xl md:text-8xl font-bold text-white mb-4 drop-shadow-lg">
            Go Fish!
          </h1>
          <p className="text-xl md:text-2xl text-white/90 mb-8">
            Catch eels to add to the global scoreboard
          </p>
          <div className="animate-bounce text-white text-lg">
            Click or tap to start
          </div>
          <div className="mt-12 text-white/70 text-center max-w-md px-4">
            <p className="mb-2"><strong>How to play:</strong></p>
            <p>1. Click/tap to cast your hook underwater</p>
            <p>2. Hold your finger/mouse near an eel</p>
            <p>3. Drag the eel above the water line</p>
            <p>4. Release to catch it!</p>
          </div>
        </div>
      )}

      <ScoreDisplay score={score} />

      {/* Instructions */}
      {!showTitle && (
        <div className="absolute bottom-4 left-1/2 transform -translate-x-1/2 z-10">
          <div className="bg-black/60 text-white px-6 py-3 rounded-lg backdrop-blur-sm text-center">
            <p>{getInstructions()}</p>
          </div>
        </div>
      )}

      <Canvas
        camera={{ position: [0, 5, 10], fov: 60 }}
        style={{
          background: 'linear-gradient(to bottom, #87ceeb, #1a4a6e)',
          touchAction: 'none'
        }}
      >
        <GameContent
          currentGameState={currentGameState}
          hookMode={hookMode}
          hookPosition={hookPosition}
          hookedFish={hookedFish}
          cameraY={cameraY}
          isMouseDown={isMouseDown}
          startCast={startCast}
          hookFish={hookFish}
          releaseFish={releaseFish}
          updateHookPosition={updateHookPosition}
          setMouseDown={setMouseDown}
          fish={fishSpawner.fish}
          updateFish={fishSpawner.updateFish}
          removeFish={fishSpawner.removeFish}
          getFishById={fishSpawner.getFishById}
        />
      </Canvas>
    </div>
  );
}
