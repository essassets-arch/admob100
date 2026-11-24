import { describe, expect, it } from "vitest";
import { adjustForQuietHours } from "./index.js";

describe("@emperor/core-notifications", () => {
  it("moves late-night reminders to 8:00 AM next morning", () => {
    const late = new Date(2026, 10, 24, 23, 30, 0);
    const shifted = adjustForQuietHours(late);
    expect(shifted.getDate()).toBe(25);
    expect(shifted.getHours()).toBe(8);
    expect(shifted.getMinutes()).toBe(0);
  });

  it("keeps daytime reminders untouched", () => {
    const noon = new Date(2026, 10, 24, 14, 15, 0);
    const shifted = adjustForQuietHours(noon);
    expect(shifted.getTime()).toBe(noon.getTime());
  });
});
