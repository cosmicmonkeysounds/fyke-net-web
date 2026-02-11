'use client';

import dynamic from 'next/dynamic';
import { ConfigProvider } from './hooks/useConfig';

// Dynamic import with no SSR to avoid Three.js hydration issues
const TrapScene = dynamic(
  () => import('./components/TrapScene').then((mod) => mod.TrapScene),
  {
    ssr: false,
    loading: () => (
      <div className="w-full h-screen flex items-center justify-center bg-gradient-to-b from-blue-900 to-blue-950">
        <div className="text-white text-2xl animate-pulse">Loading...</div>
      </div>
    ),
  }
);

export function Trap() {
  return (
    <ConfigProvider>
      <TrapScene />
    </ConfigProvider>
  );
}
