'use client';

import { useRef, useCallback, useState, Suspense, useEffect } from 'react';
import { Canvas, useFrame, useThree, ThreeEvent } from '@react-three/fiber';
import { Preload, useTexture, OrthographicCamera } from '@react-three/drei';
import { Vector3 } from 'three';
import { useGameState } from '../hooks/useGameState';
import { useFishSpawner } from '../hooks/useFishSpawner';
import { Water, WaterSurface, Sky } from './Water';
import { Hook } from './Hook';
import { FishingLine } from './FishingLine';
import { Fish } from './Fish';
import { ScoreDisplay } from './ScoreDisplay';
import { GameState, HookMode, FishState } from '../types';
import { getConfig, useConfig } from '../hooks/useConfig';

// Preload textures
function TexturePreloader() {
  useTexture([
    '/assets/Eel@2x.png',
    '/assets/BGMinnow@2x.png',
    '/assets/BGWater@2x.png',
    '/assets/BGSky@2x.png',
    '/assets/SurfaceArrow@2x.png',
    '/assets/HookWire@2x.png',
    '/assets/HookActive@2x.png',
    '/assets/HookInactive@2x.png',
    '/assets/HookBallActive@2x.png',
    '/assets/HookBallInactive@2x.png',
  ]);
  return null;
}

function CameraController({ hookPositionRef, gameStateRef, showTitle }: {
  hookPositionRef: React.MutableRefObject<Vector3>;
  gameStateRef: React.MutableRefObject<GameState>;
  showTitle: boolean;
}) {
  const { camera, viewport } = useThree();
  const targetY = useRef(getConfig().camera.surfaceY);

  useFrame(() => {
    const cfg = getConfig();
    if (showTitle) {
      // Position camera so water line is near bottom of screen
      // Water line at waterLineY, camera should be below it by half viewport height
      targetY.current = cfg.playArea.waterLineY - viewport.height / 2 + 2;
    } else if (gameStateRef.current === GameState.WAITING) {
      targetY.current = cfg.camera.surfaceY;
    } else if (gameStateRef.current === GameState.FISHING) {
      const hookY = hookPositionRef.current.y;
      const desiredY = hookY + 2;
      targetY.current = Math.max(cfg.camera.minY, Math.min(cfg.camera.maxY, desiredY));
    }

    // Smooth camera movement
    camera.position.y += (targetY.current - camera.position.y) * cfg.camera.panSpeed;
    camera.position.z = cfg.camera.distance;
    camera.position.x = 0;
  });

  return null;
}

function GameContent({
  gameStateRef,
  hookModeRef,
  hookPositionRef,
  hookJoltForceRef,
  hookedFishRef,
  isMouseDownRef,
  lineAnchorRef,
  showTitle,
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
  hookJoltForceRef: React.MutableRefObject<Vector3>;
  hookedFishRef: React.MutableRefObject<FishState | null>;
  isMouseDownRef: React.MutableRefObject<boolean>;
  lineAnchorRef: React.MutableRefObject<Vector3>;
  showTitle: boolean;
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
      const success = hookPositionRef.current.y >= getConfig().playArea.waterLineY - 0.3;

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
      <ambientLight intensity={0.8} />
      <directionalLight position={[0, 10, 10]} intensity={0.5} />

      <CameraController
        hookPositionRef={hookPositionRef}
        gameStateRef={gameStateRef}
        showTitle={showTitle}
      />

      <Sky />
      <Water />
      <WaterSurface />

      <FishingLine
        lineAnchorRef={lineAnchorRef}
        hookModeRef={hookModeRef}
      />
      <Hook
        positionRef={hookPositionRef}
        joltForceRef={hookJoltForceRef}
        modeRef={hookModeRef}
        gameStateRef={gameStateRef}
        onPositionUpdate={updateHookPosition}
        isMouseDownRef={isMouseDownRef}
        lineAnchorRef={lineAnchorRef}
      />

      <Suspense fallback={null}>
        <TexturePreloader />
        {fish.map((f) => (
          <Fish
            key={f.id}
            fish={f}
            hookPositionRef={hookPositionRef}
            hookJoltForceRef={hookJoltForceRef}
            isCatchingRef={hookModeRef}
            onHooked={handleFishHooked}
            onUpdate={updateFish}
          />
        ))}
      </Suspense>

      <mesh
        position={[0, -getConfig().playArea.height / 2, 10]}
        onPointerDown={handlePointerDown}
        onPointerUp={handlePointerUp}
        onPointerLeave={handlePointerUp}
        onPointerCancel={handlePointerUp}
      >
        <planeGeometry args={[100, getConfig().playArea.height + 50]} />
        <meshBasicMaterial visible={false} transparent opacity={0} />
      </mesh>
    </>
  );
}

