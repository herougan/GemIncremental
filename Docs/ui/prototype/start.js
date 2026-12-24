// Opens in any state from the address: #tab=forge&id=foundry, #card=daily, #frozen=1, #day=1
st.tab = P.get('tab'); st.card = P.get('card'); st.frozen = !!P.get('frozen'); st.rock = !!P.get('rock'); st.guide = day1();
if (day1()) st.phase = 'idle'; if (st.card === 'lost') st.phase = 'lost';
for (const k of ['id', 'seg', 'gem']) if (P.get(k)) st.view[k] = P.get(k);
if (st.tab === 'gem') st.sel = OWN[+(P.get('n') || 0)];
if (P.get('drag')) { st.drag = OWN[6]; st.hover = P.get('drag').split(',').map(Number); }
addEventListener('resize', render); addEventListener('keydown', e => { if (e.key === 'Escape') { st.card ? (st.card = null, render()) : go(null); } if (e.key === ' ') { e.preventDefault(); document.querySelector('.big').click(); } });
render(); document.fonts.ready.then(render);
if (P.get('drag')) { const [x, y] = mid(st.hover), g = h('drag', html(gemSvg(GEM.jade))); g.style.transform = `translate(${x - 36}px,${y - 62}px)`; document.body.append(g); }
