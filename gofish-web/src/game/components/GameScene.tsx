'use client';

import { useRef, useCallback, useState, Suspense, useEffect, RefObject } from 'react';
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
import { getConfig, useConfig, ASSET_PREFIX } from '../hooks/useConfig';
import { DebugPanel, useDebugMode } from './DebugPanel';

// Hook to handle window/document blur events to prevent stuck eels
function useWindowBlurHandler(
  hookedFishRef: RefObject<FishState | null>,
  hookPositionRef: RefObject<Vector3>,
  setMouseDown: (down: boolean) => void,
  releaseFish: (success: boolean) => void,
  removeFish: (id: string) => void,
  updateFish: (id: string, updates: Partial<FishState>) => void,
  respawnFish: (type: 'eel' | 'minnow') => void
) {
  useEffect(() => {
    const handleWindowBlur = () => {
      setMouseDown(false);

      const hookedFish = hookedFishRef.current;
      if (hookedFish) {
        const cfg = getConfig();
        const success = hookPositionRef.current.y >= cfg.playArea.waterLineY + (cfg.playArea.waterLineYOffset || -0.5);

        if (success) {
          removeFish(hookedFish.id);
          setTimeout(() => respawnFish('eel'), 2000);
        } else {
          updateFish(hookedFish.id, { isHooked: false });
        }

        releaseFish(success);
      }
    };

    // Handle window losing focus (alt-tab, clicking outside browser, etc.)
    window.addEventListener('blur', handleWindowBlur);

    // Handle mouse leaving the document entirely
    const handleMouseLeave = (e: MouseEvent) => {
      // Only trigger if mouse actually left the window (not just moved to dev tools, etc.)
      if (e.clientY <= 0 || e.clientX <= 0 ||
          e.clientX >= window.innerWidth || e.clientY >= window.innerHeight) {
        handleWindowBlur();
      }
    };
    document.addEventListener('mouseleave', handleMouseLeave);

    // Handle visibility change (tab switching)
    const handleVisibilityChange = () => {
      if (document.hidden) {
        handleWindowBlur();
      }
    };
    document.addEventListener('visibilitychange', handleVisibilityChange);

    return () => {
      window.removeEventListener('blur', handleWindowBlur);
      document.removeEventListener('mouseleave', handleMouseLeave);
      document.removeEventListener('visibilitychange', handleVisibilityChange);
    };
  }, [hookedFishRef, hookPositionRef, setMouseDown, releaseFish, removeFish, updateFish, respawnFish]);
}

// Preload textures
function TexturePreloader() {
  useTexture([
    `${ASSET_PREFIX}/assets/Eel@2x.png`,
    `${ASSET_PREFIX}/assets/BGMinnow@2x.png`,
    `${ASSET_PREFIX}/assets/BGWater@2x.png`,
    `${ASSET_PREFIX}/assets/BGSky@2x.png`,
    `${ASSET_PREFIX}/assets/SurfaceArrow@2x.png`,
    `${ASSET_PREFIX}/assets/HookWire@2x.png`,
    `${ASSET_PREFIX}/assets/HookActive@2x.png`,
    `${ASSET_PREFIX}/assets/HookInactive@2x.png`,
    `${ASSET_PREFIX}/assets/HookBallActive@2x.png`,
    `${ASSET_PREFIX}/assets/HookBallInactive@2x.png`,
  ]);
  return null;
}

