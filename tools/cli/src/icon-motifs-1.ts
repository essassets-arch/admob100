// Bespoke vector icon emblems for Apps 001 - 050 (drawn in 0..1024 coordinate space)
export type MotifRenderer = (accent: string, ink: string, soft: string) => string;

export const MOTIFS_PART_1: Record<string, MotifRenderer> = {
  "nonogram-grid": (a, ink, soft) => `
    <rect x="232" y="232" width="560" height="560" rx="48" fill="${soft}" stroke="${ink}" stroke-width="24"/>
    <rect x="276" y="276" width="108" height="108" rx="18" fill="${a}"/>
    <rect x="400" y="276" width="108" height="108" rx="18" fill="${ink}"/>
    <rect x="648" y="276" width="108" height="108" rx="18" fill="${a}"/>
    <rect x="276" y="400" width="108" height="108" rx="18" fill="${ink}"/>
    <rect x="524" y="400" width="108" height="108" rx="18" fill="${a}"/>
    <rect x="648" y="400" width="108" height="108" rx="18" fill="${ink}"/>
    <rect x="400" y="524" width="108" height="108" rx="18" fill="${a}"/>
    <rect x="524" y="524" width="108" height="108" rx="18" fill="${ink}"/>
    <rect x="276" y="648" width="108" height="108" rx="18" fill="${a}"/>
    <rect x="648" y="648" width="108" height="108" rx="18" fill="${a}"/>
    <path d="M548 300 L608 360 M608 300 L548 360" stroke="${ink}" stroke-width="18" stroke-linecap="round" opacity="0.55"/>
    <path d="M424 672 L484 732 M484 672 L424 732" stroke="${ink}" stroke-width="18" stroke-linecap="round" opacity="0.55"/>
  `,
  "brain-pulse": (a, ink, soft) => `
    <circle cx="512" cy="512" r="290" fill="${soft}" stroke="${ink}" stroke-width="20" stroke-dasharray="28 18" opacity="0.7"/>
    <circle cx="360" cy="390" r="64" fill="${a}"/>
    <circle cx="664" cy="390" r="64" fill="${ink}"/>
    <circle cx="360" cy="634" r="64" fill="${ink}"/>
    <circle cx="664" cy="634" r="64" fill="${a}"/>
    <path d="M360 390 L664 390 L360 634 L664 634 Z" fill="none" stroke="${ink}" stroke-width="20" stroke-linejoin="round" opacity="0.85"/>
    <path d="M230 512 H370 L430 412 L512 612 L594 412 L654 512 H794" fill="none" stroke="${a}" stroke-width="28" stroke-linecap="round" stroke-linejoin="round"/>
  `,
  "calcudoku-cage": (a, ink, soft) => `
    <rect x="236" y="236" width="552" height="552" rx="44" fill="${soft}" stroke="${ink}" stroke-width="26"/>
    <path d="M236 512 H512 V236" fill="${a}" opacity="0.28"/>
    <path d="M512 512 H788 V788 H512 Z" fill="${a}" opacity="0.28"/>
    <line x1="512" y1="236" x2="512" y2="788" stroke="${ink}" stroke-width="26"/>
    <line x1="236" y1="512" x2="788" y2="512" stroke="${ink}" stroke-width="26"/>
    <path d="M330 374 H418 M374 330 V418" stroke="${a}" stroke-width="32" stroke-linecap="round"/>
    <path d="M610 334 L690 414 M690 334 L610 414" stroke="${ink}" stroke-width="32" stroke-linecap="round"/>
    <path d="M330 650 H418" stroke="${ink}" stroke-width="32" stroke-linecap="round"/>
    <circle cx="650" cy="610" r="18" fill="${a}"/><line x1="604" y1="650" x2="696" y2="650" stroke="${a}" stroke-width="28" stroke-linecap="round"/><circle cx="650" cy="690" r="18" fill="${a}"/>
  `,
  "mine-radar": (a, ink, soft) => `
    <circle cx="512" cy="512" r="280" fill="${soft}" stroke="${ink}" stroke-width="18" opacity="0.6"/>
    <circle cx="512" cy="512" r="175" fill="none" stroke="${ink}" stroke-width="16" stroke-dasharray="22 18" opacity="0.6"/>
    <circle cx="512" cy="512" r="126" fill="${ink}"/>
    <path d="M512 276 V748 M276 512 H748 M346 346 L678 678 M678 346 L346 678" stroke="${ink}" stroke-width="34" stroke-linecap="round"/>
    <circle cx="512" cy="512" r="78" fill="${a}"/>
    <path d="M474 512 L502 542 L560 478" fill="none" stroke="${ink}" stroke-width="26" stroke-linecap="round" stroke-linejoin="round"/>
  `,
  "logic-gate": (a, ink, soft) => `
    <line x1="200" y1="416" x2="360" y2="416" stroke="${ink}" stroke-width="28" stroke-linecap="round"/>
    <line x1="200" y1="608" x2="360" y2="608" stroke="${ink}" stroke-width="28" stroke-linecap="round"/>
    <line x1="680" y1="512" x2="824" y2="512" stroke="${a}" stroke-width="32" stroke-linecap="round"/>
    <path d="M350 320 H500 C615 320 690 400 690 512 C690 624 615 704 500 704 H350 Z" fill="${soft}" stroke="${ink}" stroke-width="30" stroke-linejoin="round"/>
    <circle cx="200" cy="416" r="28" fill="${a}"/>
    <circle cx="200" cy="608" r="28" fill="${a}"/>
    <circle cx="824" cy="512" r="34" fill="${a}"/>
    <circle cx="500" cy="512" r="56" fill="${a}" opacity="0.9"/>
  `,
  "matrix-cube": (a, ink, soft) => `
    <polygon points="512,212 772,362 512,512 252,362" fill="${a}" stroke="${ink}" stroke-width="22" stroke-linejoin="round"/>
    <polygon points="252,362 512,512 512,812 252,662" fill="${soft}" stroke="${ink}" stroke-width="22" stroke-linejoin="round"/>
    <polygon points="772,362 512,512 512,812 772,662" fill="${ink}" fill-opacity="0.25" stroke="${ink}" stroke-width="22" stroke-linejoin="round"/>
    <polygon points="512,300 642,375 512,450 382,375" fill="${ink}"/>
    <circle cx="382" cy="585" r="36" fill="${a}"/>
    <rect x="606" y="546" width="76" height="76" rx="14" fill="${a}"/>
  `,
  "kakuro-sum": (a, ink, soft) => `
    <rect x="240" y="240" width="544" height="544" rx="46" fill="${soft}" stroke="${ink}" stroke-width="26"/>
    <line x1="240" y1="240" x2="784" y2="784" stroke="${ink}" stroke-width="26"/>
    <path d="M240 240 L784 240 L784 784 Z" fill="${a}" opacity="0.22"/>
    <circle cx="624" cy="396" r="88" fill="${a}"/>
    <rect x="318" y="544" width="164" height="164" rx="28" fill="${ink}"/>
    <path d="M584 396 H664 M624 356 V436" stroke="${ink}" stroke-width="26" stroke-linecap="round"/>
    <rect x="366" y="592" width="68" height="68" rx="14" fill="${a}"/>
  `,
  "word-tiles": (a, ink, soft) => `
    <g transform="rotate(-10 420 460)">
      <rect x="240" y="300" width="270" height="270" rx="40" fill="${soft}" stroke="${ink}" stroke-width="24"/>
      <path d="M315 495 L375 355 L435 495 M338 448 H412" fill="none" stroke="${ink}" stroke-width="28" stroke-linecap="round" stroke-linejoin="round"/>
    </g>
    <g transform="rotate(8 600 580)">
      <rect x="470" y="420" width="300" height="300" rx="44" fill="${a}" stroke="${ink}" stroke-width="24"/>
      <path d="M540 500 L578 640 L620 532 L662 640 L700 500" fill="none" stroke="${ink}" stroke-width="28" stroke-linecap="round" stroke-linejoin="round"/>
    </g>
  `,
  "chess-knight": (a, ink, soft) => `
    <rect x="256" y="676" width="512" height="84" rx="26" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <path d="M340 676 C340 520 410 470 430 420 C380 425 330 455 305 475 C290 420 330 330 420 270 L445 224 L505 268 C615 275 700 370 700 510 C700 585 676 636 664 676 Z" fill="${soft}" stroke="${ink}" stroke-width="26" stroke-linejoin="round"/>
    <circle cx="468" cy="356" r="24" fill="${a}"/>
  `,
  "eye-grid": (a, ink, soft) => `
    <path d="M196 512 C280 340 400 284 512 284 C624 284 744 340 828 512 C744 684 624 740 512 740 C400 740 280 684 196 512 Z" fill="${soft}" stroke="${ink}" stroke-width="28" stroke-linejoin="round"/>
    <circle cx="512" cy="512" r="144" fill="${a}" stroke="${ink}" stroke-width="24"/>
    <circle cx="512" cy="512" r="54" fill="${ink}"/>
    <path d="M260 280 H330 M260 280 V350 M764 280 H694 M764 280 V350 M260 744 H330 M260 744 V674 M764 744 H694 M764 744 V674" stroke="${a}" stroke-width="24" stroke-linecap="round"/>
  `,
  "block-tetro": (a, ink, soft) => `
    <rect x="250" y="250" width="164" height="164" rx="28" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <rect x="430" y="250" width="164" height="164" rx="28" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <rect x="430" y="430" width="164" height="164" rx="28" fill="${soft}" stroke="${ink}" stroke-width="22"/>
    <rect x="610" y="430" width="164" height="164" rx="28" fill="${soft}" stroke="${ink}" stroke-width="22"/>
    <rect x="250" y="610" width="164" height="164" rx="28" fill="${soft}" stroke="${ink}" stroke-width="22"/>
    <rect x="430" y="610" width="164" height="164" rx="28" fill="${a}" stroke="${ink}" stroke-width="22"/>
  `,
  "card-spade": (a, ink, soft) => `
    <rect x="240" y="250" width="380" height="510" rx="44" transform="rotate(-10 430 505)" fill="${soft}" stroke="${ink}" stroke-width="24"/>
    <rect x="380" y="254" width="400" height="530" rx="44" fill="#FFFFFF" stroke="${ink}" stroke-width="26"/>
    <path d="M580 390 C520 470 462 515 462 574 C462 624 504 654 548 640 C562 636 572 626 580 614 C588 626 598 636 612 640 C656 654 698 624 698 574 C698 515 640 470 580 390 Z" fill="${a}" stroke="${ink}" stroke-width="20"/>
    <path d="M580 610 L542 686 H618 Z" fill="${ink}"/>
  `,
  "flask-layers": (a, ink, soft) => `
    <rect x="392" y="220" width="240" height="584" rx="120" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <rect x="364" y="210" width="296" height="52" rx="26" fill="${ink}"/>
    <path d="M412 520 H612 V684 C612 739 567 784 512 784 C457 784 412 739 412 684 Z" fill="${a}"/>
    <rect x="412" y="408" width="200" height="112" fill="#F472B6"/>
    <rect x="412" y="316" width="200" height="92" fill="#FACC15"/>
    <rect x="392" y="220" width="240" height="584" rx="120" fill="none" stroke="${ink}" stroke-width="28"/>
  `,
  "hex-2048": (a, ink, soft) => `
    <polygon points="512,216 742,348 742,612 512,744 282,612 282,348" fill="${soft}" stroke="${ink}" stroke-width="26" stroke-linejoin="round"/>
    <polygon points="512,308 662,394 662,566 512,652 362,566 362,394" fill="${a}" stroke="${ink}" stroke-width="22" stroke-linejoin="round"/>
    <circle cx="512" cy="480" r="62" fill="${ink}"/>
    <polygon points="512,720 620,782 512,844 404,782" fill="${a}" stroke="${ink}" stroke-width="18"/>
  `,
  "mancala-board": (a, ink, soft) => `
    <rect x="200" y="344" width="624" height="336" rx="140" fill="${soft}" stroke="${ink}" stroke-width="26"/>
    <rect x="242" y="400" width="96" height="224" rx="48" fill="${ink}" opacity="0.35"/>
    <rect x="686" y="400" width="96" height="224" rx="48" fill="${ink}" opacity="0.35"/>
    <circle cx="412" cy="444" r="44" fill="${a}"/>
    <circle cx="512" cy="444" r="44" fill="${ink}"/>
    <circle cx="612" cy="444" r="44" fill="${a}"/>
    <circle cx="412" cy="580" r="44" fill="${ink}"/>
    <circle cx="512" cy="580" r="44" fill="${a}"/>
    <circle cx="612" cy="580" r="44" fill="${ink}"/>
  `,
  "mahjong-tile": (a, ink, soft) => `
    <rect x="292" y="216" width="440" height="592" rx="56" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <rect x="336" y="260" width="352" height="504" rx="34" fill="none" stroke="${a}" stroke-width="18"/>
    <circle cx="512" cy="396" r="76" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <circle cx="430" cy="612" r="56" fill="${ink}"/>
    <circle cx="594" cy="612" r="56" fill="${ink}"/>
    <circle cx="512" cy="396" r="24" fill="${ink}"/>
  `,
  "bridge-islands": (a, ink, soft) => `
    <line x1="330" y1="340" x2="694" y2="340" stroke="${a}" stroke-width="24"/>
    <line x1="330" y1="382" x2="694" y2="382" stroke="${a}" stroke-width="24"/>
    <line x1="330" y1="360" x2="330" y2="684" stroke="${ink}" stroke-width="26"/>
    <line x1="694" y1="360" x2="694" y2="684" stroke="${ink}" stroke-width="26"/>
    <line x1="330" y1="684" x2="694" y2="684" stroke="${a}" stroke-width="26"/>
    <circle cx="330" cy="360" r="88" fill="${soft}" stroke="${ink}" stroke-width="24"/>
    <circle cx="694" cy="360" r="88" fill="${a}" stroke="${ink}" stroke-width="24"/>
    <circle cx="330" cy="684" r="76" fill="${a}" stroke="${ink}" stroke-width="24"/>
    <circle cx="694" cy="684" r="76" fill="${soft}" stroke="${ink}" stroke-width="24"/>
  `,
  "brick-paddle": (a, ink, soft) => `
    <rect x="220" y="250" width="176" height="82" rx="22" fill="${a}" stroke="${ink}" stroke-width="20"/>
    <rect x="424" y="250" width="176" height="82" rx="22" fill="${soft}" stroke="${ink}" stroke-width="20"/>
    <rect x="628" y="250" width="176" height="82" rx="22" fill="${a}" stroke="${ink}" stroke-width="20"/>
    <rect x="320" y="362" width="176" height="82" rx="22" fill="${soft}" stroke="${ink}" stroke-width="20"/>
    <rect x="528" y="362" width="176" height="82" rx="22" fill="${a}" stroke="${ink}" stroke-width="20"/>
    <path d="M512 690 L610 530 L470 444" fill="none" stroke="${ink}" stroke-width="18" stroke-dasharray="20 16" stroke-linecap="round"/>
    <circle cx="610" cy="530" r="46" fill="${a}" stroke="${ink}" stroke-width="20"/>
    <rect x="332" y="704" width="360" height="68" rx="34" fill="${ink}"/>
  `,
  "dice-board": (a, ink, soft) => `
    <rect x="236" y="310" width="310" height="310" rx="54" transform="rotate(-12 391 465)" fill="${soft}" stroke="${ink}" stroke-width="26"/>
    <rect x="476" y="400" width="310" height="310" rx="54" transform="rotate(10 631 555)" fill="${a}" stroke="${ink}" stroke-width="26"/>
    <circle cx="340" cy="420" r="28" fill="${ink}"/>
    <circle cx="445" cy="510" r="28" fill="${ink}"/>
    <circle cx="565" cy="495" r="28" fill="${ink}"/>
    <circle cx="695" cy="495" r="28" fill="${ink}"/>
    <circle cx="630" cy="555" r="28" fill="${ink}"/>
    <circle cx="565" cy="615" r="28" fill="${ink}"/>
    <circle cx="695" cy="615" r="28" fill="${ink}"/>
  `,
  "lightning-ring": (a, ink, soft) => `
    <circle cx="512" cy="512" r="290" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <circle cx="512" cy="512" r="228" fill="none" stroke="${a}" stroke-width="22" stroke-dasharray="80 35"/>
    <polygon points="552,276 376,536 504,536 468,748 648,484 516,484" fill="${a}" stroke="${ink}" stroke-width="22" stroke-linejoin="round"/>
  `,
  "pdf-shield": (a, ink, soft) => `
    <path d="M292 220 H584 L732 368 V784 C732 808 712 828 688 828 H292 C268 828 248 808 248 784 V264 C248 240 268 220 292 220 Z" fill="${soft}" stroke="${ink}" stroke-width="28" stroke-linejoin="round"/>
    <path d="M584 220 V368 H732" fill="none" stroke="${ink}" stroke-width="26" stroke-linejoin="round"/>
    <line x1="336" y1="456" x2="644" y2="456" stroke="${ink}" stroke-width="26" stroke-linecap="round"/>
    <line x1="336" y1="538" x2="540" y2="538" stroke="${ink}" stroke-width="26" stroke-linecap="round"/>
    <path d="M620 536 L752 584 V674 C752 746 692 792 620 820 C548 792 488 746 488 674 V584 Z" fill="${a}" stroke="${ink}" stroke-width="24" stroke-linejoin="round"/>
    <path d="M570 676 L608 714 L676 636" fill="none" stroke="${ink}" stroke-width="26" stroke-linecap="round" stroke-linejoin="round"/>
  `,
  "scan-frame": (a, ink, soft) => `
    <path d="M240 360 V240 H360 M664 240 H784 V360 M784 664 V784 H664 M360 784 H240 V664" fill="none" stroke="${a}" stroke-width="34" stroke-linecap="round" stroke-linejoin="round"/>
    <rect x="330" y="300" width="364" height="424" rx="34" fill="${soft}" stroke="${ink}" stroke-width="24"/>
    <line x1="396" y1="400" x2="628" y2="400" stroke="${ink}" stroke-width="24" stroke-linecap="round"/>
    <line x1="396" y1="476" x2="590" y2="476" stroke="${ink}" stroke-width="24" stroke-linecap="round"/>
    <line x1="396" y1="628" x2="560" y2="628" stroke="${ink}" stroke-width="24" stroke-linecap="round"/>
    <line x1="256" y1="552" x2="768" y2="552" stroke="${a}" stroke-width="26" stroke-linecap="round"/>
  `,
  "resume-ats": (a, ink, soft) => `
    <rect x="272" y="216" width="480" height="592" rx="44" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <circle cx="408" cy="356" r="56" fill="${a}"/>
    <line x1="504" y1="336" x2="672" y2="336" stroke="${ink}" stroke-width="28" stroke-linecap="round"/>
    <line x1="504" y1="396" x2="624" y2="396" stroke="${ink}" stroke-width="22" stroke-linecap="round" opacity="0.65"/>
    <line x1="352" y1="500" x2="672" y2="500" stroke="${ink}" stroke-width="24" stroke-linecap="round"/>
    <line x1="352" y1="576" x2="672" y2="576" stroke="${ink}" stroke-width="24" stroke-linecap="round"/>
    <line x1="352" y1="652" x2="548" y2="652" stroke="${ink}" stroke-width="24" stroke-linecap="round"/>
    <circle cx="672" cy="680" r="88" fill="${a}" stroke="${ink}" stroke-width="24"/>
    <path d="M632 680 L662 710 L718 648" fill="none" stroke="${ink}" stroke-width="26" stroke-linecap="round" stroke-linejoin="round"/>
  `,
  "invoice-stamp": (a, ink, soft) => `
    <path d="M280 220 H744 V796 L666 742 L588 796 L512 742 L436 796 L358 742 L280 796 Z" fill="${soft}" stroke="${ink}" stroke-width="26" stroke-linejoin="round"/>
    <circle cx="424" cy="368" r="70" fill="${a}"/>
    <path d="M424 320 V416 M454 342 C454 328 394 328 394 348 C394 368 454 368 454 390 C454 410 394 410 394 394" fill="none" stroke="${ink}" stroke-width="20" stroke-linecap="round"/>
    <line x1="536" y1="344" x2="668" y2="344" stroke="${ink}" stroke-width="26" stroke-linecap="round"/>
    <line x1="536" y1="404" x2="636" y2="404" stroke="${ink}" stroke-width="22" stroke-linecap="round" opacity="0.65"/>
    <line x1="356" y1="516" x2="668" y2="516" stroke="${ink}" stroke-width="24" stroke-linecap="round"/>
    <line x1="356" y1="596" x2="668" y2="596" stroke="${ink}" stroke-width="24" stroke-linecap="round"/>
    <rect x="476" y="640" width="196" height="56" rx="18" fill="${a}"/>
  `,
  "id-photo": (a, ink, soft) => `
    <rect x="268" y="220" width="488" height="584" rx="48" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <circle cx="512" cy="416" r="108" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <path d="M336 732 C348 616 420 568 512 568 C604 568 676 616 688 732 Z" fill="${ink}"/>
    <path d="M220 340 V220 H340 M684 220 H804 V340 M804 684 V804 H684 M340 804 H220 V684" fill="none" stroke="${a}" stroke-width="28" stroke-linecap="round"/>
  `,
  "pen-nib": (a, ink, soft) => `
    <path d="M250 756 C370 676 470 760 580 710 C670 670 720 690 778 656" fill="none" stroke="${a}" stroke-width="34" stroke-linecap="round"/>
    <path d="M512 224 L688 492 L584 644 H440 L336 492 Z" fill="${soft}" stroke="${ink}" stroke-width="26" stroke-linejoin="round"/>
    <line x1="512" y1="224" x2="512" y2="452" stroke="${ink}" stroke-width="24" stroke-linecap="round"/>
    <circle cx="512" cy="480" r="44" fill="${a}" stroke="${ink}" stroke-width="20"/>
  `,
  "compress-img": (a, ink, soft) => `
    <rect x="288" y="288" width="448" height="448" rx="48" fill="${soft}" stroke="${ink}" stroke-width="26"/>
    <circle cx="424" cy="416" r="46" fill="${a}"/>
    <path d="M320 660 L448 516 L544 608 L616 544 L704 660 Z" fill="${ink}"/>
    <path d="M180 512 H276 M240 470 L282 512 L240 554" fill="none" stroke="${a}" stroke-width="28" stroke-linecap="round" stroke-linejoin="round"/>
    <path d="M844 512 H748 M784 470 L742 512 L784 554" fill="none" stroke="${a}" stroke-width="28" stroke-linecap="round" stroke-linejoin="round"/>
  `,
  "markdown-vault": (a, ink, soft) => `
    <rect x="220" y="292" width="584" height="440" rx="54" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <path d="M312 612 V412 L416 520 L520 412 V612" fill="none" stroke="${ink}" stroke-width="38" stroke-linecap="round" stroke-linejoin="round"/>
    <path d="M660 404 V608 M596 544 L660 612 L724 544" fill="none" stroke="${a}" stroke-width="38" stroke-linecap="round" stroke-linejoin="round"/>
  `,
  "sheet-grid": (a, ink, soft) => `
    <rect x="228" y="248" width="568" height="528" rx="44" fill="${soft}" stroke="${ink}" stroke-width="26"/>
    <rect x="228" y="248" width="568" height="128" rx="44" fill="${a}"/>
    <line x1="228" y1="376" x2="796" y2="376" stroke="${ink}" stroke-width="24"/>
    <line x1="228" y1="510" x2="796" y2="510" stroke="${ink}" stroke-width="20"/>
    <line x1="228" y1="644" x2="796" y2="644" stroke="${ink}" stroke-width="20"/>
    <line x1="420" y1="376" x2="420" y2="776" stroke="${ink}" stroke-width="20"/>
    <line x1="610" y1="376" x2="610" y2="776" stroke="${ink}" stroke-width="20"/>
  `,
  "qr-corners": (a, ink, soft) => `
    <rect x="240" y="240" width="212" height="212" rx="34" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <rect x="306" y="306" width="80" height="80" rx="16" fill="${a}"/>
    <rect x="572" y="240" width="212" height="212" rx="34" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <rect x="638" y="306" width="80" height="80" rx="16" fill="${ink}"/>
    <rect x="240" y="572" width="212" height="212" rx="34" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <rect x="306" y="638" width="80" height="80" rx="16" fill="${ink}"/>
    <rect x="572" y="572" width="88" height="88" rx="18" fill="${a}"/>
    <rect x="696" y="572" width="88" height="88" rx="18" fill="${ink}"/>
    <rect x="572" y="696" width="88" height="88" rx="18" fill="${ink}"/>
    <rect x="696" y="696" width="88" height="88" rx="18" fill="${a}"/>
  `,
  "loan-chart": (a, ink, soft) => `
    <rect x="236" y="560" width="116" height="204" rx="24" fill="${soft}" stroke="${ink}" stroke-width="22"/>
    <rect x="384" y="456" width="116" height="308" rx="24" fill="${soft}" stroke="${ink}" stroke-width="22"/>
    <rect x="532" y="352" width="116" height="412" rx="24" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <rect x="680" y="252" width="116" height="512" rx="24" fill="${ink}"/>
    <path d="M268 480 L442 360 L590 280 L740 200" fill="none" stroke="${a}" stroke-width="28" stroke-linecap="round" stroke-linejoin="round"/>
    <circle cx="740" cy="200" r="28" fill="${a}"/>
  `,
  "wallet-envelope": (a, ink, soft) => `
    <rect x="220" y="316" width="584" height="420" rx="54" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <path d="M236 352 L512 544 L788 352" fill="none" stroke="${ink}" stroke-width="28" stroke-linejoin="round"/>
    <circle cx="512" cy="544" r="96" fill="${a}" stroke="${ink}" stroke-width="24"/>
    <path d="M512 492 V596 M546 516 C546 498 478 498 478 522 C478 544 546 544 546 568 C546 590 478 590 478 572" fill="none" stroke="${ink}" stroke-width="20" stroke-linecap="round"/>
  `,
  "debt-snowball": (a, ink, soft) => `
    <path d="M220 740 L804 420 V740 Z" fill="${soft}" stroke="${ink}" stroke-width="24" stroke-linejoin="round"/>
    <circle cx="430" cy="456" r="144" fill="${a}" stroke="${ink}" stroke-width="26"/>
    <circle cx="384" cy="412" r="32" fill="#FFFFFF" opacity="0.6"/>
    <path d="M590 290 L760 220 M700 200 L768 218 L738 282" fill="none" stroke="${a}" stroke-width="28" stroke-linecap="round" stroke-linejoin="round"/>
  `,
  "compound-curve": (a, ink, soft) => `
    <path d="M240 740 H784" stroke="${ink}" stroke-width="26" stroke-linecap="round"/>
    <path d="M240 260 V740" stroke="${ink}" stroke-width="26" stroke-linecap="round"/>
    <path d="M276 700 C420 692 550 610 640 440 C680 364 716 296 744 248" fill="none" stroke="${a}" stroke-width="36" stroke-linecap="round"/>
    <path d="M276 700 C420 692 550 610 640 440 C680 364 716 296 744 248 V740 H276 Z" fill="${a}" opacity="0.28"/>
    <circle cx="744" cy="248" r="38" fill="${a}" stroke="${ink}" stroke-width="18"/>
  `,
  "bill-radar": (a, ink, soft) => `
    <circle cx="512" cy="512" r="286" fill="${soft}" stroke="${ink}" stroke-width="24"/>
    <circle cx="512" cy="512" r="196" fill="none" stroke="${ink}" stroke-width="18" opacity="0.55"/>
    <circle cx="512" cy="512" r="106" fill="none" stroke="${ink}" stroke-width="18" opacity="0.55"/>
    <path d="M512 512 L714 310 A286 286 0 0 1 798 512 Z" fill="${a}" opacity="0.45"/>
    <line x1="512" y1="512" x2="714" y2="310" stroke="${a}" stroke-width="26" stroke-linecap="round"/>
    <circle cx="660" cy="420" r="32" fill="${a}" stroke="${ink}" stroke-width="14"/>
    <circle cx="512" cy="512" r="32" fill="${ink}"/>
  `,
  "split-arrows": (a, ink, soft) => `
    <circle cx="316" cy="512" r="92" fill="${a}" stroke="${ink}" stroke-width="24"/>
    <circle cx="708" cy="340" r="84" fill="${soft}" stroke="${ink}" stroke-width="24"/>
    <circle cx="708" cy="684" r="84" fill="${soft}" stroke="${ink}" stroke-width="24"/>
    <path d="M412 476 L618 372 M570 356 L624 370 L602 420" fill="none" stroke="${ink}" stroke-width="26" stroke-linecap="round" stroke-linejoin="round"/>
    <path d="M412 548 L618 652 M602 604 L624 654 L570 668" fill="none" stroke="${ink}" stroke-width="26" stroke-linecap="round" stroke-linejoin="round"/>
  `,
  "cashbook-ledger": (a, ink, soft) => `
    <rect x="260" y="220" width="504" height="584" rx="46" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <rect x="260" y="220" width="96" height="584" rx="20" fill="${ink}"/>
    <path d="M430 370 L470 330 L510 370 M470 330 V446" fill="none" stroke="${a}" stroke-width="30" stroke-linecap="round" stroke-linejoin="round"/>
    <line x1="556" y1="388" x2="692" y2="388" stroke="${ink}" stroke-width="26" stroke-linecap="round"/>
    <path d="M430 618 L470 658 L510 618 M470 542 V658" fill="none" stroke="#EF4444" stroke-width="30" stroke-linecap="round" stroke-linejoin="round"/>
    <line x1="556" y1="600" x2="692" y2="600" stroke="${ink}" stroke-width="26" stroke-linecap="round"/>
  `,
  "rate-tag": (a, ink, soft) => `
    <path d="M250 512 L512 250 H774 V512 L512 774 Z" fill="${soft}" stroke="${ink}" stroke-width="28" stroke-linejoin="round"/>
    <circle cx="670" cy="354" r="44" fill="${a}" stroke="${ink}" stroke-width="20"/>
    <line x1="416" y1="596" x2="572" y2="440" stroke="${ink}" stroke-width="30" stroke-linecap="round"/>
    <circle cx="436" cy="464" r="32" fill="${a}"/>
    <circle cx="552" cy="576" r="32" fill="${a}"/>
  `,
  "globe-coins": (a, ink, soft) => `
    <circle cx="512" cy="512" r="276" fill="${soft}" stroke="${ink}" stroke-width="26"/>
    <ellipse cx="512" cy="512" rx="136" ry="276" fill="none" stroke="${ink}" stroke-width="20"/>
    <line x1="236" y1="512" x2="788" y2="512" stroke="${ink}" stroke-width="20"/>
    <circle cx="364" cy="364" r="88" fill="${a}" stroke="${ink}" stroke-width="22"/>
    <circle cx="660" cy="660" r="88" fill="${a}" stroke="${ink}" stroke-width="22"/>
  `,
  "networth-donut": (a, ink, soft) => `
    <circle cx="512" cy="512" r="244" fill="none" stroke="${soft}" stroke-width="92"/>
    <circle cx="512" cy="512" r="244" fill="none" stroke="${a}" stroke-width="92" stroke-dasharray="560 980" stroke-linecap="round" transform="rotate(-90 512 512)"/>
    <circle cx="512" cy="512" r="244" fill="none" stroke="${ink}" stroke-width="92" stroke-dasharray="280 1260" stroke-dashoffset="-620" stroke-linecap="round" transform="rotate(-90 512 512)"/>
    <path d="M448 548 L512 460 L576 548 M512 460 V590" fill="none" stroke="${a}" stroke-width="30" stroke-linecap="round" stroke-linejoin="round"/>
  `,
  "db-meter": (a, ink, soft) => `
    <path d="M244 636 A280 280 0 1 1 780 636" fill="none" stroke="${soft}" stroke-width="48" stroke-linecap="round"/>
    <path d="M244 636 A280 280 0 0 1 680 300" fill="none" stroke="${a}" stroke-width="48" stroke-linecap="round"/>
    <line x1="512" y1="620" x2="652" y2="396" stroke="${ink}" stroke-width="30" stroke-linecap="round"/>
    <circle cx="512" cy="620" r="46" fill="${a}" stroke="${ink}" stroke-width="20"/>
    <rect x="348" y="692" width="46" height="84" rx="18" fill="${a}"/>
    <rect x="424" y="660" width="46" height="116" rx="18" fill="${ink}"/>
    <rect x="500" y="680" width="46" height="96" rx="18" fill="${a}"/>
    <rect x="576" y="650" width="46" height="126" rx="18" fill="${ink}"/>
    <rect x="652" y="700" width="46" height="76" rx="18" fill="${a}"/>
  `,
  "spirit-level": (a, ink, soft) => `
    <rect x="196" y="380" width="632" height="264" rx="132" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <rect x="332" y="424" width="360" height="176" rx="88" fill="${a}" fill-opacity="0.3" stroke="${ink}" stroke-width="20"/>
    <line x1="428" y1="424" x2="428" y2="600" stroke="${ink}" stroke-width="18"/>
    <line x1="596" y1="424" x2="596" y2="600" stroke="${ink}" stroke-width="18"/>
    <circle cx="512" cy="512" r="64" fill="${a}" stroke="${ink}" stroke-width="20"/>
    <circle cx="490" cy="490" r="18" fill="#FFFFFF"/>
  `,
  "unit-ruler": (a, ink, soft) => `
    <g transform="rotate(-45 512 512)">
      <rect x="172" y="388" width="680" height="248" rx="44" fill="${soft}" stroke="${ink}" stroke-width="28"/>
      <line x1="272" y1="388" x2="272" y2="500" stroke="${ink}" stroke-width="24" stroke-linecap="round"/>
      <line x1="352" y1="388" x2="352" y2="462" stroke="${ink}" stroke-width="22" stroke-linecap="round"/>
      <line x1="432" y1="388" x2="432" y2="516" stroke="${a}" stroke-width="28" stroke-linecap="round"/>
      <line x1="512" y1="388" x2="512" y2="462" stroke="${ink}" stroke-width="22" stroke-linecap="round"/>
      <line x1="592" y1="388" x2="592" y2="516" stroke="${a}" stroke-width="28" stroke-linecap="round"/>
      <line x1="672" y1="388" x2="672" y2="462" stroke="${ink}" stroke-width="22" stroke-linecap="round"/>
      <line x1="752" y1="388" x2="752" y2="500" stroke="${ink}" stroke-width="24" stroke-linecap="round"/>
    </g>
  `,
  "vault-key": (a, ink, soft) => `
    <polygon points="368,216 656,216 808,368 808,656 656,808 368,808 216,656 216,368" fill="${soft}" stroke="${ink}" stroke-width="28" stroke-linejoin="round"/>
    <circle cx="512" cy="512" r="172" fill="none" stroke="${a}" stroke-width="30"/>
    <circle cx="512" cy="472" r="52" fill="${ink}"/>
    <path d="M482 512 L468 624 H556 L542 512 Z" fill="${ink}"/>
  `,
  "exif-lens": (a, ink, soft) => `
    <circle cx="512" cy="512" r="276" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <circle cx="512" cy="512" r="168" fill="none" stroke="${ink}" stroke-width="22"/>
    <path d="M512 248 L620 440 M740 380 L572 528 M740 644 L512 588 M512 776 L404 584 M284 644 L452 496 M284 380 L512 436" stroke="${ink}" stroke-width="20" stroke-linecap="round"/>
    <circle cx="512" cy="512" r="68" fill="${a}"/>
    <line x1="256" y1="768" x2="768" y2="256" stroke="${a}" stroke-width="34" stroke-linecap="round"/>
  `,
  "waveform-cut": (a, ink, soft) => `
    <rect x="220" y="452" width="44" height="120" rx="22" fill="${soft}"/>
    <rect x="292" y="372" width="44" height="280" rx="22" fill="${ink}"/>
    <rect x="364" y="292" width="44" height="440" rx="22" fill="${a}"/>
    <rect x="436" y="400" width="44" height="224" rx="22" fill="${ink}"/>
    <rect x="544" y="320" width="44" height="384" rx="22" fill="${a}"/>
    <rect x="616" y="388" width="44" height="248" rx="22" fill="${ink}"/>
    <rect x="688" y="440" width="44" height="144" rx="22" fill="${soft}"/>
    <rect x="760" y="476" width="44" height="72" rx="22" fill="${soft}"/>
    <line x1="512" y1="210" x2="512" y2="814" stroke="${a}" stroke-width="24" stroke-dasharray="28 18" stroke-linecap="round"/>
  `,
  "video-gif": (a, ink, soft) => `
    <rect x="220" y="292" width="584" height="440" rx="52" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <rect x="268" y="340" width="56" height="56" rx="12" fill="${ink}"/>
    <rect x="268" y="484" width="56" height="56" rx="12" fill="${ink}"/>
    <rect x="268" y="628" width="56" height="56" rx="12" fill="${ink}"/>
    <rect x="700" y="340" width="56" height="56" rx="12" fill="${ink}"/>
    <rect x="700" y="484" width="56" height="56" rx="12" fill="${ink}"/>
    <rect x="700" y="628" width="56" height="56" rx="12" fill="${ink}"/>
    <polygon points="452,412 628,512 452,612" fill="${a}" stroke="${ink}" stroke-width="22" stroke-linejoin="round"/>
  `,
  "calc-tape": (a, ink, soft) => `
    <path d="M312 200 H712 V796 L652 752 L584 796 L512 752 L440 796 L372 752 L312 796 Z" fill="${soft}" stroke="${ink}" stroke-width="26" stroke-linejoin="round"/>
    <line x1="384" y1="320" x2="640" y2="320" stroke="${ink}" stroke-width="26" stroke-linecap="round"/>
    <line x1="384" y1="408" x2="584" y2="408" stroke="${ink}" stroke-width="26" stroke-linecap="round"/>
    <rect x="384" y="480" width="256" height="84" rx="22" fill="${a}"/>
    <line x1="384" y1="636" x2="640" y2="636" stroke="${ink}" stroke-width="30" stroke-linecap="round"/>
  `,
  "world-overlap": (a, ink, soft) => `
    <circle cx="412" cy="512" r="204" fill="${soft}" stroke="${ink}" stroke-width="26"/>
    <circle cx="612" cy="512" r="204" fill="${a}" fill-opacity="0.45" stroke="${ink}" stroke-width="26"/>
    <path d="M412 400 V512 L480 564" fill="none" stroke="${ink}" stroke-width="28" stroke-linecap="round" stroke-linejoin="round"/>
    <path d="M612 420 V512 H688" fill="none" stroke="${ink}" stroke-width="28" stroke-linecap="round" stroke-linejoin="round"/>
  `,
  "phone-diag": (a, ink, soft) => `
    <rect x="316" y="200" width="392" height="624" rx="64" fill="${soft}" stroke="${ink}" stroke-width="28"/>
    <rect x="444" y="244" width="136" height="24" rx="12" fill="${ink}"/>
    <path d="M352 520 H432 L476 410 L536 620 L584 480 L620 520 H672" fill="none" stroke="${a}" stroke-width="30" stroke-linecap="round" stroke-linejoin="round"/>
    <circle cx="512" cy="744" r="28" fill="${a}"/>
  `
};
