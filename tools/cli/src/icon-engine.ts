import { MOTIFS_PART_1 } from "./icon-motifs-1.js";
import { MOTIFS_PART_2 } from "./icon-motifs-2.js";
import type { AppManifest } from "./types.js";

const ALL_MOTIFS = { ...MOTIFS_PART_1, ...MOTIFS_PART_2 };

function hexLuminance(hex: string): number {
  const clean = hex.replace("#", "");
  const r = parseInt(clean.slice(0, 2), 16) / 255;
  const g = parseInt(clean.slice(2, 4), 16) / 255;
  const b = parseInt(clean.slice(4, 6), 16) / 255;
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
}

function backgroundPattern(index: number, accent: string): string {
  const variant = index % 5;
  if (variant === 0) {
    return `<circle cx="820" cy="200" r="320" fill="${accent}" opacity="0.14"/>
            <circle cx="160" cy="860" r="260" fill="#FFFFFF" opacity="0.06"/>`;
  }
  if (variant === 1) {
    return `<path d="M0 780 Q512 620 1024 840 L1024 1024 L0 1024 Z" fill="#000000" opacity="0.18"/>
            <circle cx="220" cy="180" r="240" fill="${accent}" opacity="0.12"/>`;
  }
  if (variant === 2) {
    return `<polygon points="1024,0 1024,420 604,0" fill="${accent}" opacity="0.15"/>
            <polygon points="0,1024 420,1024 0,604" fill="#FFFFFF" opacity="0.07"/>`;
  }
  if (variant === 3) {
    return `<circle cx="512" cy="512" r="440" fill="none" stroke="#FFFFFF" stroke-width="4" opacity="0.1"/>
            <circle cx="512" cy="512" r="370" fill="none" stroke="${accent}" stroke-width="3" opacity="0.18"/>`;
  }
  return `<rect x="-80" y="680" width="1200" height="420" transform="rotate(-12 512 800)" fill="#000000" opacity="0.14"/>
          <circle cx="780" cy="240" r="210" fill="#FFFFFF" opacity="0.08"/>`;
}

export function renderAppIconSvg(app: AppManifest): string {
  const { primaryColor, secondaryColor, accentColor, iconMotif } = app.designIdentity;
  const renderer = ALL_MOTIFS[iconMotif];
  if (!renderer) {
    throw new Error(`Missing icon motif renderer for "${iconMotif}" (app ${app.id})`);
  }

  const isDarkBg = hexLuminance(primaryColor) < 0.42;
  const ink = isDarkBg ? "#F8FAFC" : "#0F172A";
  const soft = isDarkBg ? "rgba(255,255,255,0.14)" : "rgba(255,255,255,0.88)";
  const num = parseInt(app.id, 10);
  const gradId = `bg_${app.id}`;
  const shineId = `shine_${app.id}`;
  const shadowId = `shadow_${app.id}`;
  const angleX2 = num % 2 === 0 ? "100%" : "0%";

  return `<?xml version="1.0" encoding="UTF-8"?>
<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 1024 1024">
  <defs>
    <linearGradient id="${gradId}" x1="0%" y1="0%" x2="${angleX2}" y2="100%">
      <stop offset="0%" stop-color="${primaryColor}"/>
      <stop offset="100%" stop-color="${secondaryColor}"/>
    </linearGradient>
    <linearGradient id="${shineId}" x1="0%" y1="0%" x2="0%" y2="100%">
      <stop offset="0%" stop-color="#FFFFFF" stop-opacity="0.22"/>
      <stop offset="42%" stop-color="#FFFFFF" stop-opacity="0.02"/>
      <stop offset="100%" stop-color="#000000" stop-opacity="0.14"/>
    </linearGradient>
    <filter id="${shadowId}" x="-10%" y="-10%" width="120%" height="120%">
      <feDropShadow dx="0" dy="18" stdDeviation="18" flood-color="#000000" flood-opacity="0.28"/>
    </filter>
    <clipPath id="squircle_${app.id}">
      <rect x="0" y="0" width="1024" height="1024" rx="224" ry="224"/>
    </clipPath>
  </defs>

  <g clip-path="url(#squircle_${app.id})">
    <rect x="0" y="0" width="1024" height="1024" fill="url(#${gradId})"/>
    ${backgroundPattern(num, accentColor)}
    <rect x="0" y="0" width="1024" height="1024" fill="url(#${shineId})"/>
    <rect x="20" y="20" width="984" height="984" rx="206" ry="206" fill="none" stroke="#FFFFFF" stroke-opacity="0.16" stroke-width="6"/>
    <g filter="url(#${shadowId})">
      ${renderer(accentColor, ink, soft)}
    </g>
  </g>
</svg>
`;
}

export function listRegisteredMotifs(): string[] {
  return Object.keys(ALL_MOTIFS);
}
