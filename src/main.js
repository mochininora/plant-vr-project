"use strict";

const canvas = document.querySelector("#game-canvas");
const gl = canvas.getContext("webgl", {
  antialias: true,
  alpha: false,
  xrCompatible: true,
});

const ui = {
  score: document.querySelector("#score"),
  time: document.querySelector("#time"),
  streak: document.querySelector("#streak"),
  menu: document.querySelector("#menu"),
  message: document.querySelector("#message"),
  desktopStart: document.querySelector("#desktop-start"),
  vrStart: document.querySelector("#vr-start"),
  reticle: document.querySelector("#reticle"),
};

if (!gl) {
  ui.message.textContent =
    "This browser could not start WebGL. Try a recent browser with graphics acceleration enabled.";
  ui.desktopStart.disabled = true;
  ui.vrStart.disabled = true;
  throw new Error("WebGL is not available.");
}

const GAME_LENGTH = 45;
const MAX_TARGETS = 11;
const TARGET_LIFE = 8.5;
const TARGET_COLORS = [
  [0.2, 0.9, 1.0],
  [1.0, 0.74, 0.25],
  [0.65, 0.98, 0.36],
  [1.0, 0.42, 0.58],
  [0.58, 0.55, 1.0],
];

const state = {
  mode: "desktop",
  playing: false,
  score: 0,
  streak: 0,
  timeLeft: GAME_LENGTH,
  nextTargetAt: 0,
  targets: [],
  bursts: [],
  controllerRays: [],
  lastHitAt: -100,
  lastFrameAt: 0,
  desktopRay: {
    origin: [0, 0, 0],
    direction: [0, 0, -1],
  },
};

let xrSession = null;
let xrReferenceSpace = null;
let desktopFrameHandle = 0;

const shader = createProgram(
  `
    attribute vec3 aPosition;
    attribute vec3 aNormal;

    uniform mat4 uMvp;
    uniform mat4 uModel;

    varying vec3 vNormal;
    varying vec3 vWorld;

    void main() {
      vec4 world = uModel * vec4(aPosition, 1.0);
      vWorld = world.xyz;
      vNormal = mat3(uModel) * aNormal;
      gl_Position = uMvp * vec4(aPosition, 1.0);
    }
  `,
  `
    precision mediump float;

    uniform vec3 uColor;
    uniform float uGlow;

    varying vec3 vNormal;
    varying vec3 vWorld;

    void main() {
      vec3 normal = normalize(vNormal);
      vec3 light = normalize(vec3(-0.35, 0.9, 0.45));
      float diffuse = max(dot(normal, light), 0.0);
      float heightGlow = smoothstep(-0.2, 2.7, vWorld.y) * 0.18;
      vec3 color = uColor * (0.28 + diffuse * 0.74 + heightGlow + uGlow);
      gl_FragColor = vec4(color, 1.0);
    }
  `
);

const locations = {
  aPosition: gl.getAttribLocation(shader, "aPosition"),
  aNormal: gl.getAttribLocation(shader, "aNormal"),
  uMvp: gl.getUniformLocation(shader, "uMvp"),
  uModel: gl.getUniformLocation(shader, "uModel"),
  uColor: gl.getUniformLocation(shader, "uColor"),
  uGlow: gl.getUniformLocation(shader, "uGlow"),
};

const cube = createCubeMesh();
const buffers = {
  vertex: gl.createBuffer(),
  index: gl.createBuffer(),
};

gl.bindBuffer(gl.ARRAY_BUFFER, buffers.vertex);
gl.bufferData(gl.ARRAY_BUFFER, cube.vertices, gl.STATIC_DRAW);
gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, buffers.index);
gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, cube.indices, gl.STATIC_DRAW);

gl.useProgram(shader);
gl.enableVertexAttribArray(locations.aPosition);
gl.enableVertexAttribArray(locations.aNormal);
gl.vertexAttribPointer(locations.aPosition, 3, gl.FLOAT, false, 24, 0);
gl.vertexAttribPointer(locations.aNormal, 3, gl.FLOAT, false, 24, 12);
gl.enable(gl.DEPTH_TEST);
gl.enable(gl.CULL_FACE);

