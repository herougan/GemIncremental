// Plays back a recorded fight. Film coordinates are tiles x 100; ten positions a second, events at fifty ticks a second.
import * as THREE from "three";
import { GLTFLoader } from "three/addons/loaders/GLTFLoader.js";

const $ = id => document.getElementById(id);
/** What the panels leave of the screen, from the bottom left, 0 to 1. */
const free = { x: .175, y: .0978, w: .53, h: .8167 };
const scenes = [
  { id: "forest", name: "First evening", sky: "#bfe3bd", say: "Round 15, five gems. The map starts this small and grows as you go, fastest in the first 200 rounds." },
  { id: "garden", name: "The Paper Garden", sky: "#f3cf9f", say: "Round 641. Enemies that get through the small Japanese garden come out of a gate into the big map. Everyone visits the honeypot first, and the stone on the road shields whoever steps on it." },
  { id: "market", name: "The Night Market", sky: "#ffd79c", say: "Round 1,051. Each of the five small places next door has its own rule and goals. Here, whoever falls among the stalls drops a little Dust." },
  { id: "marble", name: "Months in", sky: "#dfe3ee", say: "Round 2,101, in Marble and Gold. Ten slots of high-tier gems against enemies with more health than you can write out." },
  { id: "observatory", name: "The late game", sky: "#cfd6ee", say: "Round 3,311, in the Security Zone. Twelve gems on the board, all nine machines going round, and the spare gems out on errands." },
];
const paint = { Fire: "#ff7a3c", Ice: "#8fdcff", Water: "#4aa8ff", Nature: "#74dd5a", Electric: "#ffe14a", Dark: "#b06bff", Light: "#fff4b8", Earth: "#d09a5a", Metal: "#cfd8e3", Poison: "#b7e34a" };

const canvas = $("view");
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true });
renderer.setPixelRatio(Math.min(devicePixelRatio, 2));
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFSoftShadowMap;
const camera = new THREE.PerspectiveCamera(30, 1, 1, 200);
const loader = new GLTFLoader();
let world, film, kit, marks, units = [], now = 0, playing = true, speed = 1, last = 0, loading = 0;

const materials = {};
/** One look per kind of surface; the colours are in the models' corners. */
function look(name) {
  const kind = name.split(".")[0];
  return materials[kind] ??= new THREE.MeshStandardMaterial({
    vertexColors: true, flatShading: true,
    roughness: { Gem: .18, Metal: .4, Gold: .35, Eye: .2, Wax: .5 }[kind] ?? .85,
    metalness: { Metal: .3, Gold: .4 }[kind] ?? 0,
    ...(kind === "Gem" ? { emissive: "#ffffff", emissiveIntensity: .06 } : {}),
    ...(kind === "Glow" ? { emissive: "#ffffff", emissiveIntensity: .25 } : {}),
  });
}

function piece(key) {
  const source = kit.getObjectByName(key);
  if (!source) return new THREE.Group();
  const copy = source.clone();
  copy.position.set(0, 0, 0);
  return copy;
}
const env = p => (p[6] && kit.getObjectByName(film.place + "__" + p[0])) ? film.place + "__" + p[0] : ["" + film.zone, "common", film.place].map(f => f + "__" + p[0]).find(k => kit.getObjectByName(k));
const put = (object, x, z, y = 0) => { object.position.set(x, y, -z); world.add(object); return object; };

async function open(scene) {
  const mine = ++loading;
  $("wait").style.display = "grid";
  $("wait").textContent = "Loading the fight";
  $("say").textContent = scene.say;
  document.querySelectorAll("#scenes button").forEach(b => b.setAttribute("aria-pressed", b.dataset.id === scene.id));
  try {
    const [data, model] = await Promise.all([
      fetch(`film_${scene.id}.json`).then(r => r.json()),
      new Promise((done, fail) => loader.load(`${scene.id}.glb`, done, e => { if (mine === loading) $("wait").textContent = `Loading the fight, ${Math.round(e.loaded / 1024).toLocaleString("en")} KB`; }, fail)),
    ]);
    if (mine !== loading) return;
    film = data;
    $("panels").src = `pc_${scene.id}.webp`;
    kit = model.scene;
    kit.traverse(o => { if (o.isMesh) { o.material = look(o.material.name); o.castShadow = o.receiveShadow = true; } });
    build(scene);
    $("wait").style.display = "none";
  } catch (problem) {
    if (mine === loading) $("wait").textContent = "This fight didn't load. Check your connection and pick it again.";
    console.error(problem);
  }
}

