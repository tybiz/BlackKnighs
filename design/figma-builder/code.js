// Finishes the "Black Knights – UI Specification & Prototype" file: the online screens, every prototype
// interaction, and the specification page (overview, user flows, navigation, wireframes, style guide).
// Run it in that file: Plugins > Development > Import plugin from manifest, then run it. Safe to run again:
// it first removes what it generated before.

const W = 1280, H = 720, COL = 1400, ROW = 920;
const SPEC_PREFIX = 'Spec · ';
const ONLINE_SCREENS = ['11 Log In', '12 Register', '13 Confirm Email', '14 Lobby', '15 Searching', '16 Profile'];

let colors = {}, styles = {}, comps = {};

// ---------- basics ----------

function paint(name) {
  const variable = colors[name];
  if (!variable) throw new Error('Missing color variable ' + name);
  return figma.variables.setBoundVariableForPaint({ type: 'SOLID', color: { r: 0, g: 0, b: 0 } }, 'color', variable);
}

function solid(hex, opacity) {
  const c = { r: parseInt(hex.slice(1, 3), 16) / 255, g: parseInt(hex.slice(3, 5), 16) / 255, b: parseInt(hex.slice(5, 7), 16) / 255 };
  return opacity === undefined ? { type: 'SOLID', color: c } : { type: 'SOLID', color: c, opacity };
}

async function text(value, style, color, width) {
  const t = figma.createText();
  await t.setTextStyleIdAsync(styles[style].id);
  t.characters = value;
  t.fills = [paint(color)];
  if (width) { t.resize(width, t.height); t.textAutoResize = 'HEIGHT'; }
  return t;
}

// Documentation text (Inter, dark on paper) for the specification page.
async function doc(value, size, weight, color, width) {
  const t = figma.createText();
  t.fontName = { family: 'Inter', style: weight || 'Regular' };
  t.fontSize = size;
  t.lineHeight = { unit: 'PERCENT', value: 145 };
  t.characters = value;
  t.fills = [solid(color || '#1A1A1F')];
  if (width) { t.resize(width, t.height); t.textAutoResize = 'HEIGHT'; }
  return t;
}

function stack(direction, options) {
  const f = figma.createFrame();
  f.layoutMode = direction;
  f.primaryAxisSizingMode = 'AUTO';
  f.counterAxisSizingMode = 'AUTO';
  f.fills = [];
  f.clipsContent = false;
  const o = options || {};
  f.itemSpacing = o.gap || 0;
  f.paddingLeft = f.paddingRight = o.padX !== undefined ? o.padX : (o.pad || 0);
  f.paddingTop = f.paddingBottom = o.padY !== undefined ? o.padY : (o.pad || 0);
  if (o.name) f.name = o.name;
  if (o.align) f.counterAxisAlignItems = o.align;
  return f;
}
const col = o => stack('VERTICAL', o);
const row = o => stack('HORIZONTAL', o);

function at(parent, node, x, y) { parent.appendChild(node); node.x = x; node.y = y; return node; }

function make(key, props, variant) {
  let comp = comps[key];
  if (comp.type === 'COMPONENT_SET') comp = comp.children.find(c => c.name === variant) || comp.defaultVariant;
  const instance = comp.createInstance();
  const values = {};
  for (const k of Object.keys(instance.componentProperties)) {
    const base = k.split('#')[0];
    if (props && base in props) values[k] = props[base];
  }
  instance.setProperties(values);
  return instance;
}

function screen(page, name, c, r) {
  const f = figma.createFrame();
  f.name = name;
  f.resize(W, H);
  f.x = c * COL; f.y = r * ROW;
  f.fills = [paint('base/night')];
  page.appendChild(f);
  return f;
}

async function header(f, title, subtitle) {
  const h = col({ name: 'Header', gap: 4, align: 'CENTER' });
  h.appendChild(await text(title, 'Display/Title', 'accent/gold'));
  if (subtitle) h.appendChild(await text(subtitle, 'Body/Regular', 'text/secondary'));
  at(f, h, 0, 48);
  h.x = (W - h.width) / 2;
}

function named(instance, name) { instance.name = name; return instance; }

// ---------- online screens ----------

