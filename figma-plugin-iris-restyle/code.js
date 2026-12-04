/**
 * IRIS Soft Restyle — run inside "IRIS Game UI" file
 * Soft gradients, faint borders, playful composition, 1920×1080
 */

const hex = (h) => {
  const n = h.replace("#", "");
  return {
    r: parseInt(n.slice(0, 2), 16) / 255,
    g: parseInt(n.slice(2, 4), 16) / 255,
    b: parseInt(n.slice(4, 6), 16) / 255,
  };
};

const C = {
  sky: hex("5BA4E8"),
  sky2: hex("9AD4F5"),
  lemon: hex("F5D76E"),
  lemon2: hex("FFE9A8"),
  mint: hex("7BC9A6"),
  mint2: hex("B8E8D4"),
  candy: hex("F2A0C0"),
  candy2: hex("FFD0E0"),
  cream: hex("FFF8F0"),
  blush: hex("FFE8F0"),
  white: hex("FFFFFF"),
  ink: hex("2A3A48"),
  soft: hex("F8D5E0"),
};

const softShadow = [
  {
    type: "DROP_SHADOW",
    color: { r: 0.35, g: 0.4, b: 0.5, a: 0.14 },
    offset: { x: 0, y: 12 },
    radius: 32,
    spread: 0,
    visible: true,
    blendMode: "NORMAL",
  },
];

function grad(c1, c2, angleDeg = 135) {
  const a = (angleDeg * Math.PI) / 180;
  return {
    type: "GRADIENT_LINEAR",
    gradientTransform: [
      [Math.cos(a), Math.sin(a), 0],
      [-Math.sin(a), Math.cos(a), 1],
    ],
    gradientStops: [
      { position: 0, color: { ...c1, a: 1 } },
      { position: 1, color: { ...c2, a: 1 } },
    ],
  };
}

function screenBg(f) {
  f.fills = [grad(C.cream, C.blush, 160)];
  f.clipsContent = true;
  // floating soft blobs
  const blobs = [
    { x: -120, y: -80, w: 520, h: 420, c1: C.sky2, c2: C.mint2, o: 0.45 },
    { x: 1380, y: -40, w: 640, h: 520, c1: C.candy2, c2: C.lemon2, o: 0.5 },
    { x: 1100, y: 620, w: 900, h: 700, c1: C.mint2, c2: C.sky2, o: 0.35 },
    { x: -80, y: 760, w: 480, h: 400, c1: C.lemon2, c2: C.candy2, o: 0.4 },
  ];
  for (const b of blobs) {
    const e = figma.createEllipse();
    e.resize(b.w, b.h);
    e.x = b.x;
    e.y = b.y;
    e.fills = [grad(b.c1, b.c2, 90)];
    e.opacity = b.o;
    try {
      e.effects = [{ type: "LAYER_BLUR", radius: 48, visible: true }];
    } catch (err) {
      e.effects = softShadow;
    }
    f.appendChild(e);
  }
  // soft mint dots (smaller, playful)
  for (let i = 0; i < 18; i++) {
    const d = figma.createEllipse();
    const s = 14 + (i % 5) * 10;
    d.resize(s, s);
    d.x = 1200 + (i % 6) * 90 + (i % 3) * 12;
    d.y = 480 + Math.floor(i / 6) * 100;
    d.fills = [{ type: "SOLID", color: C.mint }];
    d.opacity = 0.18 + (i % 4) * 0.06;
    f.appendChild(d);
  }
}

async function loadFonts() {
  await figma.loadFontAsync({ family: "Fredoka", style: "Bold" });
  await figma.loadFontAsync({ family: "Nunito", style: "Bold" });
  await figma.loadFontAsync({ family: "Nunito", style: "ExtraBold" });
  await figma.loadFontAsync({ family: "Caveat", style: "Bold" });
}

function text(chars, opts = {}) {
  const t = figma.createText();
  t.fontName = opts.font || { family: "Nunito", style: "Bold" };
  t.characters = chars;
  t.fontSize = opts.size || 18;
  t.fills = [{ type: "SOLID", color: opts.color || C.ink }];
  if (opts.opacity != null) t.opacity = opts.opacity;
  return t;
}

function softPill(label, c1, c2, ink = false) {
  const b = figma.createFrame();
  b.layoutMode = "HORIZONTAL";
  b.primaryAxisAlignItems = "CENTER";
  b.counterAxisAlignItems = "CENTER";
  b.paddingLeft = 36;
  b.paddingRight = 36;
  b.paddingTop = 16;
  b.paddingBottom = 16;
  b.cornerRadius = 999;
  b.fills = [grad(c1, c2, 120)];
  b.strokes = [{ type: "SOLID", color: C.white, opacity: 0.35 }];
  b.strokeWeight = 1.5;
  b.effects = softShadow;
  const t = text(label, {
    font: { family: "Nunito", style: "ExtraBold" },
    size: 20,
    color: ink ? C.ink : C.white,
  });
  b.appendChild(t);
  b.layoutSizingHorizontal = "HUG";
  b.layoutSizingVertical = "HUG";
  return b;
}

