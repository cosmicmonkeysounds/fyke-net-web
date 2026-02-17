'use client';

import { useRef, useMemo } from 'react';
import { useFrame, useThree, useLoader } from '@react-three/fiber';
import { Group, Vector3, Raycaster, Plane, Sprite, SpriteMaterial, TextureLoader, Texture } from 'three';
import { HookMode, GameState } from '../types';
import { getConfig, ASSET_PREFIX } from '../hooks/useConfig';

interface HookProps {
  positionRef: React.MutableRefObject<Vector3>;
  joltForceRef: React.MutableRefObject<Vector3>;
  modeRef: React.MutableRefObject<HookMode>;
  gameStateRef: React.MutableRefObject<GameState>;
  onPositionUpdate: (position: Vector3) => void;
  isMouseDownRef: React.MutableRefObject<boolean>;
  lineAnchorRef: React.MutableRefObject<Vector3>;
}

// Compute a scale that preserves the texture's native aspect ratio.
// The config scale is treated as the desired height; width is derived from aspect ratio.
function aspectScale(tex: Texture, configScale: number[]): [number, number, number] {
  const img = tex.image as HTMLImageElement | undefined;
  if (!img || !img.width || !img.height) return configScale as [number, number, number];
  const aspect = img.width / img.height;
  // Use the Y component of configScale as the reference size
  const h = configScale[1];
  return [h * aspect, h, configScale[2] ?? 1];
}

// Reusable objects to avoid GC
const raycaster = new Raycaster();
const groundPlane = new Plane(new Vector3(0, 0, 1), 0);
const intersectPoint = new Vector3();

export function Hook({ positionRef, joltForceRef, modeRef, gameStateRef, onPositionUpdate, isMouseDownRef, lineAnchorRef }: HookProps) {
  const groupRef = useRef<Group>(null);
  const accumulatedJoltRef = useRef({ x: 0, y: 0 });
  const { camera, pointer, viewport } = useThree();

  // Load textures
  const surfaceArrowTex = useLoader(TextureLoader, `${ASSET_PREFIX}/assets/SurfaceArrow@2x.png`);
  const hookWireTex = useLoader(TextureLoader, `${ASSET_PREFIX}/assets/HookWire@2x.png`);
  const hookActiveTex = useLoader(TextureLoader, `${ASSET_PREFIX}/assets/HookActive@2x.png`);
  const hookInactiveTex = useLoader(TextureLoader, `${ASSET_PREFIX}/assets/HookInactive@2x.png`);
  const ballActiveTex = useLoader(TextureLoader, `${ASSET_PREFIX}/assets/HookBallActive@2x.png`);
  const ballInactiveTex = useLoader(TextureLoader, `${ASSET_PREFIX}/assets/HookBallInactive@2x.png`);

  const config = getConfig();
  const hookConfig = config.hook;

  // Compute aspect-ratio-corrected scales from loaded textures
  const surfaceArrowScale = useMemo(() => aspectScale(surfaceArrowTex, hookConfig.surface.scale), [surfaceArrowTex, hookConfig.surface.scale]);
  const wireScale = useMemo(() => aspectScale(hookWireTex, hookConfig.underwater.wire.scale), [hookWireTex, hookConfig.underwater.wire.scale]);
  const hookActiveScale = useMemo(() => aspectScale(hookActiveTex, hookConfig.underwater.hook.scale), [hookActiveTex, hookConfig.underwater.hook.scale]);
  const hookInactiveScale = useMemo(() => aspectScale(hookInactiveTex, hookConfig.underwater.hook.scale), [hookInactiveTex, hookConfig.underwater.hook.scale]);
  const ballScale = useMemo(() => aspectScale(ballActiveTex, hookConfig.underwater.ball.scale), [ballActiveTex, hookConfig.underwater.ball.scale]);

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
      // BUT preserve UNDERWATER_REELING when fish is hooked
      if (mode !== HookMode.UNDERWATER_REELING) {
        if (isMouseDown) {
          mode = HookMode.UNDERWATER_CATCHING;
        } else if (mode === HookMode.UNDERWATER_CATCHING) {
          // Only transition to idle if we were catching
          mode = HookMode.UNDERWATER_IDLE;
        }
        modeRef.current = mode;
      }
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
      targetY = cfg.playArea.waterLineY + (cfg.hook.surface.yOffset || 0);
    } else if (gameState === GameState.FISHING) {
      targetY = Math.max(cfg.playArea.waterLineY - cfg.playArea.height + 2,
                Math.min(cfg.playArea.waterLineY + 2, intersectPoint.y));
    } else {
      targetY = position.y;
    }

    // Accumulate jolt forces (permanent until fish released)
    const joltForce = joltForceRef.current;
    const accumulated = accumulatedJoltRef.current;

    // Add new jolt forces to accumulated offset
    accumulated.x += joltForce.x;
    accumulated.y += joltForce.y;

    // Consume the pending jolt force
    joltForce.x = 0;
    joltForce.y = 0;

    // Reset accumulated offset when not reeling (fish released)
    if (mode !== HookMode.UNDERWATER_REELING) {
      accumulated.x = 0;
      accumulated.y = 0;
    }

    // Apply accumulated offset to target
    const joltedTargetX = targetX + accumulated.x;
    const joltedTargetY = targetY + accumulated.y;

    // Smooth movement toward jolted target
    const newX = position.x + (joltedTargetX - position.x) * Math.min(1, speed * delta);
    const newY = position.y + (joltedTargetY - position.y) * Math.min(1, speed * delta);

    position.set(newX, newY, 0);
    onPositionUpdate(position);

    // Update visual position
    groupRef.current.position.set(newX, newY, 0);

    // Update line anchor position (different for surface vs underwater)
    if (isSurface) {
      const surfaceAnchor = hc.surface.lineAnchorOffset || [0, 0];
      lineAnchorRef.current.set(
        newX + surfaceAnchor[0],
        newY + surfaceAnchor[1],
        0
      );
    } else {
      const anchorOffset = hc.underwater.lineAnchorOffset;
      lineAnchorRef.current.set(
        newX + anchorOffset[0],
        newY + anchorOffset[1],
        anchorOffset[2]
      );
    }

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
          // Update scale to match active/inactive texture aspect ratio
          const s = isActive ? hookActiveScale : hookInactiveScale;
          hook.scale.set(s[0], s[1], s[2]);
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
        scale={surfaceArrowScale}
        position={surface.position}
        visible={true}
      >
        <spriteMaterial map={surfaceArrowTex} transparent alphaTest={0.1} />
      </sprite>

      {/* Underwater hook group */}
      <group visible={false}>
        {/* Hook wire - connects ball to hook */}
        <sprite
          position={underwater.wire.position}
          scale={wireScale}
        >
          <spriteMaterial map={hookWireTex} transparent alphaTest={0.1} />
        </sprite>

        {/* Hook barb */}
        <sprite
          position={underwater.hook.position}
          scale={hookInactiveScale}
        >
          <spriteMaterial map={hookInactiveTex} transparent alphaTest={0.1} />
        </sprite>

        {/* Ball at top (line anchor) */}
        <sprite
          position={underwater.ball.position}
          scale={ballScale}
        >
          <spriteMaterial map={ballInactiveTex} transparent alphaTest={0.1} />
        </sprite>
      </group>
    </group>
  );
}
