// File: game-grid.js
// Purpose: Canvas 2D renderer for the infinite square grid with 5 zoom levels,
//          adaptive grid lines, panning, placement, connectors, and selection /
//          drag-to-move / delete of placed components.
// Part of: Elemental Synthesis - Game Specification (Section 15: Canvas 2D rendering)

import { sideMidWorld, connectorWorldPoints, strokeConnectors, drawConnectionArrows, drawPortDots } from "./grid-connectors.js?v=3";

const BASE_CELL = 64;                       // World pixels per cell at zoom 1x (Spec 16).
const SCALES = [1, 0.5, 0.25, 0.125, 0.1];  // The 5 discrete zoom levels.
const MIN_LINE_SPACING = 12;                // Minimum screen px between minor lines.
const STEPS = [1, 2, 5, 10, 20, 50, 100, 200, 500, 1000];
const CLICK_SLOP = 4;                       // Px of movement still counted as a click.
const FLASH_MS = 350;                       // Placement/move success/failure flash duration.
const CONNECTOR_COLOR = "#22d3ee";          // Connector line color (cyan).
const PORT_OUTPUT_COLOR = "#22c55e";        // Output port color (green).
const PORT_INPUT_COLOR = "#ef4444";         // Input port color (red).
const CONNECTOR_WIDTH = 6;                  // Connector width in px at zoom 1x.
const INSTANCE_COLOR = "#f59e0b";           // Selected component ring color (amber).

let canvas, ctx, dotNet;
let level = 0;
let camera = { x: 0, y: 0 };   // World px at the viewport center.
let hover = null;              // { x, y } cell under the pointer.
let hoverPort = null;          // { x, y, side } port under the pointer.
let hoverComp = null;          // { x, y } component under the pointer.
let pendingPort = null;        // { x, y, side, role } pending connector port.
let portRoles = new Map();     // Persisted port roles: key "${x},${y},${side}" -> "output"|"input"
let selectedInstance = null;   // { x, y } selected placed component.
let selectedConnector = null;  // { from, to, cells } selected connector line.
let dragComp = null;           // { from, cell } component being dragged.
let mode = "pan";              // pan | port | component for the active pointer.
let dragging = false;
let moved = false;
let last = { x: 0, y: 0 };
let down = { x: 0, y: 0 };
let components = [];           // { typeId, x, y, rotation, icon } from server state.
let connectors = [];           // { from, to, cells } from server state.
let selected = null;           // Selected toolbox component type id, or null.
let flash = null;              // { x, y, ok, until } action feedback.
let notice = null;             // Temporary message shown at top of canvas.
let noticeUntil = 0;
let raf = 0;
let observer;

const scale = () => SCALES[level];

export function init(target, dotNetRef) {
    canvas = target;
    ctx = canvas.getContext("2d");
    dotNet = dotNetRef;
    level = 0;
    camera = { x: 0, y: 0 };
    hover = null;
    hoverPort = null;
    hoverComp = null;
    pendingPort = null;
    selectedInstance = null;
    dragComp = null;
    mode = "pan";
    components = [];
    connectors = [];
    selected = null;
    flash = null;

    observer = new ResizeObserver(resize);
    observer.observe(canvas);
    canvas.addEventListener("pointerdown", onPointerDown);
    canvas.addEventListener("pointermove", onPointerMove);
    canvas.addEventListener("pointerup", onPointerUp);
    canvas.addEventListener("pointercancel", onPointerUp);
    canvas.addEventListener("pointerleave", onPointerLeave);
    canvas.addEventListener("wheel", onWheel, { passive: false });
    canvas.addEventListener("contextmenu", onContextMenu);
    window.addEventListener("keydown", onKeyDown);
    resize();
}

export function setComponents(list) {
    components = Array.isArray(list) ? list : [];
    requestDraw();
}

export function setConnectors(list) {
    connectors = Array.isArray(list) ? list : [];
    requestDraw();
}


export function setPendingPort(port) {
    pendingPort = port || null;
    if (pendingPort) {
        portRoles.set(`${pendingPort.x},${pendingPort.y},${pendingPort.side}`, pendingPort.role);
    }
    requestDraw();
}

export function setSelectedInstance(instance) {
    selectedInstance = instance || null;
    requestDraw();
}

export function setSelection(typeId) {
    selected = typeId || null;
    updateCursor();
    requestDraw();
}