function softField(label, placeholder) {
  const row = figma.createFrame();
  row.layoutMode = "VERTICAL";
  row.itemSpacing = 8;
  row.primaryAxisSizingMode = "AUTO";
  row.counterAxisSizingMode = "FIXED";
  row.resizeWithoutConstraints(440, 78);
  row.fills = [];
  row.appendChild(
    text(label, { font: { family: "Nunito", style: "ExtraBold" }, size: 14, opacity: 0.7 })
  );
  const inp = figma.createFrame();
  inp.layoutMode = "HORIZONTAL";
  inp.counterAxisAlignItems = "CENTER";
  inp.paddingLeft = 22;
  inp.paddingRight = 22;
  inp.paddingTop = 14;
  inp.paddingBottom = 14;
  inp.cornerRadius = 28;
  inp.fills = [{ type: "SOLID", color: C.white, opacity: 0.7 }];
  inp.strokes = [{ type: "SOLID", color: C.sky, opacity: 0.22 }];
  inp.strokeWeight = 1.5;
  inp.effects = [
    {
      type: "DROP_SHADOW",
      color: { r: 0.4, g: 0.5, b: 0.6, a: 0.08 },
      offset: { x: 0, y: 6 },
      radius: 16,
      spread: 0,
      visible: true,
      blendMode: "NORMAL",
    },
  ];
  inp.resizeWithoutConstraints(440, 52);
  inp.appendChild(text(placeholder, { size: 16, opacity: 0.4 }));
  inp.layoutSizingHorizontal = "FIXED";
  inp.layoutSizingVertical = "HUG";
  row.appendChild(inp);
  return row;
}

function softSelect(label, value) {
  const row = softField(label, value);
  // swap last child content slightly — reuse field look
  const inp = row.children[1];
  if (inp && "children" in inp) {
    for (const c of [...inp.children]) c.remove();
    const inner = figma.createFrame();
    inner.layoutMode = "HORIZONTAL";
    inner.primaryAxisAlignItems = "SPACE_BETWEEN";
    inner.counterAxisAlignItems = "CENTER";
    inner.fills = [];
    inner.resizeWithoutConstraints(396, 24);
    inner.appendChild(text(value, { size: 16 }));
    inner.appendChild(text("▾", { size: 16, color: C.sky }));
    inner.layoutSizingHorizontal = "FILL";
    inner.layoutSizingVertical = "HUG";
    inp.appendChild(inner);
  }
  return row;
}

function makeLogo() {
  const logo = figma.createFrame();
  logo.layoutMode = "HORIZONTAL";
  logo.itemSpacing = 12;
  logo.primaryAxisAlignItems = "CENTER";
  logo.counterAxisAlignItems = "CENTER";
  logo.fills = [];
  const pairs = [
    [C.sky, C.sky2],
    [C.lemon, C.lemon2],
    [C.mint, C.mint2],
    [C.candy, C.candy2],
  ];
  const letters = ["I", "R", "I", "S"];
  for (let i = 0; i < 4; i++) {
    const circle = figma.createFrame();
    circle.resize(112, 112);
    circle.cornerRadius = 999;
    circle.fills = [grad(pairs[i][0], pairs[i][1], 130)];
    circle.strokes = [{ type: "SOLID", color: C.white, opacity: 0.4 }];
    circle.strokeWeight = 2;
    circle.effects = [
      {
        type: "DROP_SHADOW",
        color: { r: 1, g: 0.85, b: 0.9, a: 0.5 },
        offset: { x: 0, y: 0 },
        radius: 22,
        spread: 2,
        visible: true,
        blendMode: "NORMAL",
      },
    ];
    circle.layoutMode = "HORIZONTAL";
    circle.primaryAxisAlignItems = "CENTER";
    circle.counterAxisAlignItems = "CENTER";
    circle.appendChild(
      text(letters[i], { font: { family: "Fredoka", style: "Bold" }, size: 52, color: C.white })
    );
    logo.appendChild(circle);
  }
  logo.layoutSizingHorizontal = "HUG";
  logo.layoutSizingVertical = "HUG";
  return logo;
}

