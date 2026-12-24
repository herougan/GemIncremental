// Icon drawings on a 24 grid, one chunky silhouette each. "currentColor" takes the text colour of the place
// it sits in; currencies carry their own colours. tools/rasterise_icons.py can turn these into PNGs.
const S = (d, w = 2.6) => `<path d="${d}" fill="none" stroke="currentColor" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"/>`;
const F = d => `<path d="${d}" fill="currentColor" fill-rule="evenodd"/>`;
const C = (x, y, r, f = 'currentColor') => `<circle cx="${x}" cy="${y}" r="${r}" fill="${f}"/>`;
const ICONS = {
  // money
  gold: `<circle cx="12" cy="12.6" r="10" fill="#A86A06"/><circle cx="12" cy="11.4" r="10" fill="#FFC531"/><circle cx="12" cy="11.4" r="7" fill="#F0A818"/><path d="M12 6.6l4 4.8-4 4.8-4-4.8z" fill="#FFE79A"/>`,
  dust: `<path d="M12 2l3 7 7 3-7 3-3 7-3-7-7-3 7-3z" fill="#FF9EB8"/><path d="M12 2l3 7-3 3-3-3z" fill="#FFD3DE"/><circle cx="19.5" cy="4.5" r="2" fill="#FF9EB8"/><circle cx="4.5" cy="19.5" r="1.7" fill="#FF9EB8"/>`,
  prism: `<path d="M12 2l10.5 19h-21z" fill="#7FE3FF"/><path d="M12 2l3.5 19h-14z" fill="#D9F7FF"/><path d="M12 2l10.5 19h-7z" fill="#B78BFF"/><path d="M15.5 21L12 2l6 19z" fill="#FFD84D"/>`,
  // elements
  fire: F('M12.5 1.500c.8 4.200 6.5 6.600 6.5 13a7 7 0 01-14 .3c0-3 1.5-4.800 3-6.400.3 1.7 1 2.700 2 3.200C9.400 7.5 10.300 4 12.5 1.500z'),
  ice: S('M12 2.500v19M3.800 7.200l16.400 9.600M20.200 7.200L3.800 16.800M9.300 3.800L12 6.400l2.700-2.600M9.300 20.200l2.700-2.600 2.700 2.600', 2.4),
  nature: F('M20.800 3.200C11 2.600 3.600 6.800 4 14.200c.1 1.300.4 2.400.9 3.300L3 20.600l1.800 1.2 2-3c7.800 2.5 14.600-3.600 14-15.600zM7.600 16C9 12 12 9 16 7.400 13 10 10.400 13 9.400 16.800z'),
  electric: F('M14.5 1.500L4.5 13.400h6L8.800 22.500l10.700-12.700h-6.300z'),
  dark: F('M20 15.200A9 9 0 118.800 4a7.400 7.400 0 0011.2 11.2zM17 3l1 2.600L20.600 6.600 18 7.600l-1 2.600-1-2.600-2.600-1L16 5.600z'),
  light: C(12, 12, 5) + S('M12 2v2.200M12 19.800V22M2 12h2.200M19.800 12H22M4.9 4.9l1.600 1.600M17.5 17.500l1.600 1.600M4.9 19.100l1.600-1.600M17.5 6.500l1.600-1.600'),
  earth: F('M8.5 4L15 3l3 6 4 11.500H2L6 11z M9 10l-2.600 7.500h3.200L12 13z'),
  water: F('M12 2c4.5 5.800 7 9 7 12.600a7 7 0 01-14 0C5 11 7.5 7.800 12 2zM8 14.500a4 4 0 003.600 4.200v-1.800A2.300 2.300 0 019.800 14.500z'),
  metal: F('M12 1.800l9 5.100v10.200l-9 5.100-9-5.100V6.9zM12 8a4 4 0 100 8 4 4 0 000-8z'),
  gold_element: F('M6.5 7h11l2.700 5H3.800zM3 14h8.200l2 5.500H.8zM12.800 14H21l2.200 5.500H14.800z'),
  poison: F('M12 2a8.5 8.5 0 00-5 15.300V21h10v-3.700A8.5 8.5 0 0012 2zM8.700 9.300a2 2 0 110 4 2 2 0 010-4zm6.600 0a2 2 0 110 4 2 2 0 010-4zM11 16l1-2 1 2z'),
  wind: S('M3 9h11.500a3 3 0 10-2.800-4M3 14h15.500a3 3 0 11-2.800 4M3 19h6'),
  // forges
  foundry: F('M2 8h6v-2h14v3c-4 0-6 1.5-6.5 4.200L17 17h1.500v3.500h-13V17H7l1.5-3.600C5 13 2.600 11.2 2 8z'),
  attunement: F('M12 1.500l3 4-3 4-3-4zM5 10l2.5 3.300L5 16.600 2.5 13.300zM19 10l2.5 3.300L19 16.600l-2.5-3.300zM10.5 11h3v7H18v3.500H6V18h4.500z'),
  architect: F('M3 3l18 18H3zM8 13.500V17h3.500zM14.5 2.500l2-1 5.5 9.5-2.300 1.300z'),
  gem_cutter: F('M6 5h12l4 6-10 11L2 11zM8 8l-2 3h4zM12 8l-1 3h2zM16 8l-2 3h4z'),
  treasury: F('M4 6.500A3.5 3.5 0 017.5 3h9A3.5 3.5 0 0120 6.500V10h-5.500V8.500h-5V10H4zM4 12h5.500v2.500h5V12H20v8.500H4z'),
  runeforge: F('M7.5 1.500h9L20 7v11l-4 4.500H8L4 18V7zM11 6v12h2.200v-5l2.600-2.600-1.5-1.5-1.100 1.100V6z'),
  research: F('M9 2h6v2.500h-1V9l6 10.200c.8 1.400-.2 3.300-2 3.300H6c-1.800 0-2.800-1.9-2-3.300L10 9V4.500H9zM9 15l-1.600 3h9.200L15 15z'),
  sanctum: F('M12 2l9.5 7v2.500h-19V9zM4 13h3.500v6H4zm6.200 0h3.600v6h-3.600zM16.5 13H20v6h-3.500zM2.5 20h19v2.500h-19z'),
  // stats
  attack: F('M21.5 2.500l-1 6L10.300 18.700l-5-5L15.5 3.500zM4.200 14.600l5.200 5.200-1.7 1.7-1.7-1.7L3.600 22 2 20.400l2.200-2.400-1.7-1.7z'),
  attack_speed: F('M3 5l8 7-8 7zM12.5 5l8.5 7-8.5 7z'),
  range: S('M12 3.500a8.5 8.5 0 100 17 8.5 8.5 0 000-17z') + C(12, 12, 3),
  crit_chance: S('M12 5a7 7 0 100 14 7 7 0 000-14zM12 1.500V7M12 17v5.500M1.5 12H7M17 12h5.5'),
  crit_damage: F('M12 1l2.600 6.200L21 4.700l-2.800 6.200L23 14l-6 .8.6 7L12 18l-5.600 3.800.6-7L1 14l4.800-3.100L3 4.700l6.400 2.500z'),
  dps: S('M3 20V13M9 20V7M15 20v-9M21 20V3.5', 3.4),
  core: F('M12 1.500l8 6.5-3 13.500H7L4 8zM12 6L8 9l1.5 8z'),
  // the big button and field controls
  freeze: S('M12 2.500v19M3.800 7.200l16.400 9.600M20.200 7.200L3.800 16.800M9.300 3.800L12 6.400l2.700-2.600M9.300 20.200l2.700-2.600 2.700 2.600', 2.4),
  play: F('M6 3.200c0-1 1-1.5 1.800-1L20.5 11c.8.5.8 1.5 0 2L7.800 21.800c-.8.5-1.800 0-1.800-1z'),
  retry: S('M19.5 12a7.5 7.5 0 11-2.200-5.300M18.5 2.500v5h-5', 3),
  push: F('M12 2l9 10h-5v9H8v-9H3z'),
  farm: S('M4 12a8 8 0 0114-5.300M20 12a8 8 0 01-14 5.300M18.5 2v5h-5M5.5 22v-5h5', 2.8),
  rock: F('M7.5 4.500L15 3l6 7.5-2 9H4l-2-7.500zM8.5 7L5 11.500l3.5 1.5 3-4z'),
  place: F('M12 1.500a7.5 7.5 0 017.5 7.500c0 5-7.5 13.5-7.5 13.500S4.5 14 4.5 9A7.5 7.5 0 0112 1.500zM12 6a3 3 0 100 6 3 3 0 000-6z'),
  store: F('M3 4h18v5H3zM4.5 10.500h15V20h-15zM9 12.500V15h6v-2.500z'),
  // places
  gems: F('M6.5 3h11L22 9.5 12 21.5 2 9.500zM8 6L6 9h3.600zM12 6l-1.2 3h2.400zM16 6l-1.600 3H18z'),
  fuse: C(6, 6.5, 4) + C(18, 6.5, 4) + S('M7.5 10c1 3 2.5 3.5 4.5 3.500s3.5-.5 4.5-3.500M12 13v3', 2.4) + F('M12 14l4.5 4.200L12 23l-4.5-4.800z'),
  forges: F('M2 8h6v-2h14v3c-4 0-6 1.5-6.5 4.200L17 17h1.500v3.500h-13V17H7l1.5-3.600C5 13 2.600 11.2 2 8z'),
  goals: F('M4 2h2.500v1H20l-3 4.700 3 4.800H6.500V22H4z'),
  menu: S('M4 6h16M4 12h16M4 18h16', 3),
  travel: F('M8.5 3l7 2.500L21.5 3v15.500L15.5 21l-7-2.5-6 2.500V5.500zM8 6.500v9l1.5.5v-9zM15 8v9l1-.4v-9z'),
  collection: F('M3 3h8v8H3zM13 3h8v8h-8zM3 13h8v8H3zM17 12.500l4.5 4.5-4.5 4.5-4.5-4.500z'),
  bestiary: F('M5 2l3 4h8l3-4 1.5 9.500c.8 6-3.5 10.5-8.5 10.500S2.700 17.5 3.5 11.500zM8 10.500l1 3.5 2-1.500zM16 10.500l-3 2 2 1.500zM9.5 17l2.5 1.5 2.5-1.500z'),
  settings: F('M10 1.500h4l.6 3 2.200.9 2.600-1.7 2.800 2.800-1.7 2.600.9 2.200 3 .6v4l-3 .6-.9 2.200 1.7 2.600-2.800 2.800-2.600-1.7-2.200.9-.6 3h-4l-.6-3-2.200-.9-2.600 1.7-2.800-2.800 1.7-2.600L3 16.500l-3-.6v-4l3-.6.9-2.200L2.200 6.5 5 3.700l2.600 1.7 2.200-.9zM12 8.500a4 4 0 100 8 4 4 0 000-8z').replace('<path', '<path transform="translate(1.2 .3) scale(.9)"'),
  // marks and small actions
  close: S('M5.5 5.500l13 13M18.5 5.500l-13 13', 3.4),
  back: S('M14.5 4.500L7 12l7.5 7.5', 3.4),
  arrow_right: S('M9.5 5l7 7-7 7', 3.4),
  check: S('M4 12.500l5.5 5.500L20 6.5', 3.6),
  lock: F('M7 10V7a5 5 0 0110 0v3h1.500v11.500h-13V10zM9.5 10h5V7a2.5 2.5 0 00-5 0zM12 13a1.800 1.800 0 100 3.600 1.800 1.800 0 000-3.600z'),
  unlock: F('M7 10V7a5 5 0 019.700-1.600l-2.300.9A2.5 2.5 0 009.5 7v3h9v11.500h-13V10zM12 13a1.800 1.800 0 100 3.600 1.800 1.800 0 000-3.600z'),
  scrap: F('M8.5 2h7v2.500H21V7H3V4.500h5.500zM5 9h14l-1.300 13H6.300zM9 11.500l.6 8h1.600l-.4-8zM13.200 11.500l-.4 8h1.600l.6-8z'),
  reroll: S('M4 12a8 8 0 0114-5.300M20 12a8 8 0 01-14 5.300M18.5 2v5h-5M5.5 22v-5h5', 2.8),
  clock: S('M12 3a9 9 0 100 18 9 9 0 000-18zM12 7v5.500l3.5 2', 2.6),
  boss: F('M2 18L1 6l6 4.500L12 3l5 7.500L23 6l-1 12zM3 19.5h18V22H3z'),
  flying: F('M12 9C9 4 4 3.5 1 5c2 1 2.5 2.5 3 4.500S6.5 14 12 19c5.5-5 7.5-7.5 8-9.500s1-3.5 3-4.500c-3-1.5-8-1-11 4z'),
  trophy: F('M7 2h10v2h5c0 5-2 7.5-5.5 8-1 1.7-2 2.5-3 2.800V18H17v3.500H7V18h3.500v-3.200c-1-.3-2-1.100-3-2.800C4 11.5 2 9 2 4h5zM4.700 6.500c.3 1.5 1 2.5 2.300 3V6.500zM17 9.500c1.300-.5 2-1.5 2.300-3H17z'),
  calendar: F('M6.5 1.500H9V4h6V1.500h2.500V4H22v18H2V4h4.500zM4.5 9v10.500h15V9zM7 11.500h4v4H7z'),
  streak: F('M12.5 1.500c.8 4.200 6.5 6.600 6.5 13a7 7 0 01-14 .3c0-3 1.5-4.800 3-6.400.3 1.7 1 2.700 2 3.200C9.400 7.5 10.300 4 12.5 1.500z'),
  moon: F('M20 15.200A9 9 0 118.800 4a7.400 7.400 0 0011.2 11.2z'),
  alert: F('M12 2l11 19.5H1zM10.700 9l.5 6h1.600l.5-6zM12 16.500a1.300 1.300 0 100 2.600 1.300 1.300 0 000-2.600z'),
  heart: F('M12 21.5C4 15.500 1.500 11.500 1.500 7.800A5.500 5.500 0 0112 5.300 5.500 5.500 0 0122.500 7.800c0 3.700-2.500 7.700-10.500 13.700z'),
  help: S('M8 8.500a4 4 0 118 0c0 3-4 3-4 6', 3) + C(12, 19.5, 2),
  music: F('M8 4l13-2.500v14a3.5 3.5 0 11-2.5-3.300V7L10.5 8.500V18a3.5 3.5 0 11-2.5-3.300z'),
  sound: F('M3 9h4l6-5.500v17L7 15H3z') + S('M16.5 8.500a5 5 0 010 7M19.5 5.500a9 9 0 010 13', 2.2),
};
// The names the game asks for (Docs/ui/icons.txt) that share a drawing.
for (const [a, b] of Object.entries({ element_fire: 'fire', element_ice: 'ice', element_nature: 'nature', element_electric: 'electric', element_dark: 'dark', element_light: 'light', element_earth: 'earth', element_water: 'water', element_metal: 'metal', element_gold: 'gold_element', element_poison: 'poison', element_wind: 'wind',
  forge_foundry: 'foundry', forge_attunement: 'attunement', forge_architect: 'architect', forge_gemcutter: 'gem_cutter', forge_treasury: 'treasury', forge_runeforge: 'runeforge', forge_research: 'research', forge_sanctum: 'sanctum',
  crit: 'crit_chance', storage: 'store', wing: 'flying', gem: 'gems', forge: 'foundry', rune: 'runeforge', kill: 'bestiary', round: 'push', stage: 'goals', zone: 'travel', level: 'attack_speed', daily: 'calendar', quest: 'goals', book: 'bestiary', offline: 'moon', slot: 'place', star: 'crit_damage', element: 'fire', elite: 'boss', special: 'help', shield: 'core', hit: 'attack', speed: 'attack_speed', achievement: 'trophy', skull: 'poison', map: 'travel' })) ICONS[a] ??= ICONS[b];