export function stepZoom(direction) {
    const rect = canvas.getBoundingClientRect();
    zoomAt(direction, rect.width / 2, rect.height / 2);
}

export function resetView() {
    camera = { x: 0, y: 0 };
    setLevel(0);
    requestDraw();
}

export function dispose() {
    observer?.disconnect();
    canvas.removeEventListener("pointerdown", onPointerDown);
    canvas.removeEventListener("pointermove", onPointerMove);
    canvas.removeEventListener("pointerup", onPointerUp);
    canvas.removeEventListener("pointercancel", onPointerUp);
    canvas.removeEventListener("pointerleave", onPointerLeave);
    canvas.removeEventListener("wheel", onWheel);
    canvas.removeEventListener("contextmenu", onContextMenu);
    window.removeEventListener("keydown", onKeyDown);
    if (raf) cancelAnimationFrame(raf);
    raf = 0;
}

function setLevel(next) {
    const clamped = Math.max(0, Math.min(SCALES.length - 1, next));
    if (clamped === level) return false;
    level = clamped;
    dotNet?.invokeMethodAsync("OnZoomChanged", level);
    return true;
}

function zoomAt(direction, px, py) {
    const next = Math.max(0, Math.min(SCALES.length - 1, level + direction));
    if (next === level) return;

    // Keep the world point under the anchor fixed while the scale changes.
    const rect = canvas.getBoundingClientRect();
    const oldScale = scale();
    const worldX = camera.x + (px - rect.width / 2) / oldScale;
    const worldY = camera.y + (py - rect.height / 2) / oldScale;
    level = next;
    const newScale = scale();
    camera.x = worldX - (px - rect.width / 2) / newScale;
    camera.y = worldY - (py - rect.height / 2) / newScale;

    dotNet?.invokeMethodAsync("OnZoomChanged", level);
    requestDraw();
}

function onWheel(e) {
    e.preventDefault();
    const rect = canvas.getBoundingClientRect();
    zoomAt(e.deltaY > 0 ? 1 : -1, e.clientX - rect.left, e.clientY - rect.top);
}

function onContextMenu(e) {
    e.preventDefault();
}

function onKeyDown(e) {
    if (e.key === "Escape" && (selected || pendingPort || selectedInstance || selectedConnector)) {
        dotNet?.invokeMethodAsync("OnCancelSelection");
    }

    if (e.key === "Delete" || e.key === "Backspace") {
        if (selectedConnector) {
            e.preventDefault();
            dotNet?.invokeMethodAsync("OnDeleteSelectedConnector",
                selectedConnector.from.x, selectedConnector.from.y, selectedConnector.from.side,
                selectedConnector.to.x, selectedConnector.to.y, selectedConnector.to.side);
            selectedConnector = null;
            requestDraw();
            return;
        }
        if (selectedInstance) {
            e.preventDefault();
            dotNet?.invokeMethodAsync("OnDeleteSelected");
        }
    }
}

function onPointerDown(e) {
    if (e.button !== 0 && e.button !== 2) return;

    const rect = canvas.getBoundingClientRect();
    const px = e.clientX - rect.left;
    const py = e.clientY - rect.top;

    mode = "pan";
    if (e.button === 0) {
        const port = portAt(px, py);
        const comp = port ? null : componentAt(px, py);
        if (port) mode = "port";
        else if (comp && !selected && !pendingPort) mode = "component";
    }

    dragging = true;
    moved = false;
    down = { x: e.clientX, y: e.clientY };
    last = { x: e.clientX, y: e.clientY };
    if (mode === "component") dragComp = { from: componentAt(px, py), cell: componentAt(px, py) };
    updateCursor();
    try {
        canvas.setPointerCapture(e.pointerId);
    } catch {
        // Synthetic or already-released pointer; panning still works without capture.
    }
}

function onPointerMove(e) {
    const rect = canvas.getBoundingClientRect();
    const px = e.clientX - rect.left;
    const py = e.clientY - rect.top;
    if (dragging) {
        if (Math.abs(e.clientX - down.x) + Math.abs(e.clientY - down.y) > CLICK_SLOP) moved = true;
        if (moved) {
            if (mode === "pan") {
                camera.x -= (e.clientX - last.x) / scale();
                camera.y -= (e.clientY - last.y) / scale();
            } else if (mode === "component") {
                dragComp.cell = cellAt(px, py);
            }
            hover = null;
            hoverPort = null;
            hoverComp = null;
        }
        last = { x: e.clientX, y: e.clientY };
    } else {        hoverPort = portAt(px, py);
        hoverComp = hoverPort ? null : componentAt(px, py);
        hover = hoverPort || hoverComp ? null : cellAt(px, py);
    }
    updateCursor();
    requestDraw();
}

