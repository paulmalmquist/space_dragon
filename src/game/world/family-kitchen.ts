import { VertexBuffer } from '@babylonjs/core/Buffers/buffer';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial';
import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture';
import { Color3, Vector3 } from '@babylonjs/core/Maths/math';
import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import type { Scene } from '@babylonjs/core/scene';
import { HOME_FLOOR } from '../traversal/home-block';
import { easedBox } from './interior-forms';
import type { Kit } from './kit';

type Point = [number, number, number];

/** Seeded chips of quartz and mica, repeated in metre-space on each cut slab. */
function granite(scene: Scene) {
  const map = new DynamicTexture('family.countertop', { width: 512, height: 512 }, scene, true);
  const ctx = map.getContext() as unknown as CanvasRenderingContext2D;
  let seed = 43782;
  const sample = () => {
    seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0;
    return seed / 4294967296;
  };
  ctx.fillStyle = '#debb91';
  ctx.fillRect(0, 0, 512, 512);
  for (let i = 0; i < 11000; i++) {
    const x = sample() * 512, y = sample() * 512;
    const size = .8 + Math.pow(sample(), 4) * 5;
    ctx.fillStyle = ['#522c1677', '#fff9dfbf', '#88644f9f', '#e7ceaaa3'][i % 4];
    ctx.fillRect(x, y, size, size * (.3 + sample()));
  }
  map.update();
  map.anisotropicFilteringLevel = 4;
  return map;
}

/** Two pleated ends of a tea towel folded over the oven handle. */
function teaTowel(scene: Scene, x: number) {
  const data = new VertexData();
  const positions: number[] = [], indices: number[] = [], normals: number[] = [], uvs: number[] = [];
  const path = [[2.071, .657], [2.069, .777], [2.068, .84], [2.06, .866],
    [2.042, .874], [2.022, .862], [2.016, .84], [2.012, .79], [2.015, .729],
    [2.007, .663], [2.006, .582], [2.012, .543]];
  const n = 24;
  path.forEach(([z, y], row) => {
    const hang = Math.max(0, .832 - y);
    for (let j = 0; j <= n; j++) {
      const t = j / n;
      const crease = Math.sin(19 * t + hang * 2) + .53 * Math.sin(38 * t + 5 * hang);
      positions.push(x + (t - .5) * (.241 - .19 * hang) + hang * .094,
        y + hang * Math.abs(t - .39) * .45, z + crease * (.003 + .039 * hang));
      uvs.push(t, row / (path.length - 1));
      if (row < path.length - 1 && j < n) {
        const a = row * (n + 1) + j, b = a + n + 1;
        indices.push(a, a + 1, b, b, a + 1, b + 1);
      }
    }
  });
  VertexData.ComputeNormals(positions, indices, normals);
  VertexData._ComputeSides(Mesh.DOUBLESIDE, positions, indices, normals, uvs);
  data.positions = positions; data.normals = normals; data.indices = indices; data.uvs = uvs;
  const mesh = new Mesh('family.towel', scene);
  data.applyToMesh(mesh);
  return mesh;
}

/**
 * The 01:18–01:22 sightline. The sink return stops short of the route
 * between the fridge and the living room. The reference establishes
 * finishes and appliance groupings. Widths are estimates.
 */
