'use client';

import { useRef, useMemo } from 'react';
import { useFrame } from '@react-three/fiber';
import { Vector3, BufferGeometry, LineBasicMaterial, Line as ThreeLine, Float32BufferAttribute } from 'three';
import { HookMode } from '../types';
import { getConfig } from '../hooks/useConfig';

interface FishingLineProps {
  lineAnchorRef: React.MutableRefObject<Vector3>;
  hookModeRef: React.MutableRefObject<HookMode>;
}

export function FishingLine({ lineAnchorRef, hookModeRef }: FishingLineProps) {
  const lineRef = useRef<ThreeLine>(null);
  const timeRef = useRef(0);

  // Create geometry once
  const geometry = useMemo(() => {
    const geo = new BufferGeometry();
    // Pre-allocate for max segments
    const positions = new Float32Array(20 * 3);
    geo.setAttribute('position', new Float32BufferAttribute(positions, 3));
    return geo;
  }, []);

  const material = useMemo(() => {
    const cfg = getConfig();
    return new LineBasicMaterial({
      color: cfg.line.color,
      transparent: true,
      opacity: cfg.line.opacity,
    });
  }, []);

  useFrame((_, delta) => {
    if (!lineRef.current) return;

    timeRef.current += delta;
    const cfg = getConfig();

    const anchorPos = lineAnchorRef.current;
    const isSurface = hookModeRef.current === HookMode.SURFACE;

    // Line starts from off-screen top
    const startY = cfg.playArea.waterLineY + cfg.line.startYOffset;
    const startX = anchorPos.x * 0.2;

    const positionAttr = geometry.getAttribute('position');
    const positions = positionAttr.array as Float32Array;

    if (isSurface) {
      // Simple 2-point line for surface
      positions[0] = startX;
      positions[1] = startY;
      positions[2] = 0;

      positions[3] = anchorPos.x;
      positions[4] = anchorPos.y;
      positions[5] = 0;

      geometry.setDrawRange(0, 2);
    } else {
      // Catenary curve for underwater
      const { segments, slack, swayAmplitude, swayFrequency } = cfg.line;

      for (let i = 0; i <= segments; i++) {
        const t = i / segments;
        let x = startX + (anchorPos.x - startX) * t;
        let y = startY + (anchorPos.y - startY) * t;

        // Catenary sag
        y -= Math.sin(t * Math.PI) * slack;

        // Subtle sway
        const sway = Math.sin(timeRef.current * swayFrequency + t * Math.PI * 2) *
                    swayAmplitude * Math.sin(t * Math.PI);
        x += sway;

        const idx = i * 3;
        positions[idx] = x;
        positions[idx + 1] = y;
        positions[idx + 2] = 0;
      }

      geometry.setDrawRange(0, segments + 1);
    }

    positionAttr.needsUpdate = true;
    geometry.computeBoundingSphere();
  });

  return (
    <primitive ref={lineRef} object={new ThreeLine(geometry, material)} />
  );
}