async function onPointerUp(e) {
    const wasMode = mode;
    const wasDragging = dragging;
    const drag = dragComp;
    dragging = false;
    dragComp = null;
    mode = "pan";
    updateCursor();
    if (canvas.hasPointerCapture(e.pointerId)) canvas.releasePointerCapture(e.pointerId);

    const rect = canvas.getBoundingClientRect();
    const px = e.clientX - rect.left;
    const py = e.clientY - rect.top;

    if (e.button === 2) {
        if (!moved) {
            const conn = connectorAt(px, py);
            if (conn) {
                await dotNet.invokeMethodAsync("OnConnectorRightClicked",
                    conn.from.x, conn.from.y, conn.from.side, conn.to.x, conn.to.y, conn.to.side);
            } else {
                dotNet?.invokeMethodAsync("OnCancelSelection");
            }
        }
        requestDraw();
        return;
    }

    if (!wasDragging) return;

    if (wasMode === "port") {
        if (!moved) {
            const port = portAt(px, py);
            if (port) {
                const samePort = pendingPort
                    && pendingPort.x === port.x
                    && pendingPort.y === port.y
                    && pendingPort.side === port.side;

                if (samePort) {
                    // Only a genuinely bidirectional port can change roles.
                    const capabilities = portCapabilities(port);
                    if (!capabilities.hasInput || !capabilities.hasOutput) {
                        showNotice("This port cannot change its input/output role");
                        return;
                    }

                    const newRole = pendingPort.role === "output" ? "input" : "output";
                    const err = checkPortCapacity(port, newRole);
                    if (err) {
                        showNotice(err);
                        return;
                    }

                    pendingPort.role = newRole;
                    portRoles.set(`${port.x},${port.y},${port.side}`, newRole);
                    await dotNet.invokeMethodAsync("OnPortClicked", port.x, port.y, port.side, newRole);
                } else if (!pendingPort) {
                    const role = determinePortRole(port);
                    if (!role) {
                        showNotice("This side has no input or output port");
                        return;
                    }

                    const err = checkPortCapacity(port, role);
                    if (err) {
                        showNotice(err);
                        return;
                    }

                    pendingPort = { ...port, role };
                    portRoles.set(`${port.x},${port.y},${port.side}`, role);
                    await dotNet.invokeMethodAsync("OnPortClicked", port.x, port.y, port.side, role);
                } else {
                    // Direction is always output -> input, regardless of click order.
                    const source = pendingPort.role === "output" ? pendingPort : port;
                    const target = pendingPort.role === "output" ? port : pendingPort;
                    const sourceErr = checkPortCapacity(source, "output");
                    if (sourceErr) {
                        showNotice(sourceErr);
                        return;
                    }

                    const targetErr = checkPortCapacity(target, "input");
                    if (targetErr) {
                        showNotice(targetErr);
                        return;
                    }

                    const targetRole = pendingPort.role === "output" ? "input" : "output";
                    await dotNet.invokeMethodAsync("OnPortClicked", port.x, port.y, port.side, targetRole);
                }
            }
        }
        requestDraw();
        return;
    }

    if (wasMode === "component") {
        if (!moved) {
            selectedConnector = null;
            selectedInstance = { x: drag.from.x, y: drag.from.y };
            dotNet?.invokeMethodAsync("OnInstanceSelected", true, drag.from.x, drag.from.y);
        } else {
            const to = cellAt(px, py);
            const ok = await dotNet.invokeMethodAsync("OnComponentDropped", drag.from.x, drag.from.y, to.x, to.y);
            flash = { x: to.x, y: to.y, ok, until: performance.now() + FLASH_MS };
            setTimeout(requestDraw, FLASH_MS + 20);
        }
        requestDraw();
        return;
    }

    if (moved) return;

    // Click on a connector to select it (deselects any component).
    const conn = connectorAt(px, py);
    if (conn) {
        selectedConnector = conn;
        selectedInstance = null;
        dotNet?.invokeMethodAsync("OnInstanceSelected", false, 0, 0);
        requestDraw();
        return;
    }

    if (selected) {
        selectedConnector = null;
        const cell = cellAt(px, py);
        const ok = await dotNet.invokeMethodAsync("OnCellClicked", cell.x, cell.y);
        flash = { x: cell.x, y: cell.y, ok, until: performance.now() + FLASH_MS };
        setTimeout(requestDraw, FLASH_MS + 20);
    } else if (selectedInstance) {
        selectedInstance = null;
        dotNet?.invokeMethodAsync("OnInstanceSelected", false, 0, 0);
    }

    requestDraw();
}