const matrices = {
  projection: mat4(),
  view: mat4(),
  viewProjection: mat4(),
  inverseViewProjection: mat4(),
  model: mat4(),
  mvp: mat4(),
};

const desktopCamera = {
  eye: [0, 1.75, 4.25],
  target: [0, 1.25, -2.4],
  up: [0, 1, 0],
};

checkVrSupport();
resizeCanvas();
window.addEventListener("resize", resizeCanvas);
canvas.addEventListener("pointermove", updateDesktopRay);
canvas.addEventListener("pointerdown", shootDesktop);
ui.desktopStart.addEventListener("click", () => startGame("desktop"));
ui.vrStart.addEventListener("click", enterVr);

state.desktopRay = rayFromPointer(canvas.width * 0.5, canvas.height * 0.5);
desktopFrameHandle = requestAnimationFrame(onDesktopFrame);

async function checkVrSupport() {
  if (!("xr" in navigator)) {
    ui.vrStart.disabled = true;
    ui.vrStart.textContent = "VR unavailable";
    return;
  }

  try {
    const supported = await navigator.xr.isSessionSupported("immersive-vr");
    ui.vrStart.disabled = !supported;
    ui.vrStart.textContent = supported ? "Enter VR" : "VR unavailable";
  } catch {
    ui.vrStart.disabled = true;
    ui.vrStart.textContent = "VR unavailable";
  }
}

function startGame(mode) {
  state.mode = mode;
  state.playing = true;
  state.score = 0;
  state.streak = 0;
  state.timeLeft = GAME_LENGTH;
  state.nextTargetAt = 0;
  state.targets.length = 0;
  state.bursts.length = 0;
  state.controllerRays.length = 0;
  state.lastHitAt = -100;
  state.lastFrameAt = performance.now() * 0.001;
  ui.menu.classList.add("hidden");
  ui.reticle.hidden = mode === "vr";
  updateHud();

  for (let i = 0; i < 5; i += 1) {
    spawnTarget(i * 0.12);
  }
}

async function enterVr() {
  if (!navigator.xr || xrSession) {
    return;
  }

  try {
    const session = await navigator.xr.requestSession("immersive-vr", {
      optionalFeatures: ["local-floor", "bounded-floor"],
    });

    xrSession = session;
    await gl.makeXRCompatible();
    session.updateRenderState({
      baseLayer: new XRWebGLLayer(session, gl),
    });

    try {
      xrReferenceSpace = await session.requestReferenceSpace("local-floor");
    } catch {
      xrReferenceSpace = await session.requestReferenceSpace("local");
    }

    session.addEventListener("selectstart", onVrSelect);
    session.addEventListener("end", onVrEnd);
    cancelAnimationFrame(desktopFrameHandle);
    startGame("vr");
    session.requestAnimationFrame(onXrFrame);
  } catch (error) {
    ui.message.textContent =
      "VR could not start. Check that the headset is connected and your browser allows WebXR.";
    ui.menu.classList.remove("hidden");
    console.error(error);
  }
}

function onVrEnd() {
  xrSession = null;
  xrReferenceSpace = null;
  state.mode = "desktop";
  state.playing = false;
  ui.reticle.hidden = false;
  ui.menu.classList.remove("hidden");
  ui.message.textContent = `Run complete. Final score: ${state.score}.`;
  desktopFrameHandle = requestAnimationFrame(onDesktopFrame);
}

function onVrSelect(event) {
  if (!state.playing || !xrReferenceSpace) {
    return;
  }

  const frame = event.frame;
  const pose = frame.getPose(event.inputSource.targetRaySpace, xrReferenceSpace);
  if (!pose) {
    return;
  }

  const ray = rayFromMatrix(pose.transform.matrix);
  fireRay(ray.origin, ray.direction);
}

