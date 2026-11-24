import React from "react";
import Svg, { Circle, Line, Path, Polygon, Rect } from "react-native-svg";

export const PlayIcon: React.FC<{ color: string; size?: number }> = ({ color, size = 18 }) => (
  <Svg width={size} height={size} viewBox="0 0 24 24" fill="none">
    <Polygon points="6,4 20,12 6,20" fill={color} />
  </Svg>
);

export const PauseIcon: React.FC<{ color: string; size?: number }> = ({ color, size = 18 }) => (
  <Svg width={size} height={size} viewBox="0 0 24 24" fill="none">
    <Rect x="5.5" y="4" width="4.8" height="16" rx="1.4" fill={color} />
    <Rect x="13.7" y="4" width="4.8" height="16" rx="1.4" fill={color} />
  </Svg>
);

export const RewindIcon: React.FC<{ color: string; size?: number }> = ({ color, size = 18 }) => (
  <Svg width={size} height={size} viewBox="0 0 24 24" fill="none">
    <Rect x="4" y="5" width="2.6" height="14" rx="1" fill={color} />
    <Polygon points="19,5 8.5,12 19,19" fill={color} />
  </Svg>
);

export const MirrorHIcon: React.FC<{ color: string; size?: number }> = ({ color, size = 18 }) => (
  <Svg width={size} height={size} viewBox="0 0 24 24" fill="none">
    <Line x1="12" y1="3" x2="12" y2="21" stroke={color} strokeWidth={1.8} strokeDasharray="3 2" />
    <Polygon points="9,7 3,12 9,17" fill={color} />
    <Polygon points="15,7 21,12 15,17" stroke={color} strokeWidth={1.8} fill="none" />
  </Svg>
);

export const MirrorVIcon: React.FC<{ color: string; size?: number }> = ({ color, size = 18 }) => (
  <Svg width={size} height={size} viewBox="0 0 24 24" fill="none">
    <Line x1="3" y1="12" x2="21" y2="12" stroke={color} strokeWidth={1.8} strokeDasharray="3 2" />
    <Polygon points="7,9 12,3 17,9" fill={color} />
    <Polygon points="7,15 12,21 17,15" stroke={color} strokeWidth={1.8} fill="none" />
  </Svg>
);

export const CameraLensIcon: React.FC<{ color: string; size?: number }> = ({ color, size = 18 }) => (
  <Svg width={size} height={size} viewBox="0 0 24 24" fill="none">
    <Rect x="2.5" y="6" width="14" height="12" rx="2.5" stroke={color} strokeWidth={2} />
    <Polygon points="16.5,10 21.5,7.2 21.5,16.8 16.5,14" stroke={color} strokeWidth={1.8} strokeLinejoin="round" />
    <Circle cx="9.5" cy="12" r="2.2" fill={color} />
  </Svg>
);

export const SoundIcon: React.FC<{ enabled: boolean; color: string; size?: number }> = ({
  enabled,
  color,
  size = 18
}) => (
  <Svg width={size} height={size} viewBox="0 0 24 24" fill="none">
    <Path
      d="M11 5L6 9H3V15H6L11 19V5Z"
      stroke={color}
      strokeWidth={2}
      strokeLinecap="round"
      strokeLinejoin="round"
      fill={enabled ? color : "none"}
      fillOpacity={enabled ? 0.2 : 0}
    />
    {enabled ? (
      <>
        <Path d="M15.5 8.5C16.8 9.8 16.8 14.2 15.5 15.5" stroke={color} strokeWidth={2} strokeLinecap="round" />
        <Path d="M18.5 5.8C21.2 8.8 21.2 15.2 18.5 18.2" stroke={color} strokeWidth={2} strokeLinecap="round" />
      </>
    ) : (
      <>
        <Line x1="16" y1="9" x2="21" y2="15" stroke={color} strokeWidth={2.2} strokeLinecap="round" />
        <Line x1="21" y1="9" x2="16" y2="15" stroke={color} strokeWidth={2.2} strokeLinecap="round" />
      </>
    )}
  </Svg>
);

