'use client';

import { useRef } from 'react';
import { useFrame } from '@react-three/fiber';
import { Line2 } from 'three/examples/jsm/lines/Line2.js';
import { LineGeometry } from 'three/examples/jsm/lines/LineGeometry.js';
import { LineMaterial } from 'three/examples/jsm/lines/LineMaterial.js';
import { Vector3 } from 'three';
import { Line } from '@react-three/drei';
import { HookMode } from '../types';
import { GAME_CONFIG } from '../constants';

interface FishingLineProps {
  hookPositionRef: React.MutableRefObject<Vector3>;
  hookModeRef: React.MutableRefObject<HookMode>;
}

export function FishingLine({ hookPositionRef, hookModeRef }: FishingLineProps) {
  const timeRef = useRef(0);
  const pointsRef = useRef<[number, number, number][]>([[0, 5, 0], [0, 0, 0]]);

  useFrame((_, delta) => {
    timeRef.current += delta;

    const hookPosition = hookPositionRef.current;
    const isSurface = hookModeRef.current === HookMode.SURFACE;

    const startY = GAME_CONFIG.waterLineY + 10;
    const startX = hookPosition.x * 0.3;

    if (isSurface) {
      pointsRef.current = [
        [startX, startY, 0],
        [hookPosition.x, hookPosition.y + 0.2, 0],
      ];
    } else {
      const segments = 12;
      const newPoints: [number, number, number][] = [];

      const slack = 0.8;
      const swayAmplitude = 0.06;
      const swayFrequency = 0.8;

      for (let i = 0; i <= segments; i++) {
        const t = i / segments;
        const x = startX + (hookPosition.x - startX) * t;
        let y = startY + (hookPosition.y - startY) * t;
        y -= Math.sin(t * Math.PI) * slack;

        const swayOffset = Math.sin(timeRef.current * swayFrequency + t * Math.PI * 3) *
                          swayAmplitude * Math.sin(t * Math.PI);

        newPoints.push([x + swayOffset, y, 0]);
      }

      pointsRef.current = newPoints;
    }
  });

  return (
    <Line
      points={pointsRef.current}
      color="#333333"
      lineWidth={1.5}
      transparent
      opacity={0.7}
    />
  );
}
