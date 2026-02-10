// Game Configuration
// All tweakable values in one place

export const CONFIG = {
  // ===================
  // PLAY AREA
  // ===================
  playArea: {
    // Note: Actual play width is determined by viewport at runtime
    // This is used as a max/fallback for spawning fish
    maxSpawnWidth: 12, // Conservative width for fish spawning (works on phones ~600px+)
    height: 180, // Tall play area for deep scrolling (slightly less than water bg)
    waterLineY: 0,
  },

  // ===================
  // CAMERA
  // ===================
  camera: {
    // Use orthographic-style view (no perspective distortion)
    fov: 45,
    distance: 20, // Z distance from play area
    panSpeed: 0.08, // How fast camera follows hook (0-1, higher = faster)
    surfaceY: 5, // Camera Y when at surface
    minY: -170, // Minimum camera Y (bottom of play area)
    maxY: 3, // Maximum camera Y (above water)
  },

  // ===================
  // BACKGROUNDS
  // ===================
  // Images are scaled to fill screen width while preserving aspect ratio
  // Width calculated for screens up to 2560px at zoom 50 (~52 units) + margin
  // Depth (z) affects parallax speed, not size with orthographic camera
  backgrounds: {
    // BGWater@2x.png: 3846 x 12640 (aspect: 3.287 height/width)
    water: {
      width: 60,
      height: 197.2, // 60 * (12640/3846) to preserve aspect
      z: -1,
      // Horizontal tiling and scroll animation
      tileX: 3, // How many times to tile horizontally
      scrollSpeed: 0.02, // How fast to scroll (units per second)
    },
    // BGSky@2x.png: 3838 x 2822 (aspect: 0.735 height/width)
    sky: {
      width: 60,
      height: 44.1, // 60 * (2822/3838) to preserve aspect
      z: -2,
    },
  },

  // ===================
  // HOOK
  // ===================
  hook: {
    followSpeed: 15,
    catchingFollowSpeed: 12,
    reelingFollowSpeed: 8,
    catchRadius: 0.8,

    // Surface arrow sprite
    surface: {
      scale: [1.5, 1.5, 1] as [number, number, number],
      position: [0, 0, 0] as [number, number, number],
      rotation: 0,
    },

    // Underwater hook sprites
    underwater: {
      // Wire connecting ball to hook
      wire: {
        scale: [0.4, 1.0, 1] as [number, number, number],
        position: [0, 0.15, 0] as [number, number, number],
        rotation: 0,
      },
      // Hook barb
      hook: {
        scale: [0.7, 0.7, 1] as [number, number, number],
        position: [0, -0.35, 0] as [number, number, number],
        rotation: 0,
      },
      // Ball at top (line anchor)
      ball: {
        scale: [0.45, 0.45, 1] as [number, number, number],
        position: [0, 0.65, 0] as [number, number, number],
        rotation: 0,
      },
      // Offset for line anchor from hook position
      lineAnchorOffset: [0, 0.65, 0] as [number, number, number],
    },
  },

  // ===================
  // FISHING LINE
  // ===================
  line: {
    segments: 15,
    slack: 1.0, // How much the line sags
    swayAmplitude: 0.05,
    swayFrequency: 0.6,
    color: '#222222',
    opacity: 0.8,
    startYOffset: 12, // How far above water line the line starts
  },

  // ===================
  // FISH SPAWNING
  // ===================
  fish: {
    eelCount: 15,
    minnowCount: 20,

    // Eel configuration
    eel: {
      speed: 3,
      wobbleAmplitude: 0.8,
      wobbleFrequency: 2,
      waitChance: 0.8,
      waitDurationRange: [0.3, 1.0] as [number, number],
      zRange: [1, 4] as [number, number], // Depth range for parallax
      scale: [2.5, 0.8, 1] as [number, number, number],
      yRotationOffset: 0, // Eels face right naturally
    },

    // Minnow configuration
    minnow: {
      speed: 5,
      wobbleAmplitude: 0.3,
      wobbleFrequency: 5,
      waitChance: 0.5,
      waitDurationRange: [0.2, 0.6] as [number, number],
      zRange: [2, 6] as [number, number], // Further back for parallax
      scale: [0.6, 0.4, 1] as [number, number, number],
      yRotationOffset: Math.PI, // Minnows need 180 degree flip
    },
  },

  // ===================
  // SCORING
  // ===================
  score: {
    apiEndpoint: 'https://johnjaniganmills.ca/eels/score_api.php',
    pollInterval: 5000, // ms between score polls
    fetchTimeout: 3000, // ms before fetch times out
  },
};

// Type exports for components
export type HookSpriteConfig = typeof CONFIG.hook.surface;
export type FishConfig = typeof CONFIG.fish.eel;
