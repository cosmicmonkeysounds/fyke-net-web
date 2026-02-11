import { Metadata } from 'next';
import { Game } from '@/game/Game';

export const metadata: Metadata = {
  title: 'Fyke Net Game',
};

export default function Home() {
  return (
    <main className="w-full h-screen overflow-hidden">
      <Game />
    </main>
  );
}
