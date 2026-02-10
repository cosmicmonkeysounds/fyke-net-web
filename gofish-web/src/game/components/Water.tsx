'use client';

import { useRef } from 'react';
import { useFrame, useLoader } from '@react-three/fiber';
import { Mesh, TextureLoader, RepeatWrapping } from 'three';
import { GAME_CONFIG } from '../constants';

export function Water() {
  const texture = useLoader(TextureLoader, '/assets/BGWater@2x.png');
  texture.wrapS = texture.wrapT = RepeatWrapping;
  texture.repeat.set(1, 2);

  return (
    <mesh position={[0, GAME_CONFIG.waterLineY - GAME_CONFIG.playAreaHeight / 2, -1]}>
      <planeGeometry args={[GAME_CONFIG.playAreaWidth * 1.5, GAME_CONFIG.playAreaHeight]} />
      <meshBasicMaterial map={texture} transparent opacity={0.95} />
    </mesh>
  );
}

export function WaterSurface() {
  const meshRef = useRef<Mesh>(null);

  useFrame((state) => {
    if (meshRef.current) {
      // Subtle wave motion on the surface
      meshRef.current.position.y = GAME_CONFIG.waterLineY + Math.sin(state.clock.elapsedTime * 2) * 0.02;
    }
  });

  return (
    <mesh
      ref={meshRef}
      position={[0, GAME_CONFIG.waterLineY, 0]}
    >
      <planeGeometry args={[GAME_CONFIG.playAreaWidth * 2, 0.15]} />
      <meshBasicMaterial color="#4a9ecf" transparent opacity={0.9} />
    </mesh>
  );
}

export function Sky() {
  const texture = useLoader(TextureLoader, '/assets/BGSky@2x.png');

  return (
    <mesh position={[0, GAME_CONFIG.waterLineY + 8, -2]}>
      <planeGeometry args={[GAME_CONFIG.playAreaWidth * 2, 16]} />
      <meshBasicMaterial map={texture} />
    </mesh>
  );
}
