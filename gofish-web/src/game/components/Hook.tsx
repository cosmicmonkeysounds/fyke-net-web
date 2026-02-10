'use client';

import { useRef } from 'react';
import { useFrame, useThree } from '@react-three/fiber';
import { Group, Vector3 } from 'three';
import { HookMode, GameState } from '../types';
import { GAME_CONFIG, COLORS } from '../constants';
import { clamp } from '../utils/math';

interface HookProps {
  position: Vector3;
  mode: HookMode;
  gameState: GameState;
  onPositionUpdate: (position: Vector3) => void;
  isMouseDown: boolean;
}

export function Hook({ position, mode, gameState, onPositionUpdate, isMouseDown }: HookProps) {
  const groupRef = useRef<Group>(null);
  const targetPosition = useRef<Vector3>(position.clone());
  const { camera, pointer, viewport } = useThree();

  const isSurface = mode === HookMode.SURFACE;
  const isActive = mode === HookMode.UNDERWATER_CATCHING || mode === HookMode.UNDERWATER_REELING;

  const getFollowSpeed = () => {
    switch (mode) {
      case HookMode.UNDERWATER_CATCHING:
        return GAME_CONFIG.hookCatchingFollowSpeed;
      case HookMode.UNDERWATER_REELING:
        return GAME_CONFIG.hookReelingFollowSpeed;
      default:
        return GAME_CONFIG.hookFollowSpeed;
    }
  };

  useFrame((state, delta) => {
    if (!groupRef.current) return;

    // Calculate mouse world position
    const mouseX = (pointer.x * viewport.width) / 2;
    const mouseY = (pointer.y * viewport.height) / 2 + camera.position.y;

    if (gameState === GameState.WAITING) {
      // Surface mode: hook follows mouse horizontally at water line
      const clampedX = clamp(mouseX, -GAME_CONFIG.playAreaWidth / 2, GAME_CONFIG.playAreaWidth / 2);
      targetPosition.current.set(clampedX, GAME_CONFIG.waterLineY, 0);
    } else if (gameState === GameState.FISHING) {
      // Underwater mode: hook follows mouse with soft boundaries
      const clampedX = clamp(mouseX, -GAME_CONFIG.playAreaWidth / 2 + 1, GAME_CONFIG.playAreaWidth / 2 - 1);
      const clampedY = clamp(mouseY, GAME_CONFIG.waterLineY - GAME_CONFIG.playAreaHeight + 1, GAME_CONFIG.waterLineY - 0.5);
      targetPosition.current.set(clampedX, clampedY, 0);
    }

    // Smooth movement toward target
    const speed = getFollowSpeed();
    const diff = targetPosition.current.clone().sub(position);
    const dist = diff.length();

    if (dist > 0.001) {
      const moveAmount = Math.min(dist, speed * delta);
      const newPosition = position.clone().add(diff.normalize().multiplyScalar(moveAmount));
      onPositionUpdate(newPosition);
    }

    // Update visual position
    groupRef.current.position.copy(position);
  });

  // Hook visuals
  const hookColor = isActive ? COLORS.hookActive : COLORS.hook;

  return (
    <group ref={groupRef} position={position}>
      {isSurface ? (
        // Surface hook - simple bobber
        <group>
          {/* Red bobber ball */}
          <mesh position={[0, 0.15, 0]}>
            <sphereGeometry args={[0.15, 16, 16]} />
            <meshStandardMaterial color="#ff4444" />
          </mesh>
          {/* Stem going down into water */}
          <mesh position={[0, -0.1, 0]}>
            <cylinderGeometry args={[0.02, 0.02, 0.3, 8]} />
            <meshStandardMaterial color={hookColor} />
          </mesh>
        </group>
      ) : (
        // Underwater hook - barb, wire, and lure ball
        <group>
          {/* Hook wire (main shaft) */}
          <mesh position={[0, 0.3, 0]}>
            <cylinderGeometry args={[0.02, 0.02, 0.6, 8]} />
            <meshStandardMaterial color={hookColor} metalness={0.8} roughness={0.2} />
          </mesh>

          {/* Hook curve - using a bent cylinder approach */}
          <mesh position={[0.08, -0.02, 0]} rotation={[0, 0, -Math.PI / 6]}>
            <cylinderGeometry args={[0.02, 0.02, 0.15, 8]} />
            <meshStandardMaterial color={hookColor} metalness={0.8} roughness={0.2} />
          </mesh>

          {/* Bottom of hook */}
          <mesh position={[0.12, -0.08, 0]} rotation={[0, 0, -Math.PI / 2]}>
            <cylinderGeometry args={[0.02, 0.02, 0.1, 8]} />
            <meshStandardMaterial color={hookColor} metalness={0.8} roughness={0.2} />
          </mesh>

          {/* Hook barb (point) */}
          <mesh position={[0.12, -0.15, 0]} rotation={[0, 0, Math.PI]}>
            <coneGeometry args={[0.03, 0.1, 8]} />
            <meshStandardMaterial color={hookColor} metalness={0.8} roughness={0.2} />
          </mesh>

          {/* Lure ball at top */}
          <mesh position={[0, 0.65, 0]}>
            <sphereGeometry args={[0.1, 16, 16]} />
            <meshStandardMaterial
              color={isActive ? '#ffff00' : '#ff6600'}
              emissive={isActive ? '#ffff00' : '#ff6600'}
              emissiveIntensity={isActive ? 0.5 : 0.2}
            />
          </mesh>

          {/* Catching indicator glow */}
          {isMouseDown && mode === HookMode.UNDERWATER_CATCHING && (
            <mesh position={[0, 0, 0]}>
              <sphereGeometry args={[GAME_CONFIG.hookCatchRadius, 16, 16]} />
              <meshBasicMaterial color="#ffff00" transparent opacity={0.15} />
            </mesh>
          )}
        </group>
      )}
    </group>
  );
}