function shootDesktop(event) {
  if (!state.playing || state.mode !== "desktop") {
    return;
  }

  const bounds = canvas.getBoundingClientRect();
  const x = (event.clientX - bounds.left) * (canvas.width / bounds.width);
  const y = (event.clientY - bounds.top) * (canvas.height / bounds.height);
  state.desktopRay = rayFromPointer(x, y);
  fireRay(state.desktopRay.origin, state.desktopRay.direction);
}

function updateDesktopRay(event) {
  const bounds = canvas.getBoundingClientRect();
  const x = (event.clientX - bounds.left) * (canvas.width / bounds.width);
  const y = (event.clientY - bounds.top) * (canvas.height / bounds.height);
  state.desktopRay = rayFromPointer(x, y);
}

function fireRay(origin, direction) {
  const hit = findHit(origin, direction);
  state.lastHitAt = performance.now() * 0.001;

  if (!hit) {
    state.streak = 0;
    updateHud();
    return;
  }

  const [target] = state.targets.splice(hit.index, 1);
  state.streak += 1;
  state.score += 10 + Math.min(state.streak - 1, 8) * 3;
  addBurst(target.position, target.color);
  spawnTarget(0);
  updateHud();
}

function findHit(origin, direction) {
  let closest = null;

  for (let i = 0; i < state.targets.length; i += 1) {
    const target = state.targets[i];
    const toOrigin = subtract(origin, target.position);
    const b = dot(toOrigin, direction);
    const c = dot(toOrigin, toOrigin) - target.radius * target.radius;
    const h = b * b - c;

    if (h < 0) {
      continue;
    }

    const t = -b - Math.sqrt(h);
    if (t <= 0.05) {
      continue;
    }

    if (!closest || t < closest.distance) {
      closest = { index: i, distance: t };
    }
  }

  return closest;
}

function onDesktopFrame(timeMs) {
  const time = timeMs * 0.001;
  const delta = Math.min(0.05, time - state.lastFrameAt || 0.016);
  state.lastFrameAt = time;
  updateGame(delta, time);
  renderDesktop(time);
  desktopFrameHandle = requestAnimationFrame(onDesktopFrame);
}

function onXrFrame(timeMs, frame) {
  const time = timeMs * 0.001;
  const session = frame.session;
  const delta = Math.min(0.05, time - state.lastFrameAt || 0.016);
  state.lastFrameAt = time;

  updateGame(delta, time);
  collectControllerRays(frame);

  const pose = frame.getViewerPose(xrReferenceSpace);
  if (pose) {
    const layer = session.renderState.baseLayer;
    gl.bindFramebuffer(gl.FRAMEBUFFER, layer.framebuffer);
    gl.clearColor(0.012, 0.018, 0.032, 1);
    gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);

    for (const view of pose.views) {
      const viewport = layer.getViewport(view);
      gl.viewport(viewport.x, viewport.y, viewport.width, viewport.height);
      drawScene(view.projectionMatrix, view.transform.inverse.matrix, time);
    }
  }

  session.requestAnimationFrame(onXrFrame);
}

function updateGame(delta, time) {
  if (!state.playing) {
    return;
  }

  state.timeLeft = Math.max(0, state.timeLeft - delta);
  if (state.timeLeft <= 0) {
    endGame();
    return;
  }

  state.nextTargetAt -= delta;
  if (state.nextTargetAt <= 0 && state.targets.length < MAX_TARGETS) {
    spawnTarget(time);
    const urgency = 1 - state.timeLeft / GAME_LENGTH;
    state.nextTargetAt = 0.9 - urgency * 0.45 + Math.random() * 0.28;
  }

  for (let i = state.targets.length - 1; i >= 0; i -= 1) {
    const target = state.targets[i];
    target.age += delta;
    target.spin += delta * target.spinSpeed;
    target.bob += delta;

    if (target.age > TARGET_LIFE) {
      state.targets.splice(i, 1);
      state.streak = 0;
      spawnTarget(time);
    }
  }

  for (let i = state.bursts.length - 1; i >= 0; i -= 1) {
    const burst = state.bursts[i];
    burst.age += delta;
    burst.position[0] += burst.velocity[0] * delta;
    burst.position[1] += burst.velocity[1] * delta;
    burst.position[2] += burst.velocity[2] * delta;
    burst.velocity[1] -= 0.45 * delta;

    if (burst.age > burst.life) {
      state.bursts.splice(i, 1);
    }
  }

  updateHud();
}

