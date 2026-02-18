# Fyke Net — Interactive Fishing Game

A web-based interactive fishing game built with Next.js and Three.js (React Three Fiber). Players catch eels by lowering a hook underwater and reeling them in.

## Quick Start

### 0. Opening the Terminal

All the commands below are typed into a terminal (also called "command line" or "shell"). Here's how to open one:

- **macOS**: Open **Terminal** (find it in Applications > Utilities, or press Cmd+Space and type "Terminal")
- **Windows**: Open **PowerShell** (press Win+X and choose "Windows PowerShell") or **Command Prompt** (press Win+R, type `cmd`, press Enter)

The terminal shows a prompt where you type commands and press Enter to run them. You'll see text output after each command — that's normal.

### 1. Install Homebrew (macOS only, recommended)

Homebrew is a package manager for macOS that makes it easy to install developer tools. If you're on Windows or Linux, skip this step.

Paste this into Terminal and press Enter:

```bash
/bin/bash -c "$(curl -fsSL https://raw.githubusercontent.com/Homebrew/install/HEAD/install.sh)"
```

It will ask for your password (the one you use to log into your Mac). When you type it, no characters will appear — that's normal. Press Enter when done.

After it finishes, it may print instructions to add Homebrew to your PATH. Follow those instructions (they'll look something like `echo 'eval ...' >> ~/.zprofile` — just copy and paste what it says). Then close and reopen Terminal.

Verify it's installed:

```bash
brew --version
```

### 2. Install Node.js

Node.js is the runtime that lets you run JavaScript outside a browser. npm (Node Package Manager) comes bundled with it and is used to install project dependencies.

- **macOS (with Homebrew)**: `brew install node`
- **macOS / Windows (without Homebrew)**: Download the installer from [nodejs.org](https://nodejs.org) — choose the LTS version and run the installer
- **Linux**: `sudo apt install nodejs npm` (Ubuntu/Debian) or `sudo dnf install nodejs` (Fedora)

Verify it's installed:

```bash
node --version   # should print something like v20.x.x
npm --version    # should print something like 10.x.x
```

### 3. Navigate to the Project Folder

Use the `cd` (change directory) command to navigate to wherever this project folder is on your computer. For example, if it's on your Desktop:

```bash
cd ~/Desktop/gofish-web
```

To check you're in the right place, run `ls` (macOS/Linux) or `dir` (Windows). You should see files like `package.json`, `public/`, and `src/`.

### 4. Install Dependencies

```bash
npm install
```

This reads `package.json` and downloads all the libraries the project needs into a `node_modules` folder. It may take a minute. You only need to do this once (or again if dependencies change).

### 5. Run the Dev Server

```bash
npm run dev
```

This starts a local development server. Open your browser to the URL printed in the terminal (usually `http://localhost:3000`).

Changes to code files will hot-reload automatically. Changes to `public/config.json` take effect on page refresh.

To stop the dev server, press **Ctrl+C** in the terminal.

### Pages

The project has multiple pages. With the dev server running, visit these URLs:

| URL | Description |
|-----|-------------|
| `http://localhost:3000` | The main fishing game (same as fyke-net-game) |
| `http://localhost:3000/fyke-net-game` | The main fishing game |
| `http://localhost:3000/fyke-net-trap` | The trap view — shows caught eels swimming around the screen |

Add `?debug=true` to any URL to enable the debug panel (e.g. `http://localhost:3000?debug=true`).

### 6. Build for Production

```bash
npm run build
```
This generates a static export in the `out/` folder. To prepare files for deployment to the hosting server:
```bash
bash prepare-deploy.sh
```
This creates a `deploy/` folder with files organized for upload:
- `deploy/root/` — HTML files go to the site root
- `deploy/eels/` — assets, JS bundles, and config go to `/eels/`

## Debug Mode

Add `?debug=true` to any page URL to enable the debug panel. This provides:

- **+1 Eel** — Increment the global score by 1
- **Reset to 0** — Reset the global score to 0 (also triggered by pressing **Spacebar** in debug mode)
- **Config Editor** — Edit the full game config JSON in-browser and apply it live (changes are in-memory only and reset on refresh)

## Config Reference

All game tuning is done in `public/config.json`. Below is every parameter explained.

### `playArea` — Play Area Bounds

| Parameter | Type | Description |
|-----------|------|-------------|
| `maxSpawnWidth` | number | Maximum horizontal distance from center that fish can spawn (world units) |
| `height` | number | Total vertical depth of the play area below the water line (world units) |
| `waterLineY` | number | Y position of the water surface in world coordinates |
| `waterLineYOffset` | number | Visual offset applied to the water line (shifts where water rendering starts) |

### `camera` — Camera Settings

| Parameter | Type | Description |
|-----------|------|-------------|
| `fov` | number | Field of view in degrees. Lower = more zoomed in |
| `distance` | number | Distance of the camera from the scene (Z position) |
| `panSpeed` | number | How quickly the camera follows the hook vertically (0-1, lower = smoother lag) |
| `surfaceY` | number | Camera Y position when at the water surface (WAITING state) |
| `minY` | number | Lowest the camera can go (matches bottom of play area) |
| `maxY` | number | Highest the camera can go (slightly above water line) |

### `backgrounds` — Background Layers

#### `backgrounds.water` — Underwater Background

| Parameter | Type | Description |
|-----------|------|-------------|
| `width` | number | Width of the water background plane (world units) |
| `height` | number | Height of the water background plane (world units) |
| `z` | number | Z depth of the plane (negative = behind game objects) |
| `tileX` | number | How many times the texture tiles horizontally |
| `scrollSpeed` | number | Speed of the subtle vertical scroll animation |

#### `backgrounds.sky` — Sky Background

| Parameter | Type | Description |
|-----------|------|-------------|
| `width` | number | Width of the sky background plane |
| `height` | number | Height of the sky background plane |
| `z` | number | Z depth (further back than water) |
| `tileX` | number | Horizontal tiling count |
| `offsetX` | number | Horizontal position offset |
| `offsetY` | number | Vertical position offset (use negative values to shift down) |
| `scale` | number | Overall scale multiplier |

### `hook` — Hook Behaviour

| Parameter | Type | Description |
|-----------|------|-------------|
| `followSpeed` | number | How quickly the hook follows the mouse when idle underwater |
| `catchingFollowSpeed` | number | Follow speed when mouse is held down (catching mode) |
| `reelingFollowSpeed` | number | Follow speed when reeling in a hooked fish |
| `catchRadius` | number | Distance from hook center that counts as "catching" a fish (world units) |

#### `hook.velocity` — Velocity / Spring Physics

These control the velocity-based movement system used when pointer lock is active.

| Parameter | Type | Description |
|-----------|------|-------------|
| `sensitivity` | number | Mouse movement to velocity multiplier (idle mode) |
| `maxSpeed` | number | Maximum hook speed cap (idle mode, world units/sec) |
| `springStiffness` | number | Spring force pulling velocity toward the mouse-delta target. Higher = snappier response. Critical damping = 2 * sqrt(stiffness) |
| `springDamping` | number | Damping on the spring acceleration. Below critical damping causes overshoot on big movements |
| `catchingSensitivity` | number | Mouse sensitivity when holding down (catching mode) |
| `catchingMaxSpeed` | number | Speed cap when catching |
| `reelingSensitivity` | number | Mouse sensitivity when reeling a hooked fish |
| `reelingMaxSpeed` | number | Speed cap when reeling |

#### `hook.surface` — Surface Arrow Sprite

Displayed when the hook is above water (WAITING state).

| Parameter | Type | Description |
|-----------|------|-------------|
| `scale` | [x, y, z] | Base scale of the surface arrow sprite. Y is used as reference height; X is auto-calculated from texture aspect ratio |
| `position` | [x, y, z] | Position offset relative to hook center |
| `rotation` | number | Rotation in radians |
| `yOffset` | number | Additional Y offset from the water line |
| `lineAnchorOffset` | [x, y] | Where the fishing line attaches relative to the sprite center |

#### `hook.underwater` — Underwater Hook Assembly

The underwater hook is made of three sprites: wire, hook barb, and ball.

**`hook.underwater.wire`** — Wire connecting ball to hook

| Parameter | Type | Description |
|-----------|------|-------------|
| `scale` | [x, y, z] | Sprite scale (Y = reference height, X auto-corrected for aspect ratio) |
| `position` | [x, y, z] | Position offset within the hook group |
| `rotation` | number | Rotation in radians |

**`hook.underwater.hook`** — The hook barb sprite

| Parameter | Type | Description |
|-----------|------|-------------|
| `scale` | [x, y, z] | Sprite scale |
| `position` | [x, y, z] | Position offset (shift left/right to align barb visually) |
| `rotation` | number | Rotation in radians |

**`hook.underwater.ball`** — Ball at top of hook (line anchor point)

| Parameter | Type | Description |
|-----------|------|-------------|
| `scale` | [x, y, z] | Sprite scale |
| `position` | [x, y, z] | Position offset |
| `rotation` | number | Rotation in radians |

**`hook.underwater.lineAnchorOffset`** — `[x, y, z]`: Where the fishing line connects to the underwater hook assembly (typically matches the ball position).

### `line` — Fishing Line

| Parameter | Type | Description |
|-----------|------|-------------|
| `segments` | number | Number of line segments (more = smoother curve, higher cost) |
| `slack` | number | Amount of slack/droop in the line (1.0 = natural hang) |
| `swayAmplitude` | number | How much the line sways side to side |
| `swayFrequency` | number | Speed of the swaying motion |
| `color` | string | Line color as hex string (e.g. `"#222222"`) |
| `opacity` | number | Line opacity (0-1) |
| `startYOffset` | number | Y offset above camera for the line's top anchor point (where the "rod" would be) |

### `fish` — Fish Spawning and Behaviour

| Parameter | Type | Description |
|-----------|------|-------------|
| `eelCount` | number | Number of eels to spawn |
| `minnowCount` | number | Number of minnows to spawn (decorative, not catchable) |

#### `fish.eel` — Eel Configuration

| Parameter | Type | Description |
|-----------|------|-------------|
| `speed` | number | Swimming speed (world units/sec) |
| `wobbleAmplitude` | number | How far the eel wobbles side-to-side while swimming |
| `wobbleFrequency` | number | Speed of the wobble animation |
| `waitChance` | number | Probability (0-1) of pausing at each waypoint before picking a new one |
| `waitDurationRange` | [min, max] | Random wait duration range in seconds |
| `zRange` | [min, max] | Depth range for eel Z positions (closer to camera = larger appearance) |
| `xRange` | [min, max] | Horizontal swim range from center |
| `yRange` | [min, max] | Vertical range relative to each eel's depth band |
| `aspectRatio` | number | Width-to-height ratio of the eel sprite |
| `size` | number | Base size of the eel sprite |
| `scale` | number | Additional scale multiplier |
| `yRotationOffset` | number | Rotation offset in radians to flip the sprite if needed (0 or pi) |
| `hookPointOffset` | [x, y] | Offset from eel center where the hook attaches when caught |

#### `fish.eel.hooked` — Hooked Eel Physics

Controls how an eel behaves when caught on the hook.

| Parameter | Type | Description |
|-----------|------|-------------|
| `wriggleFrequencyRange` | [min, max] | Range of wriggle animation speed (Hz) |
| `wriggleAmplitudeRange` | [min, max] | Range of wriggle intensity |
| `wriggleInterpolationSpeed` | number | How quickly wriggle params transition to new random values |
| `wriggleDecay` | number | Per-frame multiplier that gradually reduces wriggle intensity (0.98 = slow decay) |
| `joltChance` | number | Per-frame probability of the eel jolting the hook (0.02 = ~2% per frame) |
| `joltStrengthMin` | number | Minimum jolt force magnitude |
| `joltStrengthMax` | number | Maximum jolt force magnitude |
| `joltAwayFromSurfaceBias` | number | How strongly jolts pull away from the surface (0-1). Higher = eel fights harder against reeling |
| `joltCooldown` | number | Minimum time between jolts in seconds |
| `joltDecay` | number | Per-frame multiplier that reduces jolt force (0.92 = fast decay) |

#### `fish.minnow` — Minnow Configuration

Minnows are decorative background fish that cannot be caught.

| Parameter | Type | Description |
|-----------|------|-------------|
| `speed` | number | Swimming speed |
| `wobbleAmplitude` | number | Wobble intensity |
| `wobbleFrequency` | number | Wobble speed |
| `waitChance` | number | Pause probability at waypoints |
| `waitDurationRange` | [min, max] | Pause duration range |
| `zRange` | [min, max] | Z depth range (further back than eels) |
| `xRange` | [min, max] | Horizontal range |
| `yRange` | [min, max] | Vertical range |
| `aspectRatio` | number | Sprite aspect ratio |
| `size` | number | Base sprite size |
| `scale` | number | Scale multiplier |
| `yRotationOffset` | number | Rotation offset (pi to flip sprite) |

### `score` — Score API

| Parameter | Type | Description |
|-----------|------|-------------|
| `apiEndpoint` | string | URL of the PHP score API endpoint |
| `pollInterval` | number | How often to poll the server for score updates (milliseconds) |
| `fetchTimeout` | number | Timeout for score API requests (milliseconds) |

## Editing the "About the Project" Panel

The About panel is shown when clicking the "About the Project" link on the title screen. Its content is defined directly in `src/game/components/GameScene.tsx`, starting around line 360. The panel has three sections you can edit:

### Project Description

Find the `<p>` tag after the "About" heading (around line 388). Replace the placeholder text with your project description:

```tsx
<p
  className="text-gray-500 leading-relaxed"
  style={{ fontSize: '20px', marginBottom: '56px' }}
>
  Your project description goes here.
</p>
```

### Contributor Bios

There are two contributor blocks (Katherine and John), each with the same structure. For each person you can edit:

1. **Name and link** — the `<a href="...">` tag sets the name and where it links to
2. **Subtitle** — the small uppercase text below the name (e.g. role or title)
3. **Bio** — the paragraph below the subtitle

```tsx
<h3 ...>
  <a href="https://kdrae.com" ...>
    Katherine Diemert
  </a>
</h3>
<p className="uppercase text-gray-400" ...>
  subtitle / role goes here
</p>
<p className="text-gray-500 leading-relaxed" ...>
  bio text goes here
</p>
```

The second contributor block (John) follows the same pattern further down. To add or remove contributors, copy or delete one of these blocks — each is wrapped in a `<div>` with a divider `<div>` above it.

### Styling

The panel uses Tailwind CSS utility classes for styling. Key classes:
- `text-gray-900` / `text-gray-500` / `text-gray-400` — text colors (900 = darkest)
- `text-red-500` — hover color on name links
- `font-bold` / `font-semibold` — font weights
- Font sizes are set via inline `style={{ fontSize: '...' }}` rather than Tailwind classes

## Project Structure

```
gofish-web/
├── public/
│   ├── config.json          # All game tuning parameters
│   └── assets/              # Sprite images (PNG)
├── src/
│   ├── app/                 # Next.js app router pages
│   └── game/
│       ├── components/      # React Three Fiber components
│       │   ├── GameScene.tsx # Main game container & state machine
│       │   ├── Hook.tsx      # Hook movement & rendering
│       │   ├── Fish.tsx      # Eel & minnow spawning/AI
│       │   ├── FishingLine.tsx
│       │   ├── ScoreDisplay.tsx
│       │   └── DebugPanel.tsx
│       ├── hooks/           # React hooks
│       │   ├── useConfig.tsx # Config loading & context
│       │   └── useGameState.ts
│       └── types.ts         # Shared type definitions
├── prepare-deploy.sh        # Build + organize files for upload
└── package.json
```