async function buildOnline(page) {
  const out = {};

  const login = screen(page, '11 Log In', 0, 2);
  await header(login, 'Log in', 'Server: http://192.168.0.102:8081');
  const lf = col({ name: 'Form', gap: 20 });
  lf.appendChild(make('field', { Label: 'Email', Value: 'tymek@example.com' }));
  lf.appendChild(make('field', { Label: 'Password', Value: '••••••••••' }));
  const la = row({ name: 'Actions', gap: 16 });
  la.appendChild(named(make('primary', { Label: 'Log in' }), 'Log in'));
  la.appendChild(named(make('secondary', { Label: 'Create account' }), 'Create account'));
  lf.appendChild(la);
  at(login, lf, (W - 360) / 2, 210);
  at(login, named(make('secondary', { Label: 'Back  (Esc)' }), 'Back'), 96, 640);
  out.login = login;

  const reg = screen(page, '12 Register', 1, 2);
  await header(reg, 'New account', 'You confirm it with a code sent by email');
  const rf = col({ name: 'Form', gap: 16 });
  rf.appendChild(make('field', { Label: 'Username', Value: 'tymek' }));
  rf.appendChild(make('field', { Label: 'Email', Value: 'tymek@example.com' }));
  rf.appendChild(make('field', { Label: 'Password', Value: '••••••••••' }));
  rf.appendChild(make('field', { Label: 'Repeat password', Value: '••••••••••' }));
  rf.appendChild(await text('At least 8 characters with upper and lower case letters and a digit.', 'Body/Small', 'text/muted', 360));
  rf.appendChild(named(make('primary', { Label: 'Create account' }), 'Create account'));
  at(reg, rf, (W - 360) / 2, 180);
  at(reg, named(make('secondary', { Label: 'Back  (Esc)' }), 'Back'), 96, 640);
  out.register = reg;

  const conf = screen(page, '13 Confirm Email', 2, 2);
  await header(conf, 'Confirm your email', 'We sent a 6-digit code to tymek@example.com');
  const cf = col({ name: 'Form', gap: 20 });
  cf.appendChild(make('field', { Label: 'Email', Value: 'tymek@example.com' }));
  cf.appendChild(make('field', { Label: 'Code', Value: '482913' }));
  cf.appendChild(named(make('primary', { Label: 'Confirm' }), 'Confirm'));
  cf.appendChild(await text('Didn\'t get it? Check spam or register again.', 'Body/Small', 'text/muted', 360));
  at(conf, cf, (W - 360) / 2, 210);
  at(conf, named(make('secondary', { Label: 'Back  (Esc)' }), 'Back'), 96, 640);
  out.confirm = conf;

  const lobby = screen(page, '14 Lobby', 3, 2);
  await header(lobby, 'Online', 'Player: tymek  ·  Silver 1256');
  const status = row({ name: 'Status', gap: 8, align: 'CENTER' });
  const dot = figma.createEllipse(); dot.resize(10, 10); dot.fills = [paint('state/success')]; status.appendChild(dot);
  status.appendChild(await text('Connected to http://192.168.0.102:8081', 'Body/Small', 'text/secondary'));
  at(lobby, status, 0, 150); status.x = (W - status.width) / 2;
  const knight = row({ name: 'Knight', gap: 16, align: 'CENTER', padX: 16, padY: 10 });
  knight.fills = [paint('base/surface')]; knight.strokes = [paint('base/line')]; knight.strokeWeight = 2; knight.cornerRadius = 2;
  knight.appendChild(await text('Knight', 'Body/Regular', 'text/secondary'));
  knight.appendChild(await text('◀  Spyglass Knight · 30 HP  ▶', 'Body/Large', 'text/primary'));
  at(lobby, knight, 0, 200); knight.x = (W - knight.width) / 2;
  const modes = row({ name: 'Modes', gap: 16 });
  modes.appendChild(named(make('primary', { Label: 'Ranked match' }), 'Ranked match'));
  modes.appendChild(named(make('secondary', { Label: 'Casual match' }), 'Casual match'));
  at(lobby, modes, 0, 290); modes.x = (W - modes.width) / 2;
  const priv = col({ name: 'Private', gap: 12, align: 'CENTER', pad: 24 });
  priv.fills = [paint('base/surface')]; priv.cornerRadius = 4;
  priv.appendChild(await text('Private match', 'Display/Heading', 'accent/gold'));
  priv.appendChild(named(make('secondary', { Label: 'Create private match' }), 'Create private match'));
  const join = row({ name: 'Join', gap: 12, align: 'MAX' });
  join.appendChild(make('field', { Label: 'Invite code', Value: 'K7Q2M9' }));
  join.appendChild(named(make('secondary', { Label: 'Join' }), 'Join'));
  priv.appendChild(join);
  at(lobby, priv, 0, 370); priv.x = (W - priv.width) / 2;
  at(lobby, named(make('secondary', { Label: 'Back  (Esc)' }), 'Back'), 96, 640);
  at(lobby, named(make('secondary', { Label: 'Profile' }), 'Profile'), W - 96 - 120, 640);
  out.lobby = lobby;

  const search = screen(page, '15 Searching', 4, 2);
  const sc = col({ name: 'Searching', gap: 16, align: 'CENTER' });
  sc.appendChild(await text('Searching ranked', 'Display/Title', 'accent/gold'));
  sc.appendChild(await text('0:12', 'Display/Heading', 'text/primary'));
  sc.appendChild(named(comps.spinner.defaultVariant.createInstance(), 'Spinner'));
  sc.appendChild(await text('The match starts as soon as an opponent is found.', 'Body/Regular', 'text/secondary'));
  sc.appendChild(named(make('secondary', { Label: 'Cancel  (Esc)' }), 'Cancel'));
  at(search, sc, 0, 0); sc.x = (W - sc.width) / 2; sc.y = (H - sc.height) / 2;
  out.search = search;

  const prof = screen(page, '16 Profile', 5, 2);
  await header(prof, 'tymek', 'Silver  ·  1256 rating');
  const rec = row({ name: 'Record', gap: 48 });
  for (const [n, label] of [['12', 'Wins'], ['7', 'Losses'], ['1', 'Draws'], ['20', 'Matches']]) {
    const s = col({ gap: 2, align: 'CENTER' });
    s.appendChild(await text(n, 'Display/Heading', 'text/primary'));
    s.appendChild(await text(label, 'Body/Small', 'text/secondary'));
    rec.appendChild(s);
  }
  at(prof, rec, 0, 160); rec.x = (W - rec.width) / 2;
  const hist = col({ name: 'History', gap: 8 });
  hist.appendChild(await text('Recent matches', 'Body/Large', 'accent/gold'));
  for (const [o, oc, opp, k, d] of [
    ['Win', 'state/success', 'vs mrok', 'Spyglass vs Diamond', '+16'],
    ['Loss', 'accent/blood', 'vs ania', 'Spyglass vs Ace', '−12'],
    ['Win', 'state/success', 'vs bartek', 'Diamond vs Spyglass', '+14'],
    ['Draw', 'text/secondary', 'vs kuba', 'Ace vs Ace', 'casual']]) {
    const r = row({ name: 'Match', gap: 24, align: 'CENTER', padX: 16, padY: 10 });
    r.fills = [paint('base/surface')]; r.cornerRadius = 2;
    r.primaryAxisSizingMode = 'FIXED'; r.resize(640, r.height);
    for (const [v, s, c, w] of [[o, 'Body/Regular', oc, 70], [opp, 'Body/Regular', 'text/primary', 140], [k, 'Body/Small', 'text/secondary', 250], [d, 'Body/Regular', oc, 70]]) {
      const t = await text(v, s, c); t.resize(w, t.height); t.textAutoResize = 'HEIGHT'; r.appendChild(t);
    }
    hist.appendChild(r);
  }
  at(prof, hist, (W - 640) / 2, 270);
  at(prof, named(make('secondary', { Label: 'Back  (Esc)' }), 'Back'), 96, 640);
  at(prof, named(make('secondary', { Label: 'Log out' }), 'Log out'), W - 96 - 110, 640);
  out.profile = prof;
  return out;
}

// ---------- animated components ----------

const smart = duration => ({ type: 'SMART_ANIMATE', easing: { type: 'EASE_IN_AND_OUT' }, duration });
const changeTo = (variant, duration) => ({ type: 'NODE', destinationId: variant.id, navigation: 'CHANGE_TO', transition: smart(duration) });
const after = (seconds, variant, duration) => ({ trigger: { type: 'AFTER_TIMEOUT', timeout: seconds }, actions: [changeTo(variant, duration)] });
const hover = (variant, duration) => ({ trigger: { type: 'ON_HOVER' }, actions: [changeTo(variant, duration)] });

