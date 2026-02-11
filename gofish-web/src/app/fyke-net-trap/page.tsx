import { Metadata } from 'next';
import { Trap } from '@/game/Trap';

export const metadata: Metadata = {
  title: 'Fyke Net Trap',
};

export default function TrapPage() {
  return (
    <main className="w-full h-screen overflow-hidden">
      <Trap />
    </main>
  );
}
