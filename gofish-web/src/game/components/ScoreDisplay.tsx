'use client';

import { ScoreState } from '../types';

interface ScoreDisplayProps {
  score: ScoreState;
}

export function ScoreDisplay({ score }: ScoreDisplayProps) {
  return (
    <div className="absolute top-4 left-4 z-10">
      <div className="bg-black/60 text-white px-6 py-3 rounded-lg backdrop-blur-sm">
        <div className="text-3xl font-bold">
          Eels: {score.score}
        </div>
        <div className="text-sm text-gray-300 mt-1">
          {score.isLocked ? (
            <span className="text-yellow-400">Resetting...</span>
          ) : score.isOnline ? (
            <span className="text-green-400">Connected</span>
          ) : (
            <span className="text-red-400">Offline</span>
          )}
        </div>
      </div>
    </div>
  );
}