function onPointerLeave() {
    hover = null;
    hoverPort = null;
    hoverComp = null;
    requestDraw();
}

function updateCursor() {
    if (dragging && moved) {
        canvas.style.cursor = "grabbing";
        return;
    }
    canvas.style.cursor = hoverPort ? "pointer"
        : selected ? "crosshair"
            : hoverComp ? "move"
                : "grab";
}

function cellAt(px, py) {
    const rect = canvas.getBoundingClientRect();
    const worldX = camera.x + (px - rect.width / 2) / scale();
    const worldY = camera.y + (py - rect.height / 2) / scale();
    return { x: Math.floor(worldX / BASE_CELL), y: Math.floor(worldY / BASE_CELL) };
}

function componentAt(px, py) {
    const cell = cellAt(px, py);
    return components.find(c => c.x === cell.x && c.y === cell.y) || null;
}

function connectorAt(px, py) {
    const rect = canvas.getBoundingClientRect();
    const s = scale();
    const toScreen = (wx, wy) => ({ x: (wx - camera.x) * s + rect.width / 2, y: (wy - camera.y) * s + rect.height / 2 });
    const tolerance = Math.max(6, 3 + 3 * s);

    for (const conn of connectors) {
        const pts = connectorWorldPoints(conn, BASE_CELL).map(p => toScreen(p.x, p.y));
        for (let i = 1; i < pts.length; i++) {
            if (distanceToSegment(px, py, pts[i - 1], pts[i]) <= tolerance) return conn;
        }
    }
    return null;
}

function distanceToSegment(px, py, a, b) {
    const dx = b.x - a.x;
    const dy = b.y - a.y;
    const lengthSq = dx * dx + dy * dy;
    const t = lengthSq === 0 ? 0 : Math.max(0, Math.min(1, ((px - a.x) * dx + (py - a.y) * dy) / lengthSq));
    return Math.hypot(px - (a.x + t * dx), py - (a.y + t * dy));
}

function portAt(px, py) {
    const rect = canvas.getBoundingClientRect();
    const s = scale();
    const cell = BASE_CELL * s;
    const tolerance = Math.max(8, cell * 0.18);

    for (const c of components) {
        for (let side = 0; side < 4; side++) {
            if (inputCapacity(c, side) <= 0 && outputCapacity(c, side) <= 0) continue;

            const w = sideMidWorld(c.x, c.y, side, BASE_CELL);
            const sx = (w.x - camera.x) * s + rect.width / 2;
            const sy = (w.y - camera.y) * s + rect.height / 2;
            if (Math.hypot(px - sx, py - sy) <= tolerance) return { x: c.x, y: c.y, side };
        }
    }
    return null;
}

/// <summary>
/// Counts existing connectors touching a component on a given side.
/// </summary>
function countConnectorsOnSide(x, y, side) {
    let count = 0;
    for (const conn of connectors) {
        if ((conn.from.x === x && conn.from.y === y && conn.from.side === side) ||
            (conn.to.x === x && conn.to.y === y && conn.to.side === side)) {
            count++;
        }
    }
    return count;
}

/// <summary>
/// Counts total connectors touching a component (either end).
/// </summary>
function countTotalConnectors(x, y) {
    return connectors.filter(c => (c.from.x === x && c.from.y === y) || (c.to.x === x && c.to.y === y)).length;
}

/// <summary>
/// Gets the input capacity count for a side of a component.
/// </summary>
function inputCapacity(comp, side) {
    const sideIndex = side;
    const counts = [comp.inputs?.topCount, comp.inputs?.rightCount, comp.inputs?.bottomCount, comp.inputs?.leftCount];
    return counts[sideIndex] ?? 0;
}

