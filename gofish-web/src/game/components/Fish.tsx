'use client';

import { useRef, useMemo } from 'react';
import { useFrame, useLoader } from '@react-three/fiber';
import { Sprite, Vector3, TextureLoader } from 'three';
import { FishState, HookMode } from '../types';
import { CONFIG } from '../config';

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
  const spriteRef = useRef<Sprite>(null);
  const behaviorRef = useRef({
    targetX: fish.position.x,
    waitUntil: 0,
    movingRight: fish.facingRight,
    initialized: false,
    wasHooked: false,
  });

  const fishConfig = fish.type === 'eel' ? CONFIG.fish.eel : CONFIG.fish.minnow;

  const texture = useLoader(
    TextureLoader,
    fish.type === 'eel' ? '/assets/Eel@2x.png' : '/assets/BGMinnow@2x.png'
  );

  const scale = useMemo(() => {
    return fishConfig.scale;
  }, [fishConfig]);

  // Whether this fish type needs to be flipped (minnows face left by default)
  const needsFlip = fishConfig.yRotationOffset !== 0;

  useFrame((state, delta) => {
    if (!spriteRef.current) return;

    const behavior = behaviorRef.current;
    const currentTime = state.clock.elapsedTime;

    // Use viewport width for bounds (dynamic per device)
    const halfWidth = state.viewport.width / 2;

    // Initialize behavior once
    if (!behavior.initialized) {
      behavior.initialized = true;
      const direction = behavior.movingRight ? 1 : -1;
      const distance = randomRange(2, 5);
      behavior.targetX = clamp(
        fish.position.x + direction * distance,
        -halfWidth + 1,
        halfWidth - 1
      );
    }

    // If hooked, snap to hook position
    if (fish.isHooked) {
      const hookPos = hookPositionRef.current;

      // Quick snap to hook Z when first hooked
      if (!behavior.wasHooked) {
        behavior.wasHooked = true;
        fish.position.z = 0; // Snap to hook's Z plane immediately
      }

      // Follow hook position
      fish.position.x = hookPos.x + fish.hookPointOffset.x;
      fish.position.y = hookPos.y - 0.5;

      spriteRef.current.position.set(
        fish.position.x,
        fish.position.y,
        fish.position.z
      );
      return;
    } else {
      // Reset hooked state if released
      behavior.wasHooked = false;
    }

    const bounds = {
      minX: -halfWidth + 1,
      maxX: halfWidth - 1,
    };

    // Check if we should wait
    if (currentTime < behavior.waitUntil) {
      const wobble = Math.sin(fish.wobblePhase + currentTime * fishConfig.wobbleFrequency) * 0.05;
      spriteRef.current.position.y = fish.position.y + wobble;
      return;
    }

    // Move toward target
    const distToTarget = Math.abs(behavior.targetX - fish.position.x);

    if (distToTarget < 0.2) {
      if (Math.random() < fishConfig.waitChance) {
        behavior.waitUntil = currentTime + randomRange(
          fishConfig.waitDurationRange[0],
          fishConfig.waitDurationRange[1]
        );
      }

      if (fish.position.x <= bounds.minX + 0.5 ||
          fish.position.x >= bounds.maxX - 0.5 ||
          Math.random() < 0.3) {
        behavior.movingRight = !behavior.movingRight;
      }

      const direction = behavior.movingRight ? 1 : -1;
      const distance = randomRange(2, 6);
      behavior.targetX = clamp(
        fish.position.x + direction * distance,
        bounds.minX,
        bounds.maxX
      );

      const yVariation = randomRange(-0.3, 0.3);
      fish.position.y = clamp(
        fish.position.y + yVariation,
        CONFIG.playArea.waterLineY - CONFIG.playArea.height + 2,
        CONFIG.playArea.waterLineY - 1
      );
    } else {
      const moveSpeed = fishConfig.speed * delta;
      const direction = behavior.targetX > fish.position.x ? 1 : -1;
      fish.position.x += direction * moveSpeed;

      const wobblePhase = fish.wobblePhase + delta * fishConfig.wobbleFrequency * Math.PI * 2;
      fish.wobblePhase = wobblePhase % (Math.PI * 2);
    }

    // Update sprite position
    spriteRef.current.position.set(fish.position.x, fish.position.y, fish.position.z);

    // Flip sprite based on direction
    // Eels (yRotationOffset=0) face right by default, minnows (yRotationOffset=PI) face left
    // For eels: movingRight = positive scale, movingLeft = negative scale
    // For minnows: movingRight = negative scale (flip), movingLeft = positive scale
    const facingRight = behavior.movingRight;
    const baseScale = Math.abs(scale[0]);
    if (needsFlip) {
      // Minnows: invert the direction logic
      spriteRef.current.scale.x = facingRight ? -baseScale : baseScale;
    } else {
      // Eels: normal direction logic
      spriteRef.current.scale.x = facingRight ? baseScale : -baseScale;
    }

    // Check for hook collision (only eels, only when catching)
    const isCatching = isCatchingRef.current === HookMode.UNDERWATER_CATCHING;
    if (isCatching && fish.type === 'eel') {
      const hookPos = hookPositionRef.current;
      const dx = hookPos.x - fish.position.x;
      const dy = hookPos.y - fish.position.y;
      const distance = Math.sqrt(dx * dx + dy * dy);

      if (distance < CONFIG.hook.catchRadius + 0.5) {
        onHooked(fish);
      }
    }
  });

  return (
    <sprite
      ref={spriteRef}
      position={[fish.position.x, fish.position.y, fish.position.z]}
      scale={[scale[0], scale[1], scale[2]]}
    >
      <spriteMaterial
        map={texture}
        transparent
        opacity={fish.isHooked ? 0.9 : 1}
      />
    </sprite>
  );
}
