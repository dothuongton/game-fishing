import * as T from 'three';
import {mergeGeometries} from 'three/addons/utils/BufferGeometryUtils.js';

type WorldView = 'lobby' | 'lake';
type Peer = {slot: number; state: number; bank?: number; depth?: number; avatar?: number; name?: string; cast?: number};
type Frame = {
  distance: number | null;
  phase: string;
  hold: boolean;
  reducedMotion: boolean;
  bank?: number;
  depth?: number;
  peers?: Peer[];
};

type Color = number | string;
type Point = [number, number, number];

type Look = {
  zenith: Color; horizon: Color; sun: Color; land: Color; bank: Color; water: Color;
  shore: Color; ridge: Color; leaves: Color[]; foliage: 'bamboo' | 'trees' | 'palm' | 'pine';
};

const looks: Look[] = [
  {zenith: 0x6a9fab, horizon: 0xdfca9a, sun: 0xffe0a0, land: 0x6f9757, bank: 0xbba173, water: 0x2b716a,
    shore: 0x9bb997, ridge: 0x668b79, leaves: [0x365f43, 0x5f884b, 0xa3aa67], foliage: 'bamboo'},
  {zenith: 0x6098c4, horizon: 0xb5cfbd, sun: 0xffedb1, land: 0x66854b, bank: 0xb1a178, water: 0x2b6e8c,
    shore: 0x81bbba, ridge: 0x6c8e87, leaves: [0x355d4c, 0x628c55, 0x88a460], foliage: 'trees'},
  {zenith: 0x6ab7c9, horizon: 0xf9ce99, sun: 0xffedb5, land: 0xc9a066, bank: 0xe3bc83, water: 0x168991,
    shore: 0x84cab7, ridge: 0xc6906d, leaves: [0x50754c, 0x648654, 0x77935a], foliage: 'palm'},
  {zenith: 0x546e8c, horizon: 0xaeafb0, sun: 0xe7d6ad, land: 0x778576, bank: 0xa19e87, water: 0x286c77,
    shore: 0x93bbb2, ridge: 0x5d717b, leaves: [0x465c57, 0x57716a, 0x6f8270], foliage: 'pine'},
  {zenith: 0x7d90a2, horizon: 0xf2bb8b, sun: 0xffe0a1, land: 0x9c794c, bank: 0xba9765, water: 0x467d79,
    shore: 0xa9b795, ridge: 0x926d66, leaves: [0xbf6742, 0xe58d3f, 0xb65036], foliage: 'trees'},
  {zenith: 0x7a789f, horizon: 0xffc5a0, sun: 0xffdfac, land: 0x727b61, bank: 0xaa9b83, water: 0x536b87,
    shore: 0xb7b9ae, ridge: 0x787890, leaves: [0x4f655e, 0x687b70, 0x889083], foliage: 'pine'},
];

const streetLook: Look = {
  zenith: 0x79a5ad, horizon: 0xe1d0a5, sun: 0xffdd99, land: 0x789564, bank: 0xb5a283, water: 0x588a87,
  shore: 0x9cb68a, ridge: 0x7c9b83, leaves: [0x4b7048, 0x648c4a, 0x84a05c], foliage: 'palm',
};
const pi = Math.PI;
const between = new T.Vector3();
const vertical = new T.Vector3(0, 1, 0);
const unitBox = new T.BoxGeometry(1, 1, 1);
const unitRound = new T.SphereGeometry(1, 16, 10);
const unitPebble = new T.IcosahedronGeometry(1, 0);
const unitCylinder = new T.CylinderGeometry(1, 1, 1, 12);
const unitCone = new T.ConeGeometry(1, 1, 8);
const unitLeaf = new T.SphereGeometry(1, 8, 5);
const materials = new Map<string, T.MeshStandardMaterial>();
const matteColors = new T.MeshStandardMaterial({vertexColors: true, roughness: .84});

function material(color: Color, roughness = .84, metalness = 0) {
  const key = `${color}:${roughness}:${metalness}`;
  let finish = materials.get(key);
  if (!finish) {
    finish = new T.MeshStandardMaterial({ color, roughness, metalness });
    materials.set(key, finish);
  }
  return finish;
}

function group(parent: T.Object3D, [x, y, z]: Point = [0, 0, 0]) {
  const child = new T.Group();
  child.position.set(x, y, z);
  parent.add(child);
  return child;
}

function form(parent: T.Object3D, geometry: T.BufferGeometry, color: Color | T.Material, at: Point, scale?: Point) {
  const object = new T.Mesh(geometry, color instanceof T.Material ? color : material(color));
  object.position.set(...at);
  if (scale) object.scale.set(...scale);
  object.receiveShadow = true;
  parent.add(object);
  return object;
}

function box(parent: T.Object3D, color: Color | T.Material, at: Point, span: Point) {
  return form(parent, unitBox, color, at, span);
}

function ball(parent: T.Object3D, color: Color | T.Material, at: Point, radii: Point) {
  return form(parent, unitRound, color, at, radii);
}

function rock(parent: T.Object3D, color: Color, at: Point, radii: Point, twist = 0) {
  const part = form(parent, unitPebble, color, at, radii);
  part.rotation.set(twist * .39, twist, twist * .17);
  return part;
}

function pole(parent: T.Object3D, color: Color | T.Material, a: Point, b: Point, radius: number) {
  const mesh = form(parent, unitCylinder, color, a);
  fit(mesh, new T.Vector3(...a), new T.Vector3(...b), radius);
  return mesh;
}

function fit(mesh: T.Mesh, a: T.Vector3, b: T.Vector3, radius: number) {
  between.subVectors(b, a);
  mesh.position.copy(a).addScaledVector(between, .5);
  mesh.scale.set(radius, Math.max(.0001, between.length()), radius);
  mesh.quaternion.setFromUnitVectors(vertical, between.normalize());
}

function batchStatic(parent: T.Group) {
  // The animated parts retain their transforms. Collapsing static meshes by finish keeps the scenery cheap to draw.
  const batches = new Map<T.Material, T.Mesh[]>();
  parent.updateWorldMatrix(true, true);
  const inverse = parent.matrixWorld.clone().invert();
  parent.traverse(object => {
    if (!(object instanceof T.Mesh) || object instanceof T.InstancedMesh || Array.isArray(object.material)) return;
    let batch = batches.get(object.material);
    if (!batch) {
      batch = [];
      batches.set(object.material, batch);
    }
    batch.push(object);
  });
  const matrix = new T.Matrix4();
  for (const [finish, objects] of batches) {
    if (objects.length < 2) continue;
    const pieces = objects.map(object => {
      const geometry = object.geometry.index ? object.geometry.toNonIndexed() : object.geometry.clone();
      return geometry.applyMatrix4(matrix.multiplyMatrices(inverse, object.matrixWorld));
    });
    const geometry = mergeGeometries(pieces);
    for (const piece of pieces) piece.dispose();
    if (!geometry) continue;
    for (const object of objects) object.removeFromParent();
    const assembly = new T.Mesh(geometry, finish);
    assembly.castShadow = objects.some(object => object.castShadow);
    assembly.receiveShadow = objects.some(object => object.receiveShadow);
    parent.add(assembly);
  }
}

function batchMatteColors(parent: T.Group) {
  parent.updateWorldMatrix(true, true);
  const inverse = parent.matrixWorld.clone().invert();
  const matrix = new T.Matrix4();
  const meshes: T.Mesh[] = [];
  const pieces: T.BufferGeometry[] = [];
  parent.traverse(object => {
    if (!(object instanceof T.Mesh) || object instanceof T.InstancedMesh) return;
    const finish = object.material;
    if (!(finish instanceof T.MeshStandardMaterial) || finish.roughness !== .84 || finish.metalness || finish.map) return;
    const geometry = object.geometry.index ? object.geometry.toNonIndexed() : object.geometry.clone();
    geometry.applyMatrix4(matrix.multiplyMatrices(inverse, object.matrixWorld));
    const colors = new T.BufferAttribute(new Float32Array(geometry.getAttribute('position').count * 3), 3);
    for (let point = 0; point < colors.count; point++) colors.setXYZ(point, finish.color.r, finish.color.g, finish.color.b);
    geometry.setAttribute('color', colors);
    meshes.push(object);
    pieces.push(geometry);
  });
  const geometry = pieces.length > 1 ? mergeGeometries(pieces) : null;
  for (const piece of pieces) piece.dispose();
  if (!geometry) return;
  const mesh = new T.Mesh(geometry, matteColors);
  mesh.castShadow = meshes.some(part => part.castShadow);
  mesh.receiveShadow = meshes.some(part => part.receiveShadow);
  for (const part of meshes) part.removeFromParent();
  parent.add(mesh);
}

function seeded(seed: number) {
  return () => {
    seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0;
    return seed / 4294967296;
  };
}

function sky(parent: T.Scene, look: Look) {
  const skyType = new T.ShaderMaterial({
    side: T.BackSide,
    depthWrite: false,
    fog: false,
    uniforms: {
      above: {value: new T.Color(look.zenith)},
      below: {value: new T.Color(look.horizon)},
      sunTint: {value: new T.Color(look.sun)},
    },
    vertexShader: `
      varying vec3 vDirection;
      void main() {
        vDirection = position;
        gl_Position = projectionMatrix * modelViewMatrix * vec4(position,1.);
      }`,
    fragmentShader: `
      uniform vec3 above, below, sunTint;
      varying vec3 vDirection;
      void main() {
        vec3 ray = normalize(vDirection);
        float h = smoothstep(-.08,.73,ray.y);
        vec3 c = mix(below, above, h);
        float dotSun = max(0., dot(ray, normalize(vec3(-.57,.20,-.8))));
        c = mix(c,sunTint,pow(dotSun,28.)*.42 + smoothstep(.9980,.9991,dotSun)*.48);
        float cloud = sin(ray.x*32.+sin(ray.z*13.))*sin(ray.z*24.+ray.y*57.);
        float sweep = smoothstep(.42,.94,cloud)*smoothstep(.09,.23,ray.y)*(1.-smoothstep(.25,.41,ray.y));
        c = mix(c,below,sweep*.35);
        gl_FragColor=vec4(c,1.);
        #include <tonemapping_fragment>
        #include <colorspace_fragment>
      }`,
  });
  const globe = new T.Mesh(new T.SphereGeometry(100, 32, 20), skyType);
  globe.frustumCulled = false;
  globe.renderOrder = -10;
  parent.add(globe);
  parent.fog = new T.Fog(look.horizon, 19, 57);

  parent.add(new T.HemisphereLight(0xfff4d4, 0x849189, 2.18));
  const sun = new T.DirectionalLight(look.sun, 2.35);
  sun.position.set(-7, 10, 8);
  sun.castShadow = true;
  sun.shadow.mapSize.set(1024, 1024);
  sun.shadow.camera.left = -9;
  sun.shadow.camera.right = 9;
  sun.shadow.camera.top = 9;
  sun.shadow.camera.bottom = -9;
  sun.shadow.normalBias = .045;
  sun.shadow.bias = -.0004;
  sun.shadow.camera.far = 41;
  parent.add(sun, sun.target);
}

