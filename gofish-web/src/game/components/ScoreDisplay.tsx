'use client';

import Image from 'next/image';
import { ScoreState } from '../types';

interface ScoreDisplayProps {
  score: ScoreState;
}

export function ScoreDisplay({ score }: ScoreDisplayProps) {
  return (
    <div className="absolute bottom-4 left-4 z-10">
      <div className="bg-black/60 text-white px-4 py-3 rounded-lg backdrop-blur-sm flex items-center gap-3">
        <Image
          src="/assets/EelPot@2x.png"
          alt="Eel Pot"
          width={48}
          height={48}
          className="object-contain"
        />
        <div>
          <div className="text-3xl font-bold">
            {score.score}
          </div>
          <div className="text-xs text-gray-300">
            {score.isLocked ? (
              <span className="text-yellow-400">Resetting...</span>
            ) : score.isOnline ? (
              <span className="text-green-400">Online</span>
            ) : (
              <span className="text-red-400">Offline</span>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
