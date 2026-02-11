<?php
/**
 * Global Eel Score API
 *
 * Endpoints:
 *   GET  - Returns current state: {"score": 123, "lid": "on", "locked": false, "lockRemainingMs": 0}
 *   POST - Various actions:
 *     {"add": 1}           - Add to score (blocked during animation lock)
 *     {"score": 123}       - Set absolute score (blocked during animation lock)
 *     {"lid": "on|off"}    - Set lid state (from ESP32). off->on transition resets score and locks
 *
 * Upload this file to: https://johnjaniganmills.ca/eels/score_api.php
 * Also upload: config.json (will be created with defaults if missing)
 */

header('Content-Type: application/json');
header('Access-Control-Allow-Origin: *');
header('Access-Control-Allow-Methods: GET, POST, OPTIONS');
header('Access-Control-Allow-Headers: Content-Type');

// Handle preflight OPTIONS request
if ($_SERVER['REQUEST_METHOD'] === 'OPTIONS') {
    http_response_code(200);
    exit();
}

$configFile = __DIR__ . '/config.json';
$stateFile = __DIR__ . '/state.json';

// Default configuration
$defaultConfig = [
    'animationLockDurationMs' => 5000,  // 5 seconds lock after lid removed
    'allowScoreWhileLidOff' => false,   // Block scoring while lid is off
    'maxScore' => 999999
];

/**
 * Load or create config
 */
function loadConfig($configFile, $defaultConfig) {
    if (!file_exists($configFile)) {
        file_put_contents($configFile, json_encode($defaultConfig, JSON_PRETTY_PRINT), LOCK_EX);
        return $defaultConfig;
    }

    $config = json_decode(file_get_contents($configFile), true);
    if ($config === null) {
        return $defaultConfig;
    }

    // Merge with defaults for any missing keys
    return array_merge($defaultConfig, $config);
}

/**
 * Load or create state
 */
function loadState($stateFile) {
    $defaultState = [
        'score' => 0,
        'lid' => 'on',
        'lockUntil' => 0,
        'lastLidChange' => 0
    ];

    if (!file_exists($stateFile)) {
        file_put_contents($stateFile, json_encode($defaultState, JSON_PRETTY_PRINT), LOCK_EX);
        return $defaultState;
    }

    $state = json_decode(file_get_contents($stateFile), true);
    if ($state === null) {
        return $defaultState;
    }

    return array_merge($defaultState, $state);
}

/**
 * Save state
 */
function saveState($stateFile, $state) {
    file_put_contents($stateFile, json_encode($state, JSON_PRETTY_PRINT), LOCK_EX);
}

/**
 * Check if score modifications are locked
 */
function isLocked($state, $config) {
    $now = microtime(true) * 1000; // Current time in milliseconds

    // Locked if within animation lock period
    if ($now < $state['lockUntil']) {
        return true;
    }

    // Optionally locked if lid is off
    if (!$config['allowScoreWhileLidOff'] && $state['lid'] === 'off') {
        return true;
    }

    return false;
}

/**
 * Get remaining lock time in milliseconds
 */
function getLockRemainingMs($state) {
    $now = microtime(true) * 1000;
    $remaining = $state['lockUntil'] - $now;
    return max(0, (int)$remaining);
}

/**
 * Build response array
 */
function buildResponse($state, $config, $success = true, $error = null, $event = null) {
    $response = [
        'score' => $state['score'],
        'lid' => $state['lid'],
        'locked' => isLocked($state, $config),
        'lockRemainingMs' => getLockRemainingMs($state),
        'success' => $success
    ];

    if ($error !== null) {
        $response['error'] = $error;
    }

    if ($event !== null) {
        $response['event'] = $event;
    }

    return $response;
}

// Load config and state
$config = loadConfig($configFile, $defaultConfig);
$state = loadState($stateFile);

try {
    if ($_SERVER['REQUEST_METHOD'] === 'GET') {
        // Return current state
        echo json_encode(buildResponse($state, $config));

    } elseif ($_SERVER['REQUEST_METHOD'] === 'POST') {
        $input = json_decode(file_get_contents('php://input'), true);

        if ($input === null) {
            http_response_code(400);
            echo json_encode(buildResponse($state, $config, false, 'Invalid JSON'));
            exit();
        }

        $event = null;

        // Handle lid state change (from ESP32)
        if (isset($input['lid'])) {
            $newLid = strtolower($input['lid']);

            if ($newLid !== 'on' && $newLid !== 'off') {
                http_response_code(400);
                echo json_encode(buildResponse($state, $config, false, 'Invalid lid value. Use "on" or "off"'));
                exit();
            }

            $oldLid = $state['lid'];

            // Lid removed (on -> off): reset score and trigger animation
            if ($oldLid === 'on' && $newLid === 'off') {
                $state['score'] = 0;
                $state['lockUntil'] = (microtime(true) * 1000) + $config['animationLockDurationMs'];
                $event = 'lid_removed';
            }
            // Lid replaced (off -> on): just update state
            elseif ($oldLid === 'off' && $newLid === 'on') {
                $event = 'lid_replaced';
            }

            $state['lid'] = $newLid;
            $state['lastLidChange'] = microtime(true) * 1000;
            saveState($stateFile, $state);

            echo json_encode(buildResponse($state, $config, true, null, $event));
            exit();
        }

        // Handle score addition
        if (isset($input['add'])) {
            if (isLocked($state, $config)) {
                echo json_encode(buildResponse($state, $config, false, 'Score locked during animation'));
                exit();
            }

            $state['score'] = min($config['maxScore'], max(0, $state['score'] + (int)$input['add']));
            saveState($stateFile, $state);

            echo json_encode(buildResponse($state, $config));
            exit();
        }

        // Handle absolute score set
        if (isset($input['score'])) {
            // Allow force flag to bypass lock (for debug panel)
            $force = isset($input['force']) && $input['force'] === true;

            if (!$force && isLocked($state, $config)) {
                echo json_encode(buildResponse($state, $config, false, 'Score locked during animation'));
                exit();
            }

            $state['score'] = min($config['maxScore'], max(0, (int)$input['score']));
            // Clear any lock when force-setting score
            if ($force) {
                $state['lockUntil'] = 0;
            }
            saveState($stateFile, $state);

            echo json_encode(buildResponse($state, $config));
            exit();
        }

        http_response_code(400);
        echo json_encode(buildResponse($state, $config, false, 'Missing action. Use: add, score, or lid'));

    } else {
        http_response_code(405);
        echo json_encode(buildResponse($state, $config, false, 'Method not allowed'));
    }
} catch (Exception $e) {
    http_response_code(500);
    echo json_encode(buildResponse($state, $config, false, 'Server error'));
}
?>
