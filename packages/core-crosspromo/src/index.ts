export interface CrossPromoAppEntry {
  id: string;
  slug: string;
  name: string;
  shortName: string;
  category: string;
  tagline: string;
  iconUrl: string;
  playStoreUrl: string;
  appStoreUrl: string;
  landingPageUrl: string;
}

export interface PortfolioFeed {
  generatedAt: string;
  studio: string;
  domain: string;
  remoteConfig: {
    defaultInterstitialCooldownSec: number;
    defaultAppOpenCooldownSec: number;
    crossPromoEnabled: boolean;
  };
  liveCount: number;
  apps: CrossPromoAppEntry[];
}

export const DEFAULT_FEED_URL = "https://emperorsmartsolutions.com/portfolio/feed.json";

/**
 * Selects sibling Emperor Smart Solutions apps to recommend inside an app,
 * always excluding the current app and prioritizing matching-category siblings first.
 */
export function selectCrossPromoRecommendations(params: {
  feed: PortfolioFeed;
  currentAppSlug: string;
  currentCategory: string;
  limit?: number;
}): CrossPromoAppEntry[] {
  if (!params.feed.remoteConfig.crossPromoEnabled) return [];
  const limit = params.limit ?? 6;
  const others = params.feed.apps.filter((a) => a.slug !== params.currentAppSlug);
  const sameCat = others.filter((a) => a.category === params.currentCategory);
  const otherCat = others.filter((a) => a.category !== params.currentCategory);
  return [...sameCat, ...otherCat].slice(0, limit);
}

export async function fetchPortfolioFeedSafe(
  feedUrl = DEFAULT_FEED_URL,
  fallbackCache: PortfolioFeed | null = null
): Promise<PortfolioFeed | null> {
  try {
    const res = await fetch(feedUrl);
    if (!res.ok) return fallbackCache;
    return (await res.json()) as PortfolioFeed;
  } catch {
    return fallbackCache;
  }
}
