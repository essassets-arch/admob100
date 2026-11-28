// Emperor #021 Carrom Clash — Local Figma Desktop Heritage Carrom Club UI Builder
// Zero MCP quota usage · Warm Chalk Ivory, Deep Club Emerald, Burnished Rosewood, Crimson Queen & Antique Brass

(async () => {
  function hexToRgb(hex) {
    const clean = hex.replace('#', '');
    return {
      r: parseInt(clean.slice(0, 2), 16) / 255,
      g: parseInt(clean.slice(2, 4), 16) / 255,
      b: parseInt(clean.slice(4, 6), 16) / 255
    };
  }

  const tokens = {
    'Canvas/WarmChalkIvory': '#FAF6F0',
    'Surface/IvoryPaper': '#FFFDF9',
    'Surface/BirchTray': '#EFE5D4',
    'Surface/ClubBaizeEmerald': '#12402F',
    'Ink/RosewoodPrimary': '#2A170D',
    'Ink/WalnutMuted': '#735A48',
    'Action/ClubEmeraldTop': '#16804B',
    'Action/ClubEmeraldBottom': '#0F5936',
    'Action/ClubEmeraldLip': '#093822',
    'Action/SaffronAmberTop': '#EA6C19',
    'Action/SaffronAmberBottom': '#C2410C',
    'Accent/AntiqueBrass': '#D97706',
    'Accent/CrimsonQueen': '#BE1D36',
    'Board/EnglishBirch': '#F2D9AE',
    'Board/IndianRosewood': '#4A2511'
  };

  const existingCols = await figma.variables.getLocalVariableCollectionsAsync();
  let col = existingCols.find((c) => c.name === 'Carrom Clash Club Tokens');
  if (!col) col = figma.variables.createVariableCollection('Carrom Clash Club Tokens');
  const modeId = col.modes[0].modeId;

  const existingVars = await figma.variables.getLocalVariablesAsync('COLOR');
  for (const [name, hex] of Object.entries(tokens)) {
    let v = existingVars.find((x) => x.variableCollectionId === col.id && x.name === name);
    if (!v) v = figma.variables.createVariable(name, col, 'COLOR');
    v.setValueForMode(modeId, hexToRgb(hex));
  }

  const screens = [
    { name: '01_Club_Lobby_Hub', subtitle: 'Mumbai Gymkhana · Club Baize Tray · Rosewood Kit Boxes' },
    { name: '02_Club_Table_Matchmaking', subtitle: '1v1 & 2v2 Pairs Private CAR-XXXX Table · Club Champions' },
    { name: '03_Live_Carrom_Board_HUD', subtitle: 'ZERO Banners · Real Rosewood Board, Coins & Pocket Badges' },
    { name: '04_Board_Cleared_Rematch', subtitle: 'Brass Carrom Board Trophy · Re-Rack & Rematch' },
    { name: '05_Club_Trick_Shots', subtitle: '20 Offline Carrom Trick Boards · Zero Energy Walls' },
    { name: '06_Striker_Kit_Bag', subtitle: '100% Cosmetic Strikers & Heritage Boards · Equal Weight' }
  ];

  await figma.loadFontAsync({ family: 'Inter', style: 'Bold' });
  await figma.loadFontAsync({ family: 'Inter', style: 'Regular' });

  const nodes = [];
  screens.forEach((s, idx) => {
    const colIdx = idx % 3;
    const rowIdx = Math.floor(idx / 3);
    const frame = figma.createFrame();
    frame.name = s.name;
    frame.resize(430, 932);
    frame.x = colIdx * 490;
    frame.y = rowIdx * 1010;
    frame.cornerRadius = 44;
    frame.fills = [{ type: 'SOLID', color: hexToRgb('#FAF6F0') }];

    const header = figma.createText();
    header.fontName = { family: 'Inter', style: 'Bold' };
    header.fontSize = 18;
    header.characters = s.name;
    header.fills = [{ type: 'SOLID', color: hexToRgb('#2A170D') }];
    header.x = 24;
    header.y = 60;
    frame.appendChild(header);

    const sub = figma.createText();
    sub.fontName = { family: 'Inter', style: 'Regular' };
    sub.fontSize = 12;
    sub.characters = s.subtitle;
    sub.fills = [{ type: 'SOLID', color: hexToRgb('#735A48') }];
    sub.x = 24;
    sub.y = 88;
    frame.appendChild(sub);

    const heroCard = figma.createRectangle();
    heroCard.name = '3D_Carrom_Hero_Slot';
    heroCard.resize(390, 390);
    heroCard.x = 20;
    heroCard.y = 132;
    heroCard.cornerRadius = 24;
    heroCard.fills = [{ type: 'SOLID', color: hexToRgb('#FFFDF9') }];
    heroCard.strokes = [{ type: 'SOLID', color: hexToRgb('#E5D8C3') }];
    frame.appendChild(heroCard);

    const cta = figma.createRectangle();
    cta.name = 'Primary_Club_Emerald_CTA';
    cta.resize(390, 68);
    cta.x = 20;
    cta.y = 556;
    cta.cornerRadius = 18;
    cta.fills = [{ type: 'SOLID', color: hexToRgb('#0F5936') }];
    frame.appendChild(cta);

    figma.currentPage.appendChild(frame);
    nodes.push(frame);
  });

  figma.viewport.scrollAndZoomIntoView(nodes);
  figma.notify('Carrom Clash Heritage Club: 15 Club Tokens + 6 430x932 Artboards Ready!');
  figma.closePlugin();
})();