// Interactive components that animate on their own in the prototype; created once, reused on later runs.
async function animations(library) {
  const existing = name => library.children.find(c => c.type === 'COMPONENT_SET' && c.name === name);
  const right = Math.max(...library.children.map(c => c.x + c.width)) + 80;
  let x = right;

  // Menu entries light up under the mouse.
  const menuDefault = comps.menu.children.find(c => c.name === 'State=Default');
  const menuSelected = comps.menu.children.find(c => c.name === 'State=Selected');
  await menuDefault.setReactionsAsync([hover(menuSelected, 0.15)]);

  // The round timer under 5 s: grows and flashes once a second.
  let timer = existing('Timer');
  if (!timer) {
    const variants = [];
    for (const [name, size] of [['Pulse=Off', 36], ['Pulse=On', 50]]) {
      const v = figma.createComponent(); v.name = name; v.resize(150, 56); v.fills = [];
      const t = await text('4.37 s', 'Display/Heading', 'accent/blood');
      t.fontSize = size; t.name = 'Time';
      t.textAlignHorizontal = 'CENTER'; t.textAlignVertical = 'CENTER';
      t.textAutoResize = 'NONE';
      t.resize(150, 56);
      v.appendChild(t); t.x = 0; t.y = 0;
      if (size > 36) t.effects = [{ type: 'DROP_SHADOW', color: { r: 0.7, g: 0.12, b: 0.16, a: 0.9 }, offset: { x: 0, y: 0 }, radius: 12, spread: 0, visible: true, blendMode: 'NORMAL' }];
      variants.push(v);
    }
    timer = figma.combineAsVariants(variants, library);
    timer.name = 'Timer';
    timer.layoutMode = 'HORIZONTAL'; timer.itemSpacing = 24; timer.paddingLeft = timer.paddingRight = timer.paddingTop = timer.paddingBottom = 16;
    timer.description = 'Round timer under 5 seconds: pulses every second (prototype loops it).';
    timer.x = x; timer.y = 100; x += timer.width + 80;
    await variants[0].setReactionsAsync([after(0.8, variants[1], 0.12)]);
    await variants[1].setReactionsAsync([after(0.12, variants[0], 0.3)]);
  }

  // Waiting for an opponent: a highlighted card runs along a row of card backs.
  let spinner = existing('Spinner');
  if (!spinner) {
    const variants = [];
    for (let step = 0; step < 4; step++) {
      const v = figma.createComponent(); v.name = 'Step=' + (step + 1); v.resize(4 * 34 + 3 * 12, 60); v.fills = [];
      for (let i = 0; i < 4; i++) {
        const r = figma.createRectangle(); r.name = 'Card ' + (i + 1); r.resize(34, 48); r.cornerRadius = 3;
        r.fills = [paint('accent/blood')]; r.strokes = [paint('accent/gold')]; r.strokeWeight = 2;
        r.opacity = i === step ? 1 : 0.3;
        v.appendChild(r); r.x = i * 46; r.y = i === step ? 0 : 12;
      }
      variants.push(v);
    }
    spinner = figma.combineAsVariants(variants, library);
    spinner.name = 'Spinner';
    spinner.layoutMode = 'HORIZONTAL'; spinner.itemSpacing = 24; spinner.paddingLeft = spinner.paddingRight = spinner.paddingTop = spinner.paddingBottom = 16;
    spinner.description = 'Searching animation: loops through its steps on its own.';
    spinner.x = x; spinner.y = 100; x += spinner.width + 80;
    for (let i = 0; i < 4; i++) await variants[i].setReactionsAsync([after(0.22, variants[(i + 1) % 4], 0.22)]);
  }

  // A hand card rises and glows under the mouse, like in the game.
  let slot = existing('Hand Slot');
  if (!slot) {
    const variants = [];
    for (const [name, lift] of [['Lift=Off', false], ['Lift=On', true]]) {
      const v = figma.createComponent(); v.name = name; v.resize(87, 144); v.fills = []; v.clipsContent = false;
      const card = make('card', { Face: '10♠', Values: '10' }, 'Type=Black'); card.name = 'Card';
      card.rescale(1.35);
      v.appendChild(card); card.x = 0; card.y = lift ? 0 : 18;
      if (lift) card.effects = [{ type: 'DROP_SHADOW', color: { r: 0.85, g: 0.7, b: 0.29, a: 0.8 }, offset: { x: 0, y: 6 }, radius: 16, spread: 0, visible: true, blendMode: 'NORMAL' }];
      variants.push(v);
    }
    slot = figma.combineAsVariants(variants, library);
    slot.name = 'Hand Slot';
    slot.layoutMode = 'HORIZONTAL'; slot.itemSpacing = 24; slot.paddingLeft = slot.paddingRight = slot.paddingTop = slot.paddingBottom = 16;
    slot.description = 'A card in the hand: lifts and glows on hover (drag it to the table to play).';
    slot.x = x; slot.y = 100;
    await variants[0].setReactionsAsync([hover(variants[1], 0.15)]);
  }
  comps.timer = timer; comps.spinner = spinner; comps.slot = slot;
}

// Swaps the match screens' static timer and hand cards for the animated components (once).
function animateMatch(frame) {
  const bar = frame.findOne(n => n.name === 'Top Bar');
  if (bar && bar.children[1] && bar.children[1].type === 'TEXT') {
    bar.children[1].remove();
    const timer = comps.timer.defaultVariant.createInstance(); timer.name = 'Timer';
    bar.insertChild(1, timer);
  }
  const hand = frame.findOne(n => n.name === 'My Hand');
  if (!hand) return;
  for (const card of [...hand.children]) {
    if (card.type !== 'INSTANCE' || card.name === 'Hand Slot') continue;
    const props = card.componentProperties;
    const value = base => { const k = Object.keys(props).find(p => p.split('#')[0] === base); return k ? props[k].value : undefined; };
    const index = hand.children.indexOf(card);
    const slot = comps.slot.defaultVariant.createInstance(); slot.name = 'Hand Slot';
    const inner = slot.findOne(n => n.name === 'Card');
    const values = {};
    for (const k of Object.keys(inner.componentProperties)) {
      const b = k.split('#')[0];
      if (value(b) !== undefined) values[k] = value(b);
    }
    inner.setProperties(values);
    card.remove();
    hand.insertChild(index, slot);
  }
}

// ---------- prototype ----------

