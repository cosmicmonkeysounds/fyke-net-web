'use client';

import { useRef, useCallback, useState, Suspense } from 'react';
import { Canvas, useFrame, useThree, ThreeEvent } from '@react-three/fiber';
import { Preload, useTexture } from '@react-three/drei';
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

// Preload textures
function TexturePreloader() {
  useTexture([
    '/assets/Eel@2x.png',
    '/assets/BGMinnow@2x.png',
    '/assets/BGWater@2x.png',
    '/assets/BGSky@2x.png',
  ]);
  return null;
}

function CameraController({ hookPositionRef, gameStateRef }: {
  hookPositionRef: React.MutableRefObject<Vector3>;
  gameStateRef: React.MutableRefObject<GameState>;
}) {
  const { camera } = useThree();
  const targetY = useRef(5);

  useFrame(() => {
    if (gameStateRef.current === GameState.WAITING) {
      targetY.current = 5;
    } else if (gameStateRef.current === GameState.FISHING) {
      const hookY = hookPositionRef.current.y;
      const desiredY = hookY + 2;
      const minY = GAME_CONFIG.waterLineY - GAME_CONFIG.playAreaHeight + 8;
      const maxY = GAME_CONFIG.waterLineY + 3;
      targetY.current = Math.max(minY, Math.min(maxY, desiredY));
    }

    camera.position.y += (targetY.current - camera.position.y) * 0.08;
    camera.position.z = 15;
    camera.position.x = 0;
  });

  return null;
}

function HookedFishUpdater({ hookedFishRef, hookPositionRef, getFishById }: {
  hookedFishRef: React.MutableRefObject<FishState | null>;
  hookPositionRef: React.MutableRefObject<Vector3>;
  getFishById: (id: string) => FishState | undefined;
}) {
  useFrame(() => {
    const hookedFish = hookedFishRef.current;
    if (hookedFish && hookedFish.isHooked) {
      const hookedFishData = getFishById(hookedFish.id);
      if (hookedFishData) {
        hookedFishData.position.x = hookPositionRef.current.x + hookedFish.hookPointOffset.x;
        hookedFishData.position.y = hookPositionRef.current.y - 0.5;
      }
    }
  });

  return null;
}

