'use client';

import { useRef, useMemo, useState } from 'react';
import { useFrame } from '@react-three/fiber';
import { Line } from '@react-three/drei';
import { Vector3 } from 'three';
import { HookMode } from '../types';
import { GAME_CONFIG, COLORS } from '../constants';

interface FishingLineProps {
  hookPosition: Vector3;
  hookMode: HookMode;
}

export function FishingLine({ hookPosition, hookMode }: FishingLineProps) {
  const timeRef = useRef(0);
  const [points, setPoints] = useState<[number, number, number][]>([[0, 0, 0], [0, 1, 0]]);

  const isSurface = hookMode === HookMode.SURFACE;

  // Line start point (top of screen, at water line)
  const startY = GAME_CONFIG.waterLineY + 5;

  // Generate line points with catenary curve and sway
  useFrame((state, delta) => {
    timeRef.current += delta;

    let newPoints: [number, number, number][];

    if (isSurface) {
      // Simple vertical line to bobber
      newPoints = [
        [hookPosition.x, GAME_CONFIG.waterLineY + 2, 0],
        [hookPosition.x, hookPosition.y + 0.3, 0],
      ];
    } else {
      // Catenary curve with subtle sway
      const segments = 20;
      newPoints = [];

      const slack = 0.5;
      const swayAmplitude = 0.1;
      const swayFrequency = 1;

      for (let i = 0; i <= segments; i++) {
        const t = i / segments;

        // Interpolate between start and hook position
        const x = hookPosition.x * t;
        let y = startY + (hookPosition.y - startY) * t;

        // Add catenary sag
        y -= Math.sin(t * Math.PI) * slack;

        // Add subtle sway
        const swayOffset = Math.sin(timeRef.current * swayFrequency + t * Math.PI * 2) * swayAmplitude * (1 - Math.abs(t - 0.5) * 2);

        newPoints.push([x + swayOffset, y, 0]);
      }
    }

    setPoints(newPoints);
  });

  return (
    <Line
      points={points}
      color={COLORS.line}
      lineWidth={1.5}
      transparent
      opacity={isSurface ? 0.6 : 0.8}
    />
  );
}