/// <summary>
/// Gets the output capacity count for a side of a component.
/// </summary>
function outputCapacity(comp, side) {
    const sideIndex = side;
    const counts = [comp.outputs?.topCount, comp.outputs?.rightCount, comp.outputs?.bottomCount, comp.outputs?.leftCount];
    return counts[sideIndex] ?? 0;
}

/// <summary>
/// Gets the actual input/output capabilities of a physical port.
/// </summary>
function portCapabilities(port) {
    const comp = components.find(c => c.x === port.x && c.y === port.y);
    return {
        comp,
        hasInput: comp ? inputCapacity(comp, port.side) > 0 : false,
        hasOutput: comp ? outputCapacity(comp, port.side) > 0 : false
    };
}

/// <summary>
/// Determines a valid role for a port click. Bidirectional ports default to output.
/// </summary>
function determinePortRole(port) {
    const capabilities = portCapabilities(port);
    const savedRole = portRoles.get(`${port.x},${port.y},${port.side}`);

    if (savedRole === "output" && capabilities.hasOutput) return "output";
    if (savedRole === "input" && capabilities.hasInput) return "input";
    if (capabilities.hasOutput) return "output";
    if (capabilities.hasInput) return "input";
    return null;
}

/// <summary>
/// Checks port direction, existing port roles, and total connector capacity.
/// The server performs the same checks plus payload and per-direction limits.
/// </summary>
function checkPortCapacity(port, role) {
    const { comp, hasInput, hasOutput } = portCapabilities(port);
    if (!comp) return "Both connector endpoints must be placed components";
    if (role === "output" && !hasOutput) return `${comp.typeId} port is not an output`;
    if (role === "input" && !hasInput) return `${comp.typeId} port is not an input`;

    const usedAsInput = connectors.some(c =>
        c.to.x === port.x && c.to.y === port.y && c.to.side === port.side);
    const usedAsOutput = connectors.some(c =>
        c.from.x === port.x && c.from.y === port.y && c.from.side === port.side);

    if (role === "input" && usedAsInput) return "The selected input port already has a connector";
    if (role === "input" && usedAsOutput) return "The selected input port is already used as an output";
    if (role === "output" && usedAsInput) return "The selected output port is already used as an input";

    const total = countTotalConnectors(port.x, port.y);
    if (total >= comp.maxConnectors) {
        return `${comp.typeId} is at its maximum connector limit (${comp.maxConnectors}).`;
    }

    return null;
}

function showNotice(message) {
    notice = message;
    noticeUntil = performance.now() + 2000;
    requestDraw();
    setTimeout(() => {
        notice = null;
        requestDraw();
    }, 2000);
}

function resize() {
    const rect = canvas.getBoundingClientRect();
    const dpr = window.devicePixelRatio || 1;
    canvas.width = Math.max(1, Math.round(rect.width * dpr));
    canvas.height = Math.max(1, Math.round(rect.height * dpr));
    requestDraw();
}

function requestDraw() {
    if (!raf) raf = requestAnimationFrame(draw);
}

function draw() {
    raf = 0;
    const dpr = window.devicePixelRatio || 1;
    const w = canvas.width / dpr;
    const h = canvas.height / dpr;
    const s = scale();
    const cell = BASE_CELL * s;
    const toScreen = (wx, wy) => ({ x: (wx - camera.x) * s + w / 2, y: (wy - camera.y) * s + h / 2 });

    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    ctx.fillStyle = "#0b0f19";
    ctx.fillRect(0, 0, w, h);

    // Adaptive spacing: step up until minor lines stay readable at this zoom.
    const step = STEPS.find(st => st * cell >= MIN_LINE_SPACING) ?? STEPS[STEPS.length - 1];
    const majorEvery = step * 5;
    const left = camera.x - w / 2 / s;
    const right = camera.x + w / 2 / s;
    const top = camera.y - h / 2 / s;
    const bottom = camera.y + h / 2 / s;

    ctx.lineWidth = 1;
    drawLines(Math.floor(left / BASE_CELL / step) * step, Math.ceil(right / BASE_CELL / step) * step,
        step, majorEvery, i => (i * BASE_CELL - camera.x) * s + w / 2, true, h);
    drawLines(Math.floor(top / BASE_CELL / step) * step, Math.ceil(bottom / BASE_CELL / step) * step,
        step, majorEvery, i => (i * BASE_CELL - camera.y) * s + h / 2, false, w);

    drawComponents(w, h, s, cell);
    const connectorWidth = Math.max(2, CONNECTOR_WIDTH * s);
    strokeConnectors(ctx, connectors, toScreen, BASE_CELL, connectorWidth, CONNECTOR_COLOR);
    drawConnectionArrows(ctx, connectors, toScreen, BASE_CELL, connectorWidth, s);
    if (selectedConnector) {
        strokeConnectors(ctx, [selectedConnector], toScreen, BASE_CELL, Math.max(3, CONNECTOR_WIDTH * s * 1.5), "#f59e0b");
    }
    drawDragGhost(s, cell, w, h);
    drawPortDots(ctx, connectors, toScreen, BASE_CELL, Math.max(2.5, 4 * s));
    drawPortHighlights(toScreen, s);
    drawInstanceRing(s, cell, w, h);
    drawHover(s, cell, w, h);
    drawFlash(s, cell, w, h);
    drawNotice(s, w, h);

    // Animate chevrons only while at least one connection is transferring resources.
    if (connectors.some(conn => conn.state === "working")) requestDraw();
}

