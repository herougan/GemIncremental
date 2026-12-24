// Clickable prototype. Rebuilds the whole tree on each change (the game does not). Class names are gem.uss's.
const h = (cls, ...kids) => { const e = document.createElement('div'); e.className = cls; kids.flat(9).forEach(k => k != null && k !== false && e.append(k instanceof Node ? k : html(String(k)))); return e; };
const html = s => { if (!/[<&]/.test(s)) return document.createTextNode(s); const t = document.createElement('template'); t.innerHTML = s; return t.content; };
const on = (e, f) => { if (f) { e.classList.add('tap'); e.addEventListener('click', ev => { ev.stopPropagation(); f(); }); } return e; };
const ic = (n, c = '') => html(icon(n, c));
const fmt = n => { if (n < 10000) return Math.floor(n).toLocaleString('en-US'); const u = ['K', 'M', 'B', 'T', 'aa', 'ab']; let i = -1; while (n >= 1000 && i < 5) { n /= 1000; i++; } return n.toFixed(n < 10 ? 2 : n < 100 ? 1 : 0) + u[i]; };
const GEM = Object.fromEntries(GEMS.map(g => [g.id, g]));
const pick = (g, salt, pool) => pool[hash(g.id + salt) % pool.length];
GEMS.forEach(g => { // stand-in recipes; the real ones are the gems agent's
  if (g.source !== 'fusion') { g.recipe = []; return; }
  const by = (e, t) => GEMS.filter(x => x.tier === t && x.source !== 'trophy' && (x.element === e || x.secondary === e));
  const lower = t => GEMS.filter(x => x.tier === t && x.source !== 'trophy');
  const t = g.tier - 1, a = by(g.element, t).length ? pick(g, 'a', by(g.element, t)) : pick(g, 'a', lower(t));
  const e2 = g.secondary && g.secondary !== 'None' ? g.secondary : g.element, b = by(e2, t).length ? pick(g, 'b', by(e2, t)) : pick(g, 'b', lower(t));
  g.recipe = g.tier === 2 ? [a.id, b.id] : [a.id, b.id, pick(g, 'c', lower(Math.max(1, t - 1))).id];
});
GEM.opal.recipe = ['ruby', 'sapphire', 'emerald']; GEM.garnet.recipe = ['topaz', 'amethyst', 'ruby'];

const P = new URLSearchParams(location.hash.slice(1));
const st = { tab: null, view: {}, frozen: false, rock: false, speed: 2, farm: false, card: null, sel: null, day: +(P.get('day') || 24), calm: false, phase: 'fight', step: 'x1', toast: null };
const day1 = () => st.day === 1;
const purse = () => day1() ? { gold: 64, dust: 0, prism: 0 } : { gold: 1.284e9, dust: 14230, prism: 37 };
let uid = 0; const mk = (id, level, tile, more = {}) => ({ uid: ++uid, id, level, tile, ...more });
const OWN = +(P.get('day') || 24) === 1 ? [mk('ruby', 1, null, { fresh: 1 })] : [
  mk('opal', 48, [4, 5]), mk('garnet', 46, [7, 5]), mk('citrine', 41, [4, 9]), mk('moonstone', 44, [7, 9]), mk('hematite', 39, [7, 12]), mk('malachite', 40, [2, 2]),
  mk('jade', 21, null, { fresh: 1 }), mk('ruby', 12), mk('ruby', 3), mk('topaz', 8), mk('amethyst', 5), mk('tanzanite', 18, null, { locked: 1 }), mk('zircon', 9), mk('emerald', 1), mk('sapphire', 2)];
const slots = () => day1() ? 4 : 7, onBoard = () => OWN.filter(g => g.tile), stored = () => OWN.filter(g => !g.tile);