function build(scene) {
  world = new THREE.Scene();
  world.background = new THREE.Color(scene.sky);
  world.add(new THREE.HemisphereLight("#ffffff", "#c9a87a", 1.9));
  const sun = new THREE.DirectionalLight("#fff1d6", 2.6), reach = Math.max(film.width, film.height) * .75;
  sun.position.set(film.width / 2 - 7, 16, -film.height / 2 + 9);
  sun.target.position.set(film.width / 2, 0, -film.height / 2);
  sun.castShadow = true;
  sun.shadow.mapSize.set(2048, 2048);
  Object.assign(sun.shadow.camera, { left: -reach, right: reach, top: reach, bottom: -reach, near: 1, far: 50 });
  sun.shadow.normalBias = .03;
  world.add(sun, sun.target);

  for (const p of film.pieces) {
    const key = env(p);
    if (!key) continue;
    const it = put(piece(key), p[1], p[3], p[2]);
    it.rotation.y = -p[4] * Math.PI / 180;
    it.scale.setScalar(p[5]);
  }
  for (const gem of film.gems) {
    gem.look = put(piece("gem__" + gem.id), gem.x, gem.y, .12);
    gem.heart = gem.look.getObjectByName("Gem") ?? null;
    grow(gem);
    place(gem);
  }
  units = film.enemies.map(e => {
    const it = put(piece("enemy__" + film.defs[e.d].id), 0, 0);
    it.visible = false;
    it.scale.setScalar(e.b ? 1.4 : 1);
    const height = new THREE.Box3().setFromObject(it).max.y + .15;
    const bar = new THREE.Group();
    const back = new THREE.Mesh(new THREE.PlaneGeometry(.64, .1), new THREE.MeshBasicMaterial({ color: "#1d2b2e", depthTest: false }));
    const fill = new THREE.Mesh(new THREE.PlaneGeometry(.6, .06).translate(.3, 0, 0), new THREE.MeshBasicMaterial({ color: "#5fd27a", depthTest: false }));
    fill.position.x = -.3;
    back.renderOrder = 5; fill.renderOrder = 6;
    bar.add(back, fill);
    world.add(bar);
    return { ...e, it, bar, fill, height, size: it.scale.x };
  });
  marks = [];
  restart();
  frame();
}

/** The stone is drawn larger than its model, off its stand, as in the game (Gems/GemBody.cs). */
function grow(gem) {
  if (!gem.heart) return;
  gem.look.updateMatrixWorld(true);
  const box = new THREE.Box3().setFromObject(gem.heart, true), at = gem.heart.getWorldPosition(new THREE.Vector3());
  const reach = Math.max(box.max.x - at.x, at.x - box.min.x, box.max.z - at.z, at.z - box.min.z);
  const growth = Math.min(1.35, .45 / reach, (gem.look.position.y + 1.3 - box.min.y) / (box.max.y - box.min.y));
  if (!(growth > 1)) return;
  gem.heart.scale.multiplyScalar(growth);
  gem.heart.position.y += (at.y - box.min.y) * (growth - 1);
}

/** The plot under it, lit in its element's colour (ModelLibrary.GemPlace). */
function place(gem) {
  const tile = (half, corner) => {
    const s = new THREE.Shape(), e = half - corner;
    return s.moveTo(-e, -half).lineTo(e, -half).absarc(e, -e, corner, -Math.PI / 2, 0).lineTo(half, e).absarc(e, e, corner, 0, Math.PI / 2)
      .lineTo(-e, half).absarc(-e, e, corner, Math.PI / 2, Math.PI).lineTo(-half, -e).absarc(-e, -e, corner, Math.PI, Math.PI * 1.5);
  };
  const edge = tile(.46, .17), colour = paint[gem.element] ?? "#ffffff";
  edge.holes.push(tile(.38, .09));
  for (const [shape, opacity] of [[edge, 1], [tile(.38, .09), .22]]) {
    const it = new THREE.Mesh(new THREE.ShapeGeometry(shape).rotateX(-Math.PI / 2), new THREE.MeshBasicMaterial({ color: colour, transparent: true, opacity, depthWrite: false }));
    put(it, gem.x, gem.y, .17);
  }
}

