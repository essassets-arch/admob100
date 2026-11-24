import { describe, expect, it } from "vitest";
import { selectCrossPromoRecommendations, type PortfolioFeed } from "./index.js";

const mockFeed: PortfolioFeed = {
  generatedAt: "2026-11-24T00:00:00Z",
  studio: "Emperor Smart Solutions",
  domain: "emperorsmartsolutions.com",
  remoteConfig: {
    defaultInterstitialCooldownSec: 150,
    defaultAppOpenCooldownSec: 300,
    crossPromoEnabled: true
  },
  liveCount: 3,
  apps: [
    {
      id: "001",
      slug: "nonogram-studio-offline",
      name: "Nonogram Studio Offline",
      shortName: "Nonogram",
      category: "Brain, IQ & Logic Games",
      tagline: "Picross",
      iconUrl: "",
      playStoreUrl: "",
      appStoreUrl: "",
      landingPageUrl: ""
    },
    {
      id: "031",
      slug: "loan-mortgage-emi-pro",
      name: "Loan, Mortgage & EMI Pro",
      shortName: "Loan & EMI",
      category: "Personal Finance & Calculators",
      tagline: "Loan",
      iconUrl: "",
      playStoreUrl: "",
      appStoreUrl: "",
      landingPageUrl: ""
    },
    {
      id: "003",
      slug: "calcudoku-kenken-master",
      name: "Calcudoku / KenKen Master",
      shortName: "Calcudoku",
      category: "Brain, IQ & Logic Games",
      tagline: "Math logic",
      iconUrl: "",
      playStoreUrl: "",
      appStoreUrl: "",
      landingPageUrl: ""
    }
  ]
};

describe("@emperor/core-crosspromo", () => {
  it("excludes the current app and prioritizes same-category siblings first", () => {
    const recs = selectCrossPromoRecommendations({
      feed: mockFeed,
      currentAppSlug: "nonogram-studio-offline",
      currentCategory: "Brain, IQ & Logic Games",
      limit: 5
    });
    expect(recs.map((r) => r.id)).toEqual(["003", "031"]);
  });
});
