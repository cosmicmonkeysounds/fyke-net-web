'use client';

import { useRef, useMemo } from 'react';
import { useFrame, useLoader } from '@react-three/fiber';
import { Mesh, Vector3, TextureLoader, DoubleSide } from 'three';
import { FishState, HookMode } from '../types';
import { getConfig, ASSET_PREFIX } from '../hooks/useConfig';

interface FishProps {
  fish: FishState;
  hookPositionRef: React.MutableRefObject<Vector3>;
  hookJoltForceRef: React.MutableRefObject<Vector3>;
  isCatchingRef: React.MutableRefObject<HookMode>;
  onHooked: (fish: FishState) => void;
  onUpdate: (id: string, updates: Partial<FishState>) => void;
}

function randomRange(min: number, max: number): number {
  return Math.random() * (max - min) + min;
}

function clamp(value: number, min: number, max: number): number {
  return Math.max(min, Math.min(max, value));
}

export function Fish({ fish, hookPositionRef, hookJoltForceRef, isCatchingRef, onHooked, onUpdate }: FishProps) {
  const meshRef = useRef<Mesh>(null);
  const behaviorRef = useRef({
    targetX: fish.position.x,
    targetY: fish.position.y,
    velocityX: 0,
    velocityY: 0,
    waitUntil: 0,
    initialized: false,
    wasHooked: false,
    time: Math.random() * 100, // Offset for unique wobble phase
    // Hooked behavior state
    hookedTime: 0,
    wriggleIntensity: 1.0,
    lastJoltTime: 0,
    // Wriggle interpolation state
    currentFrequency: 8,
    targetFrequency: 8,
    currentAmplitude: 0.5,
    targetAmplitude: 0.5,
    nextWriggleChangeTime: 0,
  });

  const cfg = getConfig();
  const fishConfig = fish.type === 'eel' ? cfg.fish.eel : cfg.fish.minnow;
  const isEel = fish.type === 'eel';

  const texture = useLoader(
    TextureLoader,
    fish.type === 'eel' ? `${ASSET_PREFIX}/assets/Eel@2x.png` : `${ASSET_PREFIX}/assets/BGMinnow@2x.png`
  );

  // Calculate dimensions from aspect ratio, size, and scale modifier
  const dimensions = useMemo(() => {
    const aspect = fishConfig.aspectRatio || 1;
    const size = fishConfig.size || 1;
    const scale = fishConfig.scale || 1;
    return {
      width: size * aspect * scale,
      height: size * scale,
    };
  }, [fishConfig]);

  useFrame((state, delta) => {
    if (!meshRef.current) return;

    const behavior = behaviorRef.current;
    const currentTime = state.clock.elapsedTime;
    behavior.time += delta;

    // Use viewport width for bounds (dynamic per device)
    const halfWidth = state.viewport.width / 2;
    const pa = getConfig().playArea;

    const bounds = {
      minX: -halfWidth + 1,
      maxX: halfWidth - 1,
      minY: pa.waterLineY - pa.height + 2,
      maxY: pa.waterLineY - 1,
    };

    // Initialize behavior once
    if (!behavior.initialized) {
      behavior.initialized = true;
      behavior.targetY = fish.position.y;
      pickNewTarget(behavior, fish.position.x, bounds);
    }

    // If hooked, snap to hook position with wriggling/jolting behavior
    if (fish.isHooked) {
      const hookPos = hookPositionRef.current;
      const hookedConfig = isEel ? getConfig().fish.eel.hooked : undefined;

      if (!behavior.wasHooked) {
        behavior.wasHooked = true;
        behavior.hookedTime = 0;
        behavior.wriggleIntensity = 1.0;
        behavior.lastJoltTime = 0;
        behavior.nextWriggleChangeTime = 0;
        fish.position.z = 0;

        // Initialize wriggle values from ranges
        if (hookedConfig) {
          const freqRange = hookedConfig.wriggleFrequencyRange;
          const ampRange = hookedConfig.wriggleAmplitudeRange;
          behavior.currentFrequency = randomRange(freqRange[0], freqRange[1]);
          behavior.targetFrequency = randomRange(freqRange[0], freqRange[1]);
          behavior.currentAmplitude = randomRange(ampRange[0], ampRange[1]);
          behavior.targetAmplitude = randomRange(ampRange[0], ampRange[1]);
        }
      }

      // Track time since hooked
      behavior.hookedTime += delta;

      // Base position attached to hook (config offset + per-fish random offset)
      const configOffset = isEel ? (getConfig().fish.eel.hookPointOffset || [0, 0]) : [0, 0];
      const baseX = hookPos.x + configOffset[0] + fish.hookPointOffset.x;
      const baseY = hookPos.y + configOffset[1] + fish.hookPointOffset.y;

      // Apply wriggling behavior (eels only, if config exists)
      let wriggleRotation = 0;
      if (isEel && hookedConfig) {
        // Decay wriggle intensity over time
        behavior.wriggleIntensity *= Math.pow(hookedConfig.wriggleDecay, delta * 60);

        // Periodically pick new wriggle targets and interpolate toward them
        if (behavior.hookedTime >= behavior.nextWriggleChangeTime) {
          const freqRange = hookedConfig.wriggleFrequencyRange;
          const ampRange = hookedConfig.wriggleAmplitudeRange;
          behavior.targetFrequency = randomRange(freqRange[0], freqRange[1]);
          behavior.targetAmplitude = randomRange(ampRange[0], ampRange[1]);
          behavior.nextWriggleChangeTime = behavior.hookedTime + randomRange(0.3, 1.0);
        }

        // Interpolate current values toward targets
        const interpSpeed = hookedConfig.wriggleInterpolationSpeed * delta;
        behavior.currentFrequency += (behavior.targetFrequency - behavior.currentFrequency) * interpSpeed;
        behavior.currentAmplitude += (behavior.targetAmplitude - behavior.currentAmplitude) * interpSpeed;

        // Calculate wriggle rotation on Z-axis using interpolated values
        wriggleRotation = Math.sin(behavior.hookedTime * behavior.currentFrequency * Math.PI * 2)
          * behavior.currentAmplitude
          * behavior.wriggleIntensity;

        // Check for random jolts - cooldown is inversely proportional to wriggle frequency
        // Slower wriggling = longer cooldown = fewer jolts
        const freqRange = hookedConfig.wriggleFrequencyRange;
        const frequencyRatio = freqRange[1] / Math.max(behavior.currentFrequency, freqRange[0]);
        const effectiveCooldown = hookedConfig.joltCooldown * frequencyRatio;

        const timeSinceJolt = behavior.hookedTime - behavior.lastJoltTime;
        if (timeSinceJolt > effectiveCooldown && Math.random() < hookedConfig.joltChance) {
          behavior.lastJoltTime = behavior.hookedTime;

          // Reset wriggle intensity on jolt (eel is struggling again)
          behavior.wriggleIntensity = Math.min(behavior.wriggleIntensity + 0.5, 1.0);

          // Calculate jolt strength - scaled by current wriggle amplitude
          const baseJoltStrength = randomRange(hookedConfig.joltStrengthMin, hookedConfig.joltStrengthMax);
          const joltStrength = baseJoltStrength * (behavior.currentAmplitude / hookedConfig.wriggleAmplitudeRange[1]);
          const joltAngle = Math.random() * Math.PI * 2;

          // Apply surface bias - pull more toward negative Y (away from water line)
          let joltX = Math.cos(joltAngle) * joltStrength;
          let joltY = Math.sin(joltAngle) * joltStrength;

          // Bias Y direction away from surface (more likely to pull down)
          if (joltY > 0) {
            joltY *= (1 - hookedConfig.joltAwayFromSurfaceBias);
          } else {
            joltY *= (1 + hookedConfig.joltAwayFromSurfaceBias * 0.5);
          }

          // Add forces to the shared hook jolt force ref
          hookJoltForceRef.current.x += joltX;
          hookJoltForceRef.current.y += joltY;
        }
      }

      // Position fish at hook (hook position already includes accumulated jolt offset)
      fish.position.x = baseX;
      fish.position.y = baseY;

      meshRef.current.position.set(fish.position.x, fish.position.y, fish.position.z);

      // Apply wriggle rotation
      meshRef.current.rotation.z = wriggleRotation;

      return;
    } else {
      behavior.wasHooked = false;
    }

    // Physics constants - eels are slower/floatier, minnows are quicker/darty
    const acceleration = isEel ? 2.0 : 5.0;
    const dampingX = isEel ? 0.985 : 0.975; // Less damping on X for longer glides
    const dampingY = isEel ? 0.95 : 0.90;   // More damping on Y to keep subtle
    const maxSpeed = fishConfig.speed * 0.5;

    // Check if close to target, pick new one
    const distToTargetX = Math.abs(behavior.targetX - fish.position.x);
    const distToTargetY = Math.abs(behavior.targetY - fish.position.y);

    if (distToTargetX < 0.5 && distToTargetY < 0.5) {
      // Maybe wait before picking new target
      if (behavior.waitUntil === 0 && Math.random() < fishConfig.waitChance) {
        behavior.waitUntil = currentTime + randomRange(
          fishConfig.waitDurationRange[0],
          fishConfig.waitDurationRange[1]
        );
      }

      if (currentTime >= behavior.waitUntil) {
        behavior.waitUntil = 0;
        pickNewTarget(behavior, fish.position.x, bounds);
      }
    }

    // Accelerate toward target
    const dirX = behavior.targetX - fish.position.x;
    const dirY = behavior.targetY - fish.position.y;
    const dist = Math.sqrt(dirX * dirX + dirY * dirY);

    if (dist > 0.1) {
      const normalizedX = dirX / dist;
      const normalizedY = dirY / dist;

      // Eels accelerate more horizontally, minnows are more even
      behavior.velocityX += normalizedX * acceleration * delta * (isEel ? 1.2 : 1.0);
      behavior.velocityY += normalizedY * acceleration * delta * (isEel ? 0.5 : 1.0);
    }

    // Apply damping (water resistance) - less on X for longer glides
    behavior.velocityX *= dampingX;
    behavior.velocityY *= dampingY;

    // Clamp to max speed
    const speed = Math.sqrt(behavior.velocityX ** 2 + behavior.velocityY ** 2);
    if (speed > maxSpeed) {
      behavior.velocityX = (behavior.velocityX / speed) * maxSpeed;
      behavior.velocityY = (behavior.velocityY / speed) * maxSpeed;
    }

    // Apply velocity
    fish.position.x += behavior.velocityX * delta;
    fish.position.y += behavior.velocityY * delta;

    // Add gentle wobble/bobbing
    const wobbleX = Math.sin(behavior.time * fishConfig.wobbleFrequency) * fishConfig.wobbleAmplitude * 0.1;
    const wobbleY = Math.sin(behavior.time * fishConfig.wobbleFrequency * 0.7 + 1.5) * fishConfig.wobbleAmplitude * 0.15;

    // Clamp to bounds
    fish.position.x = clamp(fish.position.x, bounds.minX, bounds.maxX);
    fish.position.y = clamp(fish.position.y, bounds.minY, bounds.maxY);

    // Update sprite position with wobble
    meshRef.current.position.set(
      fish.position.x + wobbleX,
      fish.position.y + wobbleY,
      fish.position.z
    );

    // Face the direction of movement - rotate Y axis by 180 degrees to flip left/right
    const headingRight = behavior.targetX > fish.position.x;

    // Eels face right by default (rotation.y = 0), flip when swimming left (rotation.y = PI)
    // Minnows face left by default (rotation.y = 0), flip when swimming right (rotation.y = PI)
    if (isEel) {
      meshRef.current.rotation.y = headingRight ? 0 : Math.PI;
    } else {
      meshRef.current.rotation.y = headingRight ? Math.PI : 0;
    }

    // Rotate on Z-axis to orient fish toward Y direction (tilt up/down as they swim)
    // Use velocity to determine tilt angle, clamp to reasonable range
    const tiltAmount = clamp(behavior.velocityY * 0.5, -0.4, 0.4);
    // Flip tilt direction when fish is facing left
    const tiltDirection = headingRight ? 1 : -1;
    meshRef.current.rotation.z = tiltAmount * tiltDirection;

    // Check for hook collision (only eels, only when catching)
    const isCatching = isCatchingRef.current === HookMode.UNDERWATER_CATCHING;
    if (isCatching && fish.type === 'eel') {
      const hookPos = hookPositionRef.current;
      const dx = hookPos.x - fish.position.x;
      const dy = hookPos.y - fish.position.y;
      const distance = Math.sqrt(dx * dx + dy * dy);

      if (distance < getConfig().hook.catchRadius + 0.5) {
        onHooked(fish);
      }
    }
  });

  // Helper to pick a new random target
  function pickNewTarget(behavior: typeof behaviorRef.current, currentX: number, bounds: { minX: number; maxX: number; minY: number; maxY: number }) {
    // Tend to turn around at edges
    let preferRight = Math.random() > 0.5;
    if (currentX < bounds.minX + 2) preferRight = true;
    if (currentX > bounds.maxX - 2) preferRight = false;

    const direction = preferRight ? 1 : -1;
    // X distance from config xRange
    const xRange = fishConfig.xRange || [3, 10];
    const distance = randomRange(xRange[0], xRange[1]);

    behavior.targetX = clamp(
      currentX + direction * distance,
      bounds.minX,
      bounds.maxX
    );

    // Y variation from config yRange
    const yRange = fishConfig.yRange || [-1, 1];
    const yVariation = randomRange(yRange[0], yRange[1]);
    behavior.targetY = clamp(
      fish.position.y + yVariation,
      bounds.minY,
      bounds.maxY
    );
  }

  return (
    <mesh
      ref={meshRef}
      position={[fish.position.x, fish.position.y, fish.position.z]}
      raycast={() => {}}
    >
      <planeGeometry args={[dimensions.width, dimensions.height]} />
      <meshBasicMaterial
        map={texture}
        transparent
        alphaTest={0.1}
        opacity={fish.isHooked ? 0.9 : 1}
        side={DoubleSide}
      />
    </mesh>
  );
}
