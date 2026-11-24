import type { MotifRenderer } from "./icon-motifs-1.js";

// Bespoke vector icon emblems for Apps 051 - 100 (drawn in 0..1024 coordinate space)
export const MOTIFS_PART_2: Record<string, MotifRenderer> = {
  "shift-wheel": (a, ink, soft) => `
    <circle cx="512" cy="512" r="276" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <path d="M512 236 A276 276 0 0 1 752 650 L512 512 Z" fill="${a}" opacity="0.85"/>
    <path d="M512 512 L752 650 A276 276 0 0 1 272 650 Z" fill="${ink}" opacity="0.35"/>
    <circle cx="512" cy="512" r="108" fill="${soft}" stroke="${ink}" stroke-width="24"/>
    <circle cx="512" cy="512" r="40" fill="${a}"/>
  `,
  "pomodoro-rain": (a, ink, soft) => `
    <circle cx="512" cy="540" r="244" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <path d="M512 296 A244 244 0 1 1 284 630" fill="none" stroke="${a}" stroke-width="34" stroke-linecap="round"/>
    <path d="M512 396 C512 396 420 508 420 572 C420 624 460 664 512 664 C564 664 604 624 604 572 C604 508 512 396 512 396 Z" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <rect x="444" y="218" width="136" height="44" rx="22" fill="${ink}"/>
  `,
  "habit-heatmap": (a, ink, soft) => `
    <rect x="236" y="236" width="118" height="118" rx="26" fill="${a}" opacity="0.3"/>
    <rect x="382" y="236" width="118" height="118" rx="26" fill="${a}" opacity="0.65"/>
    <rect x="528" y="236" width="118" height="118" rx="26" fill="${a}"/>
    <rect x="674" y="236" width="118" height="118" rx="26" fill="${a}" opacity="0.45"/>
    <rect x="236" y="382" width="118" height="118" rx="26" fill="${a}"/>
    <rect x="382" y="382" width="118" height="118" rx="26" fill="${a}"/>
    <rect x="528" y="382" width="118" height="118" rx="26" fill="${soft}" stroke="${ink}" stroke-width="18"/>
    <rect x="674" y="382" width="118" height="118" rx="26" fill="${a}"/>
    <rect x="236" y="528" width="118" height="118" rx="26" fill="${a}" opacity="0.7"/>
    <rect x="382" y="528" width="118" height="118" rx="26" fill="${a}"/>
    <rect x="528" y="528" width="118" height="118" rx="26" fill="${a}"/>
    <rect x="674" y="528" width="118" height="118" rx="26" fill="${a}" opacity="0.85"/>
    <rect x="236" y="674" width="118" height="118" rx="26" fill="${soft}" stroke="${ink}" stroke-width="18"/>
    <rect x="382" y="674" width="118" height="118" rx="26" fill="${a}" opacity="0.5"/>
    <rect x="528" y="674" width="118" height="118" rx="26" fill="${a}"/>
    <rect x="674" y="674" width="118" height="118" rx="26" fill="${ink}"/>
  `,
  "day-radial": (a, ink, soft) => `
    <circle cx="512" cy="512" r="284" fill="${soft}" stroke="${ink}" stroke-width="26"/>
    <path d="M512 512 L512 228 A284 284 0 0 1 796 512 Z" fill="${a}"/>
    <path d="M512 512 L796 512 A284 284 0 0 1 512 796 Z" fill="${ink}" opacity="0.22"/>
    <circle cx="512" cy="512" r="136" fill="${soft}" stroke="${ink}" stroke-width="22"/>
    <path d="M512 430 V512 L572 552" fill="none" stroke="${ink}" stroke-width="26" stroke-linecap="round"/>
  `,
  "hourglass-bar": (a, ink, soft) => `
    <rect x="300" y="216" width="424" height="52" rx="26" fill="${ink}"/>
    <rect x="300" y="756" width="424" height="52" rx="26" fill="${ink}"/>
    <path d="M352 268 H672 C672 412 560 472 512 512 C560 552 672 612 672 756 H352 C352 612 464 552 512 512 C464 472 352 412 352 268 Z" fill="${soft}" stroke="${ink}" stroke-width="26" stroke-linejoin="round"/>
    <path d="M408 336 H616 C600 404 544 446 512 472 C480 446 424 404 408 336 Z" fill="${a}"/>
    <path d="M412 732 H612 L512 616 Z" fill="${a}"/>
  `,
  "balance-scales": (a, ink, soft) => `
    <line x1="512" y1="244" x2="512" y2="740" stroke="${ink}" stroke-width="30" stroke-linecap="round"/>
    <rect x="356" y="728" width="312" height="56" rx="28" fill="${ink}"/>
    <line x1="256" y1="356" x2="768" y2="296" stroke="${ink}" stroke-width="28" stroke-linecap="round"/>
    <path d="M276 356 L216 544 H376 L316 356" fill="none" stroke="${ink}" stroke-width="20"/>
    <path d="M204 544 A92 92 0 0 0 388 544 Z" fill="${soft}" stroke="${ink}" stroke-width="22"/>
    <path d="M748 296 L688 484 H848 L788 296" fill="none" stroke="${ink}" stroke-width="20"/>
    <path d="M676 484 A92 92 0 0 0 860 484 Z" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <circle cx="512" cy="326" r="42" fill="${a}" stroke="${ink}" stroke-width="20"/>
  `,
  "packing-check": (a, ink, soft) => `
    <path d="M412 320 V252 C412 224 436 204 464 204 H560 C588 204 612 224 612 252 V320" fill="none" stroke="${ink}" stroke-width="28"/>
    <rect x="248" y="320" width="528" height="476" rx="64" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <path d="M364 468 L412 516 L496 424" fill="none" stroke="${a}" stroke-width="32" stroke-linecap="round" stroke-linejoin="round"/>
    <line x1="544" y1="472" x2="672" y2="472" stroke="${ink}" stroke-width="28" stroke-linecap="round"/>
    <path d="M364 620 L412 668 L496 576" fill="none" stroke="${a}" stroke-width="32" stroke-linecap="round" stroke-linejoin="round"/>
    <line x1="544" y1="624" x2="672" y2="624" stroke="${ink}" stroke-width="28" stroke-linecap="round"/>
  `,
  "stopwatch-bill": (a, ink, soft) => `
    <rect x="436" y="204" width="152" height="52" rx="26" fill="${ink}"/>
    <circle cx="512" cy="548" r="264" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <path d="M512 372 V548 L644 480" fill="none" stroke="${a}" stroke-width="34" stroke-linecap="round" stroke-linejoin="round"/>
    <circle cx="512" cy="548" r="36" fill="${ink}"/>
    <circle cx="716" cy="708" r="88" fill="${a}" stroke="${ink}" stroke-width="22"/>
  `,
  "pantry-leaf": (a, ink, soft) => `
    <path d="M268 468 H756 L704 756 C698 784 674 804 644 804 H380 C350 804 326 784 320 756 Z" fill="${soft}" stroke="${ink}" stroke-width="28" stroke-linejoin="round"/>
    <path d="M380 468 L456 260 M644 468 L568 260" stroke="${ink}" stroke-width="28" stroke-linecap="round"/>
    <path d="M512 696 C432 696 404 596 488 536 C560 484 624 532 588 616 C568 664 544 696 512 696 Z" fill="${a}" stroke="${ink}" stroke-width="20"/>
  `,
  "detox-lotus": (a, ink, soft) => `
    <circle cx="512" cy="512" r="276" fill="${soft}" stroke="${ink}" stroke-width="24" opacity="0.85"/>
    <path d="M368 376 A200 200 0 1 0 656 376" fill="none" stroke="${ink}" stroke-width="44" stroke-linecap="round"/>
    <line x1="512" y1="264" x2="512" y2="480" stroke="${a}" stroke-width="44" stroke-linecap="round"/>
    <circle cx="512" cy="560" r="44" fill="${a}"/>
  `,
  "hiit-bolt": (a, ink, soft) => `
    <circle cx="512" cy="512" r="286" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <path d="M512 226 A286 286 0 0 1 798 512" fill="none" stroke="${a}" stroke-width="40" stroke-linecap="round"/>
    <polygon points="548,296 388,536 508,536 472,728 636,488 516,488" fill="${a}" stroke="${ink}" stroke-width="22" stroke-linejoin="round"/>
  `,
  "barbell-plate": (a, ink, soft) => `
    <line x1="184" y1="512" x2="840" y2="512" stroke="${ink}" stroke-width="38" stroke-linecap="round"/>
    <rect x="244" y="340" width="78" height="344" rx="28" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <rect x="336" y="388" width="64" height="248" rx="24" fill="${soft}" stroke="${ink}" stroke-width="22"/>
    <rect x="624" y="388" width="64" height="248" rx="24" fill="${soft}" stroke="${ink}" stroke-width="22"/>
    <rect x="702" y="340" width="78" height="344" rx="28" fill="${a}" stroke="${ink}" stroke-width="22"/>
  `,
  "moon-drop": (a, ink, soft) => `
    <path d="M636 276 C476 268 336 392 336 544 C336 692 456 792 608 776 C512 732 472 628 492 520 C510 420 568 336 636 276 Z" fill="${soft}" stroke="${ink}" stroke-width="26" stroke-linejoin="round"/>
    <path d="M644 432 C644 432 572 528 572 584 C572 628 604 660 644 660 C684 660 716 628 716 584 C716 528 644 432 644 432 Z" fill="${a}" stroke="${ink}" stroke-width="22"/>
  `,
  "fasting-arc": (a, ink, soft) => `
    <circle cx="512" cy="512" r="260" fill="none" stroke="${soft}" stroke-width="64"/>
    <path d="M512 252 A260 260 0 1 1 284 636" fill="none" stroke="${a}" stroke-width="64" stroke-linecap="round"/>
    <circle cx="512" cy="252" r="32" fill="${ink}"/>
    <circle cx="284" cy="636" r="32" fill="${ink}"/>
    <path d="M512 396 V512 L592 556" fill="none" stroke="${ink}" stroke-width="32" stroke-linecap="round" stroke-linejoin="round"/>
  `,
  "breath-rings": (a, ink, soft) => `
    <circle cx="512" cy="512" r="300" fill="${soft}" opacity="0.35"/>
    <circle cx="512" cy="512" r="228" fill="none" stroke="${ink}" stroke-width="24" opacity="0.7"/>
    <circle cx="512" cy="512" r="154" fill="none" stroke="${a}" stroke-width="28"/>
    <circle cx="512" cy="512" r="76" fill="${a}"/>
  `,
  "pill-clock": (a, ink, soft) => `
    <g transform="rotate(-40 512 512)">
      <rect x="372" y="216" width="280" height="592" rx="140" fill="${soft}" stroke="${ink}" stroke-width="28"/>
      <path d="M372 512 H652 V668 C652 745 589 808 512 808 C435 808 372 745 372 668 Z" fill="${a}"/>
      <line x1="372" y1="512" x2="652" y2="512" stroke="${ink}" stroke-width="28"/>
    </g>
    <circle cx="688" cy="688" r="100" fill="${soft}" stroke="${ink}" stroke-width="24"/>
    <path d="M688 632 V688 H736" fill="none" stroke="${a}" stroke-width="24" stroke-linecap="round"/>
  `,
  "water-caffeine": (a, ink, soft) => `
    <path d="M388 260 C388 260 248 452 248 564 C248 648 310 712 388 712 C466 712 528 648 528 564 C528 452 388 260 388 260 Z" fill="${soft}" stroke="${ink}" stroke-width="26"/>
    <ellipse cx="660" cy="560" rx="120" ry="158" transform="rotate(24 660 560)" fill="${a}" stroke="${ink}" stroke-width="26"/>
    <path d="M712 420 C650 510 676 610 608 700" fill="none" stroke="${ink}" stroke-width="24" stroke-linecap="round"/>
  `,
  "macro-rings": (a, ink, soft) => `
    <circle cx="512" cy="512" r="272" fill="none" stroke="${soft}" stroke-width="48"/>
    <circle cx="512" cy="512" r="272" fill="none" stroke="${a}" stroke-width="48" stroke-dasharray="1150 600" stroke-linecap="round" transform="rotate(-90 512 512)"/>
    <circle cx="512" cy="512" r="196" fill="none" stroke="${ink}" stroke-width="44" stroke-dasharray="840 400" stroke-linecap="round" transform="rotate(-40 512 512)"/>
    <circle cx="512" cy="512" r="122" fill="none" stroke="#F59E0B" stroke-width="40" stroke-dasharray="520 300" stroke-linecap="round" transform="rotate(20 512 512)"/>
  `,
  "headache-wave": (a, ink, soft) => `
    <circle cx="512" cy="512" r="280" fill="${soft}" stroke="${ink}" stroke-width="24"/>
    <path d="M276 512 C340 412 420 412 480 512 C540 612 620 612 748 512" fill="none" stroke="${a}" stroke-width="36" stroke-linecap="round"/>
    <path d="M512 316 V416 M462 366 H562" stroke="${ink}" stroke-width="28" stroke-linecap="round"/>
  `,
  "eye-20": (a, ink, soft) => `
    <path d="M196 512 C284 352 400 296 512 296 C624 296 740 352 828 512 C740 672 624 728 512 728 C400 728 284 672 196 512 Z" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <circle cx="512" cy="512" r="140" fill="${a}" stroke="${ink}" stroke-width="24"/>
    <circle cx="512" cy="512" r="56" fill="${ink}"/>
    <circle cx="548" cy="472" r="22" fill="#FFFFFF"/>
  `,
  "flashcards-stack": (a, ink, soft) => `
    <rect x="236" y="344" width="468" height="340" rx="44" transform="rotate(-10 470 514)" fill="${a}" stroke="${ink}" stroke-width="24"/>
    <rect x="316" y="328" width="468" height="340" rx="44" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <line x1="392" y1="448" x2="708" y2="448" stroke="${ink}" stroke-width="28" stroke-linecap="round"/>
    <line x1="392" y1="532" x2="620" y2="532" stroke="${ink}" stroke-width="24" stroke-linecap="round" opacity="0.65"/>
    <circle cx="716" cy="612" r="76" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <path d="M684 612 L708 636 L754 584" fill="none" stroke="${ink}" stroke-width="24" stroke-linecap="round" stroke-linejoin="round"/>
  `,
  "tuner-fork": (a, ink, soft) => `
    <path d="M396 228 V492 C396 560 448 612 512 612 C576 612 628 560 628 492 V228" fill="none" stroke="${ink}" stroke-width="40" stroke-linecap="round"/>
    <line x1="512" y1="612" x2="512" y2="800" stroke="${ink}" stroke-width="40" stroke-linecap="round"/>
    <path d="M276 340 C244 396 244 472 276 528 M748 340 C780 396 780 472 748 528" fill="none" stroke="${a}" stroke-width="28" stroke-linecap="round"/>
    <circle cx="512" cy="800" r="36" fill="${a}"/>
  `,
  "atom-hex": (a, ink, soft) => `
    <polygon points="512,216 764,362 764,662 512,808 260,662 260,362" fill="${soft}" stroke="${ink}" stroke-width="26" stroke-linejoin="round"/>
    <ellipse cx="512" cy="512" rx="220" ry="96" transform="rotate(30 512 512)" fill="none" stroke="${a}" stroke-width="22"/>
    <ellipse cx="512" cy="512" rx="220" ry="96" transform="rotate(-30 512 512)" fill="none" stroke="${ink}" stroke-width="22"/>
    <circle cx="512" cy="512" r="56" fill="${a}" stroke="${ink}" stroke-width="18"/>
  `,
  "mental-abacus": (a, ink, soft) => `
    <rect x="220" y="256" width="584" height="512" rx="52" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <line x1="220" y1="426" x2="804" y2="426" stroke="${ink}" stroke-width="22"/>
    <line x1="220" y1="596" x2="804" y2="596" stroke="${ink}" stroke-width="22"/>
    <circle cx="356" cy="340" r="50" fill="${a}" stroke="${ink}" stroke-width="18"/>
    <circle cx="468" cy="340" r="50" fill="${ink}"/>
    <circle cx="668" cy="512" r="50" fill="${a}" stroke="${ink}" stroke-width="18"/>
    <circle cx="556" cy="512" r="50" fill="${a}" stroke="${ink}" stroke-width="18"/>
    <circle cx="356" cy="682" r="50" fill="${ink}"/>
    <circle cx="668" cy="682" r="50" fill="${a}" stroke="${ink}" stroke-width="18"/>
  `,
  "grad-cap": (a, ink, soft) => `
    <polygon points="512,268 820,416 512,564 204,416" fill="${a}" stroke="${ink}" stroke-width="26" stroke-linejoin="round"/>
    <path d="M324 484 V652 C324 708 416 748 512 748 C608 748 700 708 700 652 V484" fill="${soft}" stroke="${ink}" stroke-width="26" stroke-linejoin="round"/>
    <line x1="768" y1="444" x2="768" y2="660" stroke="${a}" stroke-width="26" stroke-linecap="round"/>
    <circle cx="768" cy="676" r="34" fill="${ink}"/>
  `,
  "regex-brackets": (a, ink, soft) => `
    <rect x="212" y="264" width="600" height="496" rx="54" fill="${soft}" stroke="${ink}" stroke-width="26"/>
    <path d="M352 380 L284 512 L352 644" fill="none" stroke="${ink}" stroke-width="38" stroke-linecap="round" stroke-linejoin="round"/>
    <path d="M672 380 L740 512 L672 644" fill="none" stroke="${ink}" stroke-width="38" stroke-linecap="round" stroke-linejoin="round"/>
    <line x1="556" y1="364" x2="468" y2="660" stroke="${a}" stroke-width="38" stroke-linecap="round"/>
    <circle cx="424" cy="512" r="28" fill="${a}"/>
    <circle cx="600" cy="512" r="28" fill="${a}"/>
  `,
  "quote-book": (a, ink, soft) => `
    <rect x="260" y="216" width="504" height="592" rx="48" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <path d="M620 216 V408 L672 364 L724 408 V216 Z" fill="${a}" stroke="${ink}" stroke-width="20"/>
    <circle cx="420" cy="524" r="64" fill="${ink}"/>
    <path d="M484 524 C484 612 436 664 376 680" fill="none" stroke="${ink}" stroke-width="32" stroke-linecap="round"/>
    <circle cx="588" cy="524" r="64" fill="${a}" stroke="${ink}" stroke-width="20"/>
    <path d="M652 524 C652 612 604 664 544 680" fill="none" stroke="${a}" stroke-width="32" stroke-linecap="round"/>
  `,
  "quill-meter": (a, ink, soft) => `
    <path d="M292 752 C332 544 484 304 756 240 C724 468 576 644 372 688 L292 752 Z" fill="${soft}" stroke="${ink}" stroke-width="26" stroke-linejoin="round"/>
    <line x1="292" y1="752" x2="676" y2="332" stroke="${a}" stroke-width="28" stroke-linecap="round"/>
    <line x1="256" y1="784" x2="768" y2="784" stroke="${ink}" stroke-width="28" stroke-linecap="round"/>
  `,
  "atlas-compass": (a, ink, soft) => `
    <circle cx="512" cy="512" r="286" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <polygon points="512,276 584,512 512,748 440,512" fill="${a}" stroke="${ink}" stroke-width="22" stroke-linejoin="round"/>
    <polygon points="512,512 584,512 512,748 440,512" fill="${ink}" opacity="0.6"/>
    <circle cx="512" cy="512" r="44" fill="#FFFFFF" stroke="${ink}" stroke-width="18"/>
  `,
  "morse-beacon": (a, ink, soft) => `
    <circle cx="316" cy="396" r="56" fill="${a}" stroke="${ink}" stroke-width="20"/>
    <rect x="436" y="340" width="276" height="112" rx="56" fill="${soft}" stroke="${ink}" stroke-width="24"/>
    <rect x="260" y="544" width="276" height="112" rx="56" fill="${a}" stroke="${ink}" stroke-width="24"/>
    <circle cx="652" cy="600" r="56" fill="${soft}" stroke="${ink}" stroke-width="24"/>
    <circle cx="764" cy="600" r="36" fill="${ink}"/>
  `,
  "paint-roller": (a, ink, soft) => `
    <rect x="248" y="248" width="468" height="176" rx="44" fill="${a}" stroke="${ink}" stroke-width="26"/>
    <path d="M716 336 H784 V512 H512 V612" fill="none" stroke="${ink}" stroke-width="32" stroke-linecap="round" stroke-linejoin="round"/>
    <rect x="456" y="608" width="112" height="192" rx="40" fill="${soft}" stroke="${ink}" stroke-width="26"/>
  `,
  "fuel-gauge": (a, ink, soft) => `
    <rect x="268" y="256" width="368" height="532" rx="48" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <rect x="328" y="316" width="248" height="164" rx="28" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <path d="M636 376 H716 C752 376 772 404 772 440 V648 C772 688 744 712 712 712 C680 712 664 684 664 652 V540 H636" fill="none" stroke="${ink}" stroke-width="30" stroke-linecap="round" stroke-linejoin="round"/>
    <path d="M452 448 L516 364" stroke="${ink}" stroke-width="26" stroke-linecap="round"/>
  `,
  "baker-scale": (a, ink, soft) => `
    <rect x="292" y="236" width="440" height="64" rx="32" fill="${a}" stroke="${ink}" stroke-width="24"/>
    <line x1="512" y1="300" x2="512" y2="380" stroke="${ink}" stroke-width="32"/>
    <path d="M236 740 L312 380 H712 L788 740 C796 776 768 804 732 804 H292 C256 804 228 776 236 740 Z" fill="${soft}" stroke="${ink}" stroke-width="28" stroke-linejoin="round"/>
    <circle cx="512" cy="596" r="132" fill="#FFFFFF" stroke="${ink}" stroke-width="24"/>
    <line x1="512" y1="596" x2="584" y2="520" stroke="${a}" stroke-width="28" stroke-linecap="round"/>
    <circle cx="512" cy="596" r="24" fill="${ink}"/>
  `,
  "warranty-shield": (a, ink, soft) => `
    <path d="M512 204 L768 304 V516 C768 672 652 772 512 824 C372 772 256 672 256 516 V304 Z" fill="${soft}" stroke="${ink}" stroke-width="28" stroke-linejoin="round"/>
    <path d="M512 276 L700 352 V508 C700 620 616 700 512 744 C408 700 324 620 324 508 V352 Z" fill="${a}" opacity="0.35"/>
    <path d="M396 520 L476 600 L640 432" fill="none" stroke="${a}" stroke-width="44" stroke-linecap="round" stroke-linejoin="round"/>
  `,
  "coffee-dripper": (a, ink, soft) => `
    <polygon points="268,360 756,360 604,644 420,644" fill="${soft}" stroke="${ink}" stroke-width="28" stroke-linejoin="round"/>
    <rect x="340" y="644" width="344" height="64" rx="32" fill="${a}" stroke="${ink}" stroke-width="24"/>
    <path d="M432 296 C416 256 448 228 432 192 M512 296 C496 256 528 228 512 192 M592 296 C576 256 608 228 592 192" fill="none" stroke="${a}" stroke-width="24" stroke-linecap="round"/>
    <circle cx="512" cy="768" r="32" fill="${a}"/>
  `,
  "watt-plug": (a, ink, soft) => `
    <line x1="420" y1="220" x2="420" y2="372" stroke="${ink}" stroke-width="38" stroke-linecap="round"/>
    <line x1="604" y1="220" x2="604" y2="372" stroke="${ink}" stroke-width="38" stroke-linecap="round"/>
    <path d="M312 372 H712 V512 C712 620 624 708 512 708 C400 708 312 620 312 512 Z" fill="${soft}" stroke="${ink}" stroke-width="28" stroke-linejoin="round"/>
    <line x1="512" y1="708" x2="512" y2="816" stroke="${ink}" stroke-width="38" stroke-linecap="round"/>
    <polygon points="536,424 440,552 508,552 484,656 584,524 516,524" fill="${a}"/>
  `,
  "plant-droplet": (a, ink, soft) => `
    <path d="M512 784 V440" stroke="${ink}" stroke-width="30" stroke-linecap="round"/>
    <path d="M512 544 C352 544 268 440 284 284 C432 276 524 368 512 544 Z" fill="${a}" stroke="${ink}" stroke-width="24" stroke-linejoin="round"/>
    <path d="M512 644 C664 644 748 552 732 412 C596 408 508 492 512 644 Z" fill="${soft}" stroke="${ink}" stroke-width="24" stroke-linejoin="round"/>
    <path d="M680 220 C680 220 624 292 624 332 C624 364 648 388 680 388 C712 388 736 364 736 332 C736 292 680 220 680 220 Z" fill="#38BDF8" stroke="${ink}" stroke-width="18"/>
  `,
  "paw-heart": (a, ink, soft) => `
    <circle cx="328" cy="404" r="64" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <circle cx="448" cy="308" r="64" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <circle cx="576" cy="308" r="64" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <circle cx="696" cy="404" r="64" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <path d="M512 764 C352 684 316 544 396 488 C452 452 496 484 512 512 C528 484 572 452 628 488 C708 544 672 684 512 764 Z" fill="${soft}" stroke="${ink}" stroke-width="26" stroke-linejoin="round"/>
  `,
  "luggage-pin": (a, ink, soft) => `
    <path d="M512 204 C368 204 260 312 260 456 C260 632 512 820 512 820 C512 820 764 632 764 456 C764 312 656 204 512 204 Z" fill="${soft}" stroke="${ink}" stroke-width="28" stroke-linejoin="round"/>
    <circle cx="512" cy="456" r="132" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <path d="M448 456 H576 M512 392 V520" stroke="${ink}" stroke-width="24" stroke-linecap="round"/>
  `,
  "color-swatches": (a, ink, soft) => `
    <rect x="392" y="220" width="240" height="584" rx="44" transform="rotate(-24 512 680)" fill="#38BDF8" stroke="${ink}" stroke-width="24"/>
    <rect x="392" y="220" width="240" height="584" rx="44" transform="rotate(24 512 680)" fill="#FACC15" stroke="${ink}" stroke-width="24"/>
    <rect x="392" y="220" width="240" height="584" rx="44" fill="${a}" stroke="${ink}" stroke-width="26"/>
    <circle cx="512" cy="692" r="42" fill="${soft}" stroke="${ink}" stroke-width="20"/>
  `,
  "teleprompter-cam": (a, ink, soft) => `
    <rect x="216" y="264" width="592" height="496" rx="56" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <circle cx="512" cy="340" r="34" fill="${a}"/>
    <line x1="308" y1="444" x2="716" y2="444" stroke="${ink}" stroke-width="32" stroke-linecap="round"/>
    <line x1="308" y1="532" x2="660" y2="532" stroke="${a}" stroke-width="32" stroke-linecap="round"/>
    <line x1="308" y1="620" x2="584" y2="620" stroke="${ink}" stroke-width="28" stroke-linecap="round" opacity="0.6"/>
  `,
  "yarn-loop": (a, ink, soft) => `
    <circle cx="484" cy="540" r="244" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <path d="M312 404 C432 452 552 452 676 388 M268 524 C420 580 564 568 720 492 M316 664 C448 696 588 668 692 608" fill="none" stroke="${a}" stroke-width="28" stroke-linecap="round"/>
    <line x1="340" y1="744" x2="784" y2="268" stroke="${ink}" stroke-width="34" stroke-linecap="round"/>
    <circle cx="784" cy="268" r="34" fill="${a}" stroke="${ink}" stroke-width="18"/>
  `,
  "d20-poly": (a, ink, soft) => `
    <polygon points="512,200 784,356 784,668 512,824 240,668 240,356" fill="${soft}" stroke="${ink}" stroke-width="28" stroke-linejoin="round"/>
    <polygon points="512,300 700,624 324,624" fill="${a}" stroke="${ink}" stroke-width="24" stroke-linejoin="round"/>
    <line x1="512" y1="200" x2="512" y2="300" stroke="${ink}" stroke-width="22"/>
    <line x1="240" y1="356" x2="512" y2="300" stroke="${ink}" stroke-width="22"/>
    <line x1="784" y1="356" x2="512" y2="300" stroke="${ink}" stroke-width="22"/>
    <line x1="240" y1="668" x2="324" y2="624" stroke="${ink}" stroke-width="22"/>
    <line x1="784" y1="668" x2="700" y2="624" stroke="${ink}" stroke-width="22"/>
    <line x1="512" y1="824" x2="324" y2="624" stroke="${ink}" stroke-width="22"/>
    <line x1="512" y1="824" x2="700" y2="624" stroke="${ink}" stroke-width="22"/>
  `,
  "carousel-split": (a, ink, soft) => `
    <rect x="208" y="292" width="176" height="440" rx="34" fill="${soft}" stroke="${ink}" stroke-width="24"/>
    <rect x="424" y="252" width="176" height="520" rx="34" fill="${a}" stroke="${ink}" stroke-width="26"/>
    <rect x="640" y="292" width="176" height="440" rx="34" fill="${soft}" stroke="${ink}" stroke-width="24"/>
    <circle cx="512" cy="512" r="46" fill="${ink}"/>
  `,
  "mic-chapters": (a, ink, soft) => `
    <rect x="412" y="220" width="200" height="336" rx="100" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <path d="M324 468 C324 584 408 664 512 664 C616 664 700 584 700 468" fill="none" stroke="${ink}" stroke-width="28" stroke-linecap="round"/>
    <line x1="512" y1="664" x2="512" y2="796" stroke="${ink}" stroke-width="28" stroke-linecap="round"/>
    <line x1="388" y1="796" x2="636" y2="796" stroke="${ink}" stroke-width="28" stroke-linecap="round"/>
    <circle cx="512" cy="364" r="46" fill="${a}"/>
  `,
  "pixel-brush": (a, ink, soft) => `
    <rect x="240" y="240" width="128" height="128" fill="${a}"/>
    <rect x="368" y="240" width="128" height="128" fill="${soft}"/>
    <rect x="496" y="368" width="128" height="128" fill="${a}"/>
    <rect x="368" y="368" width="128" height="128" fill="${ink}"/>
    <rect x="624" y="496" width="128" height="128" fill="${soft}"/>
    <rect x="496" y="496" width="128" height="128" fill="${ink}"/>
    <rect x="624" y="624" width="128" height="128" fill="${a}"/>
    <rect x="240" y="624" width="128" height="128" fill="${soft}"/>
  `,
  "srt-captions": (a, ink, soft) => `
    <rect x="216" y="268" width="592" height="440" rx="56" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <polygon points="360,708 440,708 352,808" fill="${soft}" stroke="${ink}" stroke-width="26" stroke-linejoin="round"/>
    <rect x="296" y="388" width="204" height="60" rx="18" fill="${ink}"/>
    <rect x="536" y="388" width="192" height="60" rx="18" fill="${a}"/>
    <rect x="296" y="512" width="144" height="60" rx="18" fill="${a}"/>
    <rect x="476" y="512" width="252" height="60" rx="18" fill="${ink}"/>
  `,
  "fish-waves": (a, ink, soft) => `
    <path d="M240 668 C312 624 384 624 456 668 C528 712 600 712 672 668 C720 640 760 640 796 660" fill="none" stroke="${a}" stroke-width="32" stroke-linecap="round"/>
    <path d="M352 464 C420 344 584 344 684 464 C584 584 420 584 352 464 Z" fill="${soft}" stroke="${ink}" stroke-width="26" stroke-linejoin="round"/>
    <polygon points="368,464 244,368 244,560" fill="${a}" stroke="${ink}" stroke-width="24" stroke-linejoin="round"/>
    <circle cx="592" cy="444" r="24" fill="${ink}"/>
  `,
  "book-flame": (a, ink, soft) => `
    <path d="M220 320 C340 292 440 316 512 372 C584 316 684 292 804 320 V732 C684 704 584 728 512 784 C440 728 340 704 220 732 Z" fill="${soft}" stroke="${ink}" stroke-width="28" stroke-linejoin="round"/>
    <line x1="512" y1="372" x2="512" y2="784" stroke="${ink}" stroke-width="24"/>
    <path d="M512 204 C568 272 560 332 512 356 C464 332 456 272 512 204 Z" fill="${a}" stroke="${ink}" stroke-width="18"/>
  `,
  "ice-cross": (a, ink, soft) => `
    <circle cx="512" cy="512" r="296" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <rect x="436" y="300" width="152" height="424" rx="34" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <rect x="300" y="436" width="424" height="152" rx="34" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <rect x="448" y="448" width="128" height="128" fill="${a}"/>
  `
};