function softPreview() {
  const preview = figma.createFrame();
  preview.resize(480, 720);
  preview.cornerRadius = 64;
  preview.fills = [grad(C.soft, C.white, 180)];
  preview.strokes = [{ type: "SOLID", color: C.lemon, opacity: 0.3 }];
  preview.strokeWeight = 2;
  preview.effects = [
    ...softShadow,
    {
      type: "DROP_SHADOW",
      color: { r: 0.96, g: 0.84, b: 0.43, a: 0.35 },
      offset: { x: 0, y: 0 },
      radius: 36,
      spread: 4,
      visible: true,
      blendMode: "NORMAL",
    },
  ];
  preview.clipsContent = true;
  for (let row = 0; row < 11; row++) {
    for (let col = 0; col < 7; col++) {
      if ((row + col) % 2 === 0) {
        const r = figma.createRectangle();
        r.resize(72, 72);
        r.x = col * 72;
        r.y = row * 72;
        r.fills = [{ type: "SOLID", color: C.white, opacity: 0.4 }];
        preview.appendChild(r);
      }
    }
  }
  const sil = figma.createEllipse();
  sil.resize(150, 150);
  sil.x = 165;
  sil.y = 210;
  sil.fills = [grad(C.sky2, C.candy2, 45)];
  sil.opacity = 0.75;
  preview.appendChild(sil);
  const body = figma.createRectangle();
  body.resize(190, 250);
  body.cornerRadius = 95;
  body.x = 145;
  body.y = 330;
  body.fills = [grad(C.sky, C.mint2, 200)];
  body.opacity = 0.55;
  preview.appendChild(body);
  const pl = text("角色預覽", {
    font: { family: "Nunito", style: "ExtraBold" },
    size: 20,
    opacity: 0.5,
  });
  pl.x = 180;
  pl.y = 620;
  preview.appendChild(pl);
  return preview;
}

function glassPanel(w, pad = 40) {
  const p = figma.createFrame();
  p.layoutMode = "VERTICAL";
  p.itemSpacing = 18;
  p.paddingLeft = pad;
  p.paddingRight = pad;
  p.paddingTop = pad;
  p.paddingBottom = pad;
  p.cornerRadius = 48;
  p.fills = [{ type: "SOLID", color: C.white, opacity: 0.55 }];
  p.strokes = [{ type: "SOLID", color: C.white, opacity: 0.55 }];
  p.strokeWeight = 1.5;
  p.effects = softShadow;
  p.resizeWithoutConstraints(w, 200);
  return p;
}

function makeScreen(name, x, page) {
  const f = figma.createFrame();
  f.name = name;
  f.resize(1920, 1080);
  f.x = x;
  f.y = 0;
  screenBg(f);
  page.appendChild(f);
  return f;
}

