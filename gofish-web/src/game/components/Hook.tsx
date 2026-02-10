'use client';

import { useRef } from 'react';
import { useFrame, useThree, useLoader } from '@react-three/fiber';
import { Group, Vector3, Raycaster, Plane, Sprite, SpriteMaterial, TextureLoader } from 'three';
import { HookMode, GameState } from '../types';
import { getConfig } from '../hooks/useConfig';

interface HookProps {
  positionRef: React.MutableRefObject<Vector3>;
  joltForceRef: React.MutableRefObject<Vector3>;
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

export function Hook({ positionRef, joltForceRef, modeRef, gameStateRef, onPositionUpdate, isMouseDownRef, lineAnchorRef }: HookProps) {
  const groupRef = useRef<Group>(null);
  const { camera, pointer, viewport } = useThree();

  // Load textures
  const surfaceArrowTex = useLoader(TextureLoader, '/assets/SurfaceArrow@2x.png');
  const hookWireTex = useLoader(TextureLoader, '/assets/HookWire@2x.png');
  const hookActiveTex = useLoader(TextureLoader, '/assets/HookActive@2x.png');
  const hookInactiveTex = useLoader(TextureLoader, '/assets/HookInactive@2x.png');
  const ballActiveTex = useLoader(TextureLoader, '/assets/HookBallActive@2x.png');
  const ballInactiveTex = useLoader(TextureLoader, '/assets/HookBallInactive@2x.png');

  const config = getConfig();
  const hookConfig = config.hook;

  useFrame((_, delta) => {
    if (!groupRef.current) return;

    // Get config at runtime (allows hot-reload)
    const cfg = getConfig();
    const hc = cfg.hook;

    const gameState = gameStateRef.current;
    const position = positionRef.current;
    const isMouseDown = isMouseDownRef.current;

    // Determine hook mode based on actual state (self-correcting)
    let mode = modeRef.current;
    if (gameState === GameState.FISHING) {
      // When underwater, mode is determined by mouse state
      // This self-corrects if events got out of sync
      if (isMouseDown) {
        mode = HookMode.UNDERWATER_CATCHING;
      } else if (mode === HookMode.UNDERWATER_CATCHING) {
        // Only transition to idle if we were catching
        mode = HookMode.UNDERWATER_IDLE;
      }
      modeRef.current = mode;
    }

    const isSurface = mode === HookMode.SURFACE;
    const isActive = mode === HookMode.UNDERWATER_CATCHING || mode === HookMode.UNDERWATER_REELING;

    // Determine follow speed
    let speed = hc.followSpeed;
    if (mode === HookMode.UNDERWATER_CATCHING) speed = hc.catchingFollowSpeed;
    if (mode === HookMode.UNDERWATER_REELING) speed = hc.reelingFollowSpeed;

    // Use raycaster to get proper world position at z=0 plane
    raycaster.setFromCamera(pointer, camera);
    raycaster.ray.intersectPlane(groundPlane, intersectPoint);

    // Use viewport width for bounds (dynamic per device)
    const halfWidth = viewport.width / 2;
    const targetX = Math.max(-halfWidth + 0.5,
                    Math.min(halfWidth - 0.5, intersectPoint.x));

    let targetY: number;

    if (gameState === GameState.WAITING) {
      targetY = cfg.playArea.waterLineY;
    } else if (gameState === GameState.FISHING) {
      targetY = Math.max(cfg.playArea.waterLineY - cfg.playArea.height + 2,
                Math.min(cfg.playArea.waterLineY + 2, intersectPoint.y));
    } else {
      targetY = position.y;
    }

    // Smooth movement toward target
    const newX = position.x + (targetX - position.x) * Math.min(1, speed * delta);
    const newY = position.y + (targetY - position.y) * Math.min(1, speed * delta);

    // Apply jolt forces from hooked fish
    const joltForce = joltForceRef.current;
    const joltedX = newX + joltForce.x;
    const joltedY = newY + joltForce.y;

    // Decay jolt forces (get joltDecay from eel config if available)
    const joltDecay = cfg.fish.eel.hooked?.joltDecay ?? 0.92;
    joltForce.x *= joltDecay;
    joltForce.y *= joltDecay;

    // Zero out tiny forces to prevent drift
    if (Math.abs(joltForce.x) < 0.001) joltForce.x = 0;
    if (Math.abs(joltForce.y) < 0.001) joltForce.y = 0;

    position.set(newX, newY, 0);
    onPositionUpdate(position);

    // Update visual position (with jolt offset)
    groupRef.current.position.set(joltedX, joltedY, 0);

    // Update line anchor position (at the ball, with jolt offset)
    const anchorOffset = hc.underwater.lineAnchorOffset;
    lineAnchorRef.current.set(
      joltedX + anchorOffset[0],
      joltedY + (isSurface ? 0 : anchorOffset[1]),
      anchorOffset[2]
    );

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

  const { surface, underwater } = hookConfig;

  return (
    <group ref={groupRef} position={[0, config.playArea.waterLineY, 0]}>
      {/* Surface arrow */}
      <sprite
        scale={surface.scale}
        position={surface.position}
        visible={true}
      >
        <spriteMaterial map={surfaceArrowTex} transparent />
      </sprite>

      {/* Underwater hook group */}
      <group visible={false}>
        {/* Hook wire - connects ball to hook */}
        <sprite
          position={underwater.wire.position}
          scale={underwater.wire.scale}
        >
          <spriteMaterial map={hookWireTex} transparent />
        </sprite>

        {/* Hook barb */}
        <sprite
          position={underwater.hook.position}
          scale={underwater.hook.scale}
        >
          <spriteMaterial map={hookInactiveTex} transparent />
        </sprite>

        {/* Ball at top (line anchor) */}
        <sprite
          position={underwater.ball.position}
          scale={underwater.ball.scale}
        >
          <spriteMaterial map={ballInactiveTex} transparent />
        </sprite>
      </group>
    </group>
  );
}
