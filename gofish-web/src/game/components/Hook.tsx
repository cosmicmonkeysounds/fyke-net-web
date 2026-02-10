'use client';

import { useRef, useMemo } from 'react';
import { useFrame, useThree, useLoader } from '@react-three/fiber';
import { Group, Vector3, Raycaster, Plane, Sprite, SpriteMaterial, TextureLoader } from 'three';
import { HookMode, GameState } from '../types';
import { GAME_CONFIG } from '../constants';

interface HookProps {
  positionRef: React.MutableRefObject<Vector3>;
  modeRef: React.MutableRefObject<HookMode>;
  gameStateRef: React.MutableRefObject<GameState>;
  onPositionUpdate: (position: Vector3) => void;
  isMouseDownRef: React.MutableRefObject<boolean>;
  lineAnchorRef: React.MutableRefObject<Vector3>;
}

// Reusable objects to avoid GC
const raycaster = new Raycaster();
const groundPlane = new Plane(new Vector3(0, 0, 1), 0);
const intersectPoint = new Vector3();

export function Hook({ positionRef, modeRef, gameStateRef, onPositionUpdate, isMouseDownRef, lineAnchorRef }: HookProps) {
  const groupRef = useRef<Group>(null);
  const { camera, pointer } = useThree();

  // Load textures
  const surfaceArrowTex = useLoader(TextureLoader, '/assets/SurfaceArrow@2x.png');
  const hookWireTex = useLoader(TextureLoader, '/assets/HookWire@2x.png');
  const hookActiveTex = useLoader(TextureLoader, '/assets/HookActive@2x.png');
  const hookInactiveTex = useLoader(TextureLoader, '/assets/HookInactive@2x.png');
  const ballActiveTex = useLoader(TextureLoader, '/assets/HookBallActive@2x.png');
  const ballInactiveTex = useLoader(TextureLoader, '/assets/HookBallInactive@2x.png');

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

    // Update line anchor position (at the ball)
    lineAnchorRef.current.set(position.x, position.y + (isSurface ? 0 : 0.6), 0);

    // Update visibility and textures
    const surfaceSprite = groupRef.current.children[0] as Sprite;
    const underwaterGroup = groupRef.current.children[1] as Group;

    if (surfaceSprite && underwaterGroup) {
      surfaceSprite.visible = isSurface;
      underwaterGroup.visible = !isSurface;

      // Update hook textures based on active state
      if (!isSurface) {
        const wire = underwaterGroup.children[0] as Sprite;
        const hook = underwaterGroup.children[1] as Sprite;
        const ball = underwaterGroup.children[2] as Sprite;

        if (hook?.material) {
          (hook.material as SpriteMaterial).map = isActive ? hookActiveTex : hookInactiveTex;
          (hook.material as SpriteMaterial).needsUpdate = true;
        }
        if (ball?.material) {
          (ball.material as SpriteMaterial).map = isActive ? ballActiveTex : ballInactiveTex;
          (ball.material as SpriteMaterial).needsUpdate = true;
        }
      }
    }
  });

  return (
    <group ref={groupRef} position={[0, GAME_CONFIG.waterLineY, 0]}>
      {/* Surface arrow */}
      <sprite scale={[1.2, 1.2, 1]} visible={true}>
        <spriteMaterial map={surfaceArrowTex} transparent />
      </sprite>

      {/* Underwater hook group */}
      <group visible={false}>
        {/* Hook wire - connects ball to hook */}
        <sprite position={[0, 0.1, 0]} scale={[0.3, 0.8, 1]}>
          <spriteMaterial map={hookWireTex} transparent />
        </sprite>

        {/* Hook barb */}
        <sprite position={[0, -0.3, 0]} scale={[0.6, 0.6, 1]}>
          <spriteMaterial map={hookInactiveTex} transparent />
        </sprite>

        {/* Ball at top (line connects here) */}
        <sprite position={[0, 0.6, 0]} scale={[0.4, 0.4, 1]}>
          <spriteMaterial map={ballInactiveTex} transparent />
        </sprite>
      </group>
    </group>
  );
}