async function buildOnboarding(page) {
  // clear old screens
  for (const n of [...page.children]) n.remove();

  // 01
  {
    const s = makeScreen("01 Main Menu · First Visit", 0, page);
    const logo = makeLogo();
    logo.x = 704;
    logo.y = 250;
    s.appendChild(logo);
    const sub = text("歡迎來到 IRIS", {
      font: { family: "Caveat", style: "Bold" },
      size: 44,
      color: C.candy,
    });
    sub.x = 820;
    sub.y = 410;
    s.appendChild(sub);
    const tip = text("點擊標題開始設定你的角色", { size: 20, opacity: 0.65 });
    tip.x = 760;
    tip.y = 480;
    s.appendChild(tip);
    const cta = softPill("點一下進入 →", C.lemon, C.candy2, true);
    cta.x = 820;
    cta.y = 560;
    s.appendChild(cta);
    // playful floating accent
    const star = figma.createEllipse();
    star.resize(64, 64);
    star.x = 1180;
    star.y = 280;
    star.fills = [grad(C.lemon, C.candy, 45)];
    star.opacity = 0.85;
    star.effects = softShadow;
    s.appendChild(star);
  }

  // 02
  {
    const s = makeScreen("02 Main Menu · Return", 2100, page);
    const logo = makeLogo();
    logo.x = 704;
    logo.y = 230;
    s.appendChild(logo);
    const sub = text("歡迎回來", {
      font: { family: "Caveat", style: "Bold" },
      size: 42,
      color: C.candy,
    });
    sub.x = 860;
    sub.y = 390;
    s.appendChild(sub);
    const cta = softPill("開始遊戲", C.sky, C.mint);
    cta.x = 830;
    cta.y = 500;
    s.appendChild(cta);
  }

  // 03 Story
  {
    const s = makeScreen("03 Story Intro", 4200, page);
    const panel = glassPanel(820, 48);
    panel.primaryAxisAlignItems = "CENTER";
    panel.counterAxisAlignItems = "CENTER";
    panel.fills = [grad(C.sky, C.mint, 140)];
    panel.appendChild(
      text("故事背景介紹", {
        font: { family: "Fredoka", style: "Bold" },
        size: 40,
        color: C.white,
      })
    );
    const body = text("動畫介紹 · 這座島嶼沒有標準答案，\n每一步都值得被珍視。", {
      size: 22,
      color: C.white,
    });
    body.textAlignHorizontal = "CENTER";
    panel.appendChild(body);
    panel.layoutSizingHorizontal = "FIXED";
    panel.layoutSizingVertical = "HUG";
    panel.resizeWithoutConstraints(820, 360);
    panel.x = 550;
    panel.y = 240;
    s.appendChild(panel);
    const skip = softPill("跳過", C.candy, C.candy2);
    skip.x = 680;
    skip.y = 720;
    s.appendChild(skip);
    const cont = softPill("繼續", C.lemon, C.mint2, true);
    cont.x = 980;
    cont.y = 720;
    s.appendChild(cont);
  }

  // 04 Agreement
  {
    const s = makeScreen("04 Agreement", 6300, page);
    const panel = glassPanel(860, 40);
    panel.appendChild(
      text("同意協議和免責聲明", {
        font: { family: "Fredoka", style: "Bold" },
        size: 30,
      })
    );
    const box = figma.createFrame();
    box.layoutMode = "VERTICAL";
    box.paddingLeft = 22;
    box.paddingRight = 22;
    box.paddingTop = 18;
    box.paddingBottom = 18;
    box.cornerRadius = 28;
    box.fills = [{ type: "SOLID", color: C.cream, opacity: 0.85 }];
    box.resizeWithoutConstraints(760, 280);
    const terms = text(
      "本遊戲為療癒向社群體驗原型。\n請尊重其他玩家，勿分享個人隱私。\n內容僅供娛樂與自我探索，不構成醫療建議。\n繼續即表示你已閱讀並同意相關條款。",
      { size: 17 }
    );
    terms.resize(716, 240);
    terms.textAutoResize = "HEIGHT";
    box.appendChild(terms);
    box.layoutSizingHorizontal = "FIXED";
    box.layoutSizingVertical = "FIXED";
    panel.appendChild(box);
    const check = figma.createFrame();
    check.layoutMode = "HORIZONTAL";
    check.itemSpacing = 12;
    check.counterAxisAlignItems = "CENTER";
    check.fills = [];
    const sq = figma.createRectangle();
    sq.resize(28, 28);
    sq.cornerRadius = 10;
    sq.fills = [grad(C.lemon, C.mint2, 90)];
    sq.effects = softShadow;
    check.appendChild(sq);
    check.appendChild(
      text("我已閱讀並同意", { font: { family: "Nunito", style: "ExtraBold" }, size: 17 })
    );
    check.layoutSizingHorizontal = "HUG";
    check.layoutSizingVertical = "HUG";
    panel.appendChild(check);
    panel.layoutSizingHorizontal = "FIXED";
    panel.layoutSizingVertical = "HUG";
    panel.x = 530;
    panel.y = 140;
    s.appendChild(panel);
    const cont = softPill("繼續", C.mint, C.sky);
    cont.x = 860;
    cont.y = 900;
    s.appendChild(cont);
  }

  // 05 Profile 1
  {
    const s = makeScreen("05 Create · Profile 1", 8400, page);
    const panel = glassPanel(560, 36);
    panel.fills = [{ type: "SOLID", color: C.white, opacity: 0.62 }];
    panel.appendChild(
      text("Profile (1 of 2)", { font: { family: "Fredoka", style: "Bold" }, size: 28 })
    );
    panel.appendChild(softField("Name", "你的名字"));
    panel.appendChild(softField("Birthday", "YYYY-MM-DD"));
    panel.appendChild(softSelect("Gender", "Select"));
    panel.appendChild(softSelect("Orientation", "Select"));
    panel.appendChild(softPill("Next", C.sky, C.mint));
    panel.layoutSizingHorizontal = "FIXED";
    panel.layoutSizingVertical = "HUG";
    panel.x = 680;
    panel.y = 100;
    s.appendChild(panel);
  }

  // 06 Profile 2
  {
    const s = makeScreen("06 Create · Profile 2", 10500, page);
    const panel = glassPanel(560, 36);
    panel.appendChild(
      text("Profile (2 of 2)", { font: { family: "Fredoka", style: "Bold" }, size: 28 })
    );
    panel.appendChild(softSelect("Pronoun", "Select"));
    const vis = figma.createFrame();
    vis.layoutMode = "HORIZONTAL";
    vis.itemSpacing = 14;
    vis.counterAxisAlignItems = "CENTER";
    vis.primaryAxisAlignItems = "SPACE_BETWEEN";
    vis.paddingLeft = 20;
    vis.paddingRight = 20;
    vis.paddingTop = 14;
    vis.paddingBottom = 14;
    vis.cornerRadius = 28;
    vis.fills = [{ type: "SOLID", color: C.white, opacity: 0.75 }];
    vis.strokes = [{ type: "SOLID", color: C.sky, opacity: 0.2 }];
    vis.strokeWeight = 1.5;
    vis.resizeWithoutConstraints(440, 60);
    vis.appendChild(text("公開簡介", { font: { family: "Nunito", style: "ExtraBold" }, size: 16 }));
    const toggle = figma.createFrame();
    toggle.resize(58, 32);
    toggle.cornerRadius = 999;
    toggle.fills = [grad(C.mint, C.sky2, 90)];
    const knob = figma.createEllipse();
    knob.resize(24, 24);
    knob.x = 28;
    knob.y = 4;
    knob.fills = [{ type: "SOLID", color: C.white }];
    toggle.appendChild(knob);
    vis.appendChild(toggle);
    vis.appendChild(text("／隱藏", { size: 14, opacity: 0.55 }));
    vis.layoutSizingHorizontal = "FIXED";
    vis.layoutSizingVertical = "HUG";
    panel.appendChild(vis);
    panel.appendChild(softPill("Next", C.candy, C.lemon2, true));
    panel.layoutSizingHorizontal = "FIXED";
    panel.layoutSizingVertical = "HUG";
    panel.x = 680;
    panel.y = 180;
    s.appendChild(panel);
  }

  // 07 Appearance
  {
    const s = makeScreen("07 Create · Appearance", 12600, page);
    const title = text("Clothing Customization", {
      font: { family: "Fredoka", style: "Bold" },
      size: 34,
    });
    title.x = 100;
    title.y = 56;
    s.appendChild(title);
    const preview = softPreview();
    preview.x = 100;
    preview.y = 140;
    s.appendChild(preview);
    const right = glassPanel(680, 28);
    right.itemSpacing = 12;
    const opts = [
      ["Skin", "Light"],
      ["Eye Type", "Double Eyelid"],
      ["Hair", "Short"],
      ["Top", "T-Shirt"],
      ["Bottom", "Pants"],
      ["Shoes", "Sneakers"],
      ["Accessories", "None"],
    ];
    for (const [a, b] of opts) right.appendChild(softSelect(a, b));
    right.appendChild(softPill("Complete", C.mint, C.sky));
    right.layoutSizingHorizontal = "FIXED";
    right.layoutSizingVertical = "HUG";
    right.x = 640;
    right.y = 120;
    s.appendChild(right);
  }
}