function endGame() {
  state.playing = false;

  if (state.mode === "vr" && xrSession) {
    xrSession.end();
    return;
  }

  ui.menu.classList.remove("hidden");
  ui.message.textContent = `Run complete. Final score: ${state.score}. Press play to try another round.`;
  ui.reticle.hidden = false;
}

function spawnTarget(seed) {
  const spread = 2.4;
  const position = [
    (Math.random() - 0.5) * spread * 2,
    0.85 + Math.random() * 1.65,
    -2.0 - Math.random() * 4.2,
  ];
  const size = 0.26 + Math.random() * 0.2;
  const color = TARGET_COLORS[Math.floor(Math.random() * TARGET_COLORS.length)];

  state.targets.push({
    position,
    baseY: position[1],
    size,
    radius: size * 0.95,
    color,
    age: Math.max(0, -seed),
    spin: Math.random() * Math.PI * 2,
    spinSpeed: 1.1 + Math.random() * 1.8,
    bob: Math.random() * Math.PI * 2,
  });
}

function addBurst(position, color) {
  for (let i = 0; i < 12; i += 1) {
    const velocity = normalize([
      Math.random() - 0.5,
      Math.random() * 0.8,
      Math.random() - 0.5,
    ]);
    const speed = 0.7 + Math.random() * 1.2;
    state.bursts.push({
      position: [...position],
      velocity: scale(velocity, speed),
      color,
      size: 0.055 + Math.random() * 0.045,
      age: 0,
      life: 0.45 + Math.random() * 0.35,
    });
  }
}

function collectControllerRays(frame) {
  state.controllerRays.length = 0;

  for (const inputSource of frame.session.inputSources) {
    if (!inputSource.targetRaySpace) {
      continue;
    }

    const pose = frame.getPose(inputSource.targetRaySpace, xrReferenceSpace);
    if (!pose) {
      continue;
    }

    state.controllerRays.push(rayFromMatrix(pose.transform.matrix));
  }
}

function renderDesktop(time) {
  resizeCanvas();
  mat4Perspective(
    matrices.projection,
    Math.PI / 3,
    canvas.width / canvas.height,
    0.04,
    100
  );
  mat4LookAt(
    matrices.view,
    desktopCamera.eye,
    desktopCamera.target,
    desktopCamera.up
  );

  gl.bindFramebuffer(gl.FRAMEBUFFER, null);
  gl.viewport(0, 0, canvas.width, canvas.height);
  gl.clearColor(0.012, 0.018, 0.032, 1);
  gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
  drawScene(matrices.projection, matrices.view, time);
}

function drawScene(projection, view, time) {
  gl.useProgram(shader);
  gl.bindBuffer(gl.ARRAY_BUFFER, buffers.vertex);
  gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, buffers.index);
  gl.vertexAttribPointer(locations.aPosition, 3, gl.FLOAT, false, 24, 0);
  gl.vertexAttribPointer(locations.aNormal, 3, gl.FLOAT, false, 24, 12);

  mat4Multiply(matrices.viewProjection, projection, view);

  drawCube([0, -0.04, -3.35], [7.4, 0.06, 7.8], 0, [0.07, 0.12, 0.18], 0);
  drawCube([0, 1.5, -6.95], [7.4, 3.0, 0.05], 0, [0.06, 0.1, 0.15], 0);
  drawArenaRails();

  for (const target of state.targets) {
    const pulse = Math.sin((time + target.bob) * 4.0) * 0.05;
    target.position[1] = target.baseY + Math.sin(target.bob * 1.8) * 0.1;
    drawCube(
      target.position,
      [target.size + pulse, target.size + pulse, target.size + pulse],
      target.spin,
      target.color,
      0.18
    );
  }

  for (const burst of state.bursts) {
    const life = 1 - burst.age / burst.life;
    drawCube(
      burst.position,
      [burst.size * life, burst.size * life, burst.size * life],
      burst.age * 8,
      burst.color,
      0.26 * life
    );
  }

  if (state.mode === "desktop") {
    const flash = Math.max(0, 1 - (time - state.lastHitAt) * 12);
    drawRay(
      desktopCamera.eye,
      state.desktopRay.direction,
      6.0,
      [0.38 + flash * 0.62, 0.9, 1.0],
      0.022 + flash * 0.012
    );
  }

  for (const ray of state.controllerRays) {
    drawRay(ray.origin, ray.direction, 6.0, [0.38, 0.9, 1.0], 0.026);
  }
}

