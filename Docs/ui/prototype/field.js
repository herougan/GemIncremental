// A stand-in battlefield, only so the screenshots show what the HUD has to sit on. The game renders its own in 3D.
const MAP = ['wwwwwwwwwwww', 'wbbbbbbbbbSw', 'wbbfffffffff', 'wbffffbbbbfw', 'wbfbbbbbbbfw', 'wbffbbfffffw', 'wbbfbbfbbbbw', 'wbffffffbbbw', 'wbfbbbbfffbw', 'wbffbbbbbfbw', 'wbbfffbbffbw', 'wwbbbffffbbw', 'wbbbbbbbffbw', 'wbffffffffbw', 'wbCbbbbbbbbw', 'wwwwwwwwwwww'];
const ROUTE = [[10, 1], [10, 5], [6, 5], [6, 7], [2, 7], [2, 9], [3, 9], [3, 10], [5, 10], [5, 11], [8, 11], [8, 13], [2, 13], [2, 14]];
const ROCKS = [[4, 2], [2, 3], [7, 7]];
const KIND = (x, y) => MAP[y]?.[x] || 'w';
let G = null;
const turned = () => innerWidth > innerHeight;
function layout() {
  const wide = turned(), sa = safe(), short = wide && innerHeight < 500;
  const top = wide ? sa.t + (short ? 52 : 66) : sa.t + 106, left = wide ? sa.l + (short ? 90 : 6) : 4, bottom = innerHeight - (wide ? sa.b + (short ? 6 : 84) : sa.b + 166), right = innerWidth - (wide ? (short ? 90 : 104) + sa.r : 4);
  const dock = st.tab && wide && !short ? 430 : 0, cols = wide ? 16 : 12, rows = wide ? 12 : 16;
  const low = st.tab === 'gem' && !wide ? innerHeight - 500 - sa.b : bottom;
  const s = st.tab === 'gem' && !wide ? (right - left) / cols : Math.min((right - left - dock) / cols, (bottom - top) / rows);
  let ox = left + (right - left - dock - s * cols) / 2, oy = top + ((bottom - top) - s * rows) / 2;
  if (st.tab === 'gem' && !wide && st.sel?.tile) oy = Math.min(top, (top + low) / 2 - st.sel.tile[1] * s);
  return { s, ox, oy, wide };
}
const at = (x, y) => G.wide ? [G.ox + y * G.s, G.oy + (11 - x) * G.s] : [G.ox + x * G.s, G.oy + y * G.s];
const mid = t => at(t[0], t[1]).map(v => v + G.s / 2);
function tileAt(px, py) { const a = (px - G.ox) / G.s, b = (py - G.oy) / G.s; const t = G.wide ? [11 - Math.floor(b), Math.floor(a)] : [Math.floor(a), Math.floor(b)]; return t[0] >= 0 && t[0] < 12 && t[1] >= 0 && t[1] < 16 ? t : null; }
function drawField() {
  const svg = document.getElementById('field'); if (!svg) return; G = layout(); const s = G.s, desert = !day1(); let o = '';
  const col = desert ? { bg: '#C98B4B', w: ['#A9642F', '#7F4720'], f: ['#F2CE8A', '#D9AE66'], b: ['#DDA75F', '#B67C3B'] } : { bg: '#4C7D3F', w: ['#2F5E36', '#1F4327'], f: ['#D8C68C', '#B7A268'], b: ['#79AF55', '#55853A'] };
  const lit = st.drag || st.hold, box = (p, c, lift, r = .12) => { const [x, y] = p; return `<rect x="${x + .6}" y="${y - lift * s + .6}" width="${s - 1.2}" height="${s * (1 + lift) - 1.2}" rx="${s * r}" fill="${c[1]}"/><rect x="${x + .6}" y="${y - lift * s + .6}" width="${s - 1.2}" height="${s - 1.2}" rx="${s * r}" fill="${c[0]}"/>`; };
  const cells = []; for (let y = 0; y < 16; y++) for (let x = 0; x < 12; x++) cells.push([x, y]); if (G.wide) cells.sort((a, b) => b[0] - a[0] || a[1] - b[1]);
  o += `<rect width="100%" height="100%" fill="${col.bg}"/>`;
  for (const c of cells) if ('fSC'.includes(KIND(...c))) o += box(at(...c), col.f, 0, .06);
  if (st.rock) { const pts = ROUTE.map(t => mid(t).join(' ')).join('L'); o += `<path d="M${pts}" fill="none" stroke="#FFF3D9" stroke-width="${s * .2}" stroke-linecap="round" stroke-linejoin="round" opacity=".9"/>`; const alt = [[10, 5], [10, 2], [3, 2], [3, 5], [3, 7]].map(t => mid(t).join(' ')).join('L'); o += `<path d="M${alt}" fill="none" stroke="#2368C4" stroke-width="${s * .2}" stroke-dasharray="${s * .32} ${s * .3}" stroke-linecap="round" stroke-linejoin="round"/>`; }
  for (const c of cells) {
    const k = KIND(...c), p = at(...c), m = mid(c), rk = ROCKS.some(r => r[0] === c[0] && r[1] === c[1]) && desert;
    if (k === 'w') o += box(p, col.w, .32); if (k === 'b') o += box(p, col.b, .16);
    if (rk || (st.rock && c[0] === 8 && c[1] === 5)) o += `<path d="M${p[0] + s * .12} ${m[1] + s * .3}l${s * .1}-${s * .5} ${s * .3}-${s * .16} ${s * .26} ${s * .2} ${s * .08} ${s * .46}z" fill="${rk ? '#8C8178' : '#2368C4'}" stroke="${rk ? '#5E554E' : '#BFE3FF'}" stroke-width="1.5" opacity="${rk ? 1 : .8}"/><path d="M${p[0] + s * .22} ${m[1] - s * .2}l${s * .3}-${s * .16} ${s * .1} ${s * .24}-${s * .3} ${s * .1}z" fill="#fff" opacity=".35"/>`;
    const g = OWN.find(g => g.tile && g.tile[0] === c[0] && g.tile[1] === c[1]);
    if (lit && k === 'b' && !g) o += `<rect x="${p[0] + 2}" y="${p[1] - s * .16 + 2}" width="${s - 4}" height="${s - 4}" rx="${s * .12}" fill="#FFF3D9" opacity=".38"/><circle cx="${m[0]}" cy="${m[1] - s * .16}" r="${s * .09}" fill="#1F7A45"/>`;
    if (st.hover && st.hover[0] === c[0] && st.hover[1] === c[1]) o += `<rect x="${p[0]}" y="${p[1] - s * .16}" width="${s}" height="${s}" rx="${s * .14}" fill="none" stroke="${k === 'b' ? '#1F7A45' : '#BF332B'}" stroke-width="4"/>`;
    if (g) { const sel = st.sel === g; if (sel) o += `<circle cx="${m[0]}" cy="${m[1]}" r="${s * 3.4}" fill="#FFF3D9" opacity=".16"/><circle cx="${m[0]}" cy="${m[1]}" r="${s * 3.4}" fill="none" stroke="#FFF3D9" stroke-width="2.5" stroke-dasharray="7 6"/>`; o += `<ellipse cx="${m[0]}" cy="${m[1] + s * .12}" rx="${s * .4}" ry="${s * .24}" fill="#3B2218"/><ellipse cx="${m[0]}" cy="${m[1] + s * .04}" rx="${s * .4}" ry="${s * .24}" fill="#FBE6BF"/><g class="fgem" data-uid="${g.uid}" transform="translate(${m[0] - s * .46} ${m[1] - s * .92}) scale(${s * .92 / 24})">${gemSvg(GEM[g.id]).replace(/<\/?svg[^>]*>/g, '')}</g>`; }
    if (k === 'C') o += `<g transform="translate(${m[0] - s * .6} ${m[1] - s * .95}) scale(${s * 1.2 / 24})" color="#FF5D6C">${ICONS.core}</g>`;
    if (k === 'S') o += `<ellipse cx="${m[0]}" cy="${m[1]}" rx="${s * .42}" ry="${s * .3}" fill="#3B2218"/><ellipse cx="${m[0]}" cy="${m[1]}" rx="${s * .28}" ry="${s * .18}" fill="#8C48DC"/>`;
  }
  if (st.phase === 'fight' && !day1()) [[10, 3.4, 1], [8.6, 5, .9], [7.2, 5, .55], [6, 6.2, 1], [4.4, 7, .3]].forEach(([x, y, hp], i) => { const [cx, cy] = mid([x, y]); o += `<ellipse cx="${cx}" cy="${cy + s * .2}" rx="${s * .3}" ry="${s * .12}" fill="#000" opacity=".25"/><path d="M${cx - s * .3} ${cy + s * .2}c0-${s * .7} ${s * .6}-${s * .7} ${s * .6} 0z" fill="${['#7A3E8E', '#7A3E8E', '#3E6E8E', '#7A3E8E', '#3E6E8E'][i]}"/><circle cx="${cx - s * .09}" cy="${cy - s * .06}" r="${s * .05}" fill="#fff"/><circle cx="${cx + s * .09}" cy="${cy - s * .06}" r="${s * .05}" fill="#fff"/><rect x="${cx - s * .3}" y="${cy - s * .52}" width="${s * .6}" height="4" rx="2" fill="#12292E"/><rect x="${cx - s * .3}" y="${cy - s * .52}" width="${s * .6 * hp}" height="4" rx="2" fill="#FF6B5B"/>`; if (i === 2) o += `<text x="${cx}" y="${cy - s * .7}" text-anchor="middle" class="num num--crit" fill="#FFC531">3.6M</text>`; if (i === 3) o += `<text x="${cx + s * .4}" y="${cy - s * .6}" text-anchor="middle" class="num" fill="#FFF3D9">1.8M</text>`; });
  document.querySelector('body > .why')?.remove(); if (st.drag && st.hover && KIND(...st.hover) !== 'b') { const [cx, cy] = mid(st.hover), w = h('why', 'Gems go on the raised tiles'); document.body.append(w); w.style.left = Math.min(Math.max(8, cx - w.offsetWidth / 2), innerWidth - w.offsetWidth - 8) + 'px'; w.style.top = cy - s * 3 - 36 + 'px'; }
  svg.setAttribute('width', innerWidth); svg.setAttribute('height', innerHeight); svg.innerHTML = o;
  svg.querySelectorAll('.fgem').forEach(e => { const g = OWN.find(x => x.uid == e.dataset.uid); e.style.cursor = 'pointer'; e.addEventListener('click', ev => { ev.stopPropagation(); st.sel = g; st.tab = 'gem'; st.view = {}; render(); }); e.addEventListener('pointerdown', ev => { drag = { g, x: ev.clientX, y: ev.clientY + 12, live: false }; }); });
  svg.onclick = ev => { if (st.hold) { const t = tileAt(ev.clientX, ev.clientY); if (t && KIND(...t) === 'b' && onBoard().length < slots()) { st.hold.tile = t; toast('place', GEM[st.hold.id].name + ' placed'); } else toast('alert', onBoard().length >= slots() ? `All ${slots()} slots are full` : 'Gems go on the raised tiles'); st.hold = null; render(); } else if (st.tab) go(null); };
}
