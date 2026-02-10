'use client';

import { useRef, useMemo } from 'react';
import { useFrame, useLoader } from '@react-three/fiber';
import { Mesh, TextureLoader, RepeatWrapping, ClampToEdgeWrapping } from 'three';
import { CONFIG } from '../config';

export function Water() {
  const texture = useLoader(TextureLoader, '/assets/BGWater@2x.png');

  // Configure texture for horizontal tiling
  useMemo(() => {
    const { water } = CONFIG.backgrounds;
    texture.wrapS = RepeatWrapping; // Tile horizontally
    texture.wrapT = ClampToEdgeWrapping; // Don't tile vertically
    texture.repeat.set(water.tileX, 1);
  }, [texture]);

  // Animate horizontal scroll
  useFrame((_, delta) => {
    const { water } = CONFIG.backgrounds;
    texture.offset.x += water.scrollSpeed * delta;
  });

  const { water } = CONFIG.backgrounds;
  // Position so top of water aligns with water line
  const yPos = CONFIG.playArea.waterLineY - water.height / 2;

  return (
    <mesh position={[0, yPos, water.z]}>
      <planeGeometry args={[water.width, water.height]} />
      <meshBasicMaterial map={texture} transparent opacity={0.95} />
    </mesh>
  );
}

export function WaterSurface() {
  const meshRef = useRef<Mesh>(null);

  useFrame((state) => {
    if (meshRef.current) {
      // Subtle wave motion on the surface
      meshRef.current.position.y = CONFIG.playArea.waterLineY + Math.sin(state.clock.elapsedTime * 2) * 0.02;
    }
  });

  return (
    <mesh
      ref={meshRef}
      position={[0, CONFIG.playArea.waterLineY, 0]}
    >
      <planeGeometry args={[60, 0.15]} />
      <meshBasicMaterial color="#4a9ecf" transparent opacity={0.9} />
    </mesh>
  );
}

export function Sky() {
  const texture = useLoader(TextureLoader, '/assets/BGSky@2x.png');

  const { sky } = CONFIG.backgrounds;
  // Position so bottom of sky aligns with water line
  const yPos = CONFIG.playArea.waterLineY + sky.height / 2;

  return (
    <mesh position={[0, yPos, sky.z]}>
      <planeGeometry args={[sky.width, sky.height]} />
      <meshBasicMaterial map={texture} />
    </mesh>
  );
}