export function GameScene() {
  const gameState = useGameState();
  const fishSpawner = useFishSpawner();
  const [showTitle, setShowTitle] = useState(true);
  const { config } = useConfig();
  const lineAnchorRef = useRef(new Vector3(0, config.playArea.waterLineY, 0));
  const containerRef = useRef<HTMLDivElement>(null);

  // Prevent unwanted browser interactions
  useEffect(() => {
    const preventDefault = (e: Event) => {
      e.preventDefault();
      return false;
    };

    const preventSelect = (e: Event) => {
      e.preventDefault();
      return false;
    };

    // Prevent context menu (right-click)
    document.addEventListener('contextmenu', preventDefault);
    // Prevent drag start
    document.addEventListener('dragstart', preventDefault);
    // Prevent selection
    document.addEventListener('selectstart', preventSelect);

    return () => {
      document.removeEventListener('contextmenu', preventDefault);
      document.removeEventListener('dragstart', preventDefault);
      document.removeEventListener('selectstart', preventSelect);
    };
  }, []);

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

  // Calculate orthographic camera frustum based on viewport
  const frustumSize = 15;

  return (
    <div
      ref={containerRef}
      className="w-full h-screen relative select-none overflow-hidden cursor-none game-container"
      onContextMenu={(e) => e.preventDefault()}
      onDragStart={(e) => e.preventDefault()}
      onSelectCapture={(e) => e.preventDefault()}
    >
      {showTitle && (
        <div
          className="absolute inset-0 z-20 flex flex-col items-center justify-center cursor-pointer"
          onClick={handleStart}
          onTouchStart={handleStart}
        >
          <div className="bg-black/50 backdrop-blur-sm rounded-xl px-8 py-6 text-center">
            <h1 className="text-5xl md:text-7xl font-bold text-white mb-2 drop-shadow-lg">
              Fyke Nets
            </h1>
            <p className="text-lg md:text-xl text-white/90 mb-4">
              Catch eels to add to the global scoreboard
            </p>
            <div className="animate-bounce text-white text-base">
              Click or tap to start
            </div>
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
        orthographic
        camera={{
          zoom: 50,
          position: [0, config.camera.surfaceY, config.camera.distance],
          near: 0.1,
          far: 100,
        }}
        style={{
          background: 'linear-gradient(to bottom, #87ceeb, #1a4a6e)',
          touchAction: 'none',
          cursor: 'none',
        }}
        gl={{ antialias: true, powerPreference: 'high-performance' }}
        dpr={[1, 2]}
      >
        <Suspense fallback={null}>
          <GameContent
            gameStateRef={gameState.gameStateRef}
            hookModeRef={gameState.hookModeRef}
            hookPositionRef={gameState.hookPositionRef}
            hookJoltForceRef={gameState.hookJoltForceRef}
            hookedFishRef={gameState.hookedFishRef}
            isMouseDownRef={gameState.isMouseDownRef}
            lineAnchorRef={lineAnchorRef}
            showTitle={showTitle}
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
