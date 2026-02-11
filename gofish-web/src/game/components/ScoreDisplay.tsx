'use client';

import { useState, useEffect, useRef } from 'react';
import Image from 'next/image';
import { ScoreState } from '../types';
import { ASSET_PREFIX } from '../hooks/useConfig';

interface ScoreDisplayProps {
  score: ScoreState;
}

export function ScoreDisplay({ score }: ScoreDisplayProps) {
  const [displayScore, setDisplayScore] = useState(score.score);
  const [isAnimating, setIsAnimating] = useState(false);
  const previousScoreRef = useRef(score.score);
  const animationFrameRef = useRef<number | null>(null);

  useEffect(() => {
    const previousScore = previousScoreRef.current;
    const newScore = score.score;

    // If new score is lower than previous, animate countdown
    if (newScore < previousScore && previousScore > 0) {
      setIsAnimating(true);

      // Calculate animation duration based on difference (faster for larger differences)
      const diff = previousScore - newScore;
      const stepDuration = Math.max(20, Math.min(100, 2000 / diff)); // 20-100ms per step
      let currentDisplay = previousScore;

      const animate = () => {
        currentDisplay--;
        setDisplayScore(currentDisplay);

        if (currentDisplay > newScore) {
          animationFrameRef.current = window.setTimeout(animate, stepDuration) as unknown as number;
        } else {
          setIsAnimating(false);
          setDisplayScore(newScore);
        }
      };

      // Start animation
      animationFrameRef.current = window.setTimeout(animate, stepDuration) as unknown as number;
    } else {
      // Normal score update (going up or staying same)
      setDisplayScore(newScore);
    }

    previousScoreRef.current = newScore;

    return () => {
      if (animationFrameRef.current) {
        clearTimeout(animationFrameRef.current);
      }
    };
  }, [score.score]);

  return (
    <div className="absolute bottom-4 left-4 z-10 flex items-center gap-2">
      <Image
        src={`${ASSET_PREFIX}/assets/EelPot@2x.png`}
        alt="Eel Pot"
        width={56}
        height={56}
        className="object-contain"
      />
      <div
        className={`text-3xl font-bold transition-colors duration-200 ${
          isAnimating ? 'text-red-400' : 'text-white'
        }`}
      >
        {displayScore}
      </div>
    </div>
  );
}
