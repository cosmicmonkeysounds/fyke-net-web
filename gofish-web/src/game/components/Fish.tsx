'use client';

import { useRef, useEffect } from 'react';
import { useFrame } from '@react-three/fiber';
import { Group, Vector2, Vector3 } from 'three';
import { FishState, FishConfig } from '../types';
import { EEL_CONFIG, MINNOW_CONFIG, GAME_CONFIG, COLORS } from '../constants';
import { randomRange, clamp, moveToward } from '../utils/math';

interface FishProps {
  fish: FishState;
  hookPosition: Vector3;
  isCatching: boolean;
  onHooked: (fish: FishState) => void;
  onUpdate: (id: string, updates: Partial<FishState>) => void;
}

export function Fish({ fish, hookPosition, isCatching, onHooked, onUpdate }: FishProps) {
  const groupRef = useRef<Group>(null);
  const behaviorRef = useRef<{
    targetX: number;
    waitUntil: number;
    movingRight: boolean;
  }>({
    targetX: fish.position.x,
    waitUntil: 0,
    movingRight: fish.facingRight,
  });

  const config: FishConfig = fish.type === 'eel' ? EEL_CONFIG : MINNOW_CONFIG;

  // Initialize behavior
  useEffect(() => {
    const bounds = {
      minX: -GAME_CONFIG.playAreaWidth / 2 + 1,
      maxX: GAME_CONFIG.playAreaWidth / 2 - 1,
    };

    // Set initial target
    const direction = behaviorRef.current.movingRight ? 1 : -1;
    const distance = randomRange(
      config.progressAmountRange[0],
      config.progressAmountRange[1]
    ) * GAME_CONFIG.playAreaWidth;

    behaviorRef.current.targetX = clamp(
      fish.position.x + direction * distance,
      bounds.minX,
      bounds.maxX
    );
  }, [fish.position.x, config]);

  useFrame((state, delta) => {
    if (!groupRef.current || fish.isHooked) {
      // If hooked, just update visual position
      if (groupRef.current && fish.isHooked) {
        groupRef.current.position.copy(fish.position);
      }
      return;
    }

    const bounds = {
      minX: -GAME_CONFIG.playAreaWidth / 2 + 1,
      maxX: GAME_CONFIG.playAreaWidth / 2 - 1,
    };

    const behavior = behaviorRef.current;
    const currentTime = state.clock.elapsedTime;

    // Check if we should wait
    if (currentTime < behavior.waitUntil) {
      // Just wobble in place
      const wobble = Math.sin(fish.wobblePhase + currentTime * config.wobbleFrequency) *
        config.wobbleAmplitude * 0.3;
      groupRef.current.position.y = fish.position.y + wobble * 0.1;
      groupRef.current.position.x = fish.position.x;
      groupRef.current.position.z = fish.position.z;
      return;
    }

    // Move toward target
    const distToTarget = Math.abs(behavior.targetX - fish.position.x);

    if (distToTarget < 0.1) {
      // Reached target, pick new behavior
      if (Math.random() < config.waitChance) {
        // Wait for a bit
        behavior.waitUntil = currentTime + randomRange(
          config.waitDurationRange[0],
          config.waitDurationRange[1]
        );
      }

      // Possibly turn around at edges or randomly
      if (fish.position.x <= bounds.minX + 0.5 ||
          fish.position.x >= bounds.maxX - 0.5 ||
          Math.random() < 0.3) {
        behavior.movingRight = !behavior.movingRight;
        onUpdate(fish.id, { facingRight: behavior.movingRight });
      }

      // Pick new target
      const direction = behavior.movingRight ? 1 : -1;
      const distance = randomRange(
        config.progressAmountRange[0],
        config.progressAmountRange[1]
      ) * GAME_CONFIG.playAreaWidth * 0.5;

      const yVariation = randomRange(
        config.yVariationRange[0],
        config.yVariationRange[1]
      );

      behavior.targetX = clamp(
        fish.position.x + direction * distance,
        bounds.minX,
        bounds.maxX
      );

      // Update Y with variation
      const newY = clamp(
        fish.position.y + yVariation * 0.5,
        GAME_CONFIG.waterLineY - GAME_CONFIG.playAreaHeight + 1,
        GAME_CONFIG.waterLineY - 1
      );

      onUpdate(fish.id, {
        position: new Vector3(fish.position.x, newY, fish.position.z),
      });
    } else {
      // Move toward target with wobble
      const moveSpeed = config.speed * delta;
      const newX = moveToward(fish.position.x, behavior.targetX, moveSpeed);

      // Calculate wobble perpendicular to movement
      const wobblePhase = fish.wobblePhase + delta * config.wobbleFrequency * Math.PI * 2;
      const wobbleY = Math.sin(wobblePhase) * config.wobbleAmplitude * 0.1;

      const newPosition = new Vector3(
        newX,
        fish.position.y + wobbleY,
        fish.position.z
      );

      // Update velocity for visual reference
      const velocity = new Vector2(
        (newX - fish.position.x) / delta,
        wobbleY / delta
      );

      onUpdate(fish.id, {
        position: newPosition,
        velocity,
        wobblePhase: wobblePhase % (Math.PI * 2),
      });
    }

    // Update visual position
    groupRef.current.position.copy(fish.position);
    groupRef.current.scale.x = fish.facingRight ? 1 : -1;

    // Check for hook collision when catching
    if (isCatching && !fish.isHooked && fish.type === 'eel') {
      const distance = Math.sqrt(
        Math.pow(hookPosition.x - fish.position.x, 2) +
        Math.pow(hookPosition.y - fish.position.y, 2)
      );

      if (distance < GAME_CONFIG.hookCatchRadius) {
        onHooked(fish);
      }
    }
  });

  // Visual representation
  const isEel = fish.type === 'eel';
  const bodyColor = isEel ? COLORS.eel : COLORS.minnow;
  const lightColor = isEel ? COLORS.eelLight : COLORS.minnowLight;

  return (
    <group
      ref={groupRef}
      position={fish.position}
      scale={[fish.facingRight ? 1 : -1, 1, 1]}
    >
      {isEel ? (
        // Eel body - elongated snake-like
        <group rotation={[0, 0, Math.PI / 2]}>
          {/* Main body - multiple segments for eel look */}
          <mesh position={[0, 0, 0]}>
            <cylinderGeometry args={[0.12, 0.15, 0.8, 12]} />
            <meshStandardMaterial color={bodyColor} />
          </mesh>
          <mesh position={[0, 0.5, 0]}>
            <cylinderGeometry args={[0.1, 0.12, 0.5, 12]} />
            <meshStandardMaterial color={bodyColor} />
          </mesh>
          <mesh position={[0, -0.5, 0]}>
            <cylinderGeometry args={[0.15, 0.12, 0.5, 12]} />
            <meshStandardMaterial color={bodyColor} />
          </mesh>

          {/* Head */}
          <mesh position={[0, 0.85, 0]}>
            <sphereGeometry args={[0.1, 12, 12]} />
            <meshStandardMaterial color={lightColor} />
          </mesh>

          {/* Eye */}
          <mesh position={[0.06, 0.88, 0.06]}>
            <sphereGeometry args={[0.03, 8, 8]} />
            <meshBasicMaterial color="#000000" />
          </mesh>

          {/* Tail fin */}
          <mesh position={[0, -0.85, 0]} rotation={[Math.PI / 2, 0, 0]}>
            <coneGeometry args={[0.15, 0.25, 4]} />
            <meshStandardMaterial color={lightColor} transparent opacity={0.8} />
          </mesh>

          {/* Dorsal fin */}
          <mesh position={[0, 0, 0.1]} rotation={[0, 0, 0]}>
            <boxGeometry args={[0.02, 0.8, 0.15]} />
            <meshStandardMaterial color={lightColor} transparent opacity={0.6} />
          </mesh>
        </group>
      ) : (
        // Minnow body - small compact fish
        <group rotation={[0, 0, Math.PI / 2]}>
          {/* Body */}
          <mesh>
            <sphereGeometry args={[0.12, 16, 12]} />
            <meshStandardMaterial color={bodyColor} />
          </mesh>

          {/* Tail */}
          <mesh position={[0, -0.18, 0]} rotation={[Math.PI / 2, 0, 0]}>
            <coneGeometry args={[0.1, 0.15, 3]} />
            <meshStandardMaterial color={lightColor} />
          </mesh>

          {/* Eye */}
          <mesh position={[0.06, 0.06, 0.08]}>
            <sphereGeometry args={[0.025, 8, 8]} />
            <meshBasicMaterial color="#000000" />
          </mesh>

          {/* Dorsal fin */}
          <mesh position={[0, 0.02, 0.1]} rotation={[0, 0, 0]}>
            <boxGeometry args={[0.01, 0.08, 0.08]} />
            <meshStandardMaterial color={lightColor} transparent opacity={0.7} />
          </mesh>
        </group>
      )}

      {/* Hooked indicator */}
      {fish.isHooked && (
        <mesh position={[0, 0.5, 0]}>
          <sphereGeometry args={[0.08, 8, 8]} />
          <meshBasicMaterial color="#ff0000" />
        </mesh>
      )}
    </group>
  );
}