async function wire(page) {
  const frames = {};
  for (const f of page.children) if (f.type === 'FRAME') frames[f.name.slice(0, 2)] = f;
  const find = (screenNo, name) => {
    const f = frames[screenNo];
    return f && f.findOne(n => n.name === name);
  };
  const go = to => ({ type: 'NODE', destinationId: frames[to].id, navigation: 'NAVIGATE', transition: null, to });
  // How deep a screen sits in the menus: going deeper pushes from the right, going back from the left.
  const depth = { '01': 0, '02': 1, '03': 2, '05': 2, '09': 2, '10': 2, '11': 2, '04': 3, '12': 3, '14': 3, '13': 4, '15': 4, '16': 4 };
  const ease = { type: 'EASE_IN_AND_OUT' };
  function transition(from, to) {
    if ((from === '06' && to === '07') || (from === '07' && to === '06')) return { type: 'SMART_ANIMATE', easing: ease, duration: 0.3 };
    if (from === '01') return { type: 'DISSOLVE', easing: ease, duration: 0.6 };
    if (['06', '07', '08'].includes(to) || ['06', '07', '08'].includes(from)) return { type: 'DISSOLVE', easing: ease, duration: 0.45 };
    const back = depth[to] < depth[from];
    return { type: 'PUSH', direction: back ? 'RIGHT' : 'LEFT', matchLayers: false, easing: ease, duration: 0.35 };
  }
  function screenOf(n) {
    while (n.parent && n.parent.type !== 'PAGE') n = n.parent;
    return n.name.slice(0, 2);
  }
  const click = to => ({ trigger: { type: 'ON_CLICK' }, actions: [go(to)] });
  const key = (codes, to) => ({ trigger: { type: 'ON_KEY_DOWN', device: 'KEYBOARD', keyCodes: codes }, actions: [go(to)] });
  const ESC = 27, ENTER = 13;
  let count = 0;
  async function on(node, reactions) {
    if (!node) return;
    const from = screenOf(node);
    await node.setReactionsAsync(reactions.map(r => ({
      trigger: r.trigger,
      actions: r.actions.map(({ to, ...action }) => ({ ...action, transition: transition(from, to) }))
    })));
    count++;
  }

  await on(frames['01'], [{ trigger: { type: 'AFTER_TIMEOUT', timeout: 1.5 }, actions: [go('02')] }, click('02')]);
  await on(find('02', 'Quick Match'), [click('03')]);
  await on(find('02', 'Campaign'), [click('05')]);
  await on(find('02', 'Online'), [click('11')]);
  await on(find('02', 'Guide'), [click('09')]);
  await on(find('02', 'Options'), [click('10')]);
  await on(frames['02'], [key([ENTER], '03')]);
  for (const k of ['Spyglass Knight', 'Diamond Knight', 'Ace Knight']) await on(find('03', k), [click('04')]);
  await on(find('03', 'Back'), [click('02')]);
  await on(frames['03'], [key([ESC], '02'), key([ENTER], '04')]);
  for (const k of ['Goblin', 'Spyglass Knight', 'Diamond Knight', 'Ace Knight']) await on(find('04', k), [click('06')]);
  await on(find('04', 'Back'), [click('03')]);
  await on(frames['04'], [key([ESC], '03'), key([ENTER], '06')]);
  await on(find('05', 'Fight'), [click('06')]);
  await on(find('05', 'Back'), [click('02')]);
  await on(frames['05'], [key([ESC], '02'), key([ENTER], '06')]);
  await on(find('06', 'Menu'), [click('07')]);
  await on(find('06', 'Pass'), [click('08')]);
  await on(frames['06'], [key([ESC], '07'), key([82], '08')]);
  await on(find('07', 'Resume'), [click('06')]);
  await on(find('07', 'Guide'), [click('09')]);
  await on(find('07', 'Forfeit'), [click('08')]);
  await on(frames['07'], [key([ESC], '06')]);
  await on(find('08', 'Play again'), [click('06')]);
  await on(find('08', 'Main menu'), [click('02')]);
  await on(frames['08'], [key([ENTER], '06'), key([ESC], '02')]);
  await on(find('09', 'Back'), [click('02')]);
  await on(frames['09'], [key([ESC], '02')]);
  await on(find('10', 'Back'), [click('02')]);
  await on(frames['10'], [key([ESC], '02')]);
  await on(find('11', 'Log in'), [click('14')]);
  await on(find('11', 'Create account'), [click('12')]);
  await on(find('11', 'Back'), [click('02')]);
  await on(frames['11'], [key([ESC], '02'), key([ENTER], '14')]);
  await on(find('12', 'Create account'), [click('13')]);
  await on(find('12', 'Back'), [click('11')]);
  await on(frames['12'], [key([ESC], '11'), key([ENTER], '13')]);
  await on(find('13', 'Confirm'), [click('14')]);
  await on(find('13', 'Back'), [click('11')]);
  await on(frames['13'], [key([ESC], '11'), key([ENTER], '14')]);
  for (const b of ['Ranked match', 'Casual match', 'Create private match']) await on(find('14', b), [click('15')]);
  await on(find('14', 'Join'), [click('06')]);
  await on(find('14', 'Profile'), [click('16')]);
  await on(find('14', 'Back'), [click('02')]);
  await on(frames['14'], [key([ESC], '02')]);
  await on(find('15', 'Cancel'), [click('14')]);
  await on(frames['15'], [{ trigger: { type: 'AFTER_TIMEOUT', timeout: 3 }, actions: [go('06')] }, key([ESC], '14')]);
  await on(find('16', 'Back'), [click('14')]);
  await on(find('16', 'Log out'), [click('02')]);
  await on(frames['16'], [key([ESC], '14')]);

  page.flowStartingPoints = [{ nodeId: frames['01'].id, name: 'Black Knights – full game flow' }];
  return count;
}

// ---------- specification page ----------

function paper(page, name, x, y, w, h) {
  const f = figma.createFrame();
  f.name = SPEC_PREFIX + name;
  f.resize(w, h);
  f.x = x; f.y = y;
  f.fills = [solid('#F4F1EA')];
  f.cornerRadius = 8;
  page.appendChild(f);
  return f;
}

async function docBlock(parent, x, y, width, heading, body) {
  const b = col({ gap: 8 });
  b.appendChild(await doc(heading, 22, 'Bold', '#1A1A1F', width));
  b.appendChild(await doc(body, 16, 'Regular', '#2C2C33', width));
  at(parent, b, x, y);
  return b;
}

async function overview(page) {
  const f = paper(page, '1 Overview', 0, 0, 1600, 1500);
  at(f, await doc('Black Knights — UI specification', 48, 'Bold'), 80, 64);
  at(f, await doc('Version 1.0  ·  Desktop game (Godot 4.6 .NET)  ·  Prototype on page "02 Prototype", reusable parts on "03 Components"', 18, 'Regular', '#6B6B73'), 80, 136);
  const left = [
    ['Topic', 'Black Knights is a real-time, head-to-head card duel built on blackjack. Two knights play at the same time: each builds a table total as close to the round target (21) as possible without going over. The lower total takes damage; suits add armor, armor breaking, damage and healing. Every knight has a skill (peek at the enemy table, merge cards, flexible aces). The first to drop the opponent to 0 HP wins.'],
    ['Modes', 'Quick match against a bot, a campaign of levels with story (lore) pages, online play (ranked, casual and private matches through a game server), replays of saved matches. A text-mode client shares the same game logic.'],
    ['Target users', 'Players 12+ who like short competitive card games: casual players (quick match, campaign) and competitive players (ranked online). Sessions of 3–8 minutes.'],
    ['Platforms and devices', 'Desktop only: Windows 10/11 (x64) and macOS 12+ (Apple silicon and Intel). Mouse or trackpad plus keyboard. No touch or gamepad in version 1.'],
    ['Resolution', 'Art is drawn on a 640×360 base canvas and scaled by whole numbers, so pixels stay sharp. Minimum supported window: 1280×720 (×2, all designs in this file). Supported: 1920×1080 (×3), 2560×1440 (×4), 3840×2160 (×6). Other aspect ratios get black bars (letterbox) instead of stretching; the UI keeps a 16:9 safe area. Fullscreen and windowed are switchable in Options.']
  ];
  const right = [
    ['Input', 'Everything works with the mouse and with the keyboard. Menus: arrows + Enter, Esc goes back. Match: click the deck or Q to draw, drag a card to the table (W + number) to play, drag to the discard pile (E + number), R passes, A/S use skills, Esc opens the pause menu.'],
    ['Screens (16)', '01 Boot · 02 Main Menu · 03 Character Select · 04 Opponent Select · 05 Lore Stop · 06 Match · 07 Pause · 08 Match Result · 09 Guide · 10 Options · 11 Log In · 12 Register · 13 Confirm Email · 14 Lobby · 15 Searching · 16 Profile'],
    ['Prototype', 'Start the flow "Black Knights – full game flow" (Present, top right). Buttons and list entries are clickable; the keys Enter, Esc and R work on the screens where the game has them. Boot and Searching continue on their own after a short delay. Animated: menu entries light up on hover, hand cards lift on hover, the round timer pulses, the searching cards run in a loop, Match ↔ Pause uses Smart Animate, menus push sideways (forward from the right, back from the left).'],
    ['Requirements for implementation', 'Use the color variables and text styles of this file, never raw values. Screens keep 96 px side margins in menus and 40 px in the match. Every action needs a visible state (ready, cooldown, disabled) and a keyboard shortcut. Texts must fit at 1280×720 without wrapping into other elements.']
  ];
  let y = 220;
  for (const [h, b] of left) { const blk = await docBlock(f, 80, y, 680, h, b); y += blk.height + 36; }
  y = 220;
  for (const [h, b] of right) { const blk = await docBlock(f, 840, y, 680, h, b); y += blk.height + 36; }
}