function drawArenaRails() {
  const railColor = [0.11, 0.32, 0.44];
  const zPositions = [-1.2, -2.4, -3.6, -4.8, -6.0];

  for (const z of zPositions) {
    drawCube([-3.7, 0.08, z], [0.04, 0.12, 0.04], 0, railColor, 0);
    drawCube([3.7, 0.08, z], [0.04, 0.12, 0.04], 0, railColor, 0);
    drawCube([0, 0.06, z], [7.4, 0.025, 0.025], 0, railColor, 0);
  }
}

function drawCube(position, scaleValue, rotationY, color, glow) {
  makeModelMatrix(matrices.model, position, scaleValue, rotationY);
  mat4Multiply(matrices.mvp, matrices.viewProjection, matrices.model);
  gl.uniformMatrix4fv(locations.uMvp, false, matrices.mvp);
  gl.uniformMatrix4fv(locations.uModel, false, matrices.model);
  gl.uniform3fv(locations.uColor, color);
  gl.uniform1f(locations.uGlow, glow);
  gl.drawElements(gl.TRIANGLES, cube.indices.length, gl.UNSIGNED_SHORT, 0);
}

function drawRay(origin, direction, length, color, width) {
  makeRayMatrix(matrices.model, origin, direction, length, width);
  mat4Multiply(matrices.mvp, matrices.viewProjection, matrices.model);
  gl.uniformMatrix4fv(locations.uMvp, false, matrices.mvp);
  gl.uniformMatrix4fv(locations.uModel, false, matrices.model);
  gl.uniform3fv(locations.uColor, color);
  gl.uniform1f(locations.uGlow, 0.35);
  gl.drawElements(gl.TRIANGLES, cube.indices.length, gl.UNSIGNED_SHORT, 0);
}

function updateHud() {
  ui.score.textContent = String(state.score);
  ui.time.textContent = String(Math.ceil(state.timeLeft));
  ui.streak.textContent = String(state.streak);
}

function resizeCanvas() {
  const pixelRatio = Math.min(window.devicePixelRatio || 1, 2);
  const width = Math.max(1, Math.floor(canvas.clientWidth * pixelRatio));
  const height = Math.max(1, Math.floor(canvas.clientHeight * pixelRatio));

  if (canvas.width !== width || canvas.height !== height) {
    canvas.width = width;
    canvas.height = height;
  }
}

function rayFromPointer(x, y) {
  mat4Perspective(
    matrices.projection,
    Math.PI / 3,
    canvas.width / canvas.height,
    0.04,
    100
  );
  mat4LookAt(
    matrices.view,
    desktopCamera.eye,
    desktopCamera.target,
    desktopCamera.up
  );
  mat4Multiply(matrices.viewProjection, matrices.projection, matrices.view);
  mat4Invert(matrices.inverseViewProjection, matrices.viewProjection);

  const ndcX = (x / canvas.width) * 2 - 1;
  const ndcY = 1 - (y / canvas.height) * 2;
  const near = transformPoint(matrices.inverseViewProjection, [ndcX, ndcY, -1]);
  const far = transformPoint(matrices.inverseViewProjection, [ndcX, ndcY, 1]);

  return {
    origin: near,
    direction: normalize(subtract(far, near)),
  };
}