function grove(parent: T.Object3D, look: Look, kind: Look['foliage'], at: Point, size: number, phase: number) {
  const tree = group(parent, at);
  tree.scale.setScalar(size);
  const bark = kind === 'bamboo' ? 0x8f9060 : 0x76644a;
  if (kind === 'palm') {
    pole(tree, bark, [0, 0, 0], [.1, 1.04, 0], .105);
    pole(tree, bark, [.1, .98, 0], [.26, 2.6, -.12], .077);
    for (let leaf = 0; leaf < 7; leaf++) {
      const azimuth = leaf * 2 * pi / 7 + phase;
      const canopy = group(tree, [.25, 2.64, -.12]);
      canopy.rotation.y = azimuth;
      const base = ball(canopy, look.leaves[leaf % 3], [.49, .035, 0], [.55, .065, .155]);
      base.rotation.z = .20;
      const tip = ball(canopy, look.leaves[(leaf + 1) % 3], [.93, -.11, 0], [.36, .05, .116]);
      tip.rotation.z = -.48;
    }
    return;
  }
  if (kind === 'pine') {
    pole(tree, bark, [0, 0, 0], [0, 2.75, 0], .115);
    for (let part = 0; part < 4; part++) {
      const branch = form(tree, unitCone, look.leaves[part % 3], [0, 1.02 + part * .48, 0],
        [.81 - part * .16, 1.13 - part * .08, .77 - part * .14]);
      branch.rotation.y = phase + part * .3;
    }
    return;
  }
  if (kind === 'bamboo') {
    for (let stem = -1; stem <= 1; stem++) {
      const x = stem * .19;
      pole(tree, bark, [x, 0, 0], [x + stem * .16, 2.65 - Math.abs(stem) * .42, stem * .18], .047);
      for (let leaf = 0; leaf < 4; leaf++) {
        const height = .92 + leaf * .39;
        const side = (leaf % 2 ? 1 : -1) * .4;
        const tuft = rock(tree, look.leaves[leaf % 3], [x + side, height, stem * .16], [.43, .19, .52], phase + leaf);
        tuft.rotation.z += side * .64;
      }
    }
    return;
  }
  pole(tree, bark, [0, 0, 0], [.08, 2.1, 0], .126);
  pole(tree, bark, [0, .9, 0], [-.46, 1.93, .22], .061);
  pole(tree, bark, [0, 1.21, 0], [.48, 2.14, -.22], .053);
  for (let leaf = 0; leaf < 5; leaf++) {
    const angle = leaf * 2.4 + phase;
    rock(tree, look.leaves[leaf % 3], [Math.cos(angle) * .51, 2.22 + Math.sin(angle * 2) * .26, Math.sin(angle) * .51],
      [.72, .67, .74], angle);
  }
  rock(tree, look.leaves[1], [.07, 2.71, 0], [.81, .59, .76], phase);
}

function cabin(parent: T.Object3D, at: Point, width: number, height: number, color: Color, roof: Color, facade = false) {
  const c = group(parent, at);
  const deep = facade ? 2.05 : 1.7;
  const floor = .23;
  box(c, 0x766b55, [0, floor * .5, 0], [width + .23, floor, deep + .19]);
  box(c, color, [0, floor + height * .5, 0], [width, height, deep]);
  const roofAngle = .34;
  const roofWidth = width * .58;
  for (const side of [-1, 1]) {
    const panel = box(c, roof, [side * width * .27, floor + height + width * .09, 0],
      [roofWidth, .13, deep + .52]);
    panel.rotation.z = -side * roofAngle;
    box(c, 0xb7a180, [side * width * .54, floor + height - .025, 0], [.075, .13, deep + .59]);
  }
  box(c, roof, [0, floor + height + width * .18, 0], [.10, .105, deep + .60]);
  box(c, 0xa78b68, [0, floor + .61, deep * .503], [.7, 1.22, .058]);
  box(c, 0x354845, [0, floor + .63, deep * .519], [.58, 1.09, .048]);
  ball(c, 0xd8bf84, [.21, floor + .56, deep * .552], [.034, .033, .024]);
  for (const side of [-1, 1]) {
    const x = side * width * .30;
    box(c, 0xc6ad82, [x, floor + height * .62, deep * .514], [.57, .63, .085]);
    box(c, 0x567f7e, [x, floor + height * .62, deep * .54], [.45, .50, .055]);
    box(c, 0xe1c393, [x, floor + height * .62, deep * .557], [.04, .52, .031]);
    box(c, 0xe1c393, [x, floor + height * .62, deep * .557], [.47, .045, .031]);
  }

  if (facade) {
    box(c, 0x5d5747, [0, .18, 1.18], [width + .15, .17, .55]);
    const stripeCount = 8;
    for (let tile = 0; tile < stripeCount; tile++) {
      const awning = box(c, tile % 2 ? 0xe3d0a2 : roof,
        [(tile - (stripeCount - 1) / 2) * width / stripeCount, 1.53, 1.34], [width / stripeCount, .085, .62]);
      awning.rotation.x = .18;
    }
  }
  return c;
}

function wheel(parent: T.Object3D, at: Point, radius: number) {
  const assembly = group(parent, at);
  form(assembly, new T.TorusGeometry(radius * .84, radius * .16, 8, 30), 0x282f2d, [0, 0, 0]);
  for (const side of [-1, 1]) {
    form(assembly, new T.TorusGeometry(radius * .73, .023, 5, 28), material(0xc3bb9a, .43, .19), [0, 0, side * .059]);
    const tireTrim = form(assembly, new T.TorusGeometry(radius * .92, .008, 4, 28), 0x454641, [0, 0, side * .061]);
    tireTrim.receiveShadow = false;
  }
  const spokes = new T.InstancedMesh(unitCylinder, material(0xc7c6b1, .37, .22), 18);
  const matrixNode = new T.Object3D();
  const a = new T.Vector3();
  const b = new T.Vector3();
  for (let index = 0; index < 18; index++) {
    const angle = index * pi / 9;
    const side = index % 2 ? 1 : -1;
    a.set(Math.cos(angle + .31 * side) * .078, Math.sin(angle + .31 * side) * .078, side * .065);
    b.set(Math.cos(angle) * radius * .73, Math.sin(angle) * radius * .73, side * .050);
    between.subVectors(b, a);
    matrixNode.position.copy(a).addScaledVector(between, .5);
    matrixNode.scale.set(.009, between.length(), .009);
    matrixNode.quaternion.setFromUnitVectors(vertical, between.normalize());
    matrixNode.updateMatrix();
    spokes.setMatrixAt(index, matrixNode.matrix);
  }
  assembly.add(spokes);
  pole(assembly, material(0xd0c2a3, .48, .25), [0, 0, -.12], [0, 0, .12], radius * .215);
  pole(assembly, 0x665e4c, [0, 0, -.134], [0, 0, .134], radius * .077);
  return assembly;
}

function fender(parent: T.Object3D, at: Point, radius: number, color: Color) {
  const curve = new T.TorusGeometry(radius, .052, 7, 22, pi * 1.13);
  const shell = form(parent, curve, color, at, [1, 1, 1.56]);
  shell.rotation.z = -.13;
}

function goldenFish(parent: T.Object3D) {
  const f = group(parent, [-1.44, 1.18, 0]);
  f.rotation.set(.1, -.13, .09);
  const x = [-1.08, -.88, -.65, -.32, .02, .42, .72, .93, 1.03];
  const h = [.05, .16, .28, .4, .45, .38, .29, .19, .075];
  const w = [.055, .107, .18, .24, .27, .247, .199, .14, .075];
  const mesh = new T.BufferGeometry();
  const positions: number[] = [];
  const color: number[] = [];
  const triangles: number[] = [];
  for (let ring = 0; ring < x.length; ring++) {
    for (let j = 0; j < 20; j++) {
      const a = j * pi / 10;
      positions.push(x[ring], Math.cos(a) * h[ring], Math.sin(a) * w[ring]);
      const shade = new T.Color(0xeea52d).lerp(new T.Color(0xffdf7c), (1 - Math.cos(a)) * .4);
      color.push(shade.r, shade.g, shade.b);
      if (ring === x.length - 1) continue;
      const cur = ring * 20 + j;
      const next = ring * 20 + (j + 1) % 20;
      triangles.push(cur, next, next + 20, cur, next + 20, cur + 20);
    }
  }
  mesh.setIndex(triangles);
  mesh.setAttribute('position', new T.Float32BufferAttribute(positions, 3));
  mesh.setAttribute('color', new T.Float32BufferAttribute(color, 3));
  mesh.computeVertexNormals();
  form(f, mesh, new T.MeshStandardMaterial({vertexColors: true, roughness: .50, metalness: .11}), [0, 0, 0]);

  const finColor = material(0xcd782d, .72);
  for (const direction of [-1, 1]) {
    const fin = ball(f, finColor, [-1.19, direction * .18, -.03], [.29, .10, .084]);
    fin.rotation.z = -direction * .58;
  }
  const dorsal = ball(f, 0xd9842e, [-.20, .34, -.015], [.46, .16, .047]);
  dorsal.rotation.z = .05;
  for (const side of [-1, 1]) {
    const pectoral = ball(f, 0xd48234, [.27, -.18, side * .22], [.29, .083, .10]);
    pectoral.rotation.z = .52;
    ball(f, 0xf2c651, [.94, -.064, side * .079], [.12, .055, .051]);
    ball(f, 0x4f3928, [.75, .096, side * .159], [.104, .103, .048]);
    ball(f, 0xf7d887, [.762, .103, side * .199], [.080, .081, .026]);
    ball(f, 0x272c25, [.779, .105, side * .222], [.047, .049, .017]);
    ball(f, 0xfff3c4, [.795, .126, side * .233], [.018, .017, .009]);
    const gill = form(f, new T.TorusGeometry(.17, .009, 5, 15, 2.30), 0xad6a31, [.54, -.015, side * .177]);
    gill.rotation.set(0, side * .24, 1.96);
    for (let row = -1; row <= 1; row++) {
      for (let column = 0; column < 7; column++) {
        const offset = -.60 + column * .15 + (row + 1) % 2 * .077;
        const width = Math.max(.1, .268 - offset * offset * .29);
        const scale = form(f, new T.TorusGeometry(.063, .005, 4, 8, 1.9), 0xc48237,
          [offset, row * .125 + .015, side * (width - Math.abs(row) * .019)]);
        scale.rotation.z = pi * .70;
      }
    }
  }
}

const skin = 0xbd8058;
const skinLight = 0xd29565;
const navy = 0x2d4960;
const cuff = 0x617184;
const vest = 0xc85e34;
const trim = 0x8f3e2b;
const brass = 0xe0ad5c;
const trousers = 0x697650;
const leather = 0x5b4537;
const brown = 0x865739;
const hair = 0x352e2c;