function restart() {
  now = 0;
  for (const m of marks ?? []) world.remove(m.it);
  marks = [];
}

/** Stands where the game's own camera would (Board/BoardCamera.cs): as near as the free part of the screen allows. */
function frame() {
  if (!film) return;
  const box = canvas.parentElement, w = box.clientWidth, h = box.clientHeight;
  renderer.setSize(w, h, false);
  camera.aspect = w / h;
  const pitch = 56 * Math.PI / 180, tall = Math.tan(camera.fov * Math.PI / 360), wide = tall * camera.aspect;
  const up = [Math.cos(pitch), Math.sin(pitch)], ahead = [-Math.sin(pitch), Math.cos(pitch)]; // height, then into the screen
  const points = [];
  for (const x of [-.5, film.width - .5]) for (const z of [-.5, film.height - .5]) for (const y of [0, 1.1])
    points.push({ x, up: up[0] * y + up[1] * z, ahead: ahead[0] * y + ahead[1] * z });
  const left = (free.x * 2 - 1) * wide, right = ((free.x + free.w) * 2 - 1) * wide, low = (free.y * 2 - 1) * tall, high = ((free.y + free.h) * 2 - 1) * tall;
  let depth = Infinity;
  for (const a of points) for (const b of points) depth = Math.min(depth,
    (b.x - a.x + right * a.ahead - left * b.ahead) / (right - left), (b.up - a.up + high * a.ahead - low * b.ahead) / (high - low));
  const middle = (key, from, to) => (Math.max(...points.map(p => p[key] - to * (p.ahead - depth))) + Math.min(...points.map(p => p[key] - from * (p.ahead - depth)))) / 2;
  const across = middle("x", left, right), over = middle("up", low, high);
  camera.position.set(across, up[0] * over + ahead[0] * depth, -(up[1] * over + ahead[1] * depth));
  camera.rotation.set(-pitch, 0, 0);
  camera.updateProjectionMatrix();
}

const flash = (it, life, step) => { world.add(it); marks.push({ it, life, left: life, step }); };
function shot(from, to, colour, width = .05) {
  const a = new THREE.Vector3(from[0] / 100, from[2] ?? .9, -from[1] / 100), b = new THREE.Vector3(to[0] / 100, .4, -to[1] / 100), long = a.distanceTo(b);
  if (long < .01) return;
  const beam = new THREE.Mesh(new THREE.CylinderGeometry(width, width, long, 6).rotateX(Math.PI / 2), new THREE.MeshBasicMaterial({ color: colour, transparent: true }));
  beam.position.copy(a).lerp(b, .5);
  beam.lookAt(b);
  flash(beam, .22, (m, part) => { m.it.material.opacity = part; m.it.scale.x = m.it.scale.y = part; });
}
function ring(x, z, radius, colour, life = .4) {
  const it = new THREE.Mesh(new THREE.RingGeometry(.82, 1, 32).rotateX(-Math.PI / 2), new THREE.MeshBasicMaterial({ color: colour, transparent: true, depthWrite: false }));
  it.position.set(x / 100, .08, -z / 100);
  flash(it, life, (m, part) => { m.it.material.opacity = part * .5; m.it.scale.setScalar(Math.max(.01, radius * (1 - part * .6))); });
}
function number(text, x, z, crit) {
  const c = document.createElement("canvas"); c.width = 256; c.height = 72;
  const g = c.getContext("2d");
  g.font = `${crit ? 56 : 44}px Caprasimo, Georgia, serif`; g.textAlign = "center"; g.textBaseline = "middle"; g.lineWidth = 9; g.lineJoin = "round";
  g.strokeStyle = "#3a2213"; g.fillStyle = crit ? "#fcc02f" : "#fff3d9"; g.strokeText(text, 128, 36); g.fillText(text, 128, 36);
  const it = new THREE.Sprite(new THREE.SpriteMaterial({ map: new THREE.CanvasTexture(c), transparent: true, depthTest: false }));
  it.renderOrder = 8; it.scale.set(1.7, .48, 1); it.position.set(x / 100, 1.2, -z / 100);
  flash(it, .8, (m, part) => { m.it.position.y = 2 - part * .8; m.it.material.opacity = Math.min(1, part * 2); });
  Object.assign(marks.at(-1), { number: true, x, z });
}

