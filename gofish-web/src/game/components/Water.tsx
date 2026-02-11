'use client';

import { useRef, useMemo } from 'react';
import { useFrame, useLoader, useThree } from '@react-three/fiber';
import { Mesh, TextureLoader, RepeatWrapping, ClampToEdgeWrapping } from 'three';
import { getConfig, ASSET_PREFIX } from '../hooks/useConfig';

export function Water() {
  const texture = useLoader(TextureLoader, `${ASSET_PREFIX}/assets/BGWater@2x.png`);
  const meshRef = useRef<Mesh>(null);

  // Configure texture for horizontal tiling
  useMemo(() => {
    const cfg = getConfig();
    texture.wrapS = RepeatWrapping; // Tile horizontally
    texture.wrapT = ClampToEdgeWrapping; // Don't tile vertically
    texture.repeat.set(cfg.backgrounds.water.tileX, 1);
  }, [texture]);

  // Animate horizontal scroll
  useFrame((_, delta) => {
    const cfg = getConfig();
    texture.offset.x += cfg.backgrounds.water.scrollSpeed * delta;
  });

  const cfg = getConfig();
  const { water } = cfg.backgrounds;
  // Position so top of water aligns with water line
  const yPos = cfg.playArea.waterLineY - water.height / 2;

  return (
    <mesh ref={meshRef} position={[0, yPos, water.z]}>
      <planeGeometry args={[water.width, water.height]} />
      <meshBasicMaterial map={texture} transparent opacity={0.95} />
    </mesh>
  );
}

export function WaterSurface() {
  // Water line is invisible - just used for game logic (catching eels)
  // The actual water line Y position comes from config.playArea.waterLineY
  return null;
}

export function Sky() {
  const texture = useLoader(TextureLoader, `${ASSET_PREFIX}/assets/BGSky@2x.png`);
  const meshRef = useRef<Mesh>(null);
  const { viewport, camera } = useThree();

  // Configure texture for horizontal tiling
  useMemo(() => {
    const cfg = getConfig();
    texture.wrapS = RepeatWrapping; // Tile horizontally
    texture.wrapT = ClampToEdgeWrapping; // Don't tile vertically
    texture.repeat.set(cfg.backgrounds.sky.tileX || 3, 1);
  }, [texture]);

  // Update position/scale from config each frame
  useFrame(() => {
    if (meshRef.current) {
      const cfg = getConfig();
      const { sky } = cfg.backgrounds;

      // Calculate the top of the visible area based on camera position
      const cameraY = camera.position.y;
      const halfViewportHeight = viewport.height / 2;
      const topOfScreen = cameraY + halfViewportHeight;

      // Bottom of sky is anchored at waterLineY + offsetY
      const skyBottom = cfg.playArea.waterLineY + sky.offsetY;

      // Calculate height needed to reach top of screen
      const neededHeight = Math.max(1, topOfScreen - skyBottom);
      const scaleY = neededHeight / sky.height;

      // The mesh geometry is centered, so we need to position such that
      // after scaling, the bottom edge lands at skyBottom
      // Bottom edge = position.y - (sky.height * scaleY) / 2
      // skyBottom = position.y - neededHeight / 2
      // position.y = skyBottom + neededHeight / 2
      const yPos = skyBottom + neededHeight / 2;

      meshRef.current.position.set(sky.offsetX, yPos, sky.z);
      meshRef.current.scale.set(1, scaleY, 1);
    }
  });

  const cfg = getConfig();
  const { sky } = cfg.backgrounds;

  return (
    <mesh ref={meshRef} position={[sky.offsetX, cfg.playArea.waterLineY + sky.offsetY + sky.height / 2, sky.z]}>
      <planeGeometry args={[sky.width, sky.height]} />
      <meshBasicMaterial map={texture} />
    </mesh>
  );
}