function head(parent: T.Object3D, at: Point, riding: boolean) {
  const top = group(parent, at);
  ball(top, hair, [-.080, .018, 0], [.136, .145, .133]);
  ball(top, skin, [.022, -.039, 0], [.139, .143, .122]);
  ball(top, skinLight, [.142, -.040, 0], [.042, .041, .033]);
  ball(top, skin, [.110, -.103, 0], [.038, .025, .064]);
  pole(top, 0x684838, [.141, -.092, -.040], [.145, -.092, .040], .0075);
  for (const side of [-1, 1]) {
    ball(top, skinLight, [-.020, -.040, side * .119], [.047, .047, .027]);
    ball(top, 0xaa6c51, [-.025, -.045, side * .137], [.027, .028, .012]);
    ball(top, skinLight, [.065, -.066, side * .100], [.053, .039, .018]);
    ball(top, 0xf4e5c3, [.108, -.011, side * .071], [.035, .026, .028]);
    ball(top, 0x40362e, [.129, -.011, side * .082], [.018, .019, .016]);
    pole(top, hair, [.074, .023, side * .089], [.130, .026, side * .077], .0085);
    ball(top, hair, [.003, .044, side * .122], [.033, .058, .019]);
  }
  if (riding) {
    const enamel = material(0xf4dcb3, .35);
    ball(top, 0x4b3e30, [-.025, .087, 0], [.171, .031, .151]);
    ball(top, enamel, [-.031, .139, 0], [.167, .119, .151]);
    ball(top, enamel, [.095, .095, 0], [.115, .023, .132]);
    for (const side of [-1, 1]) {
      pole(top, leather, [-.059, .093, side * .135], [.052, -.120, side * .083], .012);
      pole(top, leather, [.052, -.120, side * .083], [.084, -.140, 0], .011);
      ball(top, brass, [-.054, .089, side * .150], [.016, .016, .010]);
    }
  } else {
    const dome = new T.CylinderGeometry(.108, .155, .129, 22);
    form(top, dome, 0xc0a067, [-.021, .142, 0], [1.02, 1, 1]);
    ball(top, 0x92774e, [-.016, .089, 0], [.232, .024, .207]);
    ball(top, 0xd1ad6e, [-.014, .106, 0], [.219, .018, .197]);
    form(top, new T.CylinderGeometry(.145, .153, .026, 24), 0x557a68, [-.022, .107, 0]);
  }
  batchMatteColors(top);
  batchStatic(top);
  return top;
}

function riderTorso(parent: T.Object3D, at: Point) {
  const t = group(parent, at);
  ball(t, navy, [.014, .012, 0], [.145, .249, .188]);
  ball(t, vest, [.037, -.018, 0], [.157, .221, .182]);
  box(t, trim, [.181, -.015, 0], [.026, .357, .054]);
  box(t, brass, [.198, -.004, .004], [.012, .317, .018]);
  for (const side of [-1, 1]) {
    const pocket = box(t, 0xd57842, [.145, -.061, side * .115], [.073, .091, .091]);
    pocket.rotation.y = side * .26;
    box(t, 0xab492e, [.178, -.020, side * .113], [.026, .018, .089]);
    ball(t, brass, [.199, -.037, side * .114], [.011, .011, .012]);
    box(t, trim, [.038, .182, side * .136], [.173, .039, .044]);
  }
  box(t, 0x39463f, [.045, -.203, 0], [.307, .053, .354]);
  box(t, brass, [.210, -.200, 0], [.036, .067, .073]);
  ball(t, skin, [.050, .242, 0], [.086, .109, .085]);
  const backpack = box(t, 0x647657, [-.129, .041, 0], [.117, .282, .277]);
  backpack.rotation.z = -.18;
  box(t, 0xab7945, [-.191, .106, 0], [.035, .103, .243]);
  batchMatteColors(t);
  return t;
}

function checkedCloth() {
  const size = 16;
  const data = new Uint8Array(size * size * 4);
  for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
    const index = (y * size + x) * 4;
    const tint = x >= 8 && y >= 8 ? [39, 53, 61] : x >= 8 || y >= 8 ? [121, 132, 122] : [241, 224, 182];
    for (let channel = 0; channel < 3; channel++) data[index + channel] = tint[channel] - (x + y) % 2 * 6;
    data[index + 3] = 255;
  }
  const texture = new T.DataTexture(data, size, size);
  texture.colorSpace = T.SRGBColorSpace;
  texture.wrapS = texture.wrapT = T.RepeatWrapping;
  texture.magFilter = T.LinearFilter;
  texture.minFilter = T.LinearMipmapLinearFilter;
  texture.generateMipmaps = true;
  texture.needsUpdate = true;
  return new T.MeshStandardMaterial({map: texture, side: T.DoubleSide, roughness: .93});
}

function scarf(parent: T.Object3D) {
  const mat = checkedCloth();
  const strips: T.Mesh[] = [];
  for (const length of [.59, .45]) {
    const strip = new T.PlaneGeometry(length, .090, 11, 3);
    const uv = strip.getAttribute('uv');
    for (let index = 0; index < uv.count; index++) uv.setXY(index, uv.getX(index) * 4.8, uv.getY(index) * 1.8);
    strips.push(form(parent, strip, mat, [0, 0, 0]));
  }
  return (time: number) => {
    strips.forEach((mesh, side) => {
      const geo = mesh.geometry as T.PlaneGeometry;
      const p = geo.getAttribute('position');
      for (let i = 0; i < p.count; i++) {
        const row = (i % 12) / 11;
        const edge = Math.floor(i / 12) / 3 - .5;
        const fold = Math.sin(row * 8.3 - time * 5 + side * 1.4) * row;
        p.setXYZ(i, -.028 - row * (side ? .45 : .62), .021 + row * (.14 + .04 * side) + fold * .064 + edge * .084, (side ? -.05 : .06) * row + Math.cos(row * 8 - time * 4) * row * .035 + edge * fold * .046);
      }
      p.needsUpdate = true;
      geo.computeVertexNormals();
      geo.computeBoundingSphere();
    });
  };
}

function motorTrike(parent: T.Object3D) {
  const trike = group(parent, [2.14, 0, .42]);
  trike.rotation.y = .15;
  const chassis = group(trike);
  const rider = group(trike);
  const green = material(0x39867d, .48, .07);
  const greenDark = material(0x27635e, .57);
  const greenLight = material(0x71ae99, .43);
  const steel = material(0xc1bda1, .49, .24);
  const wood = 0x95663e;
  const wheels = [
    wheel(trike, [1.26, .47, .016], .47),
    wheel(trike, [-1.77, .44, -.56], .43),
    wheel(trike, [-1.77, .44, .56], .43),
  ];
  fender(chassis, [1.26, .47, .016], .537, 0x3b8c82);
  for (const side of [-1, 1]) fender(chassis, [-1.77, .44, side * .56], .496, 0x3e7873);
  pole(chassis, steel, [-1.77, .44, -.56], [-1.77, .44, .56], .060);
  pole(chassis, greenDark, [-2.3, .49, 0], [.59, .49, 0], .12);
  const floor = box(chassis, green, [.24, .44, 0], [.99, .125, .49]);
  floor.rotation.z = .065;
  box(chassis, greenLight, [.34, .510, 0], [.57, .036, .45]);
  for (const z of [-.17, -.09, 0, .09, .17]) box(chassis, greenDark, [.31, .537, z], [.52, .023, .020]);
  pole(chassis, green, [.36, .49, 0], [1.03, 1.12, 0], .131);
  pole(chassis, greenLight, [.42, .527, .066], [1.023, 1.13, .066], .087);
  for (const side of [-1, 1]) {
    pole(chassis, steel, [1.02, 1.15, side * .092], [1.26, .47, side * .095], .052);
    pole(chassis, greenDark, [1.16, .72, side * .095], [1.26, .47, side * .095], .061);
  }
  ball(chassis, green, [1.041, 1.05, 0], [.23, .18, .227]);
  pole(chassis, steel, [1.107, 1.113, 0], [1.249, 1.107, 0], .123);
  pole(chassis, material(0xffe4a2, .42), [1.239, 1.107, 0], [1.263, 1.108, 0], .106);
  pole(chassis, steel, [1.03, 1.07, 0], [.95, 1.31, 0], .039);
  for (const side of [-1, 1]) {
    pole(chassis, steel, [.95, 1.31, 0], [.89, 1.33, side * .36], .023);
    pole(chassis, leather, [.899, 1.33, side * .24], [.878, 1.33, side * .40], .044);
    pole(chassis, steel, [.92, 1.33, side * .31], [.94, 1.59, side * .37], .012);
    const mirror = ball(chassis, steel, [.943, 1.59, side * .37], [.055, .052, .091]);
    mirror.rotation.x = side * .11;
    ball(chassis, 0xc98a39, [1.084, 1.003, side * .195], [.074, .049, .04]);
  }
  pole(chassis, greenDark, [.10, .52, 0], [.03, .90, 0], .088);
  ball(chassis, green, [-.105, .80, 0], [.36, .191, .234]);
  ball(chassis, leather, [0.015, .94, 0], [.29, .063, .19]);
  box(chassis, greenDark, [-1.50, .59, 0], [1.95, .18, 1.03]);
  box(chassis, green, [-1.49, .73, 0], [2.0, .149, 1.14]);
  for (let slat = 0; slat < 7; slat++) box(chassis, slat % 2 ? 0xa17046 : wood, [-1.49, .824, (slat - 3) * .144], [1.92, .075, .128]);
  for (const side of [-1, 1]) {
    for (let post = 0; post < 4; post++) {
      const x = -2.42 + post * .62;
      box(chassis, wood, [x, .93, side * .534], [.057, .27, .056]);
    }
    box(chassis, steel, [-1.49, 1.03, side * .555], [1.96, .042, .037]);
    box(chassis, 0xb1804f, [-1.49, .879, side * .555], [1.94, .068, .05]);
    box(chassis, 0xa54a35, [-2.49, .735, side * .38], [.046, .075, .137]);
  }
  goldenFish(chassis);

  const driver = group(rider);
  const stationary = group(driver);
  const chest = riderTorso(driver, [.29, 1.20, 0]);
  chest.rotation.z = -.29;
  const helmet = head(driver, [.43, 1.68, 0], true);
  helmet.rotation.y = -.24;
  for (const side of [-1, 1]) {
    const z = side * .16;
    pole(stationary, trousers, [.09, 1.04, z * .74], [.45, .83, z * 1.18], .119);
    ball(stationary, trousers, [.44, .823, z * 1.18], [.120, .108, .105]);
    pole(stationary, trousers, [.44, .829, z * 1.18], [.32, .60, z * 1.62], .089);
    pole(stationary, leather, [.33, .675, z * 1.51], [.277, .487, z * 1.68], .094);
    ball(stationary, brown, [.348, .480, z * 1.69], [.143, .076, .089]);
    box(stationary, 0x313332, [.348, .417, z * 1.69], [.235, .033, .155]);
    pole(chassis, 0x514c42, [.31, .416, side * .165], [.31, .416, side * .34], .025);

    const shoulder: Point = [.33, 1.367, side * .146];
    const elbow: Point = [.62, 1.225, side * .236];
    const cuffEnd: Point = [.702, 1.263, side * .271];
    const wrist: Point = [.865, 1.33, side * .327];
    pole(stationary, navy, shoulder, elbow, .091);
    ball(stationary, navy, elbow, [.084, .086, .086]);
    pole(stationary, navy, elbow, cuffEnd, .084);
    pole(stationary, cuff, [.673, 1.243, side * .257], cuffEnd, .085);
    pole(stationary, skin, cuffEnd, wrist, .056);
    ball(stationary, skinLight, wrist, [.080, .060, .053]);
    ball(stationary, skin, [.902, 1.318, side * .306], [.049, .041, .030]);
  }
  ball(stationary, 0xa8ac91, [.34, 1.520, 0], [.095, .027, .101]);
  const animateCloth = scarf(group(driver, [.31, 1.515, 0]));
  batchStatic(chassis);
  batchStatic(stationary);
  trike.traverse((object) => { if (object instanceof T.Mesh) object.castShadow = true; });
  return {trike, wheels, animateCloth, helmet};
}