// Box-and-arrow diagrams.
async function node(parent, label, x, y, kind) {
  const w = 210, h = kind === 'decision' ? 110 : 64;
  let shape;
  if (kind === 'decision') {
    shape = figma.createPolygon(); shape.pointCount = 4; shape.resize(w, h);
    shape.fills = [solid('#FFF4D6')]; shape.strokes = [solid('#D9B44A')];
  } else {
    shape = figma.createRectangle(); shape.resize(w, h); shape.cornerRadius = kind === 'terminal' ? 32 : 6;
    shape.fills = [solid(kind === 'terminal' ? '#1A1A1F' : kind === 'screen' ? '#E3EEF6' : '#FFFFFF')];
    shape.strokes = [solid(kind === 'screen' ? '#3FA0D9' : '#1A1A1F')];
  }
  shape.strokeWeight = 2;
  at(parent, shape, x, y);
  const inner = kind === 'decision' ? w - 80 : w - 28;
  const t = await doc(label, 14, 'Semi Bold', kind === 'terminal' ? '#FFFFFF' : '#1A1A1F', inner);
  t.textAlignHorizontal = 'CENTER';
  at(parent, t, x + (w - inner) / 2, y + (h - t.height) / 2);
  return { x, y, w, h };
}

async function arrow(parent, points, label) {
  const v = figma.createVector();
  const minX = Math.min(...points.map(p => p[0])), minY = Math.min(...points.map(p => p[1]));
  await v.setVectorNetworkAsync({
    vertices: points.map((p, i) => ({ x: p[0] - minX, y: p[1] - minY, strokeCap: i === points.length - 1 ? 'ARROW_EQUILATERAL' : 'NONE' })),
    segments: points.slice(1).map((_, i) => ({ start: i, end: i + 1 })),
    regions: []
  });
  v.strokes = [solid('#4A4A55')];
  v.strokeWeight = 2;
  at(parent, v, minX, minY);
  if (label) {
    const mid = points[Math.floor((points.length - 1) / 2)], next = points[Math.floor((points.length - 1) / 2) + 1];
    const t = await doc(label, 12, 'Semi Bold', '#B3202A');
    at(parent, t, (mid[0] + next[0]) / 2 + 6, (mid[1] + next[1]) / 2 - 18);
  }
}
const right = b => [b.x + b.w, b.y + b.h / 2];
const leftOf = b => [b.x, b.y + b.h / 2];
const bottom = b => [b.x + b.w / 2, b.y + b.h];
const topOf = b => [b.x + b.w / 2, b.y];
async function link(parent, a, b, label) {
  if (Math.abs(a.y + a.h / 2 - (b.y + b.h / 2)) < 2) {
    await arrow(parent, a.x < b.x ? [right(a), leftOf(b)] : [leftOf(a), right(b)], label);
  } else if (Math.abs(a.x + a.w / 2 - (b.x + b.w / 2)) < 2) {
    await arrow(parent, a.y < b.y ? [bottom(a), topOf(b)] : [topOf(a), bottom(b)], label);
  } else {
    const s = a.y < b.y ? bottom(a) : topOf(a);
    const e = a.x < b.x ? leftOf(b) : right(b);
    await arrow(parent, [s, [s[0], e[1]], e], label);
  }
}

async function userFlows(page) {
  const f = paper(page, '2 User flows', 1700, 0, 2300, 1500);
  at(f, await doc('User flows', 40, 'Bold'), 80, 56);
  at(f, await doc('What the player does and decides on the way to a match. Rounded black: start/end · white: action · blue: screen · yellow diamond: decision.', 16, 'Regular', '#6B6B73', 1600), 80, 116);

  const legendY = 180;
  // Flow A: quick match and one round
  at(f, await doc('A · Quick match', 22, 'Bold'), 80, legendY);
  const a0 = await node(f, 'Launch the game', 80, 240, 'terminal');
  const a1 = await node(f, 'Main Menu', 340, 240, 'screen');
  const a2 = await node(f, 'Choose knight', 600, 240, 'screen');
  const a3 = await node(f, 'Choose opponent', 860, 240, 'screen');
  const a4 = await node(f, 'Round: draw, play, discard, use skill', 1120, 240, 'action');
  const a5 = await node(f, 'Total close enough to 21?', 1380, 217, 'decision');
  const a6 = await node(f, 'Pass (R)', 1640, 240, 'action');
  const a7 = await node(f, 'Round resolves: damage, armor, heal', 1640, 440, 'action');
  const a8 = await node(f, 'Someone at 0 HP?', 1380, 417, 'decision');
  const a9 = await node(f, 'Match Result', 1120, 440, 'screen');
  const a10 = await node(f, 'Play again or menu', 860, 440, 'terminal');
  await link(f, a0, a1); await link(f, a1, a2, 'Quick Match'); await link(f, a2, a3); await link(f, a3, a4);
  await link(f, a4, a5); await link(f, a5, a6, 'yes'); await link(f, a6, a7);
  await arrow(f, [bottom(a5), [bottom(a5)[0], 350], [a4.x + a4.w / 2, 350], bottom(a4)], 'no, keep drawing');
  await link(f, a7, a8); await link(f, a8, a9, 'yes'); await link(f, a9, a10);
  await arrow(f, [topOf(a8), [topOf(a8)[0], 390], [a4.x + a4.w - 30, 390], [a4.x + a4.w - 30, a4.y + a4.h]], 'no: next round');

  // Flow B: online
  const by = 560;
  at(f, await doc('B · Online match', 22, 'Bold'), 80, by);
  const b0 = await node(f, 'Main Menu → Online', 80, by + 60, 'terminal');
  const b1 = await node(f, 'Logged in?', 340, by + 37, 'decision');
  const b2 = await node(f, 'Log In', 600, by + 60, 'screen');
  const b3 = await node(f, 'Has an account?', 860, by + 37, 'decision');
  const b4 = await node(f, 'Register', 860, by + 220, 'screen');
  const b5 = await node(f, 'Confirm Email (6-digit code)', 1120, by + 220, 'screen');
  const b6 = await node(f, 'Lobby: pick knight and mode', 1380, by + 60, 'screen');
  const b7 = await node(f, 'Ranked / Casual / Private?', 1640, by + 37, 'decision');
  const b8 = await node(f, 'Searching (queue)', 1640, by + 220, 'screen');
  const b9 = await node(f, 'Share or enter invite code', 1900, by + 60, 'action');
  const b10 = await node(f, 'Match → Result → Lobby', 1900, by + 220, 'terminal');
  await link(f, b0, b1); await link(f, b1, b2, 'no'); await link(f, b2, b3);
  await link(f, b3, b4, 'no'); await link(f, b4, b5);
  await arrow(f, [right(b5), [b6.x + 40, right(b5)[1]], [b6.x + 40, b6.y + b6.h]]);
  await link(f, b3, b6, 'yes');
  await arrow(f, [topOf(b1), [topOf(b1)[0], by + 20], [topOf(b6)[0], by + 20], topOf(b6)], 'yes');
  await link(f, b6, b7); await link(f, b7, b8, 'ranked / casual'); await link(f, b7, b9, 'private');
  await link(f, b8, b10, 'opponent found'); await link(f, b9, b10);

  // Flow C: campaign
  const cy = 1060;
  at(f, await doc('C · Campaign level', 22, 'Bold'), 80, cy);
  const c0 = await node(f, 'Main Menu → Campaign', 80, cy + 60, 'terminal');
  const c1 = await node(f, 'Level left?', 340, cy + 37, 'decision');
  const c2 = await node(f, 'Choose knight', 600, cy + 60, 'screen');
  const c3 = await node(f, 'Lore Stop: read pages', 860, cy + 60, 'screen');
  const c4 = await node(f, 'Fight (Match)', 1120, cy + 60, 'screen');
  const c5 = await node(f, 'Won?', 1380, cy + 37, 'decision');
  const c6 = await node(f, 'Level saved as completed', 1640, cy + 60, 'action');
  const c7 = await node(f, '"Campaign complete" message', 340, cy + 240, 'terminal');
  await link(f, c0, c1); await link(f, c1, c2, 'yes'); await link(f, c2, c3); await link(f, c3, c4); await link(f, c4, c5);
  await link(f, c5, c6, 'yes'); await link(f, c1, c7, 'no');
  await arrow(f, [bottom(c5), [bottom(c5)[0], cy + 220], [bottom(c4)[0], cy + 220], bottom(c4)], 'no: try again');
}