/** Everything that happened between two moments. */
function happen(from, to) {
  const within = list => list.filter(e => e[0] / 50 > from && e[0] / 50 <= to);
  const hits = within(film.hits);
  for (const [, g, x, z, crit, text] of hits) {
    const gem = film.gems[g];
    if (!gem) continue;
    shot([gem.x * 100, gem.y * 100], [x, z], paint[gem.element] ?? "#ffffff");
    gem.kick = 1;
    // Hits together on one spot make one number, as in the game (UI/Floaters.cs).
    if (text !== "0" && !marks.some(m => m.number && m.life - m.left < .25 && Math.hypot(m.x - x, m.z - z) < 70)) number(text, x, z, crit);
  }
  for (const [, element, x1, z1, x2, z2] of within(film.lines)) shot([x1, z1, .5], [x2, z2], paint[element] ?? "#ffffff", .035);
  for (const [, element, x, z, radius] of within(film.areas)) ring(x, z, radius / 100, paint[element] ?? "#ffffff");
  for (const [, , x, z] of within(film.deaths)) { ring(x, z, .6, "#fff3d9", .5); }
}

const facing = new THREE.Vector3();
function show(dt) {
  const at = now * film.perSecond;
  for (const u of units) {
    const i = at - u.s, count = u.p.length / 4, on = i >= 0 && i < count - 1;
    u.it.visible = on;
    u.bar.visible = false;
    if (!on) continue;
    const a = Math.floor(i) * 4, part = i - Math.floor(i);
    const x = u.p[a] + (u.p[a + 4] - u.p[a]) * part, z = u.p[a + 1] + (u.p[a + 5] - u.p[a + 1]) * part;
    const dx = u.p[a + 4] - u.p[a], dz = u.p[a + 5] - u.p[a + 1], state = u.p[a + 3];
    const step = state & 8 ? 0 : Math.abs(Math.sin((now + u.s) * 9)) * .07;
    u.it.position.set(x / 100, step + (state & 16 ? .6 : 0), -z / 100);
    if (dx || dz) {
      const want = Math.atan2(dx, -dz);
      const gap = Math.atan2(Math.sin(want - u.it.rotation.y), Math.cos(want - u.it.rotation.y));
      u.it.rotation.y += gap * Math.min(1, dt * 12);
    }
    const health = u.p[a + 2];
    if (health < 100) {
      u.bar.visible = true;
      u.bar.position.set(x / 100, u.it.position.y + u.height, -z / 100);
      u.bar.quaternion.copy(camera.quaternion);
      u.fill.scale.x = Math.max(.001, health / 100);
    }
  }
  for (const gem of film.gems) {
    gem.kick = Math.max(0, (gem.kick ?? 0) - dt * 5);
    gem.look.scale.setScalar(1 + gem.kick * .1);
    if (gem.heart) gem.heart.rotation.y += dt * .5;
  }
  for (const m of [...marks]) {
    m.left -= dt;
    if (m.left > 0) { m.step(m, m.left / m.life); continue; }
    world.remove(m.it);
    m.it.geometry?.dispose(); m.it.material.map?.dispose(); m.it.material.dispose();
    marks.splice(marks.indexOf(m), 1);
  }
  $("where").textContent = `${film.zoneName}, round ${(film.round + 1).toLocaleString("en")}`;
}

function loop(time) {
  requestAnimationFrame(loop);
  const dt = Math.min(.1, (time - last) / 1000) * (playing ? speed : 0);
  last = time;
  if (!world || !film) return;
  if (dt) {
    happen(now, now + dt);
    now += dt;
    if (now * film.perSecond > film.samples - 2) restart();
  }
  show(dt);
  renderer.render(world, camera);
}
window.fight = { to(t) { while (now < t) { happen(now, now + .05); now += .05; show(.05); } renderer.render(world, camera); }, pause() { playing = false; } };

$("scenes").innerHTML = scenes.map(s => `<button data-id="${s.id}">${s.name}</button>`).join("");
$("scenes").onclick = e => { const s = scenes.find(s => s.id === e.target.dataset.id); if (s) open(s); };
$("play").onclick = e => { playing = !playing; e.target.textContent = playing ? "Pause" : "Play"; };
$("speed").onclick = e => { speed = speed % 3 + 1; e.target.textContent = speed + "x"; };
$("again").onclick = restart;
new ResizeObserver(frame).observe(canvas.parentElement);
open(scenes[1]);
requestAnimationFrame(loop);