// ---------- pieces ----------
function well(g, { cls = '', level = true, dim = false } = {}) {
  const d = GEM[g.id];
  return h('well ' + cls, h('well__gem', html(gemSvg(d, dim))), (() => { const m = h('well__mark', html(icon(d.element === 'Gold' ? 'gold_element' : d.element.toLowerCase(), 'icon--fill'))); m.style.color = TINT[d.element]; return !cls.includes('sm') && m; })(),
    level && g.level && h('well__level', g.level), g.fresh && h('well__new', 'New'));
}
const pips = n => h('pips', Array.from({ length: n }, () => h('pip')));
const btn = (label, cls, f) => on(h('btn ' + cls, label), f);
const cost = (label, kind, amount, f) => { const can = purse()[kind] >= amount; const need = amount - purse()[kind]; return on(h('btn btn--cost ' + (can ? 'btn--go' : 'btn--off'), h('', label), h('line', ic(kind, 'icon--sm'), h('btn__sub', '&nbsp;' + fmt(amount)))), () => can ? toast('check', label + ' done') : toast('alert', `Needs ${fmt(need)} more ${kind}`)); };
const seg = (items, now, f) => h('seg', items.map(i => on(h('seg__item' + (i === now ? ' seg__item--on' : ''), i), () => { f(i); render(); })));
const meter = (v, flag) => { const m = h('meter', h('meter__fill' + (flag ? ' meter__fill--flag' : ''))); m.firstChild.style.width = Math.min(100, v * 100) + '%'; return m; };
const el = d => { const t = h('tag', ic(d.element === 'Gold' ? 'gold_element' : d.element.toLowerCase(), 'icon--sm'), h('', '&nbsp;' + d.element)); t.firstElementChild.style.color = TINT[d.element]; return t; };
const toast = (i, text) => { st.toast = [i, text]; render(); clearTimeout(toast.t); toast.t = setTimeout(() => { st.toast = null; render(); }, 2200); };
const go = (tab, view = {}) => { st.tab = tab; st.view = view; st.sel = null; st.rock = false; render(); };
const row = (left, name, sub, right, cls = '', f) => { const r = h('row ' + cls, left, h('row__text', h('row__name', name), h('row__sub', sub)), right); return f ? on(r, f) : r; };
const nodeRow = (i, n, lvl, a, b, right) => h('row', block(i), h('row__text', h('line', h('row__name', n), h('level', lvl)), h('row__sub', 'Now ' + a), b && h('row__next', 'Next ' + b)), right);
const block = (i, cls = '') => h('block ' + cls, ic(i, cls ? 'icon--xl' : 'icon--lg'));

function beads(total, done, part, boss = true) {
  const box = h('beads', h('beads__rod')); box.data = [total, done, part, boss]; return box;
}
function layBeads(box) {
  const [total, done, part, boss] = box.data, d = 16, gap = box.clientWidth - (total - 1) * d - (boss ? 22 : d);
  for (let i = 0; i < total; i++) {
    const big = boss && i === total - 1, b = h('bead' + (i < done ? ' bead--done' : i === done ? ' bead--now' : '') + (big ? ' bead--boss' : ''), big && ic('boss'));
    b.style.left = i * d + (i < done ? 0 : i === done ? gap * (1 - part) : gap) + 'px'; box.append(b);
  }
}

// ---------- HUD ----------
function hud(wide) {
  const p = purse();
  const coin = k => h('coin', ic(k), h('coin__value', fmt(p[k])));
  const kinds = day1() ? ['gold'] : ['gold', 'dust', 'prism'];
  const top = h('top', h('purse' + (day1() ? ' purse--one' : ''), kinds.map(coin)),
    h('plaque', h('line', h('plaque__name', day1() ? 'Mystic Forest' : 'Sunken Desert'), h('plaque__stage', day1() ? '1-1' : '4-7'), h('push'), h('core' + (st.phase === 'lost' ? ' core--low' : ''), ic('core', 'icon--sm'), h('core__value', st.phase === 'lost' ? '0 of 38' : day1() ? '20 of 20' : '34 of 38'))),
      h('line', (() => { const g = h('grow', beads(10, day1() ? 0 : 6, day1() ? 0 : .6)); return g; })(), (() => { const c = h('core-bar', h('core-bar__fill')); c.style.width = '84px'; c.style.marginLeft = '8px'; c.firstChild.style.width = st.phase === 'lost' ? '0%' : day1() ? '100%' : '89%'; return c; })())),
    on(h('btn btn--icon menu-btn', ic('menu')), () => go('menu')));
  const chips = day1() ? h('chips') : h('chips', h('chips__side', on(h('chip', ic('attack_speed', 'icon--sm'), `&nbsp;${st.speed}x`), () => { st.speed = st.speed % 3 + 1; render(); })),
    st.rock ? h('chip chip--on', 'Rocks: 3 of 5 used') : on(h('chip chip--flag', ic('gems', 'icon--sm'), '&nbsp;Pick a gem'), () => { st.card = 'pick'; render(); }),
    on(h('chip', ic(st.farm ? 'farm' : 'push', 'icon--sm'), st.farm ? '&nbsp;Farm' : '&nbsp;Push'), () => { st.farm = !st.farm; toast(st.farm ? 'farm' : 'push', st.farm ? 'Farming stage 4-6' : 'Pushing on from 4-7'); }));
  const mid = h('mid', st.frozen ? h('frost__tag', st.rock ? 'Tap the floor to place a rock' : 'Frozen. Move anything you like') : h(''), chips);
  if (st.drag) chips.style.visibility = 'hidden';
  const tray = h('tray', !day1() && on(h('tray__tool' + (st.rock ? ' tray__tool--on' : ''), ic('rock'), h('tray__tool-text', '2 left')), () => { st.rock = !st.rock; if (st.rock) st.frozen = true; st.tab = null; render(); }),
    stored().length ? (() => { const s = h('tray__strip ' + (wide && innerHeight < 500 ? 'scroll-y' : 'scroll-x')); const c = h('tray__cells', stored().map(g => { const w = on(well(g, { cls: st.hold === g ? 'well--sel' : '' }), () => { st.hold = null; st.sel = g; st.tab = 'gem'; render(); }); dragFrom(w, g); return w; })); s.append(c); return s; })() : h('tray__empty', 'Every gem is on the field'),
    h('tray__count', h('tray__count-n', `${onBoard().length} of ${slots()}`), h('tray__count-t', 'placed')));
  const item = (tab, name, i, n) => on(h('bar__item' + (st.tab === tab || (tab === 'gems' && st.tab === 'gem') ? ' bar__item--on' : ''), ic(i, 'icon--lg'), h('bar__label', name), n > 0 && h('badge', n)), () => st.tab === tab ? go(null) : go(tab));
  const big = st.phase === 'lost' ? ['Try again', 'retry', 'big--retry'] : st.phase === 'idle' ? ['Start', 'play', ''] : st.frozen ? ['Resume', 'play', ''] : ['Freeze', 'freeze', 'big--freeze'];
  const asleep = () => h('bar__item bar__item--asleep');
  const bar = h('bar', item('gems', 'Gems', 'gems', day1() ? 0 : 1), day1() ? asleep() : item('fuse', 'Fuse', 'fuse', 4),
    on(h('big ' + big[2], ic(big[1], 'icon--lg'), h('big__label', big[0])), () => { if (st.phase !== 'fight') { st.phase = 'fight'; st.card = null; } else st.frozen = !st.frozen; if (!st.frozen) st.rock = false; render(); }),
    day1() ? asleep() : item('forges', 'Forges', 'forges', 6), day1() ? asleep() : item('goals', 'Goals', 'goals', 3));
  const hidden = st.tab && !wide;
  if (hidden) { tray.style.visibility = 'hidden'; mid.style.visibility = 'hidden'; if (st.tab !== 'gem') top.children[1].style.visibility = 'hidden'; }
  return [st.frozen && h('frost'), h('layer hud' + (st.tab && wide ? ' hud--docked' : ''), h('hud__main', top, mid, tray), bar)];
}

