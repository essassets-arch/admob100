import { useEffect, useState } from "react";

/**
 * Lightweight ticking clock hook so "Last Active", live match timers,
 * and header clock update smoothly every second in real time.
 */
export function useLiveClock(intervalMs = 1000): number {
  const [nowMs, setNowMs] = useState(() => Date.now());
  useEffect(() => {
    const id = window.setInterval(() => setNowMs(Date.now()), intervalMs);
    return () => window.clearInterval(id);
  }, [intervalMs]);
  return nowMs;
}