function streetWorld() {
  const room = new T.Scene();
  sky(room, streetLook);
  const decoration = group(room);
  box(decoration, 0x56615c, [0, -.16, 1], [95, .30, 15.8]);
  box(decoration, 0xb7a17d, [0, .01, -5.7], [95, .24, 1.40]);
  box(decoration, 0xe0c997, [0, .131, -5.02], [95, .018, .11]);
  box(decoration, 0x6a904f, [0, -.13, -13], [106, .23, 14]);
  box(decoration, 0x629494, [0, -.185, -24], [130, .22, 15]);
  for (const z of [-4.85, 7.92]) box(decoration, 0xf3dda4, [0, .002, z], [75, .020, .07]);

  const dashes: T.Mesh[] = [];
  for (let i = -12; i <= 12; i++) dashes.push(box(room, 0xe6cd96, [i * 3.05, .008, 2.82], [1.43, .019, .115]));

  const roof: Color[] = [0x7f634a, 0xa16d51, 0x596c5b, 0x9c6045];
  const fronts: Color[] = [0xcfa880, 0xb5bc91, 0xdac29a, 0xb2b7a0, 0x977f67];
  for (let i = -7; i <= 7; i++) {
    const n = i + 7;
    const x = i * 3.63 + Math.sin(i * 38) * .42;
    const plant = i % 3 === -1 || i % 3 === 2;
    if (plant) {
      grove(decoration, streetLook, 'palm', [x, 0, -7.2], 1.17 + n % 3 * .14, n * 1.1);
      continue;
    }
    cabin(decoration, [x, .02, -7.65 - n % 2 * .33], 2.6 + n % 2 * .35, 1.58 + n % 4 * .18, fronts[n % fronts.length], roof[n % roof.length], true);
    if (n % 2 === 0) grove(decoration, streetLook, 'palm', [x + 1.6, 0, -8.74], 1.5, n);
  }
  const hillRandom = seeded(413);
  for (let i = -8; i < 9; i++) {
    rock(decoration, 0x779185, [i * 6.4, -.15, -31 - hillRandom() * 5],
      [5 + hillRandom() * 3, 3 + hillRandom() * 3.5, 5], hillRandom() * 4);
  }
  for (let i = -4; i <= 4; i++) {
    const x = i * 6.7 + .88;
    pole(decoration, 0x534f45, [x, .1, -5.80], [x, 2.79, -5.80], .038);
    pole(decoration, 0x534f45, [x, 2.79, -5.80], [x, 2.79, -5.44], .036);
    box(decoration, 0x534f45, [x, 2.743, -5.37], [.21, .084, .17]);
    box(decoration, 0xf4d28d, [x, 2.675, -5.37], [.16, .060, .13]);
    rock(decoration, 0x628050, [x + 1.12, .20, -5.9], [.44, .31, .31], i);
  }
  batchStatic(decoration);
  return {room, dashes, ...motorTrike(room)};
}

function water(parent: T.Scene, look: Look, index: number) {
  const surface = new T.ShaderMaterial({
    uniforms: {
      time: {value: 0}, hue: {value: new T.Color(look.water)}, edge: {value: new T.Color(look.shore)},
      haze: {value: new T.Color(look.horizon)}, sunlight: {value: new T.Color(look.sun)},
      blueSky: {value: new T.Color(look.zenith)}, bankTint: {value: new T.Color(look.bank)},
      treeTint: {value: new T.Color(look.ridge)},
      pace: {value: [.68, 1.20, 1.48, 1.72, .75, .54][index]},
    },
    vertexShader: `
      varying vec3 vWorld;
      void main() {
        vWorld=(modelMatrix * vec4(position,1.)).xyz;
        gl_Position=projectionMatrix * viewMatrix * vec4(vWorld,1.);
      }`,
    fragmentShader: `
      uniform float time,pace;
      uniform vec3 hue,edge,haze,sunlight,blueSky,bankTint,treeTint;
      varying vec3 vWorld;
      float bank(float x) {return .31*sin(x*.42)+.14*sin(x*1.31);}
      float hash(vec2 p) {
        p=fract(p*vec2(123.34,456.21));
        p+=dot(p,p+45.32);
        return fract(p.x*p.y);
      }
      float noise(vec2 p) {
        vec2 i=floor(p), f=fract(p);
        f=f*f*(3.-2.*f);
        return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),
                   mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);
      }
      void main() {
        vec2 p=vWorld.xz;
        float wind=time*pace;
        float breeze=noise(p*.78+vec2(wind*.07,-wind*.10));
        float waveA=sin(p.x*.68+p.y*2.8+wind*1.1+breeze*2.3);
        float waveB=sin(p.x*2.25-p.y*1.75-wind*.72+breeze*1.8);
        float waveC=sin(p.x*4.1+p.y*5.9+wind*1.23+breeze*3.2);
        vec3 normal=normalize(vec3(.062*waveB+.021*waveC,1.,.048*waveA+.027*waveC));
        vec3 toEye=normalize(cameraPosition-vWorld);
        vec3 reflected=reflect(-toEye,normal);
        float fresnel=.035+.75*pow(clamp(1.-dot(toEye,normal),0.,1.),4.2);
        float coast=max(0.,bank(p.x)-p.y);
        float shallow=1.-smoothstep(.10,2.6,coast);
        vec3 bed=mix(hue,mix(bankTint,edge,.29),shallow*.72);
        float bottomGrain=noise(p*6.2+vec2(waveC*.26,waveA*.16));
        bed*=.87+breeze*.22+shallow*(bottomGrain-.4)*.22;
        float castX=p.x+reflected.x*(p.y+19.)/max(.28,-reflected.z);
        float treeLine=.14+.026*sin(castX*.94)+.048*sin(castX*.41)+.038*noise(vec2(castX*.46,3.));
        float skyMask=smoothstep(treeLine-.047,treeLine+.056,reflected.y);
        vec3 skyColor=mix(haze,blueSky,smoothstep(.06,.65,reflected.y));
        vec3 reflection=mix(treeTint*.69,skyColor,skyMask);
        vec3 col=mix(bed,reflection,fresnel);
        float glint=max(0.,dot(normal,normalize(toEye+normalize(vec3(-.57,.30,-.80)))));
        float sunlightMask=(1.-smoothstep(.2,1.,abs(p.x*.075+.22))) * (.42+breeze*.55);
        col+=pow(glint,96.)*sunlight*sunlightMask*.79;
        float smallWave=smoothstep(.76,.972,.72*waveA+.28*waveC);
        col=mix(col,edge,smallWave*(.039+breeze*.073));
        float wetEdge=1.-smoothstep(.008,.095,abs(coast-.11-.04*waveA));
        col=mix(col,edge,wetEdge*.57);
        float fog=smoothstep(12.,44.,distance(cameraPosition,vWorld));
        col=mix(col,haze,fog*.37);
        gl_FragColor=vec4(col,1.);
        #include <tonemapping_fragment>
        #include <colorspace_fragment>
      }`,
  });
  const plane = new T.Mesh(new T.PlaneGeometry(112, 72), surface);
  plane.rotation.x = -pi / 2;
  plane.position.set(0, -.018, -32.8);
  parent.add(plane);
  return surface;
}

function shoreline(x: number) { return .31 * Math.sin(x * .42) + .14 * Math.sin(x * 1.31); }

function shore(parent: T.Scene, look: Look, index: number) {
  const vertices: number[] = [];
  const colors: number[] = [];
  const uv: number[] = [];
  const triangles: number[] = [];
  const count = 76;
  const rows = [0, .36, .94, 2.3, 4.7, 10.4];
  for (let i = 0; i < count; i++) {
    const x = -27 + i * .74;
    const front = shoreline(x);
    for (let j = 0; j < rows.length; j++) {
      const y = [-.044, .044, .101, .167, .204, .232][j] + (j ? .035 * Math.sin(i * .49) : 0);
      vertices.push(x, y, front + rows[j]);
      uv.push(x * .19, (front + rows[j]) * .22);
      const tint = new T.Color(look.bank).lerp(new T.Color(look.land), (j / (rows.length - 1)) ** .82);
      tint.multiplyScalar(.93 + .11 * Math.sin(i * 1.91 + j));
      colors.push(tint.r, tint.g, tint.b);
      if (i === count - 1 || j === rows.length - 1) continue;
      const a = i * rows.length + j;
      const b = a + rows.length;
      triangles.push(a, a + 1, b + 1, a, b + 1, b);
    }
  }
  const geo = new T.BufferGeometry();
  geo.setIndex(triangles);
  geo.setAttribute('position', new T.Float32BufferAttribute(vertices, 3));
  geo.setAttribute('color', new T.Float32BufferAttribute(colors, 3));
  geo.setAttribute('uv', new T.Float32BufferAttribute(uv, 2));
  geo.computeVertexNormals();
  const land = new T.Mesh(geo, new T.MeshStandardMaterial({
    vertexColors: true, roughness: 1, map: index === 0 ? pondTexture() : null,
  }));
  land.receiveShadow = true;
  parent.add(land);

  const noise = seeded(1008 + index * 94);
  const rocks = new T.InstancedMesh(unitPebble, material(index === 2 ? 0xc09b74 : 0x8e8c75), 80);
  const grass = new T.InstancedMesh(unitCone, material(look.leaves[0]), 140);
  const t = new T.Object3D();
  for (let i = 0; i < 140; i++) {
    const x = -17.6 + noise() * 35.2;
    const shoreZ = shoreline(x);
    const z = shoreZ + .23 + noise() * 4.3;
    const radius = .045 + noise() * .16;
    t.position.set(x, .080 + (z - shoreZ) * .029, z);
    t.scale.set(radius * 1.3, radius * .53, radius);
    t.rotation.set(noise(), noise() * 5, noise() * .3);
    t.updateMatrix();
    if (i < 80) rocks.setMatrixAt(i, t.matrix);
    t.position.set(x + .16, .13 + (z - shoreZ) * .035, z + .24);
    t.scale.set(.024, .18 + noise() * .38, .034);
    t.rotation.set(.3 + noise() * .5, noise() * 5, .09 + noise() * .25);
    t.updateMatrix();
    grass.setMatrixAt(i, t.matrix);
  }
  if (index !== 0 && index !== 2) parent.add(grass);
  parent.add(rocks);
}