function rayFromMatrix(matrix) {
  const origin = [matrix[12], matrix[13], matrix[14]];
  const direction = normalize([-matrix[8], -matrix[9], -matrix[10]]);
  return { origin, direction };
}

function createProgram(vertexSource, fragmentSource) {
  const vertex = compileShader(gl.VERTEX_SHADER, vertexSource);
  const fragment = compileShader(gl.FRAGMENT_SHADER, fragmentSource);
  const program = gl.createProgram();
  gl.attachShader(program, vertex);
  gl.attachShader(program, fragment);
  gl.linkProgram(program);

  if (!gl.getProgramParameter(program, gl.LINK_STATUS)) {
    throw new Error(gl.getProgramInfoLog(program) || "Shader program link failed.");
  }

  return program;
}

function compileShader(type, source) {
  const compiled = gl.createShader(type);
  gl.shaderSource(compiled, source);
  gl.compileShader(compiled);

  if (!gl.getShaderParameter(compiled, gl.COMPILE_STATUS)) {
    throw new Error(gl.getShaderInfoLog(compiled) || "Shader compile failed.");
  }

  return compiled;
}

function createCubeMesh() {
  const vertices = new Float32Array([
    -0.5, -0.5, 0.5, 0, 0, 1, 0.5, -0.5, 0.5, 0, 0, 1, 0.5, 0.5, 0.5, 0,
    0, 1, -0.5, 0.5, 0.5, 0, 0, 1,
    0.5, -0.5, -0.5, 0, 0, -1, -0.5, -0.5, -0.5, 0, 0, -1, -0.5, 0.5,
    -0.5, 0, 0, -1, 0.5, 0.5, -0.5, 0, 0, -1,
    -0.5, -0.5, -0.5, -1, 0, 0, -0.5, -0.5, 0.5, -1, 0, 0, -0.5, 0.5,
    0.5, -1, 0, 0, -0.5, 0.5, -0.5, -1, 0, 0,
    0.5, -0.5, 0.5, 1, 0, 0, 0.5, -0.5, -0.5, 1, 0, 0, 0.5, 0.5, -0.5,
    1, 0, 0, 0.5, 0.5, 0.5, 1, 0, 0,
    -0.5, 0.5, 0.5, 0, 1, 0, 0.5, 0.5, 0.5, 0, 1, 0, 0.5, 0.5, -0.5,
    0, 1, 0, -0.5, 0.5, -0.5, 0, 1, 0,
    -0.5, -0.5, -0.5, 0, -1, 0, 0.5, -0.5, -0.5, 0, -1, 0, 0.5, -0.5,
    0.5, 0, -1, 0, -0.5, -0.5, 0.5, 0, -1, 0,
  ]);

  const indices = new Uint16Array([
    0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7, 8, 9, 10, 8, 10, 11, 12, 13,
    14, 12, 14, 15, 16, 17, 18, 16, 18, 19, 20, 21, 22, 20, 22, 23,
  ]);

  return { vertices, indices };
}

function mat4() {
  return new Float32Array(16);
}

function makeModelMatrix(out, position, scaleValue, rotationY) {
  const c = Math.cos(rotationY);
  const s = Math.sin(rotationY);
  out[0] = c * scaleValue[0];
  out[1] = 0;
  out[2] = -s * scaleValue[0];
  out[3] = 0;
  out[4] = 0;
  out[5] = scaleValue[1];
  out[6] = 0;
  out[7] = 0;
  out[8] = s * scaleValue[2];
  out[9] = 0;
  out[10] = c * scaleValue[2];
  out[11] = 0;
  out[12] = position[0];
  out[13] = position[1];
  out[14] = position[2];
  out[15] = 1;
}