// ---------- sheets ----------
function sheet(title, note, body, { tools, foot, half, fit, back } = {}) {
  const wide = innerWidth > innerHeight, s = h('sheet sheet--in', h('sheet__head', back && (() => { const b = on(h('btn btn--icon btn--quiet', ic('back')), back); b.style.marginLeft = '-12px'; return b; })(), h('sheet__title', title), h('sheet__note', note || ''), on(h('btn btn--icon', ic('close')), () => go(null))),
    tools && h('sheet__tools', tools), h('sheet__body scroll-y', h('sheet__pad', body)), foot && h('sheet__foot', foot));
  const sa = safe(), short = wide && innerHeight < 500;
  if (wide) { s.style.right = (short ? 72 : 84) + 14 + sa.r + 'px'; s.style.top = 8 + sa.t + 'px'; s.style.bottom = 8 + sa.b + 'px'; }
  else { s.style.bottom = 76 + 14 + sa.b + 'px'; if (half) s.style.height = '404px'; else if (fit) s.style.maxHeight = innerHeight - 140 - sa.t - sa.b + 'px'; else s.style.top = 50 + sa.t + 'px'; }
  return h('dock', s);
}
const STATS = [['attack', 'Attack', '1.84M'], ['attack_speed', 'Speed', '1.32 a sec'], ['range', 'Range', '3.4 tiles'], ['crit_chance', 'Crit chance', '17%'], ['crit_damage', 'Crit damage', '+85%'], ['dps', 'Per second', '2.78M']];
const SHEETS = {
  gem() {
    const g = st.sel, d = GEM[g.id];
    const uses = GEMS.filter(x => x.recipe.includes(g.id)).slice(0, 5);
    return sheet(d.name, '', [
      h('line', well(g, { cls: 'well--lg', level: false }), (() => { const t = h('grow', h('line', el(d), h('tag tag--pale', `Tier ${d.tier}`), h('push'), on(h('btn btn--icon', ic(g.locked ? 'lock' : 'unlock')), () => { g.locked = !g.locked; toast(g.locked ? 'lock' : 'unlock', g.locked ? 'Locked: never fused or scrapped' : 'Unlocked'); })), h('wrap mt4', BLURB[g.id] || 'Splashes everything near its target.')); t.style.marginLeft = '10px'; return t; })()),
      h('stats mt8', STATS.map(([i, n, v]) => h('stat', ic(i, 'icon--sm'), h('stat__name', n), h('stat__value', v)))),
      h('section', h('h3', 'Runes'), h('push'), h('small soft', '1 of 2 sockets filled')),
      h('line', on(h('row grow mr8', runeChip(RUNES[0])), () => go('forge', { id: 'runeforge' })), on(h('row grow', block('runeforge', ''), h('row__text', h('row__name', 'Empty'), h('row__sub', 'Add a rune'))), () => go('forge', { id: 'runeforge' }))),
      h('section', h('h3', 'Used in')), h('flow', uses.map(u => on(h('cell', well({ id: u.id }, { level: false }), h('cell__name', u.name)), () => go('fuse', { seg: 'All recipes', gem: u.id })))),
      h('section', h('h3', 'Aim at'), h('push')), seg(['First', 'Last', 'Strongest', 'Nearest'], st.aim || 'First', v => st.aim = v),
      (() => { const b = h('line mt12', btn(g.tile ? 'Store' : 'Place', '', () => { if (g.tile) { g.tile = null; toast('store', d.name + ' stored'); } else { st.hold = g; st.tab = null; st.frozen = true; toast('place', 'Tap a lit tile'); } }), h('push'), st.view.scrap ? h('line', h('small', '4,120 dust. Gone for good.'), btn('Keep', 'ml8', () => { st.view.scrap = 0; render(); }), btn('Scrap', 'btn--stop ml8', () => { OWN.splice(OWN.indexOf(g), 1); st.tab = null; toast('scrap', d.name + ' scrapped for 4,120 dust'); })) : btn('Scrap', 'btn--quiet', () => { st.view.scrap = 1; render(); })); return b; })(),
    ], { half: true, foot: [seg(['x1', 'x10', 'Max'], st.step, v => st.step = v), (() => { const n = { x1: 1, x10: 10, Max: 23 }[st.step]; const b = on(h('btn btn--cost btn--go grow ml8', h('', `Raise to level ${g.level + n}`), h('line', ic('gold', 'icon--sm'), h('btn__sub', '&nbsp;' + fmt(8.2e6 * (1.16 ** n - 1) / .16)))), () => { g.level += n; toast('check', `${d.name} is level ${g.level}`); }); return b; })()] });
  },
  gems() {
    const f = st.view.seg || 'All', list = OWN.filter(g => f === 'All' || (f === 'Placed') === !!g.tile);
    return sheet('Gems', `${stored().length} of 18 stored`, [h('flow', list.map(g => on((() => { const w = well(g); if (g.tile) w.append(h('well__placed')); return h('cell', w, pips(GEM[g.id].tier), h('cell__name', GEM[g.id].name)); })(), () => { st.sel = g; st.tab = 'gem'; render(); }))),
      h('row mt8', block('store'), h('row__text', h('row__name', 'Room for more'), h('row__sub', "The Architect's Table adds storage and board slots.")), btn('Go', '', () => go('forge', { id: 'architect' })))],
      { tools: seg(['All', 'Placed', 'Stored'], f, v => st.view.seg = v) });
  },
  fuse() {
    const f = st.view.seg || 'Ready'; let body;
    const ing = ids => h('line mt4', ids.map((i, k) => [k ? h('small soft', '&nbsp;+&nbsp;') : null, well({ id: i }, { cls: 'well--sm', level: false })]));
    if (f === 'Ready') body = [['carnelian', 'Lands in storage, level 11'], ['ametrine', 'Lands in storage, level 7'], ['opal', 'Lands in storage, level 11'], ['garnet', 'Uses the Garnet on the field']].map(([id, where], k) => { const d = GEM[id]; return h('box', h('line', well({ id }, { level: false }), h('row__text', h('row__name', d.name, k === 0 ? '' : ''), h('row__sub', where)), btn('Fuse', 'btn--go', () => toast('fuse', d.name + ' made'))), ing(d.recipe.length ? d.recipe : ['ruby', 'ruby'])); });
    else if (f === 'One away') body = [['jasper', 'peridot'], ['fluorite', 'aquamarine'], ['tourmaline', 'emerald'], ['obsidian', 'onyx']].map(([id, miss]) => { const d = GEM[id]; return h('box', h('line', well({ id }, { cls: 'well--missing', level: false, dim: false }), h('row__text', h('row__name', d.name), h('row__sub', `Missing one ${GEM[miss].name}.`)), btn('How', '', () => { st.view = { seg: 'All recipes', gem: miss }; render(); }))); });
    else { const id = st.view.gem || 'frostfire'; const arm = (gid, depth) => { const d = GEM[gid], have = OWN.some(g => g.id === gid); const r = h('tree__row', Array.from({ length: depth }, () => h('tree__arm')), well({ id: gid }, { cls: 'well--sm' + (have ? '' : ' well--missing'), level: false }), h('row__text', h('row__name', d.name), h('row__sub', have ? 'You have one' : d.recipe.length ? 'Fuse it' : 'Daily gem or a pick')), have ? ic('check') : h('')); return [r, ...(have ? [] : d.recipe.flatMap(x => arm(x, depth + 1)))]; };
      body = [h('box', arm(id, 0)), h('section', h('h3', 'Tier 5')), h('flow', GEMS.filter(g => g.tier === 5).map(g => on(h('cell', well(g, { level: false, cls: g.id === id ? 'well--sel' : '' }), h('cell__name', g.name)), () => { st.view.gem = g.id; render(); })))]; }
    return sheet('Fuse', '', body, { tools: seg(['Ready', 'One away', 'All recipes'], f, v => { st.view = { seg: v }; }) });
  },
  forges() {
    return sheet('Forges', '', h('flow', FORGES.map(f => { const t = on(h('tile', block(f.id), h('tile__name', f.name), h('tile__sub', f.sub), f.n && h('badge', f.n)), () => go('forge', { id: f.id })); return t; })), { fit: true });
  },
  forge() {
    const f = FORGES.find(x => x.id === st.view.id), back = () => go('forges');
    const node = ([i, n, lvl, a, b, k, c]) => nodeRow(i, n, lvl, a, b, cost('Buy', k, c));
    if (f.id === 'runeforge') return sheet(f.name, '14 of 30 runes', st.view.seg === 'Upgrades' ? f.nodes.map(node) : [
      h('box', h('line', block('runeforge', 'block--lg'), h('row__text', h('row__name', 'Forge a rune'), h('row__sub', 'Up to four random bonuses. Legendary 1 in 200.')), cost('Forge', 'dust', 450))),
      h('section', h('h3', 'Your runes'), h('push'), h('small soft', 'Best first')), RUNES.map((r, i) => i === (st.view.rune ?? 0) ? h('box row--sel', runeChip(r), h('mt8', r.lines.map(l => h('wrap', l))), h('line mt8', h('small soft', r.worn ? `Worn by ${r.worn}` : 'Not worn'), h('push'), btn('Melt', 'btn--quiet', () => toast('dust', 'Melted for 120 dust')), cost('Reroll', 'dust', 300))) : on(h('row', runeChip(r), h('row__text', h('row__sub', r.lines[0])), r.worn && h('small soft', r.worn)), () => { st.view.rune = i; render(); }))],
      { back, tools: seg(['Runes', 'Upgrades'], st.view.seg || 'Runes', v => st.view.seg = v) });
    if (f.id === 'research') return sheet(f.name, '1 of 2 benches free', [
      h('box', h('line', block('gem_cutter'), h('row__text', h('row__name', 'Sharper facets 6'), h('row__sub', 'Ready in 2 h 14 min'))), h('mt8', meter(.62, 1))),
      h('box', h('line', block('research'), h('row__text', h('row__name', 'Bench is free'), h('row__sub', 'Start a project below')))), h('section', h('h3', 'Projects')),
      f.nodes.map(([i, n, t, a, b, k, c]) => nodeRow(i, n, t, a, b, cost('Start', k, c)))], { back });
    if (f.id === 'gem_cutter') { const id = st.view.gem || 'opal'; const d = GEM[id]; return sheet(f.name, '', [
      h('box', h('line', well({ id }, { cls: 'well--lg', level: false }), h('row__text', h('row__name', `${d.name} mastery 7`), h('row__sub', 'Now +35% attack for every Opal'), h('row__next', 'Next +40% attack'))), h('line mt8', h('grow', meter(.7, 1), h('row__sub mt4', '3 more cuts for its extra skill: every fifth hit freezes')), h('ml8', cost('Cut', 'dust', 2400)))),
      h('section', h('h3', 'Your gem types')), h('flow', [...new Set(OWN.map(g => g.id))].map(i => on(h('cell', well({ id: i, level: 3 + hash(i) % 9 }, { cls: i === id ? 'well--sel' : '' }), h('cell__name', GEM[i].name)), () => { st.view.gem = i; render(); })))], { back }); }
    return sheet(f.name, '', [h('row__sub', f.tag), h('mt8', ''), f.nodes.map(node), h('row row--asleep', ic('lock'), h('row__text', h('row__sub', '2 more open when you reach zone 4')))], { back, tools: f.id === 'architect' ? h('box', h('line', ic('place'), h('h3 ml8', 'Board slots'), h('push'), h('soft', '7 of 20')), beads(20, 7, .02, false)) : seg(['x1', 'x10', 'Max'], st.step, v => st.step = v) });
  },
  goals() {
    const f = st.view.seg || 'Today';
    const goal = ([i, t, d, v, max, r]) => { const done = v >= max; return h('box', h('line', block(i), h('row__text', h('row__name', t), h('row__sub', d)), done ? btn('Take', 'btn--go', () => toast('check', 'Took ' + r)) : h('strong small', r)), h('line mt8', (() => { const g = h('grow', meter(v / max)); return g; })(), h('small strong ml8', done ? 'Done' : `${fmt(v)} of ${fmt(max)}`))); };
    const body = f === 'Today' ? [h('box', h('line', well({ id: 'jade' }, { level: false }), h('row__text', h('row__name', "Today's gem"), h('row__sub', 'Next one in 9 h 12 min')), h('line', ic('streak', 'icon--sm'), h('strong', '&nbsp;24 days'))), h('mt4', beads(7, 3, .02, false)), h('small soft', '4 more days to a tier 3 gem')), GOALS.day.map(goal)] : f === 'Week' ? GOALS.week.map(goal) : GOALS.ach.map(goal);
    return sheet('Goals', f === 'Today' ? 'New ones in 9 h 12 min' : f === 'Week' ? 'New ones in 3 days' : '41 of 120', body, { tools: seg(['Today', 'Week', 'Achievements'], f, v => st.view.seg = v), foot: [btn('Take all 3', 'btn--go btn--wide grow', () => toast('check', 'Took 3 rewards'))] });
  },
  menu() { return sheet('Menu', '', [['travel', 'Travel', 'Go back to any stage you reached'], ['collection', 'Collection', '37 of 117 gems found'], ['bestiary', 'Bestiary', '29 of 108 monsters met'], ['settings', 'Settings', 'Sound, motion, numbers, your save']].map(([i, n, s]) => row(block(i), n, s, ic('arrow_right'), '', () => go(i))), { fit: true }); },
  collection() {
    const tiers = st.view.all ? [1, 2, 3, 4, 5, 6, 7] : [1, 2, 3, 4];
    return sheet('Collection', '37 of 117 found', tiers.map(t => { const l = GEMS.filter(g => g.tier === t); return [h('section', h('h3', `Tier ${t}`), h('push'), h('small soft', `${l.filter(g => found(g)).length} of ${l.length}`)), h('flow', l.map(g => h('cell', well({ id: g.id }, { level: false, dim: !found(g) }), h('cell__name', found(g) ? g.name : 'Not found'))))]; }), { back: () => go('menu') });
  },
  bestiary() { return sheet('Bestiary', '29 of 108 met', ZONES.slice(0, 3).map(z => [h('section', h('h3', z.name)), ENEMIES.filter(e => e.zone === z.id).slice(0, 6).map((e, i) => row(block(e.role === 'boss' ? 'boss' : e.body === 'flyer' ? 'flying' : 'bestiary'), e.name, `${e.idea[0].toUpperCase() + e.idea.slice(1)}.`, h('tray__count', h('strong', fmt(40 + hash(e.id) % 22000)), h('small go-ink strong', `+${2 + hash(e.id) % 18}% damage`))))]), { back: () => go('menu') }); },
  travel() { return sheet('Travel', 'Furthest: 4-7', [ZONES.slice(0, 5).map((z, i) => i < 2 ? row(block('check'), z.name, 'Cleared. Farm any of its 10 stages', btn('Go', '', () => { go(null); toast('travel', z.name + ' 10-1'); })) : i === 2 ? h('box', h('line', block('push'), h('row__text', h('row__name', z.name), h('row__sub', 'You are here'))), h('flow mt8', Array.from({ length: 10 }, (_, s) => { const b = btn(s < 4 ? `${s + 1}` : ic('lock', 'icon--sm'), s < 3 ? '' : s === 3 ? 'btn--go' : 'btn--off', () => s < 4 ? toast('travel', `Stage ${s + 1}`) : toast('lock', 'Clear the stage before it first')); b.style.margin = '0 6px 6px 0'; b.style.width = '54px'; return b; }))) : row(block('lock'), z.name, `Opens when you clear ${ZONES[i - 1].name}`, null, 'row--asleep'))], { back: () => go('menu') }); },
  settings() {
    const slide = (i, n, v) => h('box', h('line', ic(i), h('h3 ml8', n), h('push'), h('strong', v + '%')), (() => { const s = h('fake-slider', h('fake-slider__in'), h('fake-slider__knob')); s.children[0].style.width = v + '%'; s.children[1].style.left = `calc(${v}% - 14px)`; return s; })());
    const opt = (n, d, items, k) => h('box', h('h3', n), h('small soft', d), h('mt8', seg(items, st[k + 'S'] || items[0], v => { st[k + 'S'] = v; if (k === 'calm') st.calm = v === 'Calm'; })));
    return sheet('Settings', '', [slide('music', 'Music', 60), slide('sound', 'Sounds', 80), opt('Motion', 'Calm keeps fades and drops everything else', ['Full', 'Calm'], 'calm'), opt('Damage numbers', 'Over monsters as they are hit', ['All', 'Crits', 'Off'], 'num'), opt('Big numbers', '1.28B or 1.28e9', ['Letters', 'Scientific'], 'fmt'), opt('Size of everything', '', ['90%', '100%', '115%', '130%'], 'size'),
      h('box', h('h3', 'Your save'), h('small soft', 'Saved 12 seconds ago on this device'), h('line mt8', btn('Copy save', 'grow', () => toast('check', 'Save copied. Paste it somewhere safe')), btn('Load save', 'grow ml8', () => toast('alert', 'Paste a save first')))),
      h('box', h('h3', 'Start over'), h('small soft wrap', 'Erases 37 gem types, every forge and 24 days. It cannot be undone, so copy your save first.'), h('line mt8', h('push'), btn('Erase everything', 'btn--stop', () => { st.card = 'wipe'; render(); })))], { back: () => go('menu') });
  },
};
const found = g => g.tier < 3 || (g.tier === 3 && hash(g.id) % 3 > 0) || g.id === 'acorn_amber' || g.id === 'candied_quartz';
const runeChip = r => h('line', h('block', html(icon('runeforge'))), h('ml8', h('row__name', r.name), h('line', ...Array.from({ length: 5 }, (_, i) => { const p = h('pip'); p.style.width = p.style.height = '8px'; if (i > r.rarity) p.style.opacity = .3; return p; }), h('small soft ml8', ['Common', 'Uncommon', 'Rare', 'Epic', 'Legendary'][r.rarity]))));