let bankGrain: T.DataTexture | undefined;

function pondTexture() {
  if (bankGrain) return bankGrain;
  const size = 32;
  const seed = seeded(739);
  const pixels = new Uint8Array(size * size * 4);
  for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
    const index = (y * size + x) * 4;
    const grain = Math.min(255, Math.round(229 + seed() * 23 + 7 * Math.sin(x * 2.3 + Math.sin(y * 1.4))));
    pixels[index] = grain;
    pixels[index + 1] = Math.min(255, grain + 3);
    pixels[index + 2] = grain - 6;
    pixels[index + 3] = 255;
  }
  bankGrain = new T.DataTexture(pixels, size, size);
  bankGrain.colorSpace = T.SRGBColorSpace;
  bankGrain.wrapS = bankGrain.wrapT = T.RepeatWrapping;
  bankGrain.magFilter = T.LinearFilter;
  bankGrain.minFilter = T.LinearMipmapLinearFilter;
  bankGrain.generateMipmaps = true;
  bankGrain.needsUpdate = true;
  return bankGrain;
}

function contour(parent: T.Group, z: number, heights: number, palette: Color, seed: number) {
  const position: number[] = [];
  const tint: number[] = [];
  const faces: number[] = [];
  const width = 107;
  const columns = 91;
  const rows = 5;
  const green = new T.Color(palette);
  const random = seeded(seed);
  for (let column = 0; column < columns; column++) {
    const x = -width * .5 + column * width / (columns - 1);
    const crest = heights * (.60 + .21 * Math.sin(x * .13 + seed) + .12 * Math.sin(x * .27 + 2) + .07 * Math.sin(x * .55 + seed * 4));
    for (let row = 0; row < rows; row++) {
      const ridge = [0, .45, .84, 1, .68][row];
      const dx = row * .48 * Math.sin(x * .23);
      const dz = [.68, .31, .04, -.19, -.5][row] * 17;
      position.push(x + dx, -.19 + crest * ridge, z + dz + 1.15 * Math.sin(x * .012 + row * .9));
      const shade = green.clone().multiplyScalar(.78 + row * .071 + .09 * random());
      tint.push(shade.r, shade.g, shade.b);
      if (column === columns - 1 || row === rows - 1) continue;
      const a = column * rows + row;
      const b = a + rows;
      faces.push(a, b, b + 1, a, b + 1, a + 1);
    }
  }
  const hill = new T.BufferGeometry();
  hill.setIndex(faces);
  hill.setAttribute('position', new T.Float32BufferAttribute(position, 3));
  hill.setAttribute('color', new T.Float32BufferAttribute(tint, 3));
  hill.computeVertexNormals();
  form(parent, hill, new T.MeshStandardMaterial({vertexColors: true, roughness: 1, side: T.DoubleSide}), [0, 0, 0]);
}

function plankDock(parent: T.Group) {
  const dock = group(parent, [-2.16, .0, .24]);
  const wood: Color[] = [0xc69d64, 0xb58b58, 0xcda871, 0xb9905b];
  for (let board = 0; board < 13; board++)
    box(dock, wood[board % wood.length], [Math.sin(board * 3.4) * .025, .233, (board - 6) * .237],
      [1.82 + Math.sin(board * .9) * .06, .095, .22]);
  for (const side of [-1, 1]) {
    box(dock, 0x806047, [side * .71, .142, -.04], [.10, .136, 3.14]);
    for (const z of [-1.51, -.22, 1.26]) {
      pole(dock, 0x806047, [side * .77, -.32, z], [side * .77, .46, z], .052);
      box(dock, 0xd0ac72, [side * .77, .462, z], [.117, .049, .115]);
    }
    for (let z = -4; z <= 4; z += 2)
      box(dock, 0x785943, [side * .68, .284, z * .24], [.023, .009, .023]);
  }
  pole(dock, 0xab8d60, [.77, .38, -1.45], [.77, .30, -.26], .014);
  pole(dock, 0xab8d60, [.77, .33, -.28], [.77, .39, 1.23], .013);
}

function pondPavilion(parent: T.Group) {
  const pavilion = group(parent, [6.25, 0, -14.10]);
  pavilion.rotation.y = -.11;
  for (const x of [-1.34, 1.34]) for (const z of [-1.04, 1.04])
    pole(pavilion, 0x805b3c, [x, -.28, z], [x, 1.91, z], .070);
  box(pavilion, 0xa77e52, [0, .39, 0], [3.01, .11, 2.28]);
  box(pavilion, 0x825d3d, [0, 1.65, -.92], [2.72, .15, .17]);
  box(pavilion, 0xa47d51, [0, 1.0, -1.01], [2.62, 1.17, .091]);
  for (const side of [-1, 1]) {
    for (let board = 0; board < 8; board++) {
      const roof = box(pavilion, board % 3 === 0 ? 0xa36a47 : 0x865d46,
        [side * .82, 1.98, (board - 3.5) * .34], [1.83, .090, .33]);
      roof.rotation.z = -side * .36;
    }
    const fascia = box(pavilion, 0xbf8a57, [side * .78, 1.978, 1.333], [1.78, .108, .096]);
    fascia.rotation.z = -side * .36;
    box(pavilion, 0x6e4d36, [side * 1.26, .82, .03], [.11, .086, 2.2]);
  }
  box(pavilion, 0x7c5940, [0, 2.337, 0], [.15, .12, 2.69]);
  for (let tread = 0; tread < 4; tread++)
    box(pavilion, 0xb08b60, [0, .38 - tread * .08, 1.21 + tread * .18], [.79, .076, .29]);
  box(pavilion, 0xb09871, [-.61, .60, -.35], [1.01, .087, .35]);
}

function pondPlants(pond: T.Group, scene: T.Scene, look: Look) {
  const random = seeded(4027);
  const stem = new T.InstancedMesh(unitCylinder, material(0x8c9a65), 154);
  const leaf = new T.InstancedMesh(unitLeaf, material(0xffefcb), 340);
  const pose = new T.Object3D();
  const color = new T.Color();
  let stemCount = 0;
  let leaves = 0;
  const clumps = [[-9.15, 1.23, 2.86], [-7.5, -.19, 1.65], [-4.8, .53, 1.28], [10.6, 1.30, 2.12],
    [12.80, 3.07, 3.2], [3.88, -16.90, 1.8], [-5.69, -16.68, 1.8], [-11.8, -17.9, 2.2]];
  for (let i = 0; i < clumps.length; i++) {
    const [cx, cz, baseHeight] = clumps[i];
    for (let j = 0; j < 11; j++) {
      const angle = random() * 6.28;
      const radius = random() * .49;
      const x = cx + Math.cos(angle) * radius;
      const z = cz + Math.sin(angle) * radius;
      const h = baseHeight * (.51 + random() * .72);
      const y = z > -2 ? .13 : .05;
      pose.position.set(x, y + h * .48, z);
      pose.scale.set(.026 + .013 * random(), h, .034);
      pose.rotation.set(Math.sin(angle) * .12, angle, Math.cos(angle) * .16);
      pose.updateMatrix();
      stem.setMatrixAt(stemCount++, pose.matrix);
      for (let tuft = 0; tuft < 3; tuft++) {
        const side = tuft % 2 ? -1 : 1;
        pose.position.set(x + side * .14, y + h * (.6 + tuft * .151), z + .09 * side);
        pose.scale.set(.20 + random() * .16, .036 + random() * .024, .072 + random() * .044);
        pose.rotation.set(.05, angle + tuft * .9, side * (.28 + random() * .68));
        pose.updateMatrix();
        leaf.setMatrixAt(leaves, pose.matrix);
        color.set(look.leaves[(j + tuft) % look.leaves.length]).multiplyScalar(.89 + random() * .19);
        leaf.setColorAt(leaves++, color);
      }
    }
  }
  stem.count = stemCount;
  leaf.count = leaves;
  scene.add(stem, leaf);

  const bladeGeo = new T.BufferGeometry();
  bladeGeo.setAttribute('position', new T.Float32BufferAttribute([
    -.054, 0, 0, .054, 0, 0, -.026, .47, .082, .026, .47, .082, 0, .79, .216,
  ], 3));
  bladeGeo.setIndex([0, 1, 3, 0, 3, 2, 2, 3, 4]);
  bladeGeo.computeVertexNormals();
  const grassPaint = new T.MeshStandardMaterial({color: 0xffedc2, side: T.DoubleSide, roughness: 1});
  const grassField = new T.InstancedMesh(bladeGeo, grassPaint, 390);
  let bladeCount = 0;
  for (let cluster = 0; cluster < 130; cluster++) {
    const x = -16 + random() * 32;
    const zone = random();
    const z = shoreline(x) + (zone < .68 ? .12 + random() * .68 : .9 + random() * 3.6);
    if (x > -3.2 && x < -.9 && z < 2.03) continue;
    for (let j = 0; j < 3; j++) {
      const h = (.12 + random() * .42) * (zone < .66 ? 1.15 : .78);
      pose.position.set(x + random() * .12, .09 + (z - shoreline(x)) * .028, z + random() * .16);
      pose.rotation.set((random() - .48) * .43, random() * 6.28, (random() - .5) * .55);
      pose.scale.set(.67 + random() * .43, h, .60 + random() * .45);
      pose.updateMatrix();
      grassField.setMatrixAt(bladeCount, pose.matrix);
      grassField.setColorAt(bladeCount++, color.set(look.leaves[(j + cluster) % look.leaves.length]).multiplyScalar(.97 + random() * .16));
    }
  }
  grassField.count = bladeCount;
  scene.add(grassField);

  const padForm = new T.CircleGeometry(1, 18, .32, (Math.PI * 2) - .66).rotateX(-Math.PI / 2);
  const pads = new T.InstancedMesh(padForm, material(0xffedce), 47);
  const padPlaces = [[3.54, -.64], [6.71, -1.39], [-4.65, -.47], [7.14, -8.9], [-5.73, -7.23]];
  for (let pad = 0; pad < 47; pad++) {
    const [ax, az] = padPlaces[pad % padPlaces.length];
    const x = ax + (random() - .5) * 2.4;
    const z = az + (random() - .5) * 1.2;
    const radius = .09 + random() * .151;
    pose.position.set(x, -.002 + pad * .00012, z);
    pose.rotation.set(0, random() * 6.28, 0);
    pose.scale.set(radius * 1.36, 1, radius);
    pose.updateMatrix();
    pads.setMatrixAt(pad, pose.matrix);
    pads.setColorAt(pad, color.set([0x5f8844, 0x7eaa50, 0x4e824b, 0x739255][pad % 4]));
    if (pad % 8 !== 2) continue;
    const bloom = group(pond, [x + .045, .01, z]);
    pole(bloom, 0x618d54, [0, -.026, 0], [0, .104, 0], .009);
    for (let petal = 0; petal < 5; petal++) {
      const angle = petal * Math.PI * .4;
      const part = ball(bloom, petal % 2 ? 0xf5bbac : 0xf5d6bd, [Math.cos(angle) * .038, .105, Math.sin(angle) * .038], [.052, .021, .028]);
      part.rotation.set(0, -angle, -.29);
    }
    ball(bloom, 0xe8ae52, [0, .121, 0], [.023, .016, .024]);
  }
  scene.add(pads);
}