async function navigation(page) {
  const f = paper(page, '3 Navigation', 4100, 0, 2000, 1500);
  at(f, await doc('Navigation diagram', 40, 'Bold'), 80, 56);
  at(f, await doc('Every screen and how the player moves between them. Arrows are clicks or keys; Esc always goes back along the arrow it came from (not drawn).', 16, 'Regular', '#6B6B73', 1700), 80, 116);
  const N = {};
  const place = async (key, label, x, y) => { N[key] = await node(f, label, x, y, 'screen'); };
  await place('boot', '01 Boot', 80, 260);
  await place('menu', '02 Main Menu', 400, 260);
  await place('guide', '09 Guide', 400, 120);
  await place('options', '10 Options', 80, 440);
  await place('chars', '03 Character Select', 760, 260);
  await place('opps', '04 Opponent Select', 1080, 260);
  await place('lore', '05 Lore Stop', 1080, 440);
  await place('match', '06 Match', 1400, 260);
  await place('pause', '07 Pause', 1400, 120);
  await place('result', '08 Match Result', 1720, 260);
  await place('login', '11 Log In', 400, 700);
  await place('register', '12 Register', 400, 880);
  await place('confirm', '13 Confirm Email', 760, 880);
  await place('lobby', '14 Lobby', 1080, 700);
  await place('search', '15 Searching', 1400, 700);
  await place('profile', '16 Profile', 1400, 880);
  const L = (a, b, label) => link(f, N[a], N[b], label);
  const m = N.menu, menuBottom = m.y + m.h;
  await L('boot', 'menu', 'after 1.5 s');
  await L('menu', 'guide', 'Guide');
  await L('menu', 'options', 'Options');
  await L('menu', 'chars', 'Quick Match');
  await L('chars', 'opps');
  await L('opps', 'match');
  await arrow(f, [[565, menuBottom], [565, leftOf(N.lore)[1]], leftOf(N.lore)], 'Campaign');
  await arrow(f, [right(N.lore), [1465, right(N.lore)[1]], [1465, N.match.y + N.match.h]], 'Fight');
  await L('match', 'pause', 'Esc / Menu');
  await L('match', 'result', 'Pass / match ends');
  await arrow(f, [bottom(N.result), [bottom(N.result)[0], 600], [600, 600], [600, menuBottom]], 'Main menu');
  await arrow(f, [[445, menuBottom], [445, N.login.y]], 'Online');
  await L('login', 'lobby', 'Log in');
  await L('login', 'register', 'Create account');
  await L('register', 'confirm');
  await arrow(f, [right(N.confirm), [1110, right(N.confirm)[1]], [1110, N.lobby.y + N.lobby.h]], 'Confirm');
  await L('lobby', 'search', 'Ranked / Casual');
  await arrow(f, [topOf(N.search), bottom(N.match)], 'opponent found');
  await arrow(f, [bottom(N.lobby), [bottom(N.lobby)[0], leftOf(N.profile)[1]], leftOf(N.profile)], 'Profile');

  const note = await doc('Pause → Guide opens the Guide over the match; Match Result → Play again starts a new duel with the same choices; online matches end in the Lobby.', 14, 'Regular', '#6B6B73', 900);
  at(f, note, 80, 1300);
}

