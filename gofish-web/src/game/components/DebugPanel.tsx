'use client';

import { useState, useEffect, useCallback } from 'react';
import { useConfig, GameConfig } from '../hooks/useConfig';
import { getConfig } from '../hooks/useConfig';

interface DebugPanelProps {
  onResetScore: () => void;
  onAddScore?: () => void;
}

export function useDebugMode() {
  const [isDebug, setIsDebug] = useState(false);

  useEffect(() => {
    const params = new URLSearchParams(window.location.search);
    setIsDebug(params.get('debug') === 'true');
  }, []);

  return isDebug;
}

export function DebugPanel({ onResetScore, onAddScore }: DebugPanelProps) {
  const { config, refreshConfig } = useConfig();
  const [localConfig, setLocalConfig] = useState<string>('');
  const [isExpanded, setIsExpanded] = useState(false);
  const [isSaving, setIsSaving] = useState(false);
  const [saveStatus, setSaveStatus] = useState<'idle' | 'success' | 'error'>('idle');
  const [isResetting, setIsResetting] = useState(false);
  const [isAddingScore, setIsAddingScore] = useState(false);

  useEffect(() => {
    setLocalConfig(JSON.stringify(config, null, 2));
  }, [config]);

  const handleSaveConfig = useCallback(async () => {
    setIsSaving(true);
    setSaveStatus('idle');

    try {
      // Parse to validate JSON
      const parsed = JSON.parse(localConfig);

      // Update the in-memory config for the current session
      // This allows runtime tweaking without server-side storage
      const { configRef } = await import('../hooks/useConfig');
      configRef.current = parsed;

      // Trigger a refresh to update React state
      await refreshConfig();

      setSaveStatus('success');
      setTimeout(() => setSaveStatus('idle'), 2000);
    } catch (e) {
      console.error('Failed to save config:', e);
      setSaveStatus('error');
    } finally {
      setIsSaving(false);
    }
  }, [localConfig, refreshConfig]);

  const handleResetScore = useCallback(async () => {
    setIsResetting(true);
    try {
      const endpoint = getConfig().score.apiEndpoint;
      console.log('Resetting score via:', endpoint);

      // Use { score: 0 } to set the score to zero
      // Add force: true after uploading updated score_api.php to bypass lock
      const response = await fetch(endpoint, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ score: 0 }),
      });

      console.log('Reset response status:', response.status);
      const data = await response.json();
      console.log('Reset response data:', data);

      if (response.ok && data.success !== false) {
        onResetScore();
      } else {
        console.error('Reset failed:', data);
        alert('Reset failed: ' + (data.error || JSON.stringify(data)));
      }
    } catch (e) {
      console.error('Failed to reset score:', e);
      alert('Failed to reset score: ' + (e as Error).message);
    } finally {
      setIsResetting(false);
    }
  }, [onResetScore]);

  // Spacebar shortcut to reset score
  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.code === 'Space' && !e.repeat) {
        e.preventDefault();
        handleResetScore();
      }
    };
    window.addEventListener('keydown', handleKeyDown);
    return () => window.removeEventListener('keydown', handleKeyDown);
  }, [handleResetScore]);

  const handleAddScore = useCallback(async () => {
    setIsAddingScore(true);
    try {
      const endpoint = getConfig().score.apiEndpoint;
      const response = await fetch(endpoint, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ add: 1 }),
      });

      if (response.ok) {
        onAddScore?.();
      }
    } catch (e) {
      console.error('Failed to add score:', e);
    } finally {
      setIsAddingScore(false);
    }
  }, [onAddScore]);

  if (!isExpanded) {
    return (
      <button
        onClick={() => setIsExpanded(true)}
        className="absolute top-4 left-4 z-50 bg-black/80 text-white px-3 py-1 rounded text-sm font-mono hover:bg-black/90 cursor-pointer"
      >
        Debug
      </button>
    );
  }

  return (
    <div className="absolute top-4 left-4 z-50 bg-black/90 text-white p-4 rounded-lg font-mono text-sm max-w-md max-h-[80vh] overflow-hidden flex flex-col">
      <div className="flex justify-between items-center mb-3">
        <h3 className="font-bold text-lg">Debug Panel</h3>
        <button
          onClick={() => setIsExpanded(false)}
          className="text-gray-400 hover:text-white cursor-pointer text-xl leading-none"
        >
          x
        </button>
      </div>

      {/* Score Control Section */}
      <div className="mb-4 p-3 bg-red-900/50 rounded">
        <h4 className="font-semibold mb-2">Score Control</h4>
        <div className="flex gap-2 mb-2">
          <button
            onClick={handleAddScore}
            disabled={isAddingScore}
            className="bg-green-600 hover:bg-green-700 disabled:bg-green-800 disabled:cursor-not-allowed px-4 py-2 rounded cursor-pointer flex-1"
          >
            {isAddingScore ? 'Adding...' : '+1 Eel'}
          </button>
          <button
            onClick={handleResetScore}
            disabled={isResetting}
            className="bg-red-600 hover:bg-red-700 disabled:bg-red-800 disabled:cursor-not-allowed px-4 py-2 rounded cursor-pointer flex-1"
          >
            {isResetting ? 'Resetting...' : 'Reset to 0'}
          </button>
        </div>
        <p className="text-xs text-gray-400">
          These actions affect the global score for all clients.
        </p>
      </div>

      {/* Config Editor Section */}
      <div className="flex-1 overflow-hidden flex flex-col">
        <h4 className="font-semibold mb-2">Config Editor</h4>
        <textarea
          value={localConfig}
          onChange={(e) => setLocalConfig(e.target.value)}
          className="flex-1 min-h-[200px] bg-gray-900 text-green-400 p-2 rounded font-mono text-xs resize-none overflow-auto"
          spellCheck={false}
        />
        <div className="flex gap-2 mt-2">
          <button
            onClick={handleSaveConfig}
            disabled={isSaving}
            className="bg-blue-600 hover:bg-blue-700 disabled:bg-blue-800 disabled:cursor-not-allowed px-4 py-2 rounded cursor-pointer flex-1"
          >
            {isSaving ? 'Saving...' : 'Save & Apply'}
          </button>
          <button
            onClick={() => setLocalConfig(JSON.stringify(config, null, 2))}
            className="bg-gray-600 hover:bg-gray-700 px-4 py-2 rounded cursor-pointer"
          >
            Reset
          </button>
        </div>
        {saveStatus === 'success' && (
          <p className="text-green-400 text-xs mt-1">Config saved successfully!</p>
        )}
        {saveStatus === 'error' && (
          <p className="text-red-400 text-xs mt-1">Failed to save config. Check JSON syntax.</p>
        )}
      </div>
    </div>
  );
}