function CameraController({ hookPositionRef, gameStateRef, showTitle }: {
  hookPositionRef: React.RefObject<Vector3>;
  gameStateRef: React.RefObject<GameState>;
  showTitle: boolean;
}) {
  const { camera, viewport } = useThree();
  const targetY = useRef(getConfig().camera.surfaceY);

  useFrame(() => {
    const cfg = getConfig();
    if (showTitle) {
      // Position camera so water line is at the bottom of screen
      // Camera center should be above waterLineY by half viewport height
      targetY.current = cfg.playArea.waterLineY + viewport.height / 2;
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
  respawnFish,
}: {
  gameStateRef: React.RefObject<GameState>;
  hookModeRef: React.RefObject<HookMode>;
  hookPositionRef: React.RefObject<Vector3>;
  hookJoltForceRef: React.RefObject<Vector3>;
  hookedFishRef: React.RefObject<FishState | null>;
  isMouseDownRef: React.RefObject<boolean>;
  lineAnchorRef: React.RefObject<Vector3>;
  showTitle: boolean;
  startCast: () => void;
  hookFish: (fish: FishState) => void;
  releaseFish: (success: boolean) => void;
  updateHookPosition: (position: Vector3) => void;
  setMouseDown: (down: boolean) => void;
  fish: FishState[];
  updateFish: (id: string, updates: Partial<FishState>) => void;
  removeFish: (id: string) => void;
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
      const cfg = getConfig();
      const success = hookPositionRef.current.y >= cfg.playArea.waterLineY + (cfg.playArea.waterLineYOffset || -0.5);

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

  // Handle window blur/mouseleave to prevent stuck eels
  useWindowBlurHandler(
    hookedFishRef,
    hookPositionRef,
    setMouseDown,
    releaseFish,
    removeFish,
    updateFish,
    respawnFish
  );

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

      {!showTitle && (
        <>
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
        </>
      )}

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
  const [showAbout, setShowAbout] = useState(false);
  const { config } = useConfig();
  const lineAnchorRef = useRef(new Vector3(0, config.playArea.waterLineY, 0));
  const containerRef = useRef<HTMLDivElement>(null);
  const isDebug = useDebugMode();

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
    // Check if mobile device (touch-primary or narrow screen)
    const isMobile = typeof window !== 'undefined' &&
      (('ontouchstart' in window) || window.matchMedia('(max-width: 768px)').matches);

    if (gameState.gameStateRef.current === GameState.WAITING) {
      return isMobile
        ? 'Tap anywhere to cast your line'
        : 'Click Left Mouse Button anywhere to cast your line';
    } else if (gameState.hookedFishRef.current) {
      return 'Pull the eel above the water and release!';
    } else {
      return isMobile
        ? 'Touch and hold on the screen to steer the hook to catch an eel!'
        : 'Click and hold Left Mouse Button to catch an eel';
    }
  };

  return (
    <div
      ref={containerRef}
      className={`w-full h-screen relative select-none overflow-hidden game-container ${showTitle ? 'cursor-auto' : 'cursor-none'}`}
      onContextMenu={(e) => e.preventDefault()}
      onDragStart={(e) => e.preventDefault()}
      onSelectCapture={(e) => e.preventDefault()}
    >
      {showTitle && (
        <div className="absolute inset-0 z-20 flex flex-col items-center justify-center gap-12 -translate-y-16 cursor-auto">
          <h1 className="w-[87.5%] text-center text-6xl md:text-8xl font-bold text-red-500">
            Fyke Net
          </h1>
          <button
            onClick={handleStart}
            onTouchStart={handleStart}
            className="bg-white/40 text-red-500 font-light text-5xl rounded-full hover:bg-white/60 active:bg-white/70 transition-colors cursor-pointer"
            style={{ padding: '1.5rem 6rem' }}
          >
            Begin
          </button>
        </div>
      )}

      {showTitle && (
        <button
          className="absolute top-6 right-6 z-20 text-white font-light text-3xl hover:underline cursor-pointer bg-transparent border-none"
          onClick={() => setShowAbout(true)}
        >
          About the Project
        </button>
      )}

      {showAbout && (
        <div
          className="absolute inset-0 z-30 flex items-center justify-center cursor-auto bg-black/30"
          onClick={() => setShowAbout(false)}
        >
          <div
            className="bg-white rounded-3xl shadow-2xl overflow-y-auto relative"
            style={{ margin: '32px', maxWidth: '640px', width: 'calc(100% - 64px)', maxHeight: '85vh' }}
            onClick={(e) => e.stopPropagation()}
          >
            {/* Close button */}
            <button
              className="text-gray-300 hover:text-gray-500 cursor-pointer transition-colors absolute"
              style={{ fontSize: '52px', lineHeight: 1, top: '24px', right: '32px' }}
              onClick={() => setShowAbout(false)}
            >
              ×
            </button>

            {/* Content */}
            <div style={{ padding: '48px 48px 64px 48px' }}>
              <h2
                className="font-bold text-gray-900 tracking-tight"
                style={{ fontSize: '48px', marginBottom: '48px' }}
              >
                About
              </h2>

              <p
                className="text-gray-500 leading-relaxed"
                style={{ fontSize: '20px', marginBottom: '56px' }}
              >
                Fyke Net is an interactive installation that blhasdhasdhjjah sjdhajshdajsndajsd hajsn jashdjnasd lorem ipsusdyuasyd jhsjd hajshdjnasmdmnasdashud 
              </p>

              {/* Divider */}
              <div style={{ height: '1px', background: '#e5e7eb', marginBottom: '56px' }} />

              {/* Katherine */}
              <div style={{ marginBottom: '56px' }}>
                <h3
                  className="font-semibold"
                  style={{ fontSize: '28px', marginBottom: '8px' }}
                >
                  <a
                    href="https://kdrae.com"
                    target="_blank"
                    rel="noopener noreferrer"
                    className="text-gray-900 hover:text-red-500 transition-colors"
                  >
                    Katherine Diemert
                  </a>
                </h3>
                <p
                  className="uppercase text-gray-400"
                  style={{ fontSize: '13px', letterSpacing: '0.15em', marginBottom: '20px' }}
                >
                  something goes here
                </p>
                <p
                  className="text-gray-500 leading-relaxed"
                  style={{ fontSize: '17px' }}
                >
                  other things go here
                </p>
              </div>

              {/* Divider */}
              <div style={{ height: '1px', background: '#f3f4f6', marginBottom: '56px' }} />

              {/* John */}
              <div>
                <h3
                  className="font-semibold"
                  style={{ fontSize: '28px', marginBottom: '8px' }}
                >
                  <a
                    href="https://johnjaniganmills.ca"
                    target="_blank"
                    rel="noopener noreferrer"
                    className="text-gray-900 hover:text-red-500 transition-colors"
                  >
                    John Janigan-Mills
                  </a>
                </h3>
                <p
                  className="uppercase text-gray-400"
                  style={{ fontSize: '13px', letterSpacing: '0.15em', marginBottom: '20px' }}
                >
                  i do code sometimes
                </p>
                <p
                  className="text-gray-500 leading-relaxed"
                  style={{ fontSize: '17px' }}
                >
                  and i'll put stuff here
                </p>
              </div>
            </div>
          </div>
        </div>
      )}

      <ScoreDisplay score={gameState.score} />

      {isDebug && (
        <DebugPanel
          onResetScore={gameState.triggerScoreReset}
          onAddScore={gameState.triggerScoreReset}
        />
      )}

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
            respawnFish={fishSpawner.respawnFish}
          />
          <Preload all />
        </Suspense>
      </Canvas>
    </div>
  );
}