// Lo-fi wireframes: grey boxes only, 640×360 (the game's base canvas, ×0.5 of the designs).
async function wireframes(page) {
  const f = paper(page, '4 Wireframes', 0, 1600, 3000, 1100);
  at(f, await doc('Wireframes', 40, 'Bold'), 80, 56);
  at(f, await doc('Structure and placement only, at the 640×360 base canvas. Dark grey: images and art · outline: buttons · bars: text.', 16, 'Regular', '#6B6B73', 1600), 80, 116);
  const screens = {
    'Main Menu': [['title', 48, 50, 220, 30], ['text', 48, 86, 120], ['button', 48, 110, 180, 20, 'Quick Match'], ['button', 48, 136, 180, 20, 'Campaign'], ['button', 48, 162, 180, 20, 'Online'], ['button', 48, 188, 180, 20, 'Guide'], ['button', 48, 214, 180, 20, 'Options'], ['button', 48, 240, 180, 20, 'Quit'], ['image', 380, 120, 200, 120, 'card art'], ['text', 48, 330, 140]],
    'Character Select': [['title', 220, 24, 200, 26], ['image', 40, 80, 170, 120, 'portrait'], ['image', 235, 80, 170, 120, 'portrait'], ['image', 430, 80, 170, 120, 'portrait'], ['text', 40, 210, 120], ['text', 235, 210, 120], ['text', 430, 210, 120], ['text', 40, 226, 160], ['text', 235, 226, 160], ['text', 430, 226, 160], ['button', 48, 320, 80, 20, 'Back']],
    'Match': [['bar', 0, 0, 640, 28, 'round · timer · target'], ['image', 20, 38, 28, 28, ''], ['text', 56, 42, 90], ['text', 56, 56, 100], ['card', 280, 36, 30, 44], ['card', 300, 36, 30, 44], ['card', 320, 36, 30, 44], ['box', 130, 86, 380, 150, 'table'], ['card', 60, 92, 30, 44], ['card', 60, 156, 30, 44], ['text', 530, 120, 70], ['text', 530, 140, 70], ['card', 250, 262, 40, 58], ['card', 296, 256, 40, 58], ['card', 342, 262, 40, 58], ['image', 20, 312, 28, 28, ''], ['text', 56, 318, 100], ['button', 540, 280, 80, 18, 'Skill A'], ['button', 540, 304, 80, 18, 'Pass R'], ['button', 540, 328, 80, 18, 'Menu Esc']],
    'Match Result': [['title', 220, 110, 200, 40], ['text', 240, 160, 160], ['text', 260, 178, 120], ['button', 220, 220, 95, 22, 'Play again'], ['button', 325, 220, 95, 22, 'Main menu']],
    'Log In': [['title', 260, 24, 120, 26], ['text', 240, 56, 160], ['text', 230, 100, 60], ['field', 230, 112, 180, 22], ['text', 230, 144, 60], ['field', 230, 156, 180, 22], ['button', 230, 194, 80, 20, 'Log in'], ['button', 318, 194, 92, 20, 'Create account'], ['button', 48, 320, 80, 20, 'Back']],
    'Lobby': [['title', 270, 24, 100, 26], ['text', 230, 76, 180], ['field', 210, 100, 220, 22], ['button', 210, 140, 105, 22, 'Ranked'], ['button', 325, 140, 105, 22, 'Casual'], ['box', 200, 180, 240, 110, 'private match'], ['field', 215, 240, 140, 20], ['button', 362, 240, 60, 20, 'Join'], ['button', 48, 320, 80, 20, 'Back'], ['button', 512, 320, 80, 20, 'Profile']]
  };
  let i = 0;
  for (const [name, items] of Object.entries(screens)) {
    const x = 80 + (i % 4) * 700, y = 200 + Math.floor(i / 4) * 440;
    at(f, await doc(name, 18, 'Semi Bold'), x, y);
    const s = figma.createFrame(); s.name = 'Wireframe · ' + name; s.resize(640, 360); s.fills = [solid('#FFFFFF')]; s.strokes = [solid('#9A9AA2')]; s.strokeWeight = 1;
    at(f, s, x, y + 32);
    for (const [kind, ix, iy, iw, ih, label] of items) {
      if (kind === 'text') { const r = figma.createRectangle(); r.resize(iw, 6); r.cornerRadius = 3; r.fills = [solid('#C9C9CF')]; at(s, r, ix, iy); continue; }
      const r = figma.createRectangle(); r.resize(iw, ih);
      if (kind === 'title') { r.fills = [solid('#8A8A92')]; r.cornerRadius = 3; }
      else if (kind === 'image') { r.fills = [solid('#B4B4BB')]; }
      else if (kind === 'card') { r.fills = [solid('#FFFFFF')]; r.strokes = [solid('#6B6B73')]; r.strokeWeight = 1; r.cornerRadius = 3; }
      else if (kind === 'bar') { r.fills = [solid('#D7D7DC')]; }
      else if (kind === 'box') { r.fills = [solid('#EFEFF2')]; r.strokes = [solid('#9A9AA2')]; r.dashPattern = [4, 4]; r.cornerRadius = 6; }
      else if (kind === 'field') { r.fills = [solid('#FFFFFF')]; r.strokes = [solid('#6B6B73')]; r.strokeWeight = 1; }
      else { r.fills = []; r.strokes = [solid('#1A1A1F')]; r.strokeWeight = 1.5; r.cornerRadius = 3; }
      at(s, r, ix, iy);
      if (label) {
        const t = await doc(label, 10, 'Regular', kind === 'button' ? '#1A1A1F' : '#55555E');
        at(s, t, ix + (iw - t.width) / 2, iy + (ih - t.height) / 2);
      }
    }
    i++;
  }
}

