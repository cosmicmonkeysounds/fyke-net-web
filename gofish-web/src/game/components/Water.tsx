'use client';

import { useRef } from 'react';
import { useFrame } from '@react-three/fiber';
import { Mesh, ShaderMaterial } from 'three';
import { GAME_CONFIG, COLORS } from '../constants';

const waterVertexShader = `
  varying vec2 vUv;
  varying vec3 vPosition;

  void main() {
    vUv = uv;
    vPosition = position;
    gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);
  }
`;

const waterFragmentShader = `
  uniform float uTime;
  uniform vec3 uColorTop;
  uniform vec3 uColorBottom;
  uniform float uWaterLineY;
  uniform float uHeight;

  varying vec2 vUv;
  varying vec3 vPosition;

  void main() {
    // Create gradient from top (lighter) to bottom (darker)
    float depth = 1.0 - vUv.y;

    // Add some wave distortion to the color
    float wave = sin(vPosition.x * 2.0 + uTime) * 0.02;
    float depthWithWave = clamp(depth + wave, 0.0, 1.0);

    // Mix colors based on depth
    vec3 color = mix(uColorTop, uColorBottom, depthWithWave);

    // Add subtle caustics effect
    float caustics = sin(vPosition.x * 3.0 + uTime * 0.5) *
                     sin(vPosition.y * 2.0 + uTime * 0.3) * 0.05;
    color += vec3(caustics);

    gl_FragColor = vec4(color, 0.95);
  }
`;

export function Water() {
  const meshRef = useRef<Mesh>(null);
  const materialRef = useRef<ShaderMaterial>(null);

  useFrame((state) => {
    if (materialRef.current) {
      materialRef.current.uniforms.uTime.value = state.clock.elapsedTime;
    }
  });

  return (
    <mesh
      ref={meshRef}
      position={[0, GAME_CONFIG.waterLineY - GAME_CONFIG.playAreaHeight / 2, 0]}
    >
      <planeGeometry args={[GAME_CONFIG.playAreaWidth * 2, GAME_CONFIG.playAreaHeight]} />
      <shaderMaterial
        ref={materialRef}
        vertexShader={waterVertexShader}
        fragmentShader={waterFragmentShader}
        transparent
        uniforms={{
          uTime: { value: 0 },
          uColorTop: { value: [0.1, 0.29, 0.43] }, // #1a4a6e
          uColorBottom: { value: [0.05, 0.16, 0.25] }, // #0d2840
          uWaterLineY: { value: GAME_CONFIG.waterLineY },
          uHeight: { value: GAME_CONFIG.playAreaHeight },
        }}
      />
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
      position={[0, GAME_CONFIG.waterLineY, -0.1]}
    >
      <planeGeometry args={[GAME_CONFIG.playAreaWidth * 2, 0.1]} />
      <meshBasicMaterial color="#4a90b8" transparent opacity={0.8} />
    </mesh>
  );
}

export function Sky() {
  return (
    <mesh position={[0, GAME_CONFIG.waterLineY + 10, 1]}>
      <planeGeometry args={[GAME_CONFIG.playAreaWidth * 2, 20]} />
      <meshBasicMaterial color={COLORS.sky} />
    </mesh>
  );
}