// ---------- cards ----------
const CARDS = {
  offline: () => [h('card__title', 'While you were away'), h('card__text', '8 hours counted of the 10 h 24 min you were gone. The Treasury raises that.'), h('card__felt', h('line', h('push'), ic('gold', 'icon--xl'), h('card__big ml8', '412M'), h('push')), h('line mt8', h('push'), ic('dust', 'icon--lg'), h('h2 ml8', '380'), h('push'))), btn('Collect', 'btn--go btn--wide', () => { st.card = 'daily'; render(); })],
  daily: () => [h('card__title', "Today's gem"), h('card__text', 'Day 25 in a row. You have never owned this one.'), h('card__felt', (() => { const w = h('center', html(`<div style="width:120px;height:120px;margin:0 auto">${gemSvg(GEM.jade)}</div>`)); return w; })(), h('card__big', 'Jade'), h('pick__sub', 'Nature and electric, tier 3')), h('line', WEEK.map(([d, i, t], k) => h('day' + (k ? '' : ' day--today'), h('small', d), i ? html(`<div style="width:26px;height:26px">${gemSvg(GEM[i], k > 2)}</div>`) : ic(t[0]), h('small strong', i ? 'T' + GEM[i].tier : t[1])))), h('mt12'), btn('Take it', 'btn--go btn--wide', () => { st.card = null; toast('gems', 'Jade is in storage'); })],
  pick: () => [h('card__title', 'Pick a gem'), h('card__text', 'For clearing stage 4-6'), h('line mt12', ['peridot', 'onyx', 'moonstone'].map((id, k) => on(h('pick' + ((st.pick ?? 2) === k ? ' pick--sel' : ''), html(`<div style="width:72px;height:72px">${gemSvg(GEM[id])}</div>`), h('pick__name', GEM[id].name), h('pick__sub', ['Poison on every hit', 'Finishes off the weak', 'Chains to 3 more'][k]), h('pick__sub mt4 strong', ['Makes Jasper', 'You have none', 'You have 1'][k])), () => { st.pick = k; render(); }))), h('line mt12', btn('Reroll, 1 left', '', () => toast('reroll', 'Three new gems')), h('push'), btn('Decide later', 'btn--quiet', () => { st.card = null; render(); })), h('mt8', btn('Take ' + ['Peridot', 'Onyx', 'Moonstone'][st.pick ?? 2], 'btn--go btn--wide', () => { st.card = null; toast('gems', 'It is in storage'); }))],
  zone: () => [h('card__title', 'Sunken Desert cleared'), h('card__text', 'Its trophy is yours, and the way to The Hive is open.'), h('card__felt', html(`<div style="width:120px;height:120px;margin:0 auto">${gemSvg(GEM.mirage_topaz)}</div>`), h('card__big', 'Mirage Topaz'), h('pick__sub', 'Trophy gem, tier 4')), h('row', block('push'), h('row__text', h('row__name', 'Next: The Hive'), h('row__sub', 'Armoured swarms. Bring something that splashes.'))), btn('Go to The Hive', 'btn--go btn--wide', () => { st.card = null; render(); })],
  lost: () => [h('card__title', 'The Core broke'), h('card__text', 'You keep every gem, coin and upgrade. The stage starts again from round 1.'), h('card__felt', h('small center', 'What would help most'), h('mt8'), [['fuse', '4 fusions are ready', 'fuse'], ['foundry', '6 forge upgrades within reach', 'forges'], ['gems', 'Opal can gain 23 levels', 'gems']].map(([i, t, to]) => on((() => { const r = h('row', block(i), h('row__text', h('row__name', t)), ic('arrow_right')); return r; })(), () => { st.card = null; go(to); }))), h('line', btn('Farm 4-6', 'grow', () => { st.card = null; st.farm = true; st.phase = 'fight'; render(); }), btn('Try again', 'btn--go grow ml8', () => { st.card = null; st.phase = 'fight'; render(); }))],
  wipe: () => [h('card__title', 'Erase everything?'), h('card__text', '37 gem types, eight forges and 24 days will be gone. Nobody can bring them back.'), h('mt12', h('h3', 'Type erase to confirm')), h('fake-input mt4', 'erase'), h('line mt12', btn('Keep my game', 'grow', () => { st.card = null; render(); }), btn('Erase', 'btn--stop grow ml8', () => { st.card = null; toast('check', 'Only a prototype'); }))],
};

