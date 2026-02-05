<?php
/**
 * Global Eel Score API
 * Endpoints:
 *   GET  - Returns current score as JSON: {"score": 123}
 *   POST - Updates score, expects JSON body: {"score": 123} or {"add": 1}
 *
 * Upload this file to: https://johnjaniganmills.ca/eels/score_api.php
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

$scoreFile = __DIR__ . '/score.txt';

// Initialize score file if it doesn't exist
if (!file_exists($scoreFile)) {
    file_put_contents($scoreFile, '0');
}

/**
 * Get the current score
 */
function getScore($scoreFile) {
    $score = (int)file_get_contents($scoreFile);
    return $score;
}

/**
 * Set the score
 */
function setScore($scoreFile, $score) {
    $score = max(0, (int)$score); // Ensure non-negative
    file_put_contents($scoreFile, (string)$score, LOCK_EX);
    return $score;
}

/**
 * Add to the score
 */
function addScore($scoreFile, $amount) {
    $currentScore = getScore($scoreFile);
    $newScore = max(0, $currentScore + (int)$amount);
    file_put_contents($scoreFile, (string)$newScore, LOCK_EX);
    return $newScore;
}

try {
    if ($_SERVER['REQUEST_METHOD'] === 'GET') {
        // Return current score
        $score = getScore($scoreFile);
        echo json_encode(['score' => $score, 'success' => true]);

    } elseif ($_SERVER['REQUEST_METHOD'] === 'POST') {
        // Update score
        $input = json_decode(file_get_contents('php://input'), true);

        if ($input === null) {
            http_response_code(400);
            echo json_encode(['error' => 'Invalid JSON', 'success' => false]);
            exit();
        }

        if (isset($input['add'])) {
            // Add to current score
            $score = addScore($scoreFile, $input['add']);
        } elseif (isset($input['score'])) {
            // Set absolute score
            $score = setScore($scoreFile, $input['score']);
        } else {
            http_response_code(400);
            echo json_encode(['error' => 'Missing score or add field', 'success' => false]);
            exit();
        }

        echo json_encode(['score' => $score, 'success' => true]);

    } else {
        http_response_code(405);
        echo json_encode(['error' => 'Method not allowed', 'success' => false]);
    }
} catch (Exception $e) {
    http_response_code(500);
    echo json_encode(['error' => 'Server error', 'success' => false]);
}
?>
