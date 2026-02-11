'use client';

import Image from 'next/image';
import { ScoreState } from '../types';

interface ScoreDisplayProps {
  score: ScoreState;
}

export function ScoreDisplay({ score }: ScoreDisplayProps) {
  return (
    <div className="absolute bottom-4 left-4 z-10 flex items-center gap-2">
      <Image
        src="/assets/EelPot@2x.png"
        alt="Eel Pot"
        width={56}
        height={56}
        className="object-contain"
      />
      <div className="text-3xl font-bold text-white">
        {score.score}
      </div>
    </div>
  );
}