// ---------- drag and render ----------
let drag = null;
function dragFrom(w, g) {
  w.addEventListener('pointerdown', e => { drag = { g, x: e.clientX, y: e.clientY, live: false }; });
}
addEventListener('pointermove', e => {
  if (!drag) return;
  if (!drag.live && drag.y - e.clientY > 12) { drag.live = true; drag.ghost = h('drag', html(gemSvg(GEM[drag.g.id]))); document.body.append(drag.ghost); st.drag = drag.g; drawField(); }
  if (drag.live) { drag.ghost.style.transform = `translate(${e.clientX - 36}px,${e.clientY - 84}px)`; st.hover = tileAt(e.clientX, e.clientY - 40); drawField(); }
});
addEventListener('pointerup', () => {
  if (drag?.live) { drag.ghost.remove(); const t = st.hover; if (t && KIND(t[0], t[1]) === 'b') { const other = OWN.find(o => o.tile && o.tile[0] === t[0] && o.tile[1] === t[1]); if (other && other !== drag.g) { other.tile = drag.g.tile; drag.g.tile = t; toast('check', 'Swapped'); } else if (!drag.g.tile && onBoard().length >= slots()) toast('alert', `All ${slots()} slots are full. Drop on a gem to swap`); else { drag.g.tile = t; toast('place', GEM[drag.g.id].name + ' placed'); } } st.drag = st.hover = null; render(); }
  drag = null;
});
const safe = () => { const k = innerWidth < innerHeight && innerWidth < 500 ? { t: 47, r: 0, b: 26, l: 0 } : innerHeight < 500 ? { t: 0, r: 44, b: 12, l: 44 } : { t: 0, r: 0, b: 0, l: 0 }; return k; };

