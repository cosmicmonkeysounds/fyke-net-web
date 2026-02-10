'use client';

import dynamic from 'next/dynamic';
import { ConfigProvider } from './hooks/useConfig';

// Dynamic import with no SSR to avoid Three.js hydration issues
const GameScene = dynamic(
  () => import('./components/GameScene').then((mod) => mod.GameScene),
  {
    ssr: false,
    loading: () => (
      <div className="w-full h-screen flex items-center justify-center bg-gradient-to-b from-sky-400 to-blue-900">
        <div className="text-white text-2xl animate-pulse">Loading...</div>
      </div>
    ),
  }
);

export function Game() {
  return (
    <ConfigProvider>
      <GameScene />
    </ConfigProvider>
  );
}