function makeRayMatrix(out, origin, direction, length, width) {
  const forward = normalize(direction);
  const center = add(origin, scale(forward, length * 0.5));
  const upSeed = Math.abs(forward[1]) > 0.92 ? [1, 0, 0] : [0, 1, 0];
  const right = normalize(cross(upSeed, forward));
  const up = normalize(cross(forward, right));

  out[0] = right[0] * width;
  out[1] = right[1] * width;
  out[2] = right[2] * width;
  out[3] = 0;
  out[4] = up[0] * width;
  out[5] = up[1] * width;
  out[6] = up[2] * width;
  out[7] = 0;
  out[8] = forward[0] * length;
  out[9] = forward[1] * length;
  out[10] = forward[2] * length;
  out[11] = 0;
  out[12] = center[0];
  out[13] = center[1];
  out[14] = center[2];
  out[15] = 1;
}

function mat4Perspective(out, fovy, aspect, near, far) {
  const f = 1 / Math.tan(fovy / 2);
  out[0] = f / aspect;
  out[1] = 0;
  out[2] = 0;
  out[3] = 0;
  out[4] = 0;
  out[5] = f;
  out[6] = 0;
  out[7] = 0;
  out[8] = 0;
  out[9] = 0;
  out[10] = (far + near) / (near - far);
  out[11] = -1;
  out[12] = 0;
  out[13] = 0;
  out[14] = (2 * far * near) / (near - far);
  out[15] = 0;
}

function mat4LookAt(out, eye, center, up) {
  const z = normalize(subtract(eye, center));
  const x = normalize(cross(up, z));
  const y = cross(z, x);

  out[0] = x[0];
  out[1] = y[0];
  out[2] = z[0];
  out[3] = 0;
  out[4] = x[1];
  out[5] = y[1];
  out[6] = z[1];
  out[7] = 0;
  out[8] = x[2];
  out[9] = y[2];
  out[10] = z[2];
  out[11] = 0;
  out[12] = -dot(x, eye);
  out[13] = -dot(y, eye);
  out[14] = -dot(z, eye);
  out[15] = 1;
}

function mat4Multiply(out, a, b) {
  const a00 = a[0];
  const a01 = a[1];
  const a02 = a[2];
  const a03 = a[3];
  const a10 = a[4];
  const a11 = a[5];
  const a12 = a[6];
  const a13 = a[7];
  const a20 = a[8];
  const a21 = a[9];
  const a22 = a[10];
  const a23 = a[11];
  const a30 = a[12];
  const a31 = a[13];
  const a32 = a[14];
  const a33 = a[15];

  let b0 = b[0];
  let b1 = b[1];
  let b2 = b[2];
  let b3 = b[3];
  out[0] = b0 * a00 + b1 * a10 + b2 * a20 + b3 * a30;
  out[1] = b0 * a01 + b1 * a11 + b2 * a21 + b3 * a31;
  out[2] = b0 * a02 + b1 * a12 + b2 * a22 + b3 * a32;
  out[3] = b0 * a03 + b1 * a13 + b2 * a23 + b3 * a33;

  b0 = b[4];
  b1 = b[5];
  b2 = b[6];
  b3 = b[7];
  out[4] = b0 * a00 + b1 * a10 + b2 * a20 + b3 * a30;
  out[5] = b0 * a01 + b1 * a11 + b2 * a21 + b3 * a31;
  out[6] = b0 * a02 + b1 * a12 + b2 * a22 + b3 * a32;
  out[7] = b0 * a03 + b1 * a13 + b2 * a23 + b3 * a33;

  b0 = b[8];
  b1 = b[9];
  b2 = b[10];
  b3 = b[11];
  out[8] = b0 * a00 + b1 * a10 + b2 * a20 + b3 * a30;
  out[9] = b0 * a01 + b1 * a11 + b2 * a21 + b3 * a31;
  out[10] = b0 * a02 + b1 * a12 + b2 * a22 + b3 * a32;
  out[11] = b0 * a03 + b1 * a13 + b2 * a23 + b3 * a33;

  b0 = b[12];
  b1 = b[13];
  b2 = b[14];
  b3 = b[15];
  out[12] = b0 * a00 + b1 * a10 + b2 * a20 + b3 * a30;
  out[13] = b0 * a01 + b1 * a11 + b2 * a21 + b3 * a31;
  out[14] = b0 * a02 + b1 * a12 + b2 * a22 + b3 * a32;
  out[15] = b0 * a03 + b1 * a13 + b2 * a23 + b3 * a33;
}

