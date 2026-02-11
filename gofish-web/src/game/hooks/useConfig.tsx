'use client';

import { createContext, useContext, useState, useEffect, useCallback, useRef } from 'react';

// Base path for static assets (must match next.config.ts assetPrefix)
// Empty in development, '/eels' in production
export const ASSET_PREFIX = process.env.NODE_ENV === 'production' ? '/eels' : '';

// Config type definition
export interface GameConfig {
  playArea: {
    maxSpawnWidth: number;
    height: number;
    waterLineY: number;
    waterLineYOffset: number;
  };
  camera: {
    fov: number;
    distance: number;
    panSpeed: number;
    surfaceY: number;
    minY: number;
    maxY: number;
  };
  backgrounds: {
    water: {
      width: number;
      height: number;
      z: number;
      tileX: number;
      scrollSpeed: number;
    };
    sky: {
      width: number;
      height: number;
      z: number;
      tileX: number;
      offsetX: number;
      offsetY: number;
      scale: number;
    };
  };
  hook: {
    followSpeed: number;
    catchingFollowSpeed: number;
    reelingFollowSpeed: number;
    catchRadius: number;
    surface: {
      scale: [number, number, number];
      position: [number, number, number];
      rotation: number;
      yOffset: number;
      lineAnchorOffset: [number, number];
    };
    underwater: {
      wire: {
        scale: [number, number, number];
        position: [number, number, number];
        rotation: number;
      };
      hook: {
        scale: [number, number, number];
        position: [number, number, number];
        rotation: number;
      };
      ball: {
        scale: [number, number, number];
        position: [number, number, number];
        rotation: number;
      };
      lineAnchorOffset: [number, number, number];
    };
  };
  line: {
    segments: number;
    slack: number;
    swayAmplitude: number;
    swayFrequency: number;
    color: string;
    opacity: number;
    startYOffset: number;
  };
  fish: {
    eelCount: number;
    minnowCount: number;
    eel: {
      speed: number;
      wobbleAmplitude: number;
      wobbleFrequency: number;
      waitChance: number;
      waitDurationRange: [number, number];
      zRange: [number, number];
      xRange: [number, number];
      yRange: [number, number];
      aspectRatio: number;
      size: number;
      scale: number;
      yRotationOffset: number;
      hookPointOffset?: [number, number];
      hooked?: {
        wriggleFrequencyRange: [number, number];
        wriggleAmplitudeRange: [number, number];
        wriggleInterpolationSpeed: number;
        wriggleDecay: number;
        joltChance: number;
        joltStrengthMin: number;
        joltStrengthMax: number;
        joltAwayFromSurfaceBias: number;
        joltCooldown: number;
        joltDecay: number;
      };
    };
    minnow: {
      speed: number;
      wobbleAmplitude: number;
      wobbleFrequency: number;
      waitChance: number;
      waitDurationRange: [number, number];
      zRange: [number, number];
      xRange: [number, number];
      yRange: [number, number];
      aspectRatio: number;
      size: number;
      scale: number;
      yRotationOffset: number;
    };
  };
  score: {
    apiEndpoint: string;
    pollInterval: number;
    fetchTimeout: number;
  };
}

// Default config (used before JSON loads)
const DEFAULT_CONFIG: GameConfig = {
  playArea: { maxSpawnWidth: 12, height: 180, waterLineY: 0, waterLineYOffset: -0.5 },
  camera: { fov: 45, distance: 20, panSpeed: 0.08, surfaceY: 5, minY: -170, maxY: 3 },
  backgrounds: {
    water: { width: 60, height: 197.2, z: -1, tileX: 3, scrollSpeed: 0.02 },
    sky: { width: 60, height: 44.1, z: -2, tileX: 3, offsetX: 0, offsetY: 0, scale: 1 },
  },
  hook: {
    followSpeed: 15, catchingFollowSpeed: 12, reelingFollowSpeed: 8, catchRadius: 0.8,
    surface: { scale: [1.5, 1.5, 1], position: [0, 0, 0], rotation: 0, yOffset: 0, lineAnchorOffset: [0, 0] },
    underwater: {
      wire: { scale: [0.4, 1.0, 1], position: [0, 0.15, 0], rotation: 0 },
      hook: { scale: [0.7, 0.7, 1], position: [0, -0.35, 0], rotation: 0 },
      ball: { scale: [0.45, 0.45, 1], position: [0, 0.65, 0], rotation: 0 },
      lineAnchorOffset: [0, 0.65, 0],
    },
  },
  line: { segments: 15, slack: 1.0, swayAmplitude: 0.05, swayFrequency: 0.6, color: '#222222', opacity: 0.8, startYOffset: 12 },
  fish: {
    eelCount: 15, minnowCount: 20,
    eel: { speed: 3, wobbleAmplitude: 0.8, wobbleFrequency: 2, waitChance: 0.8, waitDurationRange: [0.3, 1.0], zRange: [0.5, 2.5], xRange: [6, 15], yRange: [-1.5, 1.5], aspectRatio: 8.345, size: 0.5, scale: 1.0, yRotationOffset: 0, hookPointOffset: [0, 0], hooked: { wriggleFrequencyRange: [4, 12], wriggleAmplitudeRange: [0.3, 0.8], wriggleInterpolationSpeed: 2.0, wriggleDecay: 0.98, joltChance: 0.02, joltStrengthMin: 0.5, joltStrengthMax: 1.5, joltAwayFromSurfaceBias: 0.7, joltCooldown: 0.3, joltDecay: 0.92 } },
    minnow: { speed: 5, wobbleAmplitude: 0.3, wobbleFrequency: 5, waitChance: 0.5, waitDurationRange: [0.2, 0.6], zRange: [3, 7], xRange: [3, 8], yRange: [-0.5, 0.5], aspectRatio: 5.0, size: 0.25, scale: 1.0, yRotationOffset: Math.PI },
  },
  score: { apiEndpoint: 'https://johnjaniganmills.ca/eels/score_api.php', pollInterval: 5000, fetchTimeout: 3000 },
};

// Shared config ref that can be updated at runtime
export const configRef = { current: DEFAULT_CONFIG };

// Config context
const ConfigContext = createContext<{
  config: GameConfig;
  refreshConfig: () => Promise<void>;
}>({
  config: DEFAULT_CONFIG,
  refreshConfig: async () => {},
});

export function useConfig() {
  return useContext(ConfigContext);
}

// Direct access to config ref for useFrame loops (avoids re-renders)
export function getConfig(): GameConfig {
  return configRef.current;
}

// Provider component
export function ConfigProvider({ children }: { children: React.ReactNode }) {
  const [config, setConfig] = useState<GameConfig>(DEFAULT_CONFIG);
  const [loaded, setLoaded] = useState(false);

  const fetchConfig = useCallback(async () => {
    try {
      const response = await fetch(ASSET_PREFIX + '/config.json?t=' + Date.now());
      if (response.ok) {
        const data = await response.json();
        configRef.current = data;
        setConfig(data);
      }
    } catch (e) {
      console.warn('Failed to load config.json, using defaults');
    }
  }, []);

  // Refresh from the current configRef (for in-memory updates from debug panel)
  const refreshConfig = useCallback(async () => {
    setConfig({ ...configRef.current });
  }, []);

  useEffect(() => {
    fetchConfig().then(() => setLoaded(true));
  }, [fetchConfig]);

  if (!loaded) {
    return null; // Or a loading spinner
  }

  const contextValue = { config, refreshConfig };

  return (
    <ConfigContext.Provider value={contextValue}>
      {children}
    </ConfigContext.Provider>
  );
}
