'use client';

import { useRef, useState, useEffect, useCallback, Suspense, useMemo } from 'react';
import { Canvas, useFrame, useLoader, useThree } from '@react-three/fiber';
import { Preload, useTexture } from '@react-three/drei';
import { Mesh, Vector3, TextureLoader, DoubleSide } from 'three';
import { ScoreDisplay } from './ScoreDisplay';
import { getConfig, useConfig, ASSET_PREFIX } from '../hooks/useConfig';
import { ScoreState } from '../types';

// Trapped eel state
interface TrappedEel {
  id: string;
  position: Vector3;
  targetX: number;
  targetY: number;
  velocityX: number;
  velocityY: number;
  time: number;
  state: 'entering' | 'swimming' | 'waiting_to_exit' | 'exiting';
  exitProgress: number;
  exitDelay: number; // Delay in seconds before starting exit animation
}

// Preload textures
function TexturePreloader() {
  useTexture([
    `${ASSET_PREFIX}/assets/Eel@2x.png`,
  ]);
  return null;
}

// Single trapped eel component
function TrappedEelSprite({ eel, trapBounds, onExited }: {
  eel: TrappedEel;
  trapBounds: { minX: number; maxX: number; minY: number; maxY: number };
  onExited: (id: string) => void;
}) {
  const meshRef = useRef<Mesh>(null);
  const behaviorRef = useRef({
    targetX: eel.targetX,
    targetY: eel.targetY,
    velocityX: eel.velocityX,
    velocityY: eel.velocityY,
    time: eel.time,
    waitUntil: 0,
  });

  const texture = useLoader(TextureLoader, `${ASSET_PREFIX}/assets/Eel@2x.png`);
  const cfg = getConfig();
  const fishConfig = cfg.fish.eel;

  const dimensions = useMemo(() => {
    const aspect = fishConfig.aspectRatio || 1;
    const size = fishConfig.size || 1;
    const scale = (fishConfig.scale || 1) * 0.7; // Slightly smaller in trap
    return {
      width: size * aspect * scale,
      height: size * scale,
    };
  }, [fishConfig]);

  useFrame((_, delta) => {
    if (!meshRef.current) return;

    const behavior = behaviorRef.current;
    behavior.time += delta;

    // Handle waiting to exit (staggered delay)
    if (eel.state === 'waiting_to_exit') {
      eel.exitDelay -= delta;
      if (eel.exitDelay <= 0) {
        eel.state = 'exiting';
      }
      // Keep swimming while waiting
      // Fall through to swimming logic below by not returning
      if (eel.exitDelay > 0) {
        // Continue normal swimming behavior while waiting
        const acceleration = 2.0;
        const dampingX = 0.985;
        const dampingY = 0.95;
        const maxSpeed = fishConfig.speed * 0.3;

        const dirX = behavior.targetX - eel.position.x;
        const dirY = behavior.targetY - eel.position.y;
        const dist = Math.sqrt(dirX * dirX + dirY * dirY);

        if (dist > 0.05) {
          behavior.velocityX += (dirX / dist) * acceleration * delta;
          behavior.velocityY += (dirY / dist) * acceleration * delta * 0.5;
        }

        behavior.velocityX *= dampingX;
        behavior.velocityY *= dampingY;

        const speed = Math.sqrt(behavior.velocityX ** 2 + behavior.velocityY ** 2);
        if (speed > maxSpeed) {
          behavior.velocityX = (behavior.velocityX / speed) * maxSpeed;
          behavior.velocityY = (behavior.velocityY / speed) * maxSpeed;
        }

        eel.position.x += behavior.velocityX * delta;
        eel.position.y += behavior.velocityY * delta;

        eel.position.x = Math.max(trapBounds.minX, Math.min(trapBounds.maxX, eel.position.x));
        eel.position.y = Math.max(trapBounds.minY, Math.min(trapBounds.maxY, eel.position.y));

        meshRef.current.position.set(eel.position.x, eel.position.y, 0);
        return;
      }
    }

    // Handle exiting animation
    if (eel.state === 'exiting') {
      // Swim upward and off screen
      eel.exitProgress += delta;
      eel.position.y += delta * 4;
      eel.position.x += Math.sin(behavior.time * 3) * delta * 1.5; // Slight wiggle

      meshRef.current.position.set(eel.position.x, eel.position.y, 0);
      meshRef.current.rotation.z = -0.3; // Tilt upward
      meshRef.current.rotation.y = 0;

      // Fade out once past the top of the swim area
      const fadeStartY = trapBounds.maxY;
      const fadeEndY = trapBounds.maxY + 3;
      const material = meshRef.current.material as any;
      if (material) {
        if (eel.position.y > fadeStartY) {
          const fadeProgress = (eel.position.y - fadeStartY) / (fadeEndY - fadeStartY);
          material.opacity = Math.max(0, 1 - fadeProgress);
        } else {
          material.opacity = 1;
        }
      }

      // Remove when fully faded
      if (eel.position.y > fadeEndY + 2) {
        onExited(eel.id);
      }
      return;
    }

    // Handle entering animation
    if (eel.state === 'entering') {
      // Swim down into the swim area
      eel.position.y -= delta * 5;

      if (eel.position.y <= behavior.targetY) {
        eel.state = 'swimming';
        eel.position.y = behavior.targetY;
      }

      meshRef.current.position.set(eel.position.x, eel.position.y, 0);
      meshRef.current.rotation.z = 0.3; // Tilt downward
      return;
    }

    // Normal swimming behavior (confined to trap)
    const acceleration = 2.0;
    const dampingX = 0.985;
    const dampingY = 0.95;
    const maxSpeed = fishConfig.speed * 0.3;

    // Check if close to target
    const distToTargetX = Math.abs(behavior.targetX - eel.position.x);
    const distToTargetY = Math.abs(behavior.targetY - eel.position.y);

    if (distToTargetX < 0.3 && distToTargetY < 0.3) {
      if (behavior.waitUntil === 0 && Math.random() < 0.6) {
        behavior.waitUntil = behavior.time + Math.random() * 0.8 + 0.2;
      }

      if (behavior.time >= behavior.waitUntil) {
        behavior.waitUntil = 0;
        // Pick new target within trap
        behavior.targetX = trapBounds.minX + Math.random() * (trapBounds.maxX - trapBounds.minX);
        behavior.targetY = trapBounds.minY + Math.random() * (trapBounds.maxY - trapBounds.minY);
      }
    }

    // Accelerate toward target
    const dirX = behavior.targetX - eel.position.x;
    const dirY = behavior.targetY - eel.position.y;
    const dist = Math.sqrt(dirX * dirX + dirY * dirY);

    if (dist > 0.05) {
      behavior.velocityX += (dirX / dist) * acceleration * delta;
      behavior.velocityY += (dirY / dist) * acceleration * delta * 0.5;
    }

    // Apply damping
    behavior.velocityX *= dampingX;
    behavior.velocityY *= dampingY;

    // Clamp speed
    const speed = Math.sqrt(behavior.velocityX ** 2 + behavior.velocityY ** 2);
    if (speed > maxSpeed) {
      behavior.velocityX = (behavior.velocityX / speed) * maxSpeed;
      behavior.velocityY = (behavior.velocityY / speed) * maxSpeed;
    }

    // Apply velocity
    eel.position.x += behavior.velocityX * delta;
    eel.position.y += behavior.velocityY * delta;

    // Clamp to trap bounds
    eel.position.x = Math.max(trapBounds.minX, Math.min(trapBounds.maxX, eel.position.x));
    eel.position.y = Math.max(trapBounds.minY, Math.min(trapBounds.maxY, eel.position.y));

    // Add wobble
    const wobbleX = Math.sin(behavior.time * fishConfig.wobbleFrequency) * 0.02;
    const wobbleY = Math.sin(behavior.time * fishConfig.wobbleFrequency * 0.7) * 0.03;

    meshRef.current.position.set(
      eel.position.x + wobbleX,
      eel.position.y + wobbleY,
      0
    );

    // Face direction of movement
    const headingRight = behavior.targetX > eel.position.x;
    meshRef.current.rotation.y = headingRight ? 0 : Math.PI;

    // Tilt based on velocity
    const tiltAmount = Math.max(-0.3, Math.min(0.3, behavior.velocityY * 0.3));
    meshRef.current.rotation.z = tiltAmount * (headingRight ? 1 : -1);
  });

  return (
    <mesh
      ref={meshRef}
      position={[eel.position.x, eel.position.y, 0]}
    >
      <planeGeometry args={[dimensions.width, dimensions.height]} />
      <meshBasicMaterial map={texture} transparent side={DoubleSide} />
    </mesh>
  );
}

