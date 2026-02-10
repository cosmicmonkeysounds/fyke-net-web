'use client';

import { useRef, useMemo } from 'react';
import { useFrame, useLoader } from '@react-three/fiber';
import { Mesh, Vector3, TextureLoader, DoubleSide } from 'three';
import { FishState, HookMode } from '../types';
import { getConfig } from '../hooks/useConfig';

interface FishProps {
  fish: FishState;
  hookPositionRef: React.MutableRefObject<Vector3>;
  isCatchingRef: React.MutableRefObject<HookMode>;
  onHooked: (fish: FishState) => void;
  onUpdate: (id: string, updates: Partial<FishState>) => void;
}

function randomRange(min: number, max: number): number {
  return Math.random() * (max - min) + min;
}

function clamp(value: number, min: number, max: number): number {
  return Math.max(min, Math.min(max, value));
}

export function Fish({ fish, hookPositionRef, isCatchingRef, onHooked, onUpdate }: FishProps) {
  const meshRef = useRef<Mesh>(null);
  const behaviorRef = useRef({
    targetX: fish.position.x,
    targetY: fish.position.y,
    velocityX: 0,
    velocityY: 0,
    waitUntil: 0,
    initialized: false,
    wasHooked: false,
    time: Math.random() * 100, // Offset for unique wobble phase
  });

  const cfg = getConfig();
  const fishConfig = fish.type === 'eel' ? cfg.fish.eel : cfg.fish.minnow;
  const isEel = fish.type === 'eel';

  const texture = useLoader(
    TextureLoader,
    fish.type === 'eel' ? '/assets/Eel@2x.png' : '/assets/BGMinnow@2x.png'
  );

  const scale = useMemo(() => {
    return fishConfig.scale;
  }, [fishConfig]);

  useFrame((state, delta) => {
    if (!meshRef.current) return;

    const behavior = behaviorRef.current;
    const currentTime = state.clock.elapsedTime;
    behavior.time += delta;

    // Use viewport width for bounds (dynamic per device)
    const halfWidth = state.viewport.width / 2;
    const pa = getConfig().playArea;

    const bounds = {
      minX: -halfWidth + 1,
      maxX: halfWidth - 1,
      minY: pa.waterLineY - pa.height + 2,
      maxY: pa.waterLineY - 1,
    };

    // Initialize behavior once
    if (!behavior.initialized) {
      behavior.initialized = true;
      behavior.targetY = fish.position.y;
      pickNewTarget(behavior, fish.position.x, bounds);
    }

    // If hooked, snap to hook position
    if (fish.isHooked) {
      const hookPos = hookPositionRef.current;

      if (!behavior.wasHooked) {
        behavior.wasHooked = true;
        fish.position.z = 0;
      }

      fish.position.x = hookPos.x + fish.hookPointOffset.x;
      fish.position.y = hookPos.y - 0.5;

      meshRef.current.position.set(fish.position.x, fish.position.y, fish.position.z);
      return;
    } else {
      behavior.wasHooked = false;
    }

    // Physics constants - eels are slower/floatier, minnows are quicker/darty
    const acceleration = isEel ? 2.0 : 5.0;
    const dampingX = isEel ? 0.985 : 0.975; // Less damping on X for longer glides
    const dampingY = isEel ? 0.95 : 0.90;   // More damping on Y to keep subtle
    const maxSpeed = fishConfig.speed * 0.5;

    // Check if close to target, pick new one
    const distToTargetX = Math.abs(behavior.targetX - fish.position.x);
    const distToTargetY = Math.abs(behavior.targetY - fish.position.y);

    if (distToTargetX < 0.5 && distToTargetY < 0.5) {
      // Maybe wait before picking new target
      if (behavior.waitUntil === 0 && Math.random() < fishConfig.waitChance) {
        behavior.waitUntil = currentTime + randomRange(
          fishConfig.waitDurationRange[0],
          fishConfig.waitDurationRange[1]
        );
      }

      if (currentTime >= behavior.waitUntil) {
        behavior.waitUntil = 0;
        pickNewTarget(behavior, fish.position.x, bounds);
      }
    }

    // Accelerate toward target
    const dirX = behavior.targetX - fish.position.x;
    const dirY = behavior.targetY - fish.position.y;
    const dist = Math.sqrt(dirX * dirX + dirY * dirY);

    if (dist > 0.1) {
      const normalizedX = dirX / dist;
      const normalizedY = dirY / dist;

      // Eels accelerate more horizontally, minnows are more even
      behavior.velocityX += normalizedX * acceleration * delta * (isEel ? 1.2 : 1.0);
      behavior.velocityY += normalizedY * acceleration * delta * (isEel ? 0.5 : 1.0);
    }

    // Apply damping (water resistance) - less on X for longer glides
    behavior.velocityX *= dampingX;
    behavior.velocityY *= dampingY;

    // Clamp to max speed
    const speed = Math.sqrt(behavior.velocityX ** 2 + behavior.velocityY ** 2);
    if (speed > maxSpeed) {
      behavior.velocityX = (behavior.velocityX / speed) * maxSpeed;
      behavior.velocityY = (behavior.velocityY / speed) * maxSpeed;
    }

    // Apply velocity
    fish.position.x += behavior.velocityX * delta;
    fish.position.y += behavior.velocityY * delta;

    // Add gentle wobble/bobbing
    const wobbleX = Math.sin(behavior.time * fishConfig.wobbleFrequency) * fishConfig.wobbleAmplitude * 0.1;
    const wobbleY = Math.sin(behavior.time * fishConfig.wobbleFrequency * 0.7 + 1.5) * fishConfig.wobbleAmplitude * 0.15;

    // Clamp to bounds
    fish.position.x = clamp(fish.position.x, bounds.minX, bounds.maxX);
    fish.position.y = clamp(fish.position.y, bounds.minY, bounds.maxY);

    // Update sprite position with wobble
    meshRef.current.position.set(
      fish.position.x + wobbleX,
      fish.position.y + wobbleY,
      fish.position.z
    );

    // Face the direction of movement - rotate Y axis by 180 degrees to flip
    const headingRight = behavior.targetX > fish.position.x;

    // Eels face right by default (rotation.y = 0), flip when swimming left (rotation.y = PI)
    // Minnows face left by default (rotation.y = 0), flip when swimming right (rotation.y = PI)
    if (isEel) {
      meshRef.current.rotation.y = headingRight ? 0 : Math.PI;
    } else {
      meshRef.current.rotation.y = headingRight ? Math.PI : 0;
    }

    // Check for hook collision (only eels, only when catching)
    const isCatching = isCatchingRef.current === HookMode.UNDERWATER_CATCHING;
    if (isCatching && fish.type === 'eel') {
      const hookPos = hookPositionRef.current;
      const dx = hookPos.x - fish.position.x;
      const dy = hookPos.y - fish.position.y;
      const distance = Math.sqrt(dx * dx + dy * dy);

      if (distance < getConfig().hook.catchRadius + 0.5) {
        onHooked(fish);
      }
    }
  });

  // Helper to pick a new random target
  function pickNewTarget(behavior: typeof behaviorRef.current, currentX: number, bounds: { minX: number; maxX: number; minY: number; maxY: number }) {
    // Tend to turn around at edges
    let preferRight = Math.random() > 0.5;
    if (currentX < bounds.minX + 2) preferRight = true;
    if (currentX > bounds.maxX - 2) preferRight = false;

    const direction = preferRight ? 1 : -1;
    // Longer distances for more natural swimming
    const distance = randomRange(isEel ? 6 : 3, isEel ? 15 : 8);

    behavior.targetX = clamp(
      currentX + direction * distance,
      bounds.minX,
      bounds.maxX
    );

    // Gentle Y variation (keep subtle)
    const yVariation = randomRange(isEel ? -1.0 : -0.4, isEel ? 1.0 : 0.4);
    behavior.targetY = clamp(
      fish.position.y + yVariation,
      bounds.minY,
      bounds.maxY
    );
  }

  return (
    <mesh
      ref={meshRef}
      position={[fish.position.x, fish.position.y, fish.position.z]}
      scale={[scale[0], scale[1], 1]}
    >
      <planeGeometry args={[1, 1]} />
      <meshBasicMaterial
        map={texture}
        transparent
        opacity={fish.isHooked ? 0.9 : 1}
        side={DoubleSide}
      />
    </mesh>
  );
}