function drawNotice(s, w, h) {
    if (!notice || performance.now() > noticeUntil) {
        notice = null;
        return;
    }
    ctx.fillStyle = "rgba(239, 68, 68, 0.9)";
    ctx.fillRect(w / 2 - 200, 10, 400, 30);
    ctx.fillStyle = "#ffffff";
    ctx.font = "600 14px 'Segoe UI', sans-serif";
    ctx.textAlign = "center";
    ctx.textBaseline = "middle";
    ctx.fillText(notice, w / 2, 25);
}

function drawLines(from, to, step, majorEvery, toScreen, vertical, extent) {
    for (let i = from; i <= to; i += step) {
        const p = Math.round(toScreen(i)) + 0.5;
        ctx.strokeStyle = i % majorEvery === 0 ? "rgba(148, 163, 184, 0.18)" : "rgba(148, 163, 184, 0.07)";
        ctx.beginPath();
        if (vertical) {
            ctx.moveTo(p, 0);
            ctx.lineTo(p, extent);
        } else {
            ctx.moveTo(0, p);
            ctx.lineTo(extent, p);
        }
        ctx.stroke();
    }
}

function drawTile(c, x, y, cell, alpha) {
    const pad = Math.max(1, cell * 0.06);
    ctx.globalAlpha = alpha;
    ctx.fillStyle = "rgba(30, 41, 59, 0.92)";
    ctx.strokeStyle = "rgba(96, 165, 250, 0.55)";
    ctx.lineWidth = 1;
    ctx.beginPath();
    ctx.roundRect(x + pad, y + pad, cell - pad * 2, cell - pad * 2, Math.max(2, cell * 0.12));
    ctx.fill();
    ctx.stroke();

    ctx.textAlign = "center";
    ctx.textBaseline = "middle";
    ctx.font = `${Math.max(8, cell * 0.45)}px 'Segoe UI Emoji', 'Noto Color Emoji', sans-serif`;
    ctx.fillText(c.icon, x + cell / 2, y + cell / 2 - (cell >= 48 ? cell * 0.08 : 0));

    if (cell >= 48) {
        ctx.font = `600 ${Math.max(9, cell * 0.16)}px 'Segoe UI', sans-serif`;
        ctx.fillStyle = "#94a3b8";
        ctx.fillText(c.typeId, x + cell / 2, y + cell * 0.82);
    }
    ctx.globalAlpha = 1;
}

function drawComponents(w, h, s, cell) {
    for (const c of components) {
        const x = (c.x * BASE_CELL - camera.x) * s + w / 2;
        const y = (c.y * BASE_CELL - camera.y) * s + h / 2;
        if (x + cell < 0 || y + cell < 0 || x > w || y > h) continue;

        const isDragSource = dragComp && dragComp.from.x === c.x && dragComp.from.y === c.y;
        drawTile(c, x, y, cell, isDragSource ? 0.35 : 1);
        drawComponentStatus(c, x, y, cell);
    }
}

function drawComponentStatus(component, x, y, cell) {
    const radius = Math.max(5, cell * 0.12);
    const left = x + radius + 2;
    const right = x + cell - radius - 2;
    const top = y + radius + 2;

    if (component.showPortWarning) {
        drawStatusBadge(component.isFull ? left : right, top, radius, "#facc15", "!");
    }
    if (component.isFull) {
        drawStatusBadge(right, top, radius, "#22c55e", "✓");
    }
}