// Computes swim bounds from the current viewport (called inside the Canvas)
function useSwimBounds() {
  const { viewport } = useThree();
  return useMemo(() => {
    // Inset slightly so eels don't clip at edges
    const pad = 0.5;
    return {
      minX: -viewport.width / 2 + pad,
      maxX: viewport.width / 2 - pad,
      minY: -viewport.height / 2 + pad,
      maxY: viewport.height / 2 - pad,
    };
  }, [viewport.width, viewport.height]);
}

// Main trap content
function TrapContent({
  eels,
  onEelExited,
}: {
  eels: TrappedEel[];
  onEelExited: (id: string) => void;
}) {
  const swimBounds = useSwimBounds();

  return (
    <>
      <ambientLight intensity={1} />

      <Suspense fallback={null}>
        <TexturePreloader />
        {eels.map((eel) => (
          <TrappedEelSprite
            key={eel.id}
            eel={eel}
            trapBounds={swimBounds}
            onExited={onEelExited}
          />
        ))}
      </Suspense>
    </>
  );
}

// Hook for polling score
function useScorePolling() {
  const [score, setScore] = useState<ScoreState>({ score: 0, isOnline: false, isLocked: false });
  const previousScoreRef = useRef(0);

  const fetchScore = useCallback(async () => {
    try {
      const response = await fetch(getConfig().score.apiEndpoint);
      if (response.ok) {
        const data = await response.json();
        setScore({
          score: data.score ?? 0,
          isOnline: true,
          isLocked: data.locked ?? false,
        });
      }
    } catch {
      // Silently fail
    }
  }, []);

  useEffect(() => {
    fetchScore();
    const interval = setInterval(fetchScore, getConfig().score.pollInterval);
    return () => clearInterval(interval);
  }, [fetchScore]);

  // Track score changes
  const scoreChange = score.score - previousScoreRef.current;
  useEffect(() => {
    previousScoreRef.current = score.score;
  }, [score.score]);

  return { score, scoreChange, previousScore: previousScoreRef.current };
}

