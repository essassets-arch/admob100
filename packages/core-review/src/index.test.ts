import { describe, expect, it } from "vitest";
import { shouldPromptForStoreReview } from "./index.js";

const DAY_MS = 24 * 60 * 60 * 1000;

describe("@emperor/core-review", () => {
  it("blocks prompt on fresh installs and unlocks after 3 days + 3 positive wins", () => {
    const install = 1_700_000_000_000;
    expect(
      shouldPromptForStoreReview({ installedAtMs: install, positiveWinCount: 3, lastPromptedAtMs: null }, install + DAY_MS)
    ).toBe(false);
    expect(
      shouldPromptForStoreReview({ installedAtMs: install, positiveWinCount: 3, lastPromptedAtMs: null }, install + 4 * DAY_MS)
    ).toBe(true);
    expect(
      shouldPromptForStoreReview(
        { installedAtMs: install, positiveWinCount: 10, lastPromptedAtMs: install + 4 * DAY_MS },
        install + 30 * DAY_MS
      )
    ).toBe(false);
  });
});
