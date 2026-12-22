/**
 * Single-Source Mathematical WorldGeometry for Carrom Clash (#021).
 * Mirrored 1:1 with Unity C# `Emperor.CarromClash.Core.CarromWorldGeometry` & `CarromEngine`.
 * All art, hitboxes, baselines, pockets, and 3D world projections MUST derive strictly from this contract.
 */

export interface Vec2 {
  x: number;
  y: number;
}

export interface ScreenViewport {
  width: number;
  height: number;
  dpr: number;
  hudTopFraction: number;
  hudBottomFraction: number;
}

export interface CarromBaselineDef {
  seat: 0 | 1 | 2 | 3;
  name: "SOUTH" | "EAST" | "NORTH" | "WEST";
  axis: "HORIZONTAL" | "VERTICAL";
  fixedMicro: number;
  minMicro: number;
  maxMicro: number;
  endCircleRadiusMicro: number;
}

export interface CarromPocketDef {
  id: 0 | 1 | 2 | 3;
  name: "BOTTOM_LEFT" | "BOTTOM_RIGHT" | "TOP_RIGHT" | "TOP_LEFT";
  xMicro: number;
  yMicro: number;
  captureRadiusMicro: number;
  rimLipRadiusMicro: number;
}

export interface CarromRackSlot {
  id: number;
  kind: "queen" | "white" | "black";
  xMicro: number;
  yMicro: number;
  radiusMicro: number;
}

export const CARROM_WORLD_GEOMETRY = {
  MICRO_SCALE: 1_000_000,
  ICF_BOARD_MM: 740,
  UNITY_BOARD_OUTER_SPAN: 10.0,
  UNITY_PLAYFIELD_SPAN: 8.44,

  BOARD_HALF_MICRO: 500_000,
  BOARD_CENTER_MICRO: { x: 0, y: 0 } as const,
  BOARD_CENTER_MM: { x: 370, y: 370 } as const,

  PUCK_RADIUS_MICRO: 24_000,
  QUEEN_RADIUS_MICRO: 24_000,
  STRIKER_RADIUS_MICRO: 31_000,
  STRIKER_MASS_RATIO: 2.7,

  BASELINE_COORD_MICRO: 345_000,
  BASELINE_HALF_SPAN_MICRO: 285_000,
  BASELINE_END_CIRCLE_MICRO: 22_000,

  POCKET_OFFSET_MICRO: 456_000,
  POCKET_CAPTURE_RADIUS_MICRO: 44_000,
  POCKET_RIM_LIP_RADIUS_MICRO: 56_000,
  POCKET_DROP_DURATION_MS: 280,

  BASELINES: [
    {
      seat: 0,
      name: "SOUTH",
      axis: "HORIZONTAL",
      fixedMicro: -345_000,
      minMicro: -285_000,
      maxMicro: 285_000,
      endCircleRadiusMicro: 22_000,
    },
    {
      seat: 1,
      name: "EAST",
      axis: "VERTICAL",
      fixedMicro: 345_000,
      minMicro: -285_000,
      maxMicro: 285_000,
      endCircleRadiusMicro: 22_000,
    },
    {
      seat: 2,
      name: "NORTH",
      axis: "HORIZONTAL",
      fixedMicro: 345_000,
      minMicro: -285_000,
      maxMicro: 285_000,
      endCircleRadiusMicro: 22_000,
    },
    {
      seat: 3,
      name: "WEST",
      axis: "VERTICAL",
      fixedMicro: -345_000,
      minMicro: -285_000,
      maxMicro: 285_000,
      endCircleRadiusMicro: 22_000,
    },
  ] as readonly CarromBaselineDef[],

  POCKETS: [
    {
      id: 0,
      name: "BOTTOM_LEFT",
      xMicro: -456_000,
      yMicro: -456_000,
      captureRadiusMicro: 44_000,
      rimLipRadiusMicro: 56_000,
    },
    {
      id: 1,
      name: "BOTTOM_RIGHT",
      xMicro: 456_000,
      yMicro: -456_000,
      captureRadiusMicro: 44_000,
      rimLipRadiusMicro: 56_000,
    },
    {
      id: 2,
      name: "TOP_RIGHT",
      xMicro: 456_000,
      yMicro: 456_000,
      captureRadiusMicro: 44_000,
      rimLipRadiusMicro: 56_000,
    },
    {
      id: 3,
      name: "TOP_LEFT",
      xMicro: -456_000,
      yMicro: 456_000,
      captureRadiusMicro: 44_000,
      rimLipRadiusMicro: 56_000,
    },
  ] as readonly CarromPocketDef[],
} as const;

const COS12 = [
  1_000_000, 866_025, 500_000, 0, -500_000, -866_025,
  -1_000_000, -866_025, -500_000, 0, 500_000, 866_025,
] as const;

const SIN12 = [
  0, 500_000, 866_025, 1_000_000, 866_025, 500_000,
  0, -500_000, -866_025, -1_000_000, -866_025, -500_000,
] as const;