async function buildIsland(page) {
  for (const n of [...page.children]) n.remove();

  function islandBg(name, x) {
    const s = figma.createFrame();
    s.name = name;
    s.resize(1920, 1080);
    s.x = x;
    s.y = 0;
    s.fills = [grad(hex("A8D8F0"), hex("7EC0E0"), 180)];
    s.clipsContent = true;
    const land = figma.createEllipse();
    land.resize(1700, 780);
    land.x = 110;
    land.y = 400;
    land.fills = [grad(hex("A8E0B4"), hex("7BC9A6"), 90)];
    land.opacity = 0.95;
    s.appendChild(land);
    const sand = figma.createEllipse();
    sand.resize(980, 320);
    sand.x = 470;
    sand.y = 680;
    sand.fills = [grad(hex("F5E6B8"), hex("F0D090"), 90)];
    sand.opacity = 0.9;
    s.appendChild(sand);
    page.appendChild(s);
    return s;
  }

  // 08 HUD
  {
    const s = islandBg("08 Main Island HUD", 0);
    const board = softPill("公告欄", C.candy, C.lemon2, true);
    board.x = 56;
    board.y = 48;
    s.appendChild(board);
    const chat = softPill("聊天室", C.sky, C.mint);
    chat.x = 220;
    chat.y = 48;
    s.appendChild(chat);
    const tip = softPill("靠近公告欄按 E 互動", C.lemon2, C.white, true);
    tip.x = 700;
    tip.y = 960;
    tip.opacity = 0.95;
    s.appendChild(tip);
  }

  // 09 Bulletin
  {
    const s = islandBg("09 Bulletin Board Menu", 2100);
    const dim = figma.createRectangle();
    dim.resize(1920, 1080);
    dim.fills = [{ type: "SOLID", color: C.ink, opacity: 0.28 }];
    s.appendChild(dim);
    const panel = glassPanel(480, 40);
    panel.primaryAxisAlignItems = "CENTER";
    panel.counterAxisAlignItems = "CENTER";
    panel.fills = [grad(C.candy, C.candy2, 160)];
    panel.appendChild(
      text("公告欄", { font: { family: "Fredoka", style: "Bold" }, size: 36, color: C.white })
    );
    panel.appendChild(softPill("分享牆", C.sky, C.sky2));
    panel.appendChild(softPill("自訂角色", C.mint, C.mint2));
    panel.appendChild(softPill("心情收集站", C.lemon, C.lemon2, true));
    panel.appendChild(softPill("關閉", hex("9AA4AE"), hex("B8C0C8")));
    panel.layoutSizingHorizontal = "FIXED";
    panel.layoutSizingVertical = "HUG";
    panel.x = 720;
    panel.y = 220;
    s.appendChild(panel);
  }

  // 10 Share Wall
  {
    const s = makeScreen("10 Share Wall", 4200, page);
    const header = figma.createFrame();
    header.layoutMode = "HORIZONTAL";
    header.primaryAxisAlignItems = "SPACE_BETWEEN";
    header.counterAxisAlignItems = "CENTER";
    header.paddingLeft = 48;
    header.paddingRight = 48;
    header.resizeWithoutConstraints(1920, 96);
    header.fills = [grad(C.sky, C.mint, 90)];
    header.appendChild(
      text("分享牆", { font: { family: "Fredoka", style: "Bold" }, size: 32, color: C.white })
    );
    header.appendChild(softPill("返回", C.candy, C.candy2));
    header.layoutSizingHorizontal = "FIXED";
    header.layoutSizingVertical = "FIXED";
    s.appendChild(header);
    const feed = figma.createFrame();
    feed.layoutMode = "VERTICAL";
    feed.itemSpacing = 18;
    feed.x = 260;
    feed.y = 140;
    feed.fills = [];
    const posts = [
      ["匿名海星", "今天第一次踏進主島，陽光好暖。"],
      ["島民A", "分享牆可以放心情與小故事～"],
      ["匿名漂流瓶", "慢慢來也沒關係。"],
    ];
    for (const [n, b] of posts) {
      const card = glassPanel(1400, 24);
      card.itemSpacing = 8;
      card.resizeWithoutConstraints(1400, 100);
      card.appendChild(text(n, { font: { family: "Nunito", style: "ExtraBold" }, size: 14, color: C.sky }));
      card.appendChild(text(b, { size: 19 }));
      card.layoutSizingHorizontal = "FIXED";
      card.layoutSizingVertical = "HUG";
      feed.appendChild(card);
    }
    feed.layoutSizingHorizontal = "HUG";
    feed.layoutSizingVertical = "HUG";
    s.appendChild(feed);
    const composer = figma.createFrame();
    composer.layoutMode = "HORIZONTAL";
    composer.itemSpacing = 16;
    composer.counterAxisAlignItems = "CENTER";
    composer.x = 260;
    composer.y = 940;
    composer.fills = [];
    const inp = softField("", "寫下一則分享…");
    // use only input part - simplify
    const bar = figma.createFrame();
    bar.layoutMode = "HORIZONTAL";
    bar.counterAxisAlignItems = "CENTER";
    bar.paddingLeft = 24;
    bar.paddingRight = 24;
    bar.cornerRadius = 28;
    bar.fills = [{ type: "SOLID", color: C.white, opacity: 0.75 }];
    bar.strokes = [{ type: "SOLID", color: C.sky, opacity: 0.22 }];
    bar.strokeWeight = 1.5;
    bar.effects = softShadow;
    bar.resizeWithoutConstraints(1100, 56);
    bar.appendChild(text("寫下一則分享…", { size: 16, opacity: 0.4 }));
    bar.layoutSizingHorizontal = "FIXED";
    bar.layoutSizingVertical = "FIXED";
    composer.appendChild(bar);
    composer.appendChild(softPill("發布", C.mint, C.sky));
    composer.layoutSizingHorizontal = "HUG";
    composer.layoutSizingVertical = "HUG";
    s.appendChild(composer);
  }

  // 11 Customize
  {
    const s = makeScreen("11 Customize Character", 6300, page);
    const title = text("自訂角色", { font: { family: "Fredoka", style: "Bold" }, size: 34 });
    title.x = 100;
    title.y = 56;
    s.appendChild(title);
    const preview = softPreview();
    preview.x = 100;
    preview.y = 140;
    s.appendChild(preview);
    const right = glassPanel(680, 28);
    right.itemSpacing = 12;
    for (const [a, b] of [
      ["Skin", "Light"],
      ["Eye Type", "Double Eyelid"],
      ["Hair", "Short"],
      ["Top", "T-Shirt"],
      ["Bottom", "Pants"],
      ["Shoes", "Sneakers"],
      ["Accessories", "None"],
    ])
      right.appendChild(softSelect(a, b));
    right.appendChild(softPill("完成", C.mint, C.candy));
    right.layoutSizingHorizontal = "FIXED";
    right.layoutSizingVertical = "HUG";
    right.x = 640;
    right.y = 120;
    s.appendChild(right);
  }

  // 12 Mood
  {
    const s = makeScreen("12 Mood Station", 8400, page);
    const panel = glassPanel(900, 44);
    panel.primaryAxisAlignItems = "CENTER";
    panel.counterAxisAlignItems = "CENTER";
    panel.fills = [grad(C.lemon2, C.candy2, 140)];
    panel.appendChild(
      text("心情收集站", { font: { family: "Fredoka", style: "Bold" }, size: 38 })
    );
    panel.appendChild(text("今天的心情是？", { size: 20, opacity: 0.7 }));
    const grid = figma.createFrame();
    grid.layoutMode = "HORIZONTAL";
    grid.layoutWrap = "WRAP";
    grid.itemSpacing = 14;
    grid.counterAxisSpacing = 14;
    grid.primaryAxisSizingMode = "FIXED";
    grid.counterAxisSizingMode = "AUTO";
    grid.resizeWithoutConstraints(760, 220);
    grid.fills = [];
    const moods = [
      ["Happy", C.candy, C.lemon2],
      ["Calm", C.mint, C.mint2],
      ["Sad", C.sky, C.sky2],
      ["Excited", hex("F0A060"), C.lemon2],
      ["Anxious", hex("C0A0E0"), C.candy2],
      ["Angry", hex("E07070"), C.candy],
    ];
    for (const [lab, a, b] of moods) grid.appendChild(softPill(lab, a, b, true));
    grid.layoutSizingHorizontal = "FIXED";
    grid.layoutSizingVertical = "HUG";
    panel.appendChild(grid);
    panel.appendChild(softPill("返回", C.sky, C.mint));
    panel.layoutSizingHorizontal = "FIXED";
    panel.layoutSizingVertical = "HUG";
    panel.x = 510;
    panel.y = 160;
    s.appendChild(panel);
  }

  // 13 Chat
  {
    const s = figma.createFrame();
    s.name = "13 Chat Room";
    s.resize(1920, 1080);
    s.x = 10500;
    s.y = 0;
    s.fills = [grad(C.cream, C.blush, 160)];
    s.clipsContent = true;
    page.appendChild(s);

    const rail = figma.createFrame();
    rail.layoutMode = "VERTICAL";
    rail.itemSpacing = 12;
    rail.paddingLeft = 22;
    rail.paddingRight = 22;
    rail.paddingTop = 32;
    rail.paddingBottom = 32;
    rail.resizeWithoutConstraints(300, 1080);
    rail.fills = [grad(C.sky, hex("6BB8E8"), 180)];
    rail.appendChild(
      text("聊天室", { font: { family: "Fredoka", style: "Bold" }, size: 28, color: C.white })
    );
    rail.appendChild(text("各群體分開空間", { size: 13, color: C.white, opacity: 0.85 }));
    const channels = ["主島大廳", "島1 圈子", "島2 圈子", "島3 圈子"];
    for (let i = 0; i < channels.length; i++) {
      const ch = figma.createFrame();
      ch.layoutMode = "HORIZONTAL";
      ch.primaryAxisAlignItems = "CENTER";
      ch.paddingLeft = 16;
      ch.paddingRight = 16;
      ch.paddingTop = 12;
      ch.paddingBottom = 12;
      ch.cornerRadius = 22;
      ch.fills = [
        i === 0
          ? grad(C.lemon, C.lemon2, 90)
          : { type: "SOLID", color: C.white, opacity: 0.85 },
      ];
      ch.strokes = [{ type: "SOLID", color: C.white, opacity: 0.35 }];
      ch.strokeWeight = 1;
      ch.effects = softShadow;
      ch.resizeWithoutConstraints(250, 46);
      ch.appendChild(
        text(channels[i], { font: { family: "Nunito", style: "ExtraBold" }, size: 15 })
      );
      ch.layoutSizingHorizontal = "FIXED";
      ch.layoutSizingVertical = "HUG";
      rail.appendChild(ch);
    }
    rail.layoutSizingHorizontal = "FIXED";
    rail.layoutSizingVertical = "FIXED";
    s.appendChild(rail);

    const main = figma.createFrame();
    main.layoutMode = "VERTICAL";
    main.itemSpacing = 18;
    main.paddingLeft = 48;
    main.paddingRight = 48;
    main.paddingTop = 36;
    main.paddingBottom = 28;
    main.x = 300;
    main.y = 0;
    main.resizeWithoutConstraints(1620, 1080);
    main.fills = [];
    const head = figma.createFrame();
    head.layoutMode = "HORIZONTAL";
    head.primaryAxisAlignItems = "SPACE_BETWEEN";
    head.counterAxisAlignItems = "CENTER";
    head.resizeWithoutConstraints(1520, 64);
    head.fills = [];
    head.appendChild(
      text("主島大廳", { font: { family: "Fredoka", style: "Bold" }, size: 34 })
    );
    head.appendChild(softPill("關閉", C.candy, C.candy2));
    head.layoutSizingHorizontal = "FIXED";
    head.layoutSizingVertical = "HUG";
    main.appendChild(head);

    const msgs = figma.createFrame();
    msgs.layoutMode = "VERTICAL";
    msgs.itemSpacing = 14;
    msgs.resizeWithoutConstraints(1520, 780);
    msgs.fills = [];
    const samples = [
      ["海星", "嗨～剛進島有點緊張", C.mint, C.mint2],
      ["漂流瓶", "慢慢探索就好！", C.sky, C.sky2],
      ["你", "謝謝，我先去看看公告欄", C.candy, C.candy2],
    ];
    for (const [n, b, a, c] of samples) {
      const bubble = figma.createFrame();
      bubble.layoutMode = "VERTICAL";
      bubble.itemSpacing = 6;
      bubble.paddingLeft = 22;
      bubble.paddingRight = 22;
      bubble.paddingTop = 14;
      bubble.paddingBottom = 14;
      bubble.cornerRadius = 26;
      bubble.bottomLeftRadius = 8;
      bubble.fills = [grad(a, c, 140)];
      bubble.strokes = [{ type: "SOLID", color: C.white, opacity: 0.4 }];
      bubble.strokeWeight = 1;
      bubble.effects = softShadow;
      bubble.appendChild(
        text(n, { font: { family: "Nunito", style: "ExtraBold" }, size: 13, opacity: 0.65 })
      );
      bubble.appendChild(text(b, { size: 17 }));
      bubble.layoutSizingHorizontal = "HUG";
      bubble.layoutSizingVertical = "HUG";
      msgs.appendChild(bubble);
    }
    msgs.layoutSizingHorizontal = "FIXED";
    msgs.layoutSizingVertical = "FIXED";
    main.appendChild(msgs);

    const composer = figma.createFrame();
    composer.layoutMode = "HORIZONTAL";
    composer.itemSpacing = 14;
    composer.counterAxisAlignItems = "CENTER";
    composer.resizeWithoutConstraints(1520, 64);
    composer.fills = [];
    const bar = figma.createFrame();
    bar.layoutMode = "HORIZONTAL";
    bar.counterAxisAlignItems = "CENTER";
    bar.paddingLeft = 24;
    bar.paddingRight = 24;
    bar.cornerRadius = 28;
    bar.fills = [{ type: "SOLID", color: C.white, opacity: 0.75 }];
    bar.strokes = [{ type: "SOLID", color: C.sky, opacity: 0.22 }];
    bar.strokeWeight = 1.5;
    bar.effects = softShadow;
    bar.resizeWithoutConstraints(1280, 56);
    bar.appendChild(text("輸入訊息…", { size: 16, opacity: 0.4 }));
    bar.layoutSizingHorizontal = "FILL";
    bar.layoutSizingVertical = "FIXED";
    composer.appendChild(bar);
    composer.appendChild(softPill("送出", C.mint, C.sky));
    composer.layoutSizingHorizontal = "FIXED";
    composer.layoutSizingVertical = "HUG";
    main.appendChild(composer);
    main.layoutSizingHorizontal = "FIXED";
    main.layoutSizingVertical = "FIXED";
    s.appendChild(main);
  }
}

(async () => {
  try {
    await loadFonts();
    const onb = figma.root.children.find((p) => p.name.includes("Onboarding"));
    const island = figma.root.children.find((p) => p.name.includes("Island"));
    if (!onb || !island) {
      figma.closePlugin("找不到 01 Onboarding / 02 Island Social 頁面，請在 IRIS Game UI 檔內執行。");
      return;
    }
    await figma.setCurrentPageAsync(onb);
    await buildOnboarding(onb);
    await figma.setCurrentPageAsync(island);
    await buildIsland(island);
    figma.closePlugin("IRIS Soft Restyle 完成：柔邊＋漸變＋趣味構圖已套用到 01–13。");
  } catch (e) {
    figma.closePlugin("錯誤：" + (e && e.message ? e.message : String(e)));
  }
})();