const icon = (name, cls = '') => `<span class="icon ${cls}" data-icon="${name}"><svg viewBox="0 0 24 24">${ICONS[name] || ''}</svg></span>`;

// A cut gem from its outline: a ring of facets shaded by the light from the upper left, and a table on top.
// The game draws the same thing with Painter2D until the rendered thumbnail exists.
const poly = (n, turn = 0, sx = 1, sy = 1) => Array.from({ length: n }, (_, i) => { const a = (i / n) * 2 * Math.PI + turn; return [Math.sin(a) * sx, -Math.cos(a) * sy]; });
const CUTS = {
  oval: poly(12, 0, .82, 1), round: poly(10, .3), cushion: [[-.6, -.95], [.6, -.95], [.95, -.6], [.95, .6], [.6, .95], [-.6, .95], [-.95, .6], [-.95, -.6]],
  step: [[-.45, -1], [.45, -1], [.75, -.7], [.75, .7], [.45, 1], [-.45, 1], [-.75, .7], [-.75, -.7]],
  marquise: [[0, -1.05], [.45, -.62], [.66, 0], [.45, .62], [0, 1.05], [-.45, .62], [-.66, 0], [-.45, -.62]],
  hex: poly(6, 0, .95, 1), trillion: [[-.25, -.85], [.25, -.85], [1, .45], [.8, .8], [-.8, .8], [-1, .45]],
  drop: [[0, -1.05], [.35, -.45], [.72, .15], [.6, .7], [.22, .98], [-.22, .98], [-.6, .7], [-.72, .15], [-.35, -.45]],
  square: [[-.85, -.85], [.85, -.85], [.85, .85], [-.85, .85]], kite: [[0, -1.05], [.8, -.25], [.45, .55], [0, 1.05], [-.45, .55], [-.8, -.25]],
  shield: [[-.8, -.8], [0, -1], [.8, -.8], [.85, .1], [.45, .75], [0, 1.05], [-.45, .75], [-.85, .1]],
};
const HUES = { Fire: '#E32B40', Ice: '#2F82F0', Nature: '#1DA75B', Electric: '#FFC01E', Dark: '#8C48DC', Light: '#FFE8AE', Earth: '#B87A3D', Water: '#17A5B5', Metal: '#92A3B1', Gold: '#EDA01C', Poison: '#97C91D', Wind: '#7FDDB8' };
const TINT = { Fire: '#FF8A63', Ice: '#8ADCFF', Nature: '#6FD873', Electric: '#FFD640', Dark: '#C79BFF', Light: '#FFF6CC', Earth: '#DDAE7C', Water: '#5FB0FF', Metal: '#C3CED6', Gold: '#F5B938', Poison: '#BFE84A', Wind: '#B4F1DA' };
const rgb = h => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16));
const mix = (a, b, t) => `rgb(${rgbOf(a).map((v, i) => Math.round(v + (rgbOf(b)[i] - v) * t)).join(',')})`;
const rgbOf = c => c[0] === '#' ? rgb(c) : c.match(/\d+/g).map(Number);
const hash = s => { let h = 2166136261; for (const c of s) { h ^= c.charCodeAt(0); h = Math.imul(h, 16777619) >>> 0; } return h; };
const cutOf = g => ({ ruby: 'oval', sapphire: 'cushion', emerald: 'step', topaz: 'marquise', amethyst: 'hex' })[g.id] || Object.keys(CUTS)[hash(g.id) % 11];
function gemSvg(g, dim) {
  const pts = CUTS[cutOf(g)], base = HUES[g.element], second = g.secondary && g.secondary !== 'None' ? HUES[g.secondary] : base;
  const P = ([x, y], k = 1) => [12 + x * 10 * k, 12 + y * 10 * k], str = a => a.map(p => p.map(v => v.toFixed(2)).join(' ')).join('L');
  let s = '';
  pts.forEach((p, i) => {
    const q = pts[(i + 1) % pts.length], mx = (p[0] + q[0]) / 2, my = (p[1] + q[1]) / 2, len = Math.hypot(mx, my), lit = -(mx * .55 + my * .83) / len;
    const c = my > .15 ? second : base;
    s += `<path d="M${str([P(p), P(q), P(q, .56), P(p, .56)])}Z" fill="${dim ? '#0c1c20' : lit > 0 ? mix(c, '#FFFFFF', lit * .5) : mix(c, '#1A0B22', -lit * .5)}"/>`;
  });
  s += `<path d="M${str(pts.map(p => P(p, .57)))}Z" fill="${dim ? '#16323a' : mix(base, '#FFFFFF', .14)}"/>`;
  if (!dim) s += `<path d="M${str([P([-.4, -.42]), P([.05, -.5]), P([-.32, .12])])}Z" fill="#fff" opacity=".55"/>`;
  return `<svg viewBox="0 0 24 24">${s}</svg>`;
}