function buildPond(parent: T.Group, scene: T.Scene, look: Look) {
  contour(parent, -49, 9.17, 0x859b91, 18);
  contour(parent, -37, 6.37, 0x79967e, 35);
  contour(parent, -26, 3.62, 0x6d946b, 77);
  box(parent, look.land, [0, -.26, -19.25], [53, .56, 5.4]);
  const random = seeded(959);
  for (let tree = 0; tree < 27; tree++) {
    const x = -22.3 + tree * 1.66 + random() * .61;
    if (x > 3.7 && x < 8.2) continue;
    const z = -18.55 - random() * 3.39;
    grove(parent, look, tree % 3 ? 'trees' : 'bamboo', [x, .07, z], .64 + random() * .78, random() * 5.5);
  }
  pondPavilion(parent);
  plankDock(parent);
  pondPlants(parent, scene, look);
  grove(parent, look, 'trees', [-9.57, .17, 1.45], 1.25, .87);
  grove(parent, look, 'trees', [10.72, .21, 2.72], 1.13, 4.08);
  rock(parent, 0x85866f, [-6.21, .109, shoreline(-6.21) + .148], [.37, .246, .161], 1.83);
  rock(parent, 0xa09b7d, [5.68, .067, shoreline(5.68) + .018], [.27, .171, .204], 2.03);
}

function backdrop(parent: T.Group, look: Look, index: number) {
  const rand = seeded(4403 + index * 315);
  for (let i = -8; i <= 8; i++) {
    const x = i * 4.8;
    const radius = 4.6 + rand() * 3.5;
    const height = index === 2 ? .8 + rand() * 2.5 : 2 + rand() * (index === 5 ? 6.35 : 4.3);
    rock(parent, look.ridge, [x, -.25, -21 - rand() * 5], [radius, height, 4.7 + rand() * 3], rand() * 3);
    box(parent, look.land, [x, -.32, -19.1], [4.9, .68, 4.1]);
  }
  for (let i = -12; i <= 12; i++) {
    if (index === 3 && Math.abs(i) < 5) continue;
    if (index === 2 && i % 3) continue;
    const x = i * 1.72 + rand() * .38;
    grove(parent, look, look.foliage, [x, .07, -18.95 - rand() * 1.2], .63 + rand() * .53, rand() * 6.2);
  }
  if (index === 0 || index === 1 || index === 4) {
    cabin(parent, [index === 4 ? 8 : 4.6, -.031, -17.1], 2.55, 1.37, index === 4 ? 0xc29a66 : 0xbbad80, 0x776b52);
    const dock = group(parent, [index === 4 ? 6 : 5, .035, -15.4]);
    for (let board = 0; board < 8; board++) {
      box(dock, board % 2 ? 0x8f7558 : 0xa08964, [0, .13, board * .25], [1.04, .11, .234]);
    }
    for (const side of [-1, 1]) for (let post = 0; post < 3; post++)
      pole(dock, 0x766148, [side * .47, -.20, post * .86 - .06], [side * .47, .38, post * .86 - .06], .066);
  }
  if (index === 3) {
    box(parent, 0x8e9b92, [0, 1.1, -17.2], [26, 2.46, .85]);
    box(parent, 0xb9b5a2, [0, 2.47, -17.08], [27, .31, 1.2]);
    for (let gate = -4; gate <= 4; gate++) {
      const x = gate * 2.67;
      const outlet = box(parent, 0x56716f, [x, .69, -16.74], [1.53, 1.14, .06]);
      outlet.rotation.x = -.05;
      for (let stream = -3; stream <= 3; stream++)
        pole(parent, stream % 2 ? 0xaad0c8 : 0x7aacaa, [x + stream * .16, .98, -16.66], [x + stream * .17, .011, -15.48], .061);
      box(parent, 0xc3bca7, [x + 1.34, 1.31, -16.61], [.23, 2.55, .4]);
      pole(parent, 0x79796e, [x, 2.56, -16.54], [x, 2.98, -16.54], .028);
    }
    pole(parent, 0x79796e, [-12.03, 2.97, -16.54], [12.03, 2.97, -16.54], .035);
  }
  if (index === 5) {
    rock(parent, 0x8d8a80, [-5.5, -.04, -14.15], [2.95, 1.47, 2.2], 4.3);
    grove(parent, look, 'pine', [-6.02, 1.10, -14.20], .81, 1.7);
    rock(parent, 0x83898c, [11.9, -.19, -17.12], [3.6, 2.18, 2.55], 2.18);
  }

  const nearPositions: Point[] = [[-9.2, .20, 1.05], [-7.4, .15, -.04], [10.6, .23, 1.52], [12.35, .22, 1.87]];
  for (let i = 0; i < nearPositions.length; i++) {
    const at = nearPositions[i];
    grove(parent, look, look.foliage, at, .91 + rand() * .64, rand() * 5);
  }
}

function shoreFisher(parent: T.Object3D, other = false) {
  const root = group(parent);
  const person = group(root);
  person.rotation.y = pi / 2;
  const torso = riderTorso(person, [.035, .97, 0]);
  torso.rotation.z = -.06;
  const face = head(person, [.131, 1.43, 0], false);
  face.rotation.y = -.17;
  const legs = [-1, 1].map(side => {
    const top = .785;
    const leg = group(person, [0, top, 0]);
    const z = side * .115;
    pole(leg, trousers, [0, 0, z], [.026, .449 - top, z], .093);
    ball(leg, trousers, [.027, .46 - top, z], [.095, .087, .084]);
    pole(leg, trousers, [.026, .45 - top, z], [-side * .036, .164 - top, z], .071);
    pole(leg, brown, [-side * .036, .233 - top, z], [-side * .036, .081 - top, z], .076);
    ball(leg, leather, [.031 - side * .036, .067 - top, z], [.141, .063, .081]);
    box(leg, 0x2e3530, [.040 - side * .036, .025 - top, z], [.229, .036, .146]);
    batchMatteColors(leg);
    return leg;
  });
  const arms = [-1, 1].map(side => ({
    side,
    upper: form(person, unitCylinder, navy, [0, 0, 0]),
    sleeveEnd: form(person, unitCylinder, cuff, [0, 0, 0]),
    lower: form(person, unitCylinder, skin, [0, 0, 0]),
    palm: ball(person, skinLight, [0, 0, 0], [.065, .052, .056]),
  }));
  const rod = group(root);
  const stem = Array.from({length: other ? 5 : 9}, () => form(rod, unitCylinder, material(0x3e5449, .54), [0, 0, 0]));
  const cork = form(rod, unitCylinder, 0xb58d55, [0, 0, 0]);
  const reel = ball(rod, material(0xaaa47b, .45, .23), [0, 0, 0], [.066, .069, .040]);
  const shoulder = new T.Vector3();
  const elbow = new T.Vector3();
  const wrist = new T.Vector3();
  const grip = new T.Vector3();
  const cuffStart = new T.Vector3();
  const cuffEnd = new T.Vector3();
  const a = new T.Vector3();
  const b = new T.Vector3();
  const tip = new T.Vector3();
  let accent: Color = navy;

  function pose(theta: number, cast: number, tug: boolean, walking: number) {
    const pull = tug ? 1 : 0;
    const swing = Math.sin(cast * pi);
    const recoil = (1 - cast) * swing;
    const breath = Math.sin(theta * 2.18);
    const stride = Math.sin(theta * 10.4) * walking;
    legs[0].rotation.z = stride * .30;
    legs[1].rotation.z = -stride * .30;
    person.position.y = Math.abs(stride) * .032;
    person.rotation.y = pi * .416 + .065 * pull - .046 * swing + .022 * Math.sin(theta * 1.16);
    torso.position.y = .97 + breath * .009 - .017 * pull;
    torso.rotation.z = -.06 + pull * .12 - swing * .072;
    face.position.y = 1.43 + breath * .012 - .018 * pull;
    face.rotation.set(.024 * breath, -.20 + .076 * swing - .088 * pull, .025 + .04 * pull);
    for (const arm of arms) {
      shoulder.set(.094, 1.124 + breath * .009 - .017 * pull, .163 * arm.side);
      elbow.set(.313 - .056 * pull - .052 * recoil, .941 + .13 * pull + .18 * swing, .222 * arm.side);
      wrist.set(.516 - .127 * pull - .20 * recoil, 1.081 + .16 * pull + .19 * swing + .007 * breath,
        arm.side === 1 ? .117 : -.016);
      cuffStart.lerpVectors(elbow, wrist, .19);
      cuffEnd.lerpVectors(elbow, wrist, .36);
      fit(arm.upper, shoulder, cuffStart, .075);
      fit(arm.sleeveEnd, cuffStart, cuffEnd, .057);
      fit(arm.lower, cuffEnd, wrist, .051);
      arm.palm.position.copy(wrist);
      if (arm.side === 1) {
        grip.copy(wrist).applyQuaternion(person.quaternion);
        grip.y += person.position.y;
      }
    }
    const lean = .93 - pull * .31 + swing * .10;
    const rise = (pull ? .97 : .70) + recoil * .33;
    const bend = pull ? .65 : .22;
    function blank(point: T.Vector3, t: number) {
      point.set(grip.x + t * .23, grip.y + t * rise - t * t * bend, grip.z - t * lean * 1.82);
    }
    a.set(grip.x - .036, grip.y - .094, grip.z + .255);
    blank(b, .13);
    fit(cork, a, b, .030);
    reel.position.set(grip.x + .061, grip.y - .077, grip.z - .096);
    for (let piece = 0; piece < stem.length; piece++) {
      const t = .10 + piece / stem.length * .90;
      blank(a, t);
      blank(b, .10 + (piece + 1) / stem.length * .90);
      fit(stem[piece], a, b, .017 * (1 - .78 * t));
    }
    tip.copy(b).add(root.position);
    return tip;
  }

  function setAccent(color: Color) {
    if (color === accent) return;
    accent = color;
    for (const arm of arms) arm.upper.material = material(color);
  }

  root.traverse(object => { if (object instanceof T.Mesh) object.castShadow = !other; });
  return {root, pose, setAccent};
}

class SurfaceSpray {
  private static readonly Count = 36;
  private readonly position = new Float32Array(SurfaceSpray.Count * 3);
  private readonly opacity = new Float32Array(SurfaceSpray.Count);
  private readonly velocity = new Float32Array(SurfaceSpray.Count * 3);
  private readonly life = new Float32Array(SurfaceSpray.Count);
  private readonly lifetime = new Float32Array(SurfaceSpray.Count);
  private readonly radius = new Float32Array(SurfaceSpray.Count);
  private readonly geometry = new T.BufferGeometry();
  private readonly rand = seeded(16187);
  private readonly shower: T.Points;
  private cursor = 0;