export function TrapScene() {
  const { config } = useConfig();
  const { score, scoreChange, previousScore } = useScorePolling();
  const [eels, setEels] = useState<TrappedEel[]>([]);
  const eelIdCounter = useRef(0);

  // Approximate spawn bounds (used outside Canvas before viewport is known).
  // The actual swim bounds are computed from the viewport inside TrapContent.
  // zoom=80 on an orthographic camera means 1 unit = 80px, so for a
  // 1920x1080 screen this is roughly +-12 x +-6.75.  We use generous
  // defaults and let the clamping inside useFrame keep eels in view.
  const spawnBounds = useMemo(() => ({
    minX: -10,
    maxX: 10,
    minY: -6,
    maxY: 6,
  }), []);

  // Create a new eel with a random position within the spawn area
  const createEel = useCallback((entering: boolean = true): TrappedEel => {
    const id = `eel-${eelIdCounter.current++}`;
    const b = spawnBounds;
    return {
      id,
      position: new Vector3(
        b.minX + Math.random() * (b.maxX - b.minX),
        entering ? 12 : b.minY + Math.random() * (b.maxY - b.minY),
        0
      ),
      targetX: b.minX + Math.random() * (b.maxX - b.minX),
      targetY: b.minY + Math.random() * (b.maxY - b.minY),
      velocityX: 0,
      velocityY: 0,
      time: Math.random() * 100,
      state: entering ? 'entering' : 'swimming',
      exitProgress: 0,
      exitDelay: 0,
    };
  }, [spawnBounds]);

  // Handle score changes
  useEffect(() => {
    if (score.score === 0 && previousScore > 0) {
      // Score reset to 0 - trigger exit animation for all eels with staggered delays
      setEels(prev => prev.map((eel, index) => ({
        ...eel,
        state: 'waiting_to_exit' as const,
        exitProgress: 0,
        exitDelay: index * 0.05, // 50ms delay between each eel
      })));
    } else if (scoreChange > 0) {
      // Score increased - add new eels with entry animation
      const newEels: TrappedEel[] = [];
      for (let i = 0; i < scoreChange; i++) {
        newEels.push(createEel(true));
      }
      setEels(prev => [...prev, ...newEels]);
    } else if (score.score > 0 && eels.length === 0) {
      // Initial load - spawn eels without animation
      const initialEels: TrappedEel[] = [];
      for (let i = 0; i < score.score; i++) {
        initialEels.push(createEel(false));
      }
      setEels(initialEels);
    }
  }, [score.score, scoreChange, previousScore, createEel, eels.length]);

  // Handle eel exited (remove from list)
  const handleEelExited = useCallback((id: string) => {
    setEels(prev => prev.filter(e => e.id !== id));
  }, []);

  return (
    <div className="w-full h-screen relative select-none overflow-hidden bg-gradient-to-b from-blue-900 to-blue-950 cursor-visible">
      <ScoreDisplay score={score} />

      <Canvas
        orthographic
        camera={{
          zoom: 80,
          position: [0, 0, 10],
          near: 0.1,
          far: 100,
        }}
        style={{
          touchAction: 'none',
        }}
        gl={{ antialias: true, powerPreference: 'high-performance' }}
        dpr={[1, 2]}
      >
        <Suspense fallback={null}>
          <TrapContent
            eels={eels}
            onEelExited={handleEelExited}
          />
          <Preload all />
        </Suspense>
      </Canvas>
    </div>
  );
}