function mat4Invert(out, a) {
  const a00 = a[0];
  const a01 = a[1];
  const a02 = a[2];
  const a03 = a[3];
  const a10 = a[4];
  const a11 = a[5];
  const a12 = a[6];
  const a13 = a[7];
  const a20 = a[8];
  const a21 = a[9];
  const a22 = a[10];
  const a23 = a[11];
  const a30 = a[12];
  const a31 = a[13];
  const a32 = a[14];
  const a33 = a[15];
  const b00 = a00 * a11 - a01 * a10;
  const b01 = a00 * a12 - a02 * a10;
  const b02 = a00 * a13 - a03 * a10;
  const b03 = a01 * a12 - a02 * a11;
  const b04 = a01 * a13 - a03 * a11;
  const b05 = a02 * a13 - a03 * a12;
  const b06 = a20 * a31 - a21 * a30;
  const b07 = a20 * a32 - a22 * a30;
  const b08 = a20 * a33 - a23 * a30;
  const b09 = a21 * a32 - a22 * a31;
  const b10 = a21 * a33 - a23 * a31;
  const b11 = a22 * a33 - a23 * a32;
  let det = b00 * b11 - b01 * b10 + b02 * b09 + b03 * b08 - b04 * b07 + b05 * b06;

  if (!det) {
    return null;
  }

  det = 1 / det;
  out[0] = (a11 * b11 - a12 * b10 + a13 * b09) * det;
  out[1] = (a02 * b10 - a01 * b11 - a03 * b09) * det;
  out[2] = (a31 * b05 - a32 * b04 + a33 * b03) * det;
  out[3] = (a22 * b04 - a21 * b05 - a23 * b03) * det;
  out[4] = (a12 * b08 - a10 * b11 - a13 * b07) * det;
  out[5] = (a00 * b11 - a02 * b08 + a03 * b07) * det;
  out[6] = (a32 * b02 - a30 * b05 - a33 * b01) * det;
  out[7] = (a20 * b05 - a22 * b02 + a23 * b01) * det;
  out[8] = (a10 * b10 - a11 * b08 + a13 * b06) * det;
  out[9] = (a01 * b08 - a00 * b10 - a03 * b06) * det;
  out[10] = (a30 * b04 - a31 * b02 + a33 * b00) * det;
  out[11] = (a21 * b02 - a20 * b04 - a23 * b00) * det;
  out[12] = (a11 * b07 - a10 * b09 - a12 * b06) * det;
  out[13] = (a00 * b09 - a01 * b07 + a02 * b06) * det;
  out[14] = (a31 * b01 - a30 * b03 - a32 * b00) * det;
  out[15] = (a20 * b03 - a21 * b01 + a22 * b00) * det;
  return out;
}

function transformPoint(matrix, point) {
  const x = point[0];
  const y = point[1];
  const z = point[2];
  const w = matrix[3] * x + matrix[7] * y + matrix[11] * z + matrix[15];
  return [
    (matrix[0] * x + matrix[4] * y + matrix[8] * z + matrix[12]) / w,
    (matrix[1] * x + matrix[5] * y + matrix[9] * z + matrix[13]) / w,
    (matrix[2] * x + matrix[6] * y + matrix[10] * z + matrix[14]) / w,
  ];
}

function add(a, b) {
  return [a[0] + b[0], a[1] + b[1], a[2] + b[2]];
}

function subtract(a, b) {
  return [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
}

function scale(a, value) {
  return [a[0] * value, a[1] * value, a[2] * value];
}

function dot(a, b) {
  return a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
}

function cross(a, b) {
  return [
    a[1] * b[2] - a[2] * b[1],
    a[2] * b[0] - a[0] * b[2],
    a[0] * b[1] - a[1] * b[0],
  ];
}

function normalize(a) {
  const length = Math.hypot(a[0], a[1], a[2]) || 1;
  return [a[0] / length, a[1] / length, a[2] / length];
}
