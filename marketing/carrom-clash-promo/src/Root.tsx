import React from "react";
import { Composition } from "remotion";
import { CaptionStyleLookbook, LookbookSampleProps } from "./CaptionStyleLookbook";
import { CarromPromoComposition, PromoCompositionProps } from "./CarromPromoComposition";
import { CarromThumbnail16x9 } from "./CarromThumbnail16x9";
import { CarromTrailer16x9, Trailer16x9Props } from "./CarromTrailer16x9";
import { CarromTrailer9x16, Trailer9x16Props } from "./CarromTrailer9x16";
import { CarromMarketingAd9x16, CarromMarketingAd9x16Props } from "./CarromMarketingAd9x16";
import { UgcCaptionLookbook, UgcLookbookProps } from "./UgcCaptionLookbook";

export const RemotionRoot: React.FC = () => {
  return (
    <>
      <Composition
        id="CarromPromo"
        component={CarromPromoComposition as React.FC<any>}
        durationInFrames={1435}
        fps={60}
        width={1080}
        height={1920}
        defaultProps={{} as PromoCompositionProps}
        calculateMetadata={({ props }) => {
          const typedProps = props as unknown as PromoCompositionProps;
          const fps = 60;
          return {
            durationInFrames: Math.max(1200, Math.round((typedProps.totalDurationSec || 23.92) * fps)),
            fps,
            width: 1080,
            height: 1920,
          };
        }}
      />
      <Composition
        id="CarromTrailer16x9"
        component={CarromTrailer16x9 as React.FC<any>}
        durationInFrames={3120}
        fps={60}
        width={1920}
        height={1080}
        defaultProps={{ audioMixFile: "audio/carrom_trailer_16x9_mix.wav" } as Trailer16x9Props}
      />
      <Composition
        id="CarromTrailer9x16"
        component={CarromTrailer9x16 as React.FC<any>}
        durationInFrames={3120}
        fps={60}
        width={1080}
        height={1920}
        defaultProps={{ audioMixFile: "audio/carrom_trailer_16x9_mix.wav" } as Trailer9x16Props}
      />
      <Composition
        id="CarromMarketingAd9x16"
        component={CarromMarketingAd9x16 as React.FC<any>}
        durationInFrames={1320}
        fps={60}
        width={1080}
        height={1920}
        defaultProps={{
          totalDurationSec: 22.0,
          audioMixFile: "audio/ugc_music_and_sfx.wav",
          captionStyle: "highlight-box",
          beats: [],
        } as CarromMarketingAd9x16Props}
      />
      <Composition
        id="UgcCaptionLookbook"
        component={UgcCaptionLookbook as React.FC<any>}
        durationInFrames={1}
        fps={60}
        width={1920}
        height={1080}
        defaultProps={{ beats: [] } as UgcLookbookProps}
      />
      <Composition
        id="CarromThumbnail16x9"
        component={CarromThumbnail16x9}
        durationInFrames={1}
        fps={60}
        width={1280}
        height={720}
      />
      <Composition
        id="CaptionLookbook"
        component={CaptionStyleLookbook as React.FC<any>}
        durationInFrames={1}
        fps={60}
        width={1920}
        height={1080}
        defaultProps={{} as LookbookSampleProps}
      />
    </>
  );
};
