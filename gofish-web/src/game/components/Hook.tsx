'use client';

import { useRef } from 'react';
import { useFrame, useThree } from '@react-three/fiber';
import { Group, Vector3, Raycaster, Plane, Sprite, SpriteMaterial } from 'three';
import { HookMode, GameState } from '../types';
import { GAME_CONFIG } from '../constants';

interface HookProps {
  positionRef: React.MutableRefObject<Vector3>;
  modeRef: React.MutableRefObject<HookMode>;
  gameStateRef: React.MutableRefObject<GameState>;
  onPositionUpdate: (position: Vector3) => void;
  isMouseDownRef: React.MutableRefObject<boolean>;
}

// Reusable objects to avoid GC
const raycaster = new Raycaster();
const groundPlane = new Plane(new Vector3(0, 0, 1), 0);
const intersectPoint = new Vector3();

export function Hook({ positionRef, modeRef, gameStateRef, onPositionUpdate, isMouseDownRef }: HookProps) {
  const groupRef = useRef<Group>(null);
  const { camera, pointer } = useThree();

  useFrame((_, delta) => {
    if (!groupRef.current) return;

    const mode = modeRef.current;
    const gameState = gameStateRef.current;
    const position = positionRef.current;

    const isSurface = mode === HookMode.SURFACE;
    const isActive = mode === HookMode.UNDERWATER_CATCHING || mode === HookMode.UNDERWATER_REELING;

    // Determine follow speed
    let speed = GAME_CONFIG.hookFollowSpeed;
    if (mode === HookMode.UNDERWATER_CATCHING) speed = GAME_CONFIG.hookCatchingFollowSpeed;
    if (mode === HookMode.UNDERWATER_REELING) speed = GAME_CONFIG.hookReelingFollowSpeed;

    // Use raycaster to get proper world position at z=0 plane
    raycaster.setFromCamera(pointer, camera);
    raycaster.ray.intersectPlane(groundPlane, intersectPoint);

    const targetX = Math.max(-GAME_CONFIG.playAreaWidth / 2 + 0.5,
                    Math.min(GAME_CONFIG.playAreaWidth / 2 - 0.5, intersectPoint.x));

    let targetY: number;

    if (gameState === GameState.WAITING) {
      targetY = GAME_CONFIG.waterLineY;
    } else if (gameState === GameState.FISHING) {
      targetY = Math.max(GAME_CONFIG.waterLineY - GAME_CONFIG.playAreaHeight + 2,
                Math.min(GAME_CONFIG.waterLineY + 2, intersectPoint.y));
    } else {
      targetY = position.y;
    }

    // Smooth movement toward target
    const newX = position.x + (targetX - position.x) * Math.min(1, speed * delta);
    const newY = position.y + (targetY - position.y) * Math.min(1, speed * delta);

    position.set(newX, newY, 0);
    onPositionUpdate(position);

    // Update visual position
    groupRef.current.position.copy(position);

    // Update sprite visibility based on mode
    const surfaceSprite = groupRef.current.children[0];
    const underwaterGroup = groupRef.current.children[1];

    if (surfaceSprite && underwaterGroup) {
      surfaceSprite.visible = isSurface;
      underwaterGroup.visible = !isSurface;

      // Update colors based on active state
      if (!isSurface && underwaterGroup.children.length >= 3) {
        const lure = underwaterGroup.children[2] as Sprite;
        if (lure.material) {
          (lure.material as SpriteMaterial).color.set(isActive ? '#ffff00' : '#ff6600');
        }
      }
    }
  });

  return (
    <group ref={groupRef} position={[0, GAME_CONFIG.waterLineY, 0]}>
      {/* Surface bobber */}
      <sprite scale={[0.5, 0.5, 1]} visible={true}>
        <spriteMaterial color="#ff4444" />
      </sprite>

      {/* Underwater hook group */}
      <group visible={false}>
        {/* Hook wire */}
        <sprite position={[0, 0.4, 0]} scale={[0.15, 0.8, 1]}>
          <spriteMaterial color="#666666" />
        </sprite>

        {/* Hook barb */}
        <sprite position={[0.1, -0.1, 0]} scale={[0.3, 0.3, 1]}>
          <spriteMaterial color="#888888" />
        </sprite>

        {/* Lure ball */}
        <sprite position={[0, 0.8, 0]} scale={[0.25, 0.25, 1]}>
          <spriteMaterial color="#ff6600" />
        </sprite>

        {/* Catching radius indicator - shown conditionally in useFrame would be complex,
            so we'll just make it always semi-visible when underwater catching */}
      </group>
    </group>
  );
}