async function styleGuide(page) {
  const f = paper(page, '5 Style guide', 3100, 1600, 2000, 2500);
  at(f, await doc('Style guide', 40, 'Bold'), 80, 56);
  at(f, await doc('Dark, torch-lit medieval tone: near-black backgrounds, gold for what matters, blood red for danger, diamond blue for magic and information. Pixel art on a 640×360 canvas, scaled by whole numbers.', 16, 'Regular', '#6B6B73', 1800), 80, 116);

  // Colors
  at(f, await doc('Color', 26, 'Bold'), 80, 200);
  const swatches = [
    ['base/night', '#0E0E12', 'Screen background'], ['base/surface', '#18181F', 'Panels, list entries'], ['base/surface-raised', '#24242D', 'Selected entry, key buttons'],
    ['base/line', '#3A3A44', 'Borders, dividers'], ['base/black', '#000000', 'Top bar, boot screen'], ['text/primary', '#FFFFFF', 'Main text'],
    ['text/secondary', '#A9A9B0', 'Labels, hints'], ['text/muted', '#6B6B73', 'Disabled, fine print'], ['accent/gold', '#D9B44A', 'Titles, focus, primary action'],
    ['accent/blood', '#B3202A', 'HP, danger, timer < 5 s, red suits'], ['accent/diamond', '#3FA0D9', 'Armor, skills, info'], ['accent/ember', '#E8892B', 'Cooldowns, warnings'],
    ['state/success', '#5FB85A', 'Ready, win, connected'], ['card/paper', '#EDE6D6', 'Card face'], ['card/ink', '#1A1A1F', 'Black suits on cards']
  ];
  for (const [i, [name, hex, use]] of swatches.entries()) {
    const x = 80 + (i % 5) * 360, y = 260 + Math.floor(i / 5) * 150;
    const sw = figma.createRectangle(); sw.resize(96, 96); sw.cornerRadius = 6; sw.fills = [paint(name)]; sw.strokes = [solid('#000000', 0.15)]; at(f, sw, x, y);
    at(f, await doc(name, 15, 'Semi Bold'), x + 112, y + 8);
    at(f, await doc(hex, 14, 'Regular', '#55555E'), x + 112, y + 34);
    at(f, await doc(use, 13, 'Regular', '#6B6B73', 220), x + 112, y + 58);
  }
  at(f, await doc('Contrast on base/night: text/primary 18.6:1, accent/gold 9.9:1, text/secondary 8.2:1 (all WCAG AA+). text/muted (3.6:1) only for non-essential text. Meaning is never carried by color alone: suits have symbols, results have words.', 15, 'Regular', '#2C2C33', 1700), 80, 720);

  // Typography
  at(f, await doc('Typography', 26, 'Bold'), 80, 820);
  const ramp = [['Display/Logo', 'Black Knights', 'Jacquard 12 · 96 / 100% · logo, result title'], ['Display/Title', 'Choose your knight', 'Jacquard 12 · 56 / 110% · screen titles'], ['Display/Heading', 'Private match', 'Jacquard 12 · 36 / 110% · section headings, totals'],
    ['Body/Large', 'Quick Match', 'Tiny5 · 24 / 130% · menu entries, names'], ['Body/Regular', 'Searching ranked 0:12', 'Tiny5 · 18 / 140% · body text, buttons'], ['Body/Small', 'Logged in as tymek', 'Tiny5 · 14 / 140% · hints, labels'],
    ['Label/Key', 'Esc', 'Tiny5 · 12 / 120% · key caps, card values (minimum size)'], ['Card/Value', '10♠', 'Tiny5 · 28 / 100% · card faces']];
  const dark = figma.createFrame(); dark.name = 'Type specimen'; dark.fills = [paint('base/night')]; dark.cornerRadius = 8; dark.resize(1800, 560);
  at(f, dark, 80, 880);
  let ty = 32;
  for (const [style, sample, note] of ramp) {
    const t = await text(sample, style, style.startsWith('Display') ? 'accent/gold' : 'text/primary'); at(dark, t, 40, ty);
    const n = await text(style + '  —  ' + note, 'Body/Small', 'text/secondary'); at(dark, n, 1000, ty + Math.max(0, (t.height - n.height) / 2));
    ty += t.height + 18;
  }

  // Components and states
  at(f, await doc('Components and states', 26, 'Bold'), 80, 1480);
  const comp = figma.createFrame(); comp.name = 'Component specimen'; comp.fills = [paint('base/night')]; comp.cornerRadius = 8; comp.resize(1800, 520);
  at(f, comp, 80, 1540);
  const items = [
    [make('primary', { Label: 'Fight' }), 'Button/Primary — one main action per screen'],
    [make('secondary', { Label: 'Back' }), 'Button/Secondary — back, cancel, minor actions'],
    [make('key', { Label: 'Pass', Key: 'R' }), 'Button/Key — match action with its shortcut'],
    [make('menu', { Label: 'Quick Match' }, 'State=Default'), 'Menu Item — default'],
    [make('menu', { Label: 'Quick Match' }, 'State=Selected'), 'Menu Item — selected / keyboard focus'],
    [make('field', { Label: 'Email', Value: 'tymek@example.com' }), 'Field — label above, Tab/Enter to next'],
    [make('hp', { Value: '22/30' }), 'HP Bar — blood fill shrinks with damage']
  ];
  let cy = 32;
  for (const [inst, note] of items) {
    at(comp, inst, 40, cy);
    const n = await text(note, 'Body/Small', 'text/secondary'); at(comp, n, 520, cy + 6);
    cy += inst.height + 18;
  }
  const cards = row({ name: 'Cards', gap: 16 });
  cards.appendChild(make('card', { Face: 'A♥', Values: '1/11' }, 'Type=Red'));
  cards.appendChild(make('card', { Face: '10♠', Values: '10' }, 'Type=Black'));
  cards.appendChild(make('card', {}, 'Type=Back'));
  at(comp, cards, 1100, 32);
  at(comp, await text('Card — red suits ♥♦ in blood, black suits ♠♣ in ink,\nback for hidden enemy cards; values in the corner.', 'Body/Small', 'text/secondary'), 1100, 140);
  const states = row({ name: 'Button states', gap: 16 });
  for (const [label, opacity, stroke] of [['Default', 1, null], ['Hover', 1, 'text/primary'], ['Pressed', 0.75, null], ['Disabled', 0.4, null]]) {
    const b = make('primary', { Label: label }); b.opacity = opacity;
    if (stroke) { b.strokes = [paint(stroke)]; b.strokeWeight = 2; }
    states.appendChild(b);
  }
  at(comp, states, 1100, 230);
  at(comp, await text('States: hover adds a light outline, pressed darkens, disabled fades to 40%.\nKeyboard focus looks like the selected menu item (gold frame + ♠).', 'Body/Small', 'text/secondary'), 1100, 290);

  // Icons, spacing, motion (text blocks)
  const blocks = [
    ['Iconography', '♠ spade: 1 damage   ♥ heart: heal 1   ♣ club: break 2 armor   ♦ diamond: +1 armor\n◆ armor value · ✓ action ready · ● connection status (green / amber / red) · key caps for shortcuts.\nIcons are drawn on the pixel grid at 8, 12 or 16 px of the base canvas.'],
    ['Spacing and layout', 'Base unit 4 px (variables space/4 … space/48). Menus: 96 px side margins, 48 px top. Match: 40 px margins, top bar 56 px. Corner radius 2 px (buttons, fields) and 4 px (panels, cards). Everything sits inside the 1280×720 safe area.'],
    ['Motion', 'Screens fade 0.4 s from black. Cards sweep off the table 0.7 s at the end of a round. The round timer turns red under 5 s and pulses each second, larger as time runs out. Prototype: menus push 350 ms (forward from the right, back from the left), match screens dissolve 450 ms, the pause menu Smart Animates in 300 ms, hover states 150 ms; all ease in and out.'],
    ['Writing', 'Short, direct English in sentence case. Buttons are verbs ("Log in", "Play again"). Errors say what to do ("Enter the invite code"). Numbers use a dot ("4.37 s").']
  ];
  let bx = 80;
  for (const [h, b] of blocks) { await docBlock(f, bx, 2120, 420, h, b); bx += 460; }
  f.resize(2000, 2500);
}

// ---------- run ----------

async function run() {
  await figma.loadFontAsync({ family: 'Inter', style: 'Regular' });
  await figma.loadFontAsync({ family: 'Inter', style: 'Semi Bold' });
  await figma.loadFontAsync({ family: 'Inter', style: 'Bold' });
  await figma.loadFontAsync({ family: 'Jacquard 12', style: 'Regular' });
  await figma.loadFontAsync({ family: 'Tiny5', style: 'Regular' });

  for (const v of await figma.variables.getLocalVariablesAsync('COLOR')) colors[v.name] = v;
  for (const s of await figma.getLocalTextStylesAsync()) styles[s.name] = s;

  const pages = {};
  for (const p of figma.root.children) { await p.loadAsync(); pages[p.name] = p; }
  const spec = pages['01 Specification'], proto = pages['02 Prototype'], library = pages['03 Components'];
  if (!spec || !proto || !library) throw new Error('Open the "Black Knights – UI Specification & Prototype" file first.');

  const names = { primary: 'Button/Primary', secondary: 'Button/Secondary', menu: 'Menu Item', key: 'Button/Key', field: 'Field', card: 'Card', hp: 'HP Bar' };
  for (const [k, n] of Object.entries(names)) {
    comps[k] = library.findOne(c => (c.type === 'COMPONENT' || c.type === 'COMPONENT_SET') && c.name === n);
    if (!comps[k]) throw new Error('Missing component ' + n);
  }

  for (const n of proto.children.filter(c => ONLINE_SCREENS.includes(c.name))) n.remove();
  for (const n of spec.children.filter(c => c.name.startsWith(SPEC_PREFIX))) n.remove();

  await figma.setCurrentPageAsync(library);
  await animations(library);
  await figma.setCurrentPageAsync(proto);
  for (const f of proto.children.filter(c => c.name === '06 Match' || c.name === '07 Pause')) animateMatch(f);
  await buildOnline(proto);
  const reactions = await wire(proto);

  await figma.setCurrentPageAsync(spec);
  await overview(spec);
  await userFlows(spec);
  await navigation(spec);
  await wireframes(spec);
  await styleGuide(spec);

  await figma.setCurrentPageAsync(proto);
  return reactions;
}

run()
  .then(count => figma.closePlugin('Done: 16 screens, ' + count + ' interactions, specification page.'))
  .catch(error => figma.closePlugin('Failed: ' + (error && error.message ? error.message : error)));
