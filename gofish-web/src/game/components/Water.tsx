'use client';

import { useRef, useMemo } from 'react';
import { useFrame, useLoader } from '@react-three/fiber';
import { Mesh, TextureLoader, RepeatWrapping, ClampToEdgeWrapping } from 'three';
import { getConfig } from '../hooks/useConfig';

export function Water() {
  const texture = useLoader(TextureLoader, '/assets/BGWater@2x.png');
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
  const texture = useLoader(TextureLoader, '/assets/BGSky@2x.png');
  const meshRef = useRef<Mesh>(null);

  // Update position/scale from config each frame (allows runtime tweaking)
  useFrame(() => {
    if (meshRef.current) {
      const cfg = getConfig();
      const { sky } = cfg.backgrounds;
      const yPos = cfg.playArea.waterLineY + sky.height / 2 + sky.offsetY;
      meshRef.current.position.set(sky.offsetX, yPos, sky.z);
      meshRef.current.scale.setScalar(sky.scale);
    }
  });

  const cfg = getConfig();
  const { sky } = cfg.backgrounds;
  const yPos = cfg.playArea.waterLineY + sky.height / 2 + sky.offsetY;

  return (
    <mesh ref={meshRef} position={[sky.offsetX, yPos, sky.z]} scale={sky.scale}>
      <planeGeometry args={[sky.width, sky.height]} />
      <meshBasicMaterial map={texture} />
    </mesh>
  );
}