function GameContent({
  gameStateRef,
  hookModeRef,
  hookPositionRef,
  hookedFishRef,
  isMouseDownRef,
  startCast,
  hookFish,
  releaseFish,
  updateHookPosition,
  setMouseDown,
  fish,
  updateFish,
  removeFish,
  getFishById,
  respawnFish,
}: {
  gameStateRef: React.MutableRefObject<GameState>;
  hookModeRef: React.MutableRefObject<HookMode>;
  hookPositionRef: React.MutableRefObject<Vector3>;
  hookedFishRef: React.MutableRefObject<FishState | null>;
  isMouseDownRef: React.MutableRefObject<boolean>;
  startCast: () => void;
  hookFish: (fish: FishState) => void;
  releaseFish: (success: boolean) => void;
  updateHookPosition: (position: Vector3) => void;
  setMouseDown: (down: boolean) => void;
  fish: FishState[];
  updateFish: (id: string, updates: Partial<FishState>) => void;
  removeFish: (id: string) => void;
  getFishById: (id: string) => FishState | undefined;
  respawnFish: (type: 'eel' | 'minnow') => void;
}) {
  const handlePointerDown = useCallback((e: ThreeEvent<PointerEvent>) => {
    e.stopPropagation();
    setMouseDown(true);

    if (gameStateRef.current === GameState.WAITING) {
      startCast();
    }
  }, [gameStateRef, startCast, setMouseDown]);

  const handlePointerUp = useCallback(() => {
    setMouseDown(false);

    const hookedFish = hookedFishRef.current;
    if (hookedFish) {
      const success = hookPositionRef.current.y >= GAME_CONFIG.waterLineY - 0.3;

      if (success) {
        removeFish(hookedFish.id);
        setTimeout(() => respawnFish('eel'), 2000);
      } else {
        updateFish(hookedFish.id, { isHooked: false });
      }

      releaseFish(success);
    }
  }, [hookedFishRef, hookPositionRef, releaseFish, removeFish, updateFish, respawnFish]);

  const handleFishHooked = useCallback((fishToHook: FishState) => {
    if (hookedFishRef.current) return;
    fishToHook.isHooked = true;
    hookFish(fishToHook);
  }, [hookFish, hookedFishRef]);

  return (
    <>
      <ambientLight intensity={0.7} />
      <directionalLight position={[5, 10, 5]} intensity={0.6} />

      <CameraController
        hookPositionRef={hookPositionRef}
        gameStateRef={gameStateRef}
      />

      <HookedFishUpdater
        hookedFishRef={hookedFishRef}
        hookPositionRef={hookPositionRef}
        getFishById={getFishById}
      />

      <Sky />
      <Water />
      <WaterSurface />

      <FishingLine
        hookPositionRef={hookPositionRef}
        hookModeRef={hookModeRef}
      />
      <Hook
        positionRef={hookPositionRef}
        modeRef={hookModeRef}
        gameStateRef={gameStateRef}
        onPositionUpdate={updateHookPosition}
        isMouseDownRef={isMouseDownRef}
      />

      <Suspense fallback={null}>
        <TexturePreloader />
        {fish.map((f) => (
          <Fish
            key={f.id}
            fish={f}
            hookPositionRef={hookPositionRef}
            isCatchingRef={hookModeRef}
            onHooked={handleFishHooked}
            onUpdate={updateFish}
          />
        ))}
      </Suspense>

      <mesh
        position={[0, 0, 5]}
        onPointerDown={handlePointerDown}
        onPointerUp={handlePointerUp}
        onPointerLeave={handlePointerUp}
        onPointerCancel={handlePointerUp}
      >
        <planeGeometry args={[100, 100]} />
        <meshBasicMaterial visible={false} transparent opacity={0} />
      </mesh>
    </>
  );
}

export function GameScene() {
  const gameState = useGameState();
  const fishSpawner = useFishSpawner();
  const [showTitle, setShowTitle] = useState(true);

  const handleStart = useCallback(() => {
    setShowTitle(false);
  }, []);

  const getInstructions = () => {
    if (gameState.gameStateRef.current === GameState.WAITING) {
      return 'Click or tap to cast your line';
    } else if (gameState.hookedFishRef.current) {
      return 'Pull the eel above the water and release!';
    } else {
      return 'Hold near an eel to hook it';
    }
  };

  return (
    <div className="w-full h-screen relative select-none overflow-hidden">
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

      <ScoreDisplay score={gameState.score} />

      {!showTitle && (
        <div className="absolute bottom-4 left-1/2 transform -translate-x-1/2 z-10 pointer-events-none">
          <div className="bg-black/60 text-white px-6 py-3 rounded-lg backdrop-blur-sm text-center">
            <p>{getInstructions()}</p>
          </div>
        </div>
      )}

      <Canvas
        camera={{ position: [0, 5, 15], fov: 50 }}
        style={{
          background: 'linear-gradient(to bottom, #87ceeb, #1a4a6e)',
          touchAction: 'none',
        }}
        gl={{ antialias: true, powerPreference: 'high-performance' }}
        dpr={[1, 2]}
      >
        <Suspense fallback={null}>
          <GameContent
            gameStateRef={gameState.gameStateRef}
            hookModeRef={gameState.hookModeRef}
            hookPositionRef={gameState.hookPositionRef}
            hookedFishRef={gameState.hookedFishRef}
            isMouseDownRef={gameState.isMouseDownRef}
            startCast={gameState.startCast}
            hookFish={gameState.hookFish}
            releaseFish={gameState.releaseFish}
            updateHookPosition={gameState.updateHookPosition}
            setMouseDown={gameState.setMouseDown}
            fish={fishSpawner.fish}
            updateFish={fishSpawner.updateFish}
            removeFish={fishSpawner.removeFish}
            getFishById={fishSpawner.getFishById}
            respawnFish={fishSpawner.respawnFish}
          />
          <Preload all />
        </Suspense>
      </Canvas>
    </div>
  );
}