export const SettingsIcon: React.FC<{ color: string; size?: number }> = ({ color, size = 18 }) => (
  <Svg width={size} height={size} viewBox="0 0 24 24" fill="none">
    <Circle cx="12" cy="12" r="3.2" stroke={color} strokeWidth={2} />
    <Path
      d="M19.4 15a1.7 1.7 0 0 0 .3 1.8l.1.1a2 2 0 1 1-2.8 2.8l-.1-.1a1.7 1.7 0 0 0-1.8-.3 1.7 1.7 0 0 0-1 1.5V21a2 2 0 1 1-4 0v-.1a1.7 1.7 0 0 0-1-1.5 1.7 1.7 0 0 0-1.8.3l-.1.1a2 2 0 1 1-2.8-2.8l.1-.1a1.7 1.7 0 0 0 .3-1.8 1.7 1.7 0 0 0-1.5-1H3a2 2 0 1 1 0-4h.1a1.7 1.7 0 0 0 1.5-1 1.7 1.7 0 0 0-.3-1.8l-.1-.1a2 2 0 1 1 2.8-2.8l.1.1a1.7 1.7 0 0 0 1.8.3h.1a1.7 1.7 0 0 0 1-1.5V3a2 2 0 1 1 4 0v.1a1.7 1.7 0 0 0 1 1.5 1.7 1.7 0 0 0 1.8-.3l.1-.1a2 2 0 1 1 2.8 2.8l-.1.1a1.7 1.7 0 0 0-.3 1.8v.1a1.7 1.7 0 0 0 1.5 1H21a2 2 0 1 1 0 4h-.1a1.7 1.7 0 0 0-1.5 1Z"
      stroke={color}
      strokeWidth={1.8}
      strokeLinecap="round"
      strokeLinejoin="round"
    />
  </Svg>
);

export const EditPenIcon: React.FC<{ color: string; size?: number }> = ({ color, size = 16 }) => (
  <Svg width={size} height={size} viewBox="0 0 24 24" fill="none">
    <Path
      d="M16.5 3.5L20.5 7.5L8 20H4V16L16.5 3.5Z"
      stroke={color}
      strokeWidth={2}
      strokeLinejoin="round"
    />
  </Svg>
);

export const PlusIcon: React.FC<{ color: string; size?: number }> = ({ color, size = 16 }) => (
  <Svg width={size} height={size} viewBox="0 0 24 24" fill="none">
    <Line x1="12" y1="5" x2="12" y2="19" stroke={color} strokeWidth={2.4} strokeLinecap="round" />
    <Line x1="5" y1="12" x2="19" y2="12" stroke={color} strokeWidth={2.4} strokeLinecap="round" />
  </Svg>
);

export const ImportFileIcon: React.FC<{ color: string; size?: number }> = ({ color, size = 16 }) => (
  <Svg width={size} height={size} viewBox="0 0 24 24" fill="none">
    <Path
      d="M14 3H7C5.9 3 5 3.9 5 5V19C5 20.1 5.9 21 7 21H17C18.1 21 19 20.1 19 19V8L14 3Z"
      stroke={color}
      strokeWidth={1.9}
      strokeLinejoin="round"
    />
    <Path d="M12 16V10M9.5 12.5L12 10L14.5 12.5" stroke={color} strokeWidth={1.9} strokeLinecap="round" strokeLinejoin="round" />
  </Svg>
);

export const ClapperIcon: React.FC<{ color: string; size?: number }> = ({ color, size = 18 }) => (
  <Svg width={size} height={size} viewBox="0 0 24 24" fill="none">
    <Rect x="3" y="9" width="18" height="11" rx="2" stroke={color} strokeWidth={2} />
    <Path d="M3 9L5.5 4.5H19.5L21 9" stroke={color} strokeWidth={2} strokeLinejoin="round" />
    <Line x1="8" y1="4.5" x2="10" y2="9" stroke={color} strokeWidth={1.8} />
    <Line x1="14" y1="4.5" x2="16" y2="9" stroke={color} strokeWidth={1.8} />
  </Svg>
);

export const SearchIcon: React.FC<{ color: string; size?: number }> = ({ color, size = 16 }) => (
  <Svg width={size} height={size} viewBox="0 0 24 24" fill="none">
    <Circle cx="11" cy="11" r="6.8" stroke={color} strokeWidth={2} />
    <Line x1="16.2" y1="16.2" x2="20.5" y2="20.5" stroke={color} strokeWidth={2.2} strokeLinecap="round" />
  </Svg>
);

export const ScriptsTabIcon: React.FC<{ color: string; size?: number }> = ({ color, size = 20 }) => (
  <Svg width={size} height={size} viewBox="0 0 24 24" fill="none">
    <Rect x="4.5" y="3.5" width="15" height="17" rx="2.5" stroke={color} strokeWidth={2} />
    <Line x1="8.5" y1="8.5" x2="15.5" y2="8.5" stroke={color} strokeWidth={2} strokeLinecap="round" />
    <Line x1="8.5" y1="12.5" x2="15.5" y2="12.5" stroke={color} strokeWidth={2} strokeLinecap="round" />
    <Line x1="8.5" y1="16.5" x2="12.5" y2="16.5" stroke={color} strokeWidth={2} strokeLinecap="round" />
  </Svg>
);