export function addFamilyKitchen(scene: Scene, kit: Kit, ceiling: Kit): void {
  function finish(name: string, roughness: number, metallic = 0) {
    const mat = new PBRMaterial('family.kitchen.' + name, scene);
    mat.roughness = roughness;
    mat.metallic = metallic;
    mat.maxSimultaneousLights = 4;
    return mat;
  }
  const paint = finish('paint', .62);
  const metal = finish('metal', .31, .53);
  const glass = finish('glass', .16, .37);
  const stone = finish('stone', .34);
  stone.albedoTexture = granite(scene);
  const strip = finish('strip', .55);
  strip.emissiveColor = new Color3(1.9, 1.39, .88);
  const splash = finish('tile', .39);
  splash.emissiveColor = new Color3(.085, .047, .021);

  function tint(mesh: Mesh, color: string) {
    const rgb = Color3.FromHexString(color).toLinearSpace();
    const values = new Float32Array(mesh.getTotalVertices() * 4);
    for (let i = 0; i < values.length; i += 4) {
      values[i] = rgb.r; values[i + 1] = rgb.g; values[i + 2] = rgb.b; values[i + 3] = 1;
    }
    mesh.setVerticesData(VertexBuffer.ColorKind, values);
    return mesh;
  }
  function box(size: Point, at: Point, color: string, material = paint, radius = 0) {
    const mesh = radius ? kit.add(easedBox(scene, size, at, radius), material) : kit.box(size, at, material);
    return tint(mesh, color);
  }
  function rod(diameter: number, height: number, at: Point, color: string, material = metal) {
    return tint(kit.cylinder(height, diameter, diameter, at, material, 'world', 14), color);
  }
  function pipe(points: Point[], radius: number, color: string) {
    const path = points.map(p => new Vector3(...p));
    return tint(kit.add(MeshBuilder.CreateTube('family.tube', { path, radius, tessellation: 9 }, scene), metal), color);
  }
  const black = '#181b20', silver = '#e8e5df', steel = '#b2b4b4', brass = '#eba377';
  const white = '#fff9ec', navy = '#244778';
  const floor = HOME_FLOOR, top = 1.061;
  const leftEdge = -12.214, stove = -10.85, rightEdge = -8.893;
  const left = stove - .411, right = stove + .411;

  function pull(x: number, y: number, z: number, vertical: boolean, length = .158) {
    for (const d of [-1, 1]) {
      const offset = (length / 2 - .018) * d;
      rod(.012, .032, [x + (vertical ? 0 : offset), y + (vertical ? offset : 0), z - .016], brass).rotation.x = Math.PI / 2;
    }
    rod(.017, length, [x, y, z - .033], brass).rotation.z = vertical ? 0 : Math.PI / 2;
  }
  function panel(x: number, y: number, z: number, width: number, h: number, dark = false) {
    // Recessed centre, full-height stiles and a narrow shadow inside the top rail.
    const face = dark ? navy : white, w = width - .007, inner = w - .104;
    box([w - .015, h - .02, .014], [x, y, z + .019], dark ? '#1d3a60' : '#e3dfd2');
    for (const s of [-1, 1]) {
      box([.052, h, .025], [x + s * (w - .052) / 2, y, z + .0125], face);
      box([inner, .052, .025], [x, y + s * (h - .052) / 2, z + .0125], face);
    }
    box([inner, .008, .009], [x, y + h / 2 - .056, z + .01], dark ? '#142742' : '#beb7a9');
  }

  // Keep a narrow pantry against the doorway, leaving room for the
  // return at the sink. Cords stop at the ceiling when the roof is cut.
  const pantry = -7.837;
  box([.354, 2.106, .636], [pantry, floor + 1.053, 2.573], '#a09b92');
  panel(pantry, 1.074, 2.226, .353, 1.748);
  panel(pantry, 2.114, 2.226, .353, .314);
  pull(pantry-.126,1.011,2.226,true,.242);
  pull(pantry-.126,2.066,2.226,true);
  for (const x of [-9.766,-9.129,-8.491]) {
    for (const [y,height,upper,lower,finish,col] of [
      [2.562,.024,.096,.096,metal,black],[2.419,.267,.009,.009,metal,black],
      [2.289,.063,.037,.053,metal,black],[2.18,.187,.134,.232,metal,'#c57850'],
      [2.085,.009,.216,.213,strip,white],
    ] as const) tint(ceiling.cylinder(height,upper,lower,[x,y,1.941],finish,'world',22,false),col);
  }
  for (const [x0, x1, count] of [[leftEdge, left, 2], [right, rightEdge, 4]]) {
    const width = x1 - x0, mid = (x0 + x1) / 2;
    box([width, .122, .481], [mid, floor + .061, 2.632], '#0b1724');
    box([width, .768, .594], [mid, .638, 2.585], '#122036');
    box([width, .761, .341], [mid, 1.887, 2.713], '#b2a996');
    box([width, .033, .408], [mid, 1.507, 2.675], '#e8dfcb');
    box([width - .042, .011, .038], [mid, 1.486, 2.527], white, strip);
    for (let i = 0; i < count; i++) {
      const w = width / count, x = x0 + (i + .5) * w;
      const handle = x + (i % 2 ? -1 : 1) * (w * .5 - .034);
      panel(x, 1.885, 2.51, w, .752);
      pull(handle, 1.646, 2.51, true, .172);
      if (x0 === right && i < 2) continue; // dishwasher
      panel(x, .545, 2.259, w, .574, true);
      pull(handle, .695, 2.259, true, .18);
      box([w - .007, .176, .027], [x, .927, 2.273], navy, paint, .004);
      pull(x, .927, 2.259, false);
    }
  }
  // Glazed tile behind the range with staggered joints, two narrow panes
  // behind the worktops and amber task strips under each upper cabinet.
  const endOfReturn = -8.021;
  box([endOfReturn - leftEdge, .53, .031], [(endOfReturn + leftEdge) / 2, 1.295, 2.875], '#97856f');
  for (let r = 0; r < 5; r++) for (let c = -1; c < 20; c++) {
    const a = leftEdge + (c + (r % 2) * .5) * .212;
    const start = Math.max(a, leftEdge), end = Math.min(a + .212, endOfReturn);
    if (end - start < .014) continue;
    box([end - start - .003, .098, .032], [(start + end) / 2, 1.105 + .101 * r, 2.843],
      ['#e7cb9e', '#f4dfbe', '#dfc9ad'][(r * 7 + c + 1) % 3], splash);
  }
  for (const x of [-11.687, -9.982]) {
    box([.758, .344, .045], [x, 1.298, 2.814], white);
    box([.716, .304, .016], [x, 1.298, 2.785], '#3c5469', glass);
    box([.797, .024, .114], [x, 1.124, 2.773], '#f9ead2');
    box([.019, .305, .022], [x + .071, 1.298, 2.778], '#d8d7ca');
  }
  function slab(a: number, b: number, z0 = 2.196, z1 = 2.851) {
    box([b - a, .046, z1 - z0], [(a + b) / 2, top - .023, (z0 + z1) / 2], '#ffffff', stone, .006);
  }
  slab(leftEdge, left);
  slab(right, -9.81);
  slab(-9.192, rightEdge);
  slab(-9.81, -9.192, 2.196, 2.296);
  slab(-9.81, -9.192, 2.702, 2.851);
  // The open end of the return holds baskets and stacked placemats.
  const tip = -8.458;
  slab(rightEdge,endOfReturn,1.842,2.854);
  box([.832,.128,.871],[tip,.214,2.388],'#172437');
  box([.834,.747,.576],[tip,.64,2.557],navy);
  box([.787,.746,.037],[tip,.642,2.252],'#152b43');
  for (const sign of [-1,1]) {
    box([.038,.773,.409],[tip+sign*.397,.631,2.071],navy);
    panel(tip+sign*.216,1.886,2.51,.432,.752);
    pull(tip+sign*.045,1.646,2.51,true,.172);
  }
  box([.868,.761,.336],[tip,1.887,2.713],'#ada392');
  for(const y of [.268,.54,.785]) box([.766,.026,.403],[tip,y,2.074],navy);
  for (const [dx,y,w,h,col] of [
    [-.181,.281,.348,.197,'#ece8d9'],[.181,.281,.304,.21,'#8997a0'],
    [-.216,.553,.259,.144,'#8baf48'],[.068,.553,.271,.167,'#a8c558'],
  ] as const) {
    box([w,h,.293],[tip+dx,y+h*.5,2.057],col,paint,.013);
    box([w+.01,.019,.301],[tip+dx,y+h-.01,2.056],col);
    box([.087,.025,.005],[tip+dx,y+h-.052,1.91],'#545552');
  }
  for (let i=0; i<6; i++) {
    box([.43,.026,.287],[tip-.112+.013*Math.cos(i),.811+.028*i,2.058],
      ['#dcb388','#fce4cc','#697773'][i%3]).rotation.y=.025*Math.cos(i*5);
  }
  for(const [dx,h,col] of [[.194,.114,'#aa482c'],[.289,.159,'#db8d41']] as const) {
    rod(.083,h,[tip+dx,.799+h*.5,2.057],col,paint);
    rod(.088,.016,[tip+dx,.799+h,2.057],white,paint);
  }
  rod(.149,.021,[tip-.029,top+.011,2.096],brass);
  rod(.127,.235,[tip-.029,top+.14,2.096],white,paint);
  rod(.019,.034,[tip-.029,top+.269,2.096],brass);
  for (const [dx,d,y,col] of [[.153,.116,.081,'#588c84'],[.296,.125,.102,'#ece6d1']] as const) {
    rod(d,y*2,[tip+dx,top+y,2.403],col,paint);
    rod(d+.009,.02,[tip+dx,top+y*2,2.403],brass);
  }
  // Recessed stainless dishwasher with a curved pull under the counter.
  const washer = right + (rightEdge - right)*.25;
  box([.755,.763,.063],[washer,.635,2.242],steel,metal,.011);
  box([.75,.055,.014],[washer,.955,2.209],black,glass);
  box([.031,.005,.004],[washer+.288,.955,2.201],'#99ccdb',strip);
  pipe([[washer-.29,.899,2.211],[washer-.261,.899,2.158],[washer,.898,2.141],
    [washer+.261,.899,2.158],[washer+.29,.899,2.211]],.014,silver);
  // Steel rim and inset sink, single gooseneck mixer.
  box([.62, .013, .408], [-9.501, top - .042, 2.499], '#323d47', metal);
  for (const s of [-1, 1]) {
    box([.656, .05, .017], [-9.501, top - .018, 2.499 + s * .205], steel, metal);
    box([.017, .05, .412], [-9.501 + s * .311, top - .018, 2.499], silver, metal);
  }
  rod(.054, .074, [-9.501, top + .037, 2.75], silver);
  pipe([[-9.501, top, 2.75], [-9.501, 1.3, 2.75], [-9.501, 1.34, 2.735], [-9.501, 1.368, 2.70],
    [-9.501, 1.375, 2.655], [-9.501, 1.365, 2.622], [-9.501, 1.33, 2.597], [-9.501, 1.268, 2.597]], .014, silver);
  rod(.035, .061, [-9.501, 1.269, 2.597], steel);

  // French-door refrigerator. Dim bevels, dark seals, handles curved clear
  // of the doors and a real recess in the left door for the dispenser.
  const fridge = -12.75, doorZ = 2.052;
  box([1.032, 1.878, .74], [fridge, 1.14, 2.512], '#696b6f', metal, .017);
  box([1.023, .06, .635], [fridge, floor + .03, 2.54], black);
  box([1.043, 1.851, .042], [fridge, 1.136, 2.129], black);
  box([1.036, .503, .08], [fridge, .463, 2.092], '#a8a5a5', metal, .012);
  const doorX = fridge - .263;
  box([.511, 1.318, .08], [fridge + .263, 1.397, 2.092], steel, metal, .012);
  box([.511, .683, .08], [doorX, 1.7155, 2.092], steel, metal, .011);
  box([.511, .29, .08], [doorX, .883, 2.092], steel, metal, .011);
  for (const s of [-1, 1]) {
    box([.123, .351, .08], [doorX + .194 * s, 1.201, 2.092], steel, metal, .006);
    const x = fridge + .047 * s;
    pipe([[x, .823, doorZ + .009], [x, .868, 2.022], [x, .956, 1.994], [x, 1.28, 1.969],
      [x, 1.583, 1.994], [x, 1.658, 2.021], [x, 1.698, doorZ + .009]], .017, silver);
  }
  box([.266, .342, .013], [doorX, 1.2, 2.105], '#444953', metal);
  box([.276, .091, .021], [doorX, 1.399, 2.046], black, glass);
  box([.079, .082, .012], [doorX, 1.185, 2.082], '#6a6767', metal);
  box([.281, .022, .126], [doorX, 1.026, 2.063], '#5a6066', metal);
  for (const dx of [-.064, 0, .064]) box([.036, .004, .003], [doorX + dx, 1.388, 2.034], white, strip);
  pipe([[fridge - .429, .649, 2.068], [fridge - .363, .649, 2.004], [fridge, .649, 1.989],
    [fridge + .363, .649, 2.004], [fridge + .429, .649, 2.068]], .017, silver);

  // Paper reminders, colourful ceramic magnets and postcards. All markings
  // are made from shapes rather than images of the original household.
  const magnets = ['#e4673d', '#6caba6', '#efba47', '#e5dacf', '#b24867'];
  const cards = [
    [-.381, 1.904, .129, .19, -.125], [-.209, 1.943, .124, .097, .078],
    [-.222, 1.666, .201, .302, .131], [.117, 1.951, .126, .102, -.14],
    [.266, 1.827, .141, .193, -.064], [.417, 1.861, .114, .183, .094],
    [.224, 1.238, .128, .152, .123], [.388, 1.287, .11, .129, -.16],
    [.338, 1.114, .174, .146, .06],
  ];
  for (const [i, [dx, y, w, h, turn]] of cards.entries()) {
    const x = fridge + dx;
    box([w, h, .003], [x, y, 2.048], i === 2 ? '#ecf258' : white).rotation.z = turn;
    if (i === 2) {
      for (let line = 0; line < 5; line++) {
        box([.133 - .013 * (line % 2), line ? .005 : .014, .002],
          [x, y + .069 - .032 * line, 2.044], '#879731').rotation.z = turn;
      }
    } else {
      box([w - .016, h - .028, .002], [x, y + .004, 2.045], magnets[i % 5]).rotation.z = turn;
      box([w * .54, .011, .002], [x - .011, y - h * .16, 2.043], '#efcb8e').rotation.z = turn;
    }
    rod(.037, .013, [x - .014, y + h * .35, 2.037], magnets[(i + 3) % 5], paint).rotation.x = Math.PI / 2;
  }

  // Slide-in oven with a separate drawer, glass door and four control knobs.
  box([.81, .884, .677], [stove, .597, 2.534], '#343038', metal);
  box([.797, .154, .049], [stove, .255, 2.174], steel, metal, .013);
  box([.798, .541, .048], [stove, .615, 2.163], steel, metal, .009);
  box([.732, .437, .021], [stove, .615, 2.134], '#11151b', glass, .009);
  box([.794, .143, .086], [stove, .97, 2.153], steel, metal, .008);
  box([.336, .104, .014], [stove, .972, 2.107], black, glass, .006);
  for (const sign of [-1, 1]) {
    for (const dx of [.232, .33]) {
      const x = stove + sign * dx;
      rod(.078, .014, [x, .97, 2.105], '#414446').rotation.x = Math.PI / 2;
      rod(.067, .046, [x, .97, 2.082], silver).rotation.x = Math.PI / 2;
      box([.005, .021, .004], [x, .991, 2.058], black);
    }
    rod(.036, .103, [stove + sign * .33, .846, 2.094], steel).rotation.x = Math.PI / 2;
  }
  rod(.037, .693, [stove, .846, 2.043], silver).rotation.z = Math.PI / 2;
  tint(kit.add(teaTowel(scene, stove - .063), paint), '#faeed5');
  box([.815, .033, .677], [stove, top - .018, 2.534], '#202226', glass, .007);
  for (const sign of [-1, 1]) for (const z of [2.365, 2.669]) {
    const ring = MeshBuilder.CreateTorus('family.burner', { diameter: z > 2.5 ? .178 : .244, thickness: .004, tessellation: 26 }, scene);
    ring.position.set(stove + sign * .197, top + .001, z);
    tint(kit.add(ring, metal), '#8a8c8c');
  }

  // Vent grille, microwave, two short cupboard doors and warm task lighting.
  box([.812, .441, .433], [stove, 1.756, 2.634], '#4a4849', metal, .01);
  box([.806, .429, .045], [stove, 1.759, 2.397], steel, metal, .008);
  box([.78, .303, .018], [stove, 1.755, 2.369], '#282c30', glass);
  box([.51, .213, .013], [stove - .101, 1.75, 2.354], '#111518', glass);
  box([.127, .284, .012], [stove + .307, 1.755, 2.353], '#191c21');
  box([.073, .015, .005], [stove + .307, 1.86, 2.346], white, strip);
  for (let i = 0; i < 12; i++) {
    box([.019, .008, .004], [stove + .276 + .031 * (i % 3), 1.791 - .039 * Math.floor(i / 3), 2.346], '#929ca0');
  }
  pipe([[stove + .2, 1.59, 2.39], [stove + .2, 1.61, 2.315],
    [stove + .2, 1.907, 2.315], [stove + .2, 1.929, 2.39]], .013, silver);
  box([.777, .023, .33], [stove, 1.525, 2.632], black);
  box([.428, .009, .041], [stove, 1.513, 2.487], white, strip);
  box([.81, .285, .364], [stove, 2.128, 2.689], '#998e83');
  for (const s of [-1, 1]) {
    panel(stove + s * .204, 2.125, 2.482, .409, .273);
    pull(stove + s * .039, 2.105, 2.482, true, .14);
  }

  // A coffee machine, cup and wood knife block to the left of the range.
  box([.291, .344, .37], [-11.951, top + .172, 2.571], '#38373a', metal, .02);
  box([.288, .118, .092], [-11.951, top + .264, 2.376], steel, metal, .013);
  box([.289, .028, .165], [-11.951, top + .014, 2.348], black, metal, .008);
  rod(.049, .047, [-11.951, top + .182, 2.363], '#383836');
  rod(.089, .084, [-11.951, top + .071, 2.361], '#f8e5d2', paint);
  rod(.075, .003, [-11.951, top + .114, 2.361], '#432810', paint);
  box([.152, .187, .15], [-11.442, top + .093, 2.565], '#b47144', paint, .006);
  for (let i = 0; i < 4; i++) {
    box([.022, .138, .032], [-11.492 + .034 * i, top + .229, 2.545], black, paint, .006).rotation.x = -.19;
  }
  // Copper utensil crock and stovetop kettle flank the sink.
  rod(.117, .16, [-10.319, top + .08, 2.56], brass);
  for (let i = 0; i < 3; i++) {
    const x = -10.319 + (i - 1) * .047;
    rod(.012, .21, [x, top + .183, 2.56], black, paint).rotation.z = (1 - i) * .31;
    tint(kit.sphere([.049, .076, .021], [x + (i - 1) * .036, top + .298, 2.56], paint, 'world', 3), black);
  }
  const kettle = -10.045;
  tint(kit.sphere([.235, .216, .216], [kettle, top + .111, 2.546], metal, 'world', 8), '#546370');
  rod(.153, .023, [kettle, top + .201, 2.546], steel);
  rod(.044, .023, [kettle, top + .221, 2.546], black);
  rod(.053, .122, [kettle - .115, top + .155, 2.545], steel).rotation.z = .96;
  pipe([[kettle - .087, 1.212, 2.549], [kettle - .111, 1.299, 2.549], [kettle - .074, 1.356, 2.549],
    [kettle + .068, 1.356, 2.549], [kettle + .11, 1.302, 2.549], [kettle + .086, 1.212, 2.549]], .016, black);
  for (let i = 0; i < 4; i++) {
    rod(.184, .029, [-9.047, top + .015 + .018 * i, 2.517], [white, '#8099ab', '#82977a', white][i], paint);
  }

  // Seasonal ornaments along the exposed cabinet crown, as in the walkthrough.
  for (const [x, d, color] of [[-11.86, .12, '#984c2c'], [-11.079, .118, '#f79519'],
    [-10.84, .179, '#cc5c30'], [-10.625, .112, '#e8a22a'], [-9.825, .152, '#fdb750']] as const) {
    const base = x < left || x > right ? 2.268 : 2.27;
    for (let i = 0; i < 7; i++) {
      const t = i * 2 * Math.PI / 7;
      tint(kit.sphere([d * .59, d * .785, d * .59],
        [x + Math.cos(t) * d * .242, base + d * .39, 2.662 + Math.sin(t) * d * .242], paint, 'world', 3), color);
    }
    rod(.018, .054, [x, base + d * .836, 2.662], '#4a4830', paint).rotation.z = .23;
  }
}