export function getCarromBaselineForSeat(seat: number, playerCount: 2 | 3 | 4): CarromBaselineDef {
  if (playerCount <= 2) {
    return seat % 2 === 0 ? CARROM_WORLD_GEOMETRY.BASELINES[0] : CARROM_WORLD_GEOMETRY.BASELINES[2];
  }
  return CARROM_WORLD_GEOMETRY.BASELINES[((seat % 4) + 4) % 4];
}

export function getCarromStrikerPositionMicro(
  seat: number,
  playerCount: 2 | 3 | 4,
  slideNormalizedMinus1To1: number,
): Vec2 {
  const clamped = Math.max(-1, Math.min(1, slideNormalizedMinus1To1));
  const baseline = getCarromBaselineForSeat(seat, playerCount);
  const offset = Math.round(clamped * CARROM_WORLD_GEOMETRY.BASELINE_HALF_SPAN_MICRO);
  if (baseline.axis === "HORIZONTAL") {
    return { x: offset, y: baseline.fixedMicro };
  }
  return { x: baseline.fixedMicro, y: offset };
}

export function generateCanonicalCarromRack(): CarromRackSlot[] {
  const slots: CarromRackSlot[] = [];
  const r = CARROM_WORLD_GEOMETRY.PUCK_RADIUS_MICRO;
  // Center Red Queen strictly at BOARD_CENTER (0, 0)
  slots.push({ id: 0, kind: "queen", xMicro: 0, yMicro: 0, radiusMicro: CARROM_WORLD_GEOMETRY.QUEEN_RADIUS_MICRO });

  const innerDist = r * 2 + 1200; // 49,200 micro-units (> 2*r = 48,000 => guaranteed zero overlap)
  let nextId = 1;
  for (let i = 0; i < 6; i++) {
    const idx = i * 2;
    const x = Math.round((innerDist * COS12[idx]) / CARROM_WORLD_GEOMETRY.MICRO_SCALE);
    const y = Math.round((innerDist * SIN12[idx]) / CARROM_WORLD_GEOMETRY.MICRO_SCALE);
    slots.push({ id: nextId++, kind: i % 2 === 0 ? "white" : "black", xMicro: x, yMicro: y, radiusMicro: r });
  }

  const outerVertexDist = innerDist * 2;
  const outerMidDist = Math.round((innerDist * 1_732_051) / CARROM_WORLD_GEOMETRY.MICRO_SCALE) + 1200;
  for (let i = 0; i < 12; i++) {
    const dist = i % 2 === 0 ? outerVertexDist : outerMidDist;
    const x = Math.round((dist * COS12[i]) / CARROM_WORLD_GEOMETRY.MICRO_SCALE);
    const y = Math.round((dist * SIN12[i]) / CARROM_WORLD_GEOMETRY.MICRO_SCALE);
    slots.push({ id: nextId++, kind: i % 2 === 0 ? "white" : "black", xMicro: x, yMicro: y, radiusMicro: r });
  }
  return slots;
}

export function microToIcfMm(xMicro: number, yMicro: number): Vec2 {
  const half = CARROM_WORLD_GEOMETRY.ICF_BOARD_MM / 2;
  return {
    x: half + (xMicro / CARROM_WORLD_GEOMETRY.MICRO_SCALE) * CARROM_WORLD_GEOMETRY.ICF_BOARD_MM,
    y: half + (yMicro / CARROM_WORLD_GEOMETRY.MICRO_SCALE) * CARROM_WORLD_GEOMETRY.ICF_BOARD_MM,
  };
}

export function microToUnityWorld(xMicro: number, yMicro: number): { x: number; y: number; z: number } {
  return {
    x: (xMicro / CARROM_WORLD_GEOMETRY.MICRO_SCALE) * CARROM_WORLD_GEOMETRY.UNITY_PLAYFIELD_SPAN,
    y: 0,
    z: (yMicro / CARROM_WORLD_GEOMETRY.MICRO_SCALE) * CARROM_WORLD_GEOMETRY.UNITY_PLAYFIELD_SPAN,
  };
}

/**
 * Center-anchored (0.5, 0.5) uniform world-to-screen transform for 2D/WebGL overlays & debug wireframes.
 */
export function carromWorldToScreen(xMicro: number, yMicro: number, vp: ScreenViewport): Vec2 {
  const usableTop = vp.height * vp.hudTopFraction;
  const usableBottom = vp.height * (1 - vp.hudBottomFraction);
  const availH = Math.max(1, usableBottom - usableTop);
  const availW = Math.max(1, vp.width * 0.94);
  const boardPx = Math.min(availW, availH);
  const playfieldPx = boardPx * (CARROM_WORLD_GEOMETRY.UNITY_PLAYFIELD_SPAN / CARROM_WORLD_GEOMETRY.UNITY_BOARD_OUTER_SPAN);
  const cx = vp.width * 0.5;
  const cy = usableTop + availH * 0.5;

  return {
    x: cx + (xMicro / CARROM_WORLD_GEOMETRY.MICRO_SCALE) * playfieldPx,
    y: cy - (yMicro / CARROM_WORLD_GEOMETRY.MICRO_SCALE) * playfieldPx,
  };
}