  constructor(parent: T.Scene) {
    this.geometry.setAttribute('position', new T.BufferAttribute(this.position, 3).setUsage(T.DynamicDrawUsage));
    this.geometry.setAttribute('fade', new T.BufferAttribute(this.opacity, 1).setUsage(T.DynamicDrawUsage));
    this.geometry.setAttribute('radius', new T.BufferAttribute(this.radius, 1).setUsage(T.DynamicDrawUsage));
    const shader = new T.ShaderMaterial({
      transparent: true,
      depthWrite: false,
      uniforms: {hue: {value: new T.Color(0xd0ecda)}},
      vertexShader: `
        attribute float fade,radius;
        varying float alpha;
        void main() {
          vec4 viewP=modelViewMatrix*vec4(position,1.);
          alpha=fade;
          gl_PointSize=clamp(radius*12./max(1.,-viewP.z),1.,12.);
          gl_Position=projectionMatrix*viewP;
        }`,
      fragmentShader: `
        uniform vec3 hue;
        varying float alpha;
        void main() {
          float soft=1.-smoothstep(.22,.5,length(gl_PointCoord-.5));
          gl_FragColor=vec4(hue,alpha*soft);
          #include <tonemapping_fragment>
          #include <colorspace_fragment>
        }`,
    });
    this.shower = new T.Points(this.geometry, shader);
    this.shower.frustumCulled = false;
    this.shower.visible = false;
    this.shower.renderOrder = 3;
    parent.add(this.shower);
  }

  burst(x: number, z: number, count: number, speed: number) {
    for (let n = 0; n < count; n++) {
      const index = this.cursor;
      this.cursor = (index + 1) % SurfaceSpray.Count;
      const at = index * 3;
      const angle = this.rand() * 2 * pi;
      const reach = speed * (.28 + this.rand() * .55);
      this.position[at] = x + Math.cos(angle) * .038;
      this.position[at + 1] = .037;
      this.position[at + 2] = z + Math.sin(angle) * .038;
      this.velocity[at] = Math.cos(angle) * reach;
      this.velocity[at + 1] = speed * (.63 + this.rand() * .68);
      this.velocity[at + 2] = Math.sin(angle) * reach;
      this.life[index] = this.lifetime[index] = .30 + this.rand() * .35;
      this.radius[index] = 1.45 + this.rand() * 2.75;
    }
    this.geometry.getAttribute('radius').needsUpdate = true;
  }

  tick(delta: number, reduced: boolean) {
    let visible = false;
    for (let index = 0; index < this.life.length; index++) {
      if (reduced) { this.life[index] = 0; continue; }
      if (this.life[index] <= 0) { this.opacity[index] = 0; continue; }
      this.life[index] = Math.max(0, this.life[index] - delta);
      const at = index * 3;
      this.position[at] += this.velocity[at] * delta;
      this.position[at + 1] += this.velocity[at + 1] * delta;
      this.position[at + 2] += this.velocity[at + 2] * delta;
      this.velocity[at + 1] -= 2.65 * delta;
      if (this.position[at + 1] < -.01) this.life[index] = 0;
      this.opacity[index] = .91 * this.life[index] / this.lifetime[index];
      visible ||= this.opacity[index] > 0;
    }
    this.shower.visible = visible;
    if (!visible) return;
    this.geometry.getAttribute('position').needsUpdate = true;
    this.geometry.getAttribute('fade').needsUpdate = true;
  }
}

function catchFlash(parent: T.Scene) {
  const flash = group(parent);
  const finish = material(0x9eb293, .52, .19);
  ball(flash, finish, [0, .025, 0], [.157, .055, .045]);
  ball(flash, 0xc4cfac, [.03, .011, 0], [.129, .027, .042]);
  for (const side of [-1, 1]) {
    const fan = ball(flash, 0x647d6b, [-.144, .027 + side * .029, 0], [.066, .021, .018]);
    fan.rotation.z = -side * .51;
  }
  flash.visible = false;
  return flash;
}

type Lake = ReturnType<typeof lakeWorld>;

function fishingRig(room: T.Scene, accent = 0xc84933, points = 12) {
  const bobber = group(room);
  ball(bobber, 0xf1ead1, [0, .115, 0], [.078, .124, .078]);
  const float = ball(bobber, accent, [0, .059, 0], [.095, .059, .095]);
  pole(bobber, 0xfadf97, [0, .097, 0], [0, .256, 0], .012);
  const tip = ball(bobber, accent, [0, .24, 0], [.023, .034, .023]);
  const positions = new Float32Array(points * 3);
  const geometry = new T.BufferGeometry();
  const attribute = new T.BufferAttribute(positions, 3).setUsage(T.DynamicDrawUsage);
  geometry.setAttribute('position', attribute);
  const line = new T.Line(geometry, new T.LineBasicMaterial({color: 0xffeed4, transparent: true, opacity: .84}));
  line.frustumCulled = false;
  room.add(line);

  function place(origin: T.Vector3, rodTip: T.Vector3, distance: number, clock: number, cast: number, bite: boolean, tug: boolean) {
    const progress = strength(distance / 100, 0, 1);
    const x = origin.x + .45 + progress * 1.05 + Math.sin(clock * 1.11) * progress * .18;
    const z = origin.z - 2.08 - progress * 7.12;
    const y = bite ? -.02 + .13 * Math.abs(Math.sin(clock * 17)) : .022 + Math.sin(clock * 3.2 + x) * .019;
    const casting = T.MathUtils.smoothstep(cast, 0, 1);
    bobber.position.set(
      T.MathUtils.lerp(rodTip.x, x, casting),
      T.MathUtils.lerp(rodTip.y, y, casting) + Math.sin(casting * pi) * 1.03,
      T.MathUtils.lerp(rodTip.z, z, casting),
    );
    bobber.rotation.x = .14 * Math.sin(clock * 2.5);
    for (let point = 0; point < points; point++) {
      const t = point / (points - 1);
      const i = point * 3;
      positions[i] = T.MathUtils.lerp(rodTip.x, bobber.position.x, t);
      positions[i + 1] = T.MathUtils.lerp(rodTip.y, bobber.position.y + .17, t) - Math.sin(t * pi) * (tug ? .036 : .22);
      positions[i + 2] = T.MathUtils.lerp(rodTip.z, bobber.position.z, t);
    }
    attribute.needsUpdate = true;
  }

  return {
    bobber,
    place,
    show(visible: boolean) { bobber.visible = line.visible = visible; },
    setAccent(color: number) { float.material = tip.material = material(color); },
  };
}

const peerAccents = [0xde624a, 0x8d68c0, 0x5f8bd1, 0xd99638, 0xbd5986, 0x32a887];
const peerPhases = ['Sẵn sàng', 'Chờ cá', 'Cá cắn', 'Đang kéo'];
const rippleGeometry = new T.RingGeometry(.90, 1, 42);

function peerNameplate(parent: T.Object3D, slot: number) {
  const canvas = document.createElement('canvas');
  canvas.width = 480;
  canvas.height = 108;
  const ink = canvas.getContext('2d');
  const texture = new T.CanvasTexture(canvas);
  texture.colorSpace = T.SRGBColorSpace;
  const tag = new T.Sprite(new T.SpriteMaterial({map: texture, transparent: true, depthWrite: false, toneMapped: false}));
  tag.scale.set(2.20, .495, 1);
  tag.position.y = 1.95 + (slot % 2) * .25;
  tag.renderOrder = 6;
  tag.visible = Boolean(ink);
  parent.add(tag);
  let signature = '';

  return (name: string, state: number, color: number) => {
    const next = name + '|' + state + '|' + color;
    if (!ink || next === signature) return;
    signature = next;
    const status = peerPhases[state] ?? peerPhases[0];
    const accent = '#' + color.toString(16).padStart(6, '0');
    ink.clearRect(0, 0, canvas.width, canvas.height);
    ink.font = 'bold 37px system-ui';
    const width = Math.max(142, Math.min(466, Math.ceil(ink.measureText(name).width) + 54));
    const x = (canvas.width - width) / 2;
    ink.fillStyle = '#163b40';
    ink.fillRect(x, 8, width, 91);
    ink.fillStyle = accent;
    ink.fillRect(x, 8, width, 4);
    ink.fillStyle = '#fffaf0';
    ink.textBaseline = 'middle';
    ink.textAlign = 'center';
    ink.fillText(name, canvas.width / 2, 42, width - 24);
    ink.font = '600 23px system-ui';
    ink.fillStyle = '#e1f5eb';
    ink.fillText(status, canvas.width / 2, 77, width - 18);
    texture.needsUpdate = true;
  };
}

function lakeVisitor(room: T.Scene, slot: number) {
  const fisher = shoreFisher(room, true);
  const rig = fishingRig(room, peerAccents[slot], 8);
  const nameplate = peerNameplate(fisher.root, slot);
  const ring = new T.Mesh(rippleGeometry, new T.MeshBasicMaterial({
    color: peerAccents[slot], transparent: true, opacity: .42, depthWrite: false,
  }));
  ring.rotation.x = -pi / 2;
  ring.renderOrder = 2;
  room.add(ring);
  return {fisher, rig, ring, nameplate, state: 0, cast: 1, distance: 45, accent: -1};
}

function lakeWorld(index: number) {
  const look = looks[index];
  const room = new T.Scene();
  sky(room, look);
  const surface = water(room, look, index);
  shore(room, look, index);
  const decoration = group(room);
  if (index === 0) buildPond(decoration, room, look);
  else backdrop(decoration, look, index);
  batchStatic(decoration);
  const fisherman = shoreFisher(room);
  const visitors = new Map<number, ReturnType<typeof lakeVisitor>>();
  const renderedSlots = new Set<number>();
  const rig = fishingRig(room);

  const rings = Array.from({length: 3}, (_, pass) => {
    const mat = new T.MeshBasicMaterial({color: 0xdaf0d2, transparent: true, opacity: .18, depthWrite: false});
    const ring = new T.Mesh(rippleGeometry, mat);
    ring.rotation.x = -pi / 2;
    ring.renderOrder = 2 + pass;
    room.add(ring);
    return ring;
  });

  const spray = new SurfaceSpray(room);
  const leap = catchFlash(room);
  return {room, surface, fisherman, visitors, renderedSlots, rig, rings, spray, leap,
    cast: 1, active: false, lastPhase: 'ready', leapAge: Infinity, nextReelSpray: 0};
}

const strength = (value: number, low: number, high: number) => Math.min(high, Math.max(low, value));

function positionAtBank(fisher: T.Object3D, bank = 95, depth = 100, dock = false, mix = 1) {
  const x = strength(-2.16 + (depth - 100) * .0055, -6.4, 6.65);
  const edge = shoreline(x);
  const z = edge + strength(bank, 66, 195) * .0087;
  const onDock = dock && Math.abs(x + 2.16) < .824 && z > -1.25 && z < 1.59;
  const y = onDock ? .280 : .12 + (z - edge) * .024;
  const distance = Math.hypot(x - fisher.position.x, z - fisher.position.z) * mix;
  if (mix >= 1) {
    fisher.position.set(x, y, z);
    return distance;
  }
  fisher.position.set(
    T.MathUtils.lerp(fisher.position.x, x, mix),
    T.MathUtils.lerp(fisher.position.y, y, mix),
    T.MathUtils.lerp(fisher.position.z, z, mix),
  );
  return distance;
}