function render() {
  const wide = innerWidth > innerHeight, sa = safe(), app = document.getElementById('app');
  const keep = [...app.querySelectorAll('.scroll-y,.scroll-x')].map(e => [e.scrollTop, e.scrollLeft]);
  app.className = `app ${wide ? 'wide' : 'tall'}${wide && innerHeight < 500 ? ' short' : ''}${st.calm ? ' calm' : ''}`;
  app.replaceChildren(h('layer field', html('<svg id="field"></svg>')), ...hud(wide).filter(Boolean));
  const H = app.querySelector('.hud'); H.style.padding = `${8 + sa.t}px ${8 + sa.r}px ${8 + sa.b}px ${8 + sa.l}px`;
  if (st.tab) app.append(SHEETS[st.tab]());
  if (st.card) { const s = h('layer scrim', h('card', CARDS[st.card]())); s.style.paddingBottom = sa.b + 'px'; app.append(s); }
  if (st.guide && !st.tab && !st.card) guide(app);
  if (st.toast) { const t = h('toasts', h('toast', ic(st.toast[0]), h('toast__text', st.toast[1]))); t.style.top = (wide ? 74 : 120) + sa.t + 'px'; app.append(t); }
  const now = app.querySelectorAll('.scroll-y,.scroll-x'); if (now.length === keep.length) now.forEach((e, i) => { e.scrollTop = keep[i][0]; e.scrollLeft = keep[i][1]; });
  app.querySelectorAll('.beads').forEach(layBeads);
  drawField();
}
function guide(app) {
  const w = app.querySelector('.tray .well'), r = w.getBoundingClientRect(), ring = h('guide__ring'), say = h('guide__say', h('guide__title', 'Drag your Ruby onto the field'), h('guide__text', 'Any lit tile will do. Corners reach the most path.'));
  Object.assign(ring.style, { left: r.left - 7 + 'px', top: r.top - 7 + 'px', width: r.width + 14 + 'px', height: r.height + 14 + 'px' });
  Object.assign(say.style, { left: Math.max(16, r.left - 10) + 'px', top: r.top - 104 + 'px' }); app.append(ring, say);
}