function drawStatusBadge(cx, cy, radius, color, symbol) {
    ctx.beginPath();
    ctx.arc(cx, cy, radius, 0, Math.PI * 2);
    ctx.fillStyle = "rgba(15, 23, 42, 0.95)";
    ctx.fill();
    ctx.lineWidth = Math.max(1, radius * 0.18);
    ctx.strokeStyle = color;
    ctx.stroke();

    ctx.fillStyle = color;
    ctx.font = `700 ${Math.max(9, radius * 1.55)}px 'Segoe UI', sans-serif`;
    ctx.textAlign = "center";
    ctx.textBaseline = "middle";
    ctx.fillText(symbol, cx, cy + radius * 0.05);
}

function drawDragGhost(s, cell, w, h) {
    if (!dragComp || !moved) return;

    const { from, cell: target } = dragComp;
    const blocked = components.some(c => c.x === target.x && c.y === target.y && !(c.x === from.x && c.y === from.y))
        || connectors.some(cn => cn.cells.some(p => p.x === target.x && p.y === target.y));

    const x = (target.x * BASE_CELL - camera.x) * s + w / 2;
    const y = (target.y * BASE_CELL - camera.y) * s + h / 2;
    ctx.fillStyle = blocked ? "rgba(239, 68, 68, 0.12)" : "rgba(34, 197, 94, 0.12)";
    ctx.fillRect(x, y, cell, cell);

    const source = components.find(c => c.x === from.x && c.y === from.y);
    if (source) drawTile(source, x, y, cell, 0.65);
}

function drawPortHighlights(toScreen, s) {
    const ring = (port, color, radius) => {
        const w = sideMidWorld(port.x, port.y, port.side, BASE_CELL);
        const p = toScreen(w.x, w.y);
        ctx.strokeStyle = color;
        ctx.lineWidth = 2;
        ctx.beginPath();
        ctx.arc(p.x, p.y, radius, 0, Math.PI * 2);
        ctx.stroke();
    };

    if (pendingPort) {
        const color = pendingPort.role === "output" ? PORT_OUTPUT_COLOR : PORT_INPUT_COLOR;
        ring(pendingPort, color, Math.max(6, 8 * s));
    }
    if (hoverPort) ring(hoverPort, "rgba(248, 250, 252, 0.75)", Math.max(5, 7 * s));
}

function drawInstanceRing(s, cell, w, h) {
    if (!selectedInstance) return;

    const x = (selectedInstance.x * BASE_CELL - camera.x) * s + w / 2;
    const y = (selectedInstance.y * BASE_CELL - camera.y) * s + h / 2;
    ctx.strokeStyle = INSTANCE_COLOR;
    ctx.lineWidth = 2;
    ctx.beginPath();
    ctx.roundRect(x + 1, y + 1, cell - 2, cell - 2, Math.max(2, cell * 0.12));
    ctx.stroke();
}

function drawHover(s, cell, w, h) {
    if (!hover || dragging) return;

    const x = (hover.x * BASE_CELL - camera.x) * s + w / 2;
    const y = (hover.y * BASE_CELL - camera.y) * s + h / 2;
    const occupied = components.some(c => c.x === hover.x && c.y === hover.y);
    const [fill, stroke] = occupied
        ? ["rgba(239, 68, 68, 0.10)", "rgba(239, 68, 68, 0.35)"]
        : selected
            ? ["rgba(34, 197, 94, 0.10)", "rgba(34, 197, 94, 0.35)"]
            : ["rgba(59, 130, 246, 0.08)", "rgba(59, 130, 246, 0.35)"];

    ctx.fillStyle = fill;
    ctx.fillRect(x, y, cell, cell);
    ctx.strokeStyle = stroke;
    ctx.lineWidth = 1;
    ctx.strokeRect(x + 0.5, y + 0.5, cell - 1, cell - 1);
}

function drawFlash(s, cell, w, h) {
    if (!flash) return;
    if (performance.now() > flash.until) {
        flash = null;
        return;
    }

    const x = (flash.x * BASE_CELL - camera.x) * s + w / 2;
    const y = (flash.y * BASE_CELL - camera.y) * s + h / 2;
    ctx.fillStyle = flash.ok ? "rgba(34, 197, 94, 0.25)" : "rgba(239, 68, 68, 0.25)";
    ctx.fillRect(x, y, cell, cell);
}