export class Scene {
  private readonly renderer?: T.WebGLRenderer;
  private readonly camera = new T.PerspectiveCamera(40, 1, .075, 122);
  private readonly lakes = new Map<number, Lake>();
  private street?: ReturnType<typeof streetWorld>;
  private view: WorldView = 'lobby';
  private location = 0;
  private time = 0;
  private width = 0;
  private height = 0;
  private ratio = 0;
  private parked = 0;
  private lost = false;

  constructor(private readonly canvas: HTMLCanvasElement) {
    try {
      this.renderer = new T.WebGLRenderer({canvas, antialias: true, alpha: false, powerPreference: 'low-power'});
      this.renderer.outputColorSpace = T.SRGBColorSpace;
      this.renderer.toneMapping = T.ACESFilmicToneMapping;
      this.renderer.toneMappingExposure = 1.13;
      this.renderer.shadowMap.enabled = true;
      this.renderer.shadowMap.type = T.PCFShadowMap;
      canvas.addEventListener('webglcontextlost', event => {
        event.preventDefault();
        this.lost = true;
        canvas.style.visibility = 'hidden';
      });
      canvas.addEventListener('webglcontextrestored', () => {
        this.lost = false;
        canvas.style.removeProperty('visibility');
      });
    } catch {
      canvas.style.visibility = 'hidden';
    }
  }

  setView(view: WorldView, map: number) {
    const location = Number.isFinite(map) ? strength(Math.round(map), 0, looks.length - 1) : 0;
    if (view !== this.view || location !== this.location) this.parked = 0;
    this.view = view;
    this.location = location;
  }

  update(delta: number, state: Frame) {
    if (!this.renderer || this.lost) return;
    const width = this.canvas.clientWidth;
    const height = this.canvas.clientHeight;
    if (width < 2 || height < 2) return;

    const ratio = Math.min(window.devicePixelRatio || 1, 1.5);
    if (width !== this.width || height !== this.height || ratio !== this.ratio) {
      this.width = width;
      this.height = height;
      this.ratio = ratio;
      this.renderer.setPixelRatio(ratio);
      this.renderer.setSize(width, height, false);
      this.camera.aspect = width / height;
    }

    const step = Number.isFinite(delta) ? strength(delta, 0, .07) : 0;
    if (!state.reducedMotion) this.time += step;
    const world = this.view === 'lobby' ? this.drawStreet(step, state.reducedMotion) : this.drawLake(step, state);
    this.camera.updateProjectionMatrix();
    this.renderer.render(world, this.camera);
  }

  private drawStreet(delta: number, reduced: boolean) {
    this.street ??= streetWorld();
    const {room, trike, wheels, dashes, animateCloth, helmet} = this.street;
    const wide = this.camera.aspect > 1.35;
    this.camera.fov = wide ? 39 : 50;
    this.camera.position.set(5.15, 3.15, wide ? 10.25 : 13.1);
    this.camera.lookAt(wide ? .74 : 1.36, wide ? 1.12 : 1.34, 0);
    this.parked = Math.min(2.5, this.parked + delta);
    const clock = reduced ? 0 : this.time;
    const approach = reduced ? 0 : (1 - T.MathUtils.smoothstep(this.parked, 0, 2.5)) * 1.63;
    trike.position.x = 2.14 - approach + Math.sin(clock * .95) * .054;
    trike.position.y = reduced ? 0 : Math.sin(clock * 7.0) * .013;
    trike.rotation.z = Math.sin(clock * 5.8) * .007;
    helmet.rotation.y = -.24 + Math.sin(clock * .8) * .075;
    for (const wheel of wheels) wheel.rotation.z = -clock * 3.15;
    const travel = clock * 1.65 % 3.05;
    for (let i = 0; i < dashes.length; i++) dashes[i].position.x = (i - 12) * 3.05 - travel;
    animateCloth(clock);
    return room;
  }

  private drawLake(delta: number, state: Frame) {
    let lake = this.lakes.get(this.location);
    if (!lake) {
      lake = lakeWorld(this.location);
      this.lakes.set(this.location, lake);
    }

    const clock = state.reducedMotion ? 0 : this.time;
    lake.surface.uniforms.time.value = clock;

    const dock = this.location === 0;
    const movement = positionAtBank(lake.fisherman.root, state.bank, state.depth, dock);
    const phase = state.phase.toLowerCase();
    const active = state.distance !== null && phase !== 'won' && phase !== 'lost';
    const priorCast = active && !lake.active ? 0 : lake.cast;
    if (active) lake.cast = state.reducedMotion ? 1 : Math.min(1, priorCast + delta * 1.18);
    lake.active = active;
    const bite = /strike|bite|cắn/.test(phase);
    const tug = state.hold || /pull|tug/.test(phase);
    const stride = !active && !state.reducedMotion ? strength(movement / Math.max(delta, .016), 0, 1) : 0;
    const tip = lake.fisherman.pose(clock, active ? lake.cast : 1, tug, stride);
    const transition = phase !== lake.lastPhase;
    const bobber = lake.rig.bobber;
    lake.rig.show(active);

    if (active) {
      const distance = state.distance ?? 100;
      lake.rig.place(lake.fisherman.root.position, tip, distance, clock, lake.cast, bite, tug);
      if (!state.reducedMotion) {
        const {x, z} = bobber.position;
        if (priorCast < .99 && lake.cast >= .99) lake.spray.burst(x, z, 15, .94);
        if (transition && bite) lake.spray.burst(x, z, 22, 1.23);
        if (tug && clock >= lake.nextReelSpray) {
          lake.spray.burst(x, z, 5, .55 + (1 - strength(distance / 100, 0, 1)) * .49);
          lake.nextReelSpray = clock + .24;
        }
      }
    }

    if (transition && phase === 'won' && !state.reducedMotion) {
      lake.leap.position.copy(bobber.position);
      lake.leapAge = 0;
      lake.spray.burst(bobber.position.x, bobber.position.z, 28, 1.38);
    }
    lake.leapAge += delta;
    lake.leap.visible = !state.reducedMotion && lake.leapAge < .64;
    if (lake.leap.visible) {
      const jump = lake.leapAge / .64;
      lake.leap.position.y = .03 + Math.sin(jump * pi) * .57;
      lake.leap.position.x -= delta * .31;
      lake.leap.position.z += delta * .69;
      lake.leap.rotation.set(jump * 1.2, -.74 + jump * 1.23, -.44 + jump * 1.18);
    }
    lake.spray.tick(delta, state.reducedMotion);
    lake.lastPhase = phase;

    lake.rings.forEach((ring, i) => {
      ring.visible = active && lake!.cast >= .98;
      if (!ring.visible) return;
      const spread = (clock * (bite ? 1.25 : tug ? .83 : .55) + i / 3) % 1;
      ring.position.set(bobber.position.x, .005 + i * .001, bobber.position.z - (tug ? i * .11 : 0));
      const radius = .12 + spread * (bite ? .78 : .47);
      ring.scale.set(radius * (tug ? .79 : 1), radius * (tug ? 1.28 : 1), radius);
      ring.material.opacity = (1 - spread) * (bite ? .74 : .46);
    });

    lake.renderedSlots.clear();
    const peerMix = state.reducedMotion ? 1 : 1 - Math.exp(-14 * delta);
    let minX = lake.fisherman.root.position.x;
    let maxX = minX;
    for (const peer of state.peers ?? []) {
      if (!Number.isInteger(peer.slot) || peer.slot < 0 || peer.slot >= 5) continue;
      let visitor = lake.visitors.get(peer.slot);
      const arrived = !visitor?.fisher.root.visible;
      if (!visitor) {
        visitor = lakeVisitor(lake.room, peer.slot);
        lake.visitors.set(peer.slot, visitor);
      }
      lake.renderedSlots.add(peer.slot);
      const root = visitor.fisher.root;
      root.visible = true;
      const peerMovement = positionAtBank(root, peer.bank, peer.depth, dock, arrived ? 1 : peerMix);
      minX = Math.min(minX, root.position.x);
      maxX = Math.max(maxX, root.position.x);
      const accent = peerAccents[peer.avatar ?? peer.slot] ?? peerAccents[peer.slot];
      if (accent !== visitor.accent) {
        visitor.accent = accent;
        visitor.fisher.setAccent(accent);
        visitor.rig.setAccent(accent);
        visitor.ring.material.color.set(accent);
      }
      visitor.nameplate(peer.name ?? ('Người chơi ' + (peer.slot + 1)), peer.state, accent);
      const fishing = peer.state > 0;
      const biting = peer.state === 2;
      const reeling = peer.state >= 3;
      if (arrived || state.reducedMotion || !fishing) visitor.cast = 1;
      else if (visitor.state === 0) visitor.cast = 0;
      else visitor.cast = Math.min(1, visitor.cast + delta * 1.18);
      const distance = peer.cast ?? 45;
      visitor.distance = arrived || visitor.state === 0 ? distance : T.MathUtils.lerp(visitor.distance, distance, peerMix);
      visitor.state = peer.state;
      const walking = !fishing && !state.reducedMotion && !arrived ? strength(peerMovement / Math.max(delta, .016), 0, 1) : 0;
      const peerTip = visitor.fisher.pose(clock + peer.slot * .16, visitor.cast, biting || reeling, walking);
      visitor.rig.show(fishing);
      if (fishing) visitor.rig.place(root.position, peerTip, visitor.distance, clock, visitor.cast, biting, reeling);
      visitor.ring.visible = fishing && visitor.cast >= .98;
      if (visitor.ring.visible) {
        const point = visitor.rig.bobber.position;
        const spread = (clock * (biting ? 1.18 : .48) + peer.slot * .18) % 1;
        const radius = .15 + spread * (biting ? .65 : .40);
        visitor.ring.position.set(point.x, .006, point.z);
        visitor.ring.scale.setScalar(radius);
        visitor.ring.material.opacity = (1 - spread) * (biting ? .82 : .58);
      }
    }
    for (const [slot, visitor] of lake.visitors) {
      if (lake.renderedSlots.has(slot)) continue;
      visitor.fisher.root.visible = false;
      visitor.rig.show(false);
      visitor.ring.visible = false;
    }

    const aspect = this.camera.aspect;
    if (aspect < 1.05) {
      const shift = (minX + maxX) / 2 + 2.16;
      const range = (maxX - minX) * Math.max(1, .55 / aspect);
      this.camera.fov = 55;
      this.camera.position.set(1.45 + shift, 4.3, 11.9 + range * .71);
      this.camera.lookAt(-3.05 + shift, .60, -4.6);
    } else {
      const wide = aspect > 1.35;
      this.camera.fov = wide ? 45 : 54;
      this.camera.position.set(4.31, wide ? 3.05 : 3.7, wide ? 8.6 : 10.3);
      this.camera.lookAt(wide ? 0 : -.53, .52, -4.6);
    }
    return lake.room;
  }
}
