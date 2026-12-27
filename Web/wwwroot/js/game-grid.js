// game-grid.js - Canvas-based game grid rendering and interaction
// Part of: Elemental Synthesis - Game Specification (Section 21: Selection Mode)

// Load the connector helpers with the same cache-busting query as this module,
// so a browser never mixes an old grid-connectors.js with new grid code.
const { sideMidWorld, cellCenterWorld, connectorWorldPoints, strokeConnectors, drawConnectionArrows, drawPortDots } =
    await import("./grid-connectors.js" + new URL(import.meta.url).search);

const BASE_CELL = 64;                       // Physical pixels per grid cell at 1x zoom.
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
const SELECTION_COLOR = "#3b82f6";          // Area-selection ring / rect color (blue).

let canvas, ctx, dotNet;
let level = 0;
let camera = { x: 0, y: 0 };   // World px at the viewport center.
let hover = null;              // { x, y } cell under the pointer.
let hoverPort = null;          // { x, y, side } port under the pointer.
let hoverComp = null;          // { x, y } component under the pointer.
let pendingPort = null;        // { x, y, side, role } pending connector port.
let portRoles = new Map();     // Persisted port roles: key "${x},${y},${side}" -> "output"|"input"

function scale() {
    return SCALES[level] ?? 1;
}

async function onPointerDown(px, py) {
    if (moved) return;

    // Paste preview: the next click places the clipboard at that cell.
    if (pastePreview) {
        const cell = cellAt(px, py);
        dotNet?.invokeMethodAsync("OnPasteAt", cell.x, cell.y);
        return;
    }

    // Click on a connector to select it (deselects any component).
    const port = portAt(px, py);
    if (port) {
        const role = determinePortRole(port);
        if (!role) {
            showNotice("Port is not connectable");
            requestDraw();
            return;
        }
        selectedConnector = null;
        selectedInstance = null;
        dotNet?.invokeMethodAsync("OnConnectorSelected", false, 0, 0, 0, 0, 0, 0);
        dotNet?.invokeMethodAsync("OnInstanceSelected", false, 0, 0);
        await dotNet?.invokeMethodAsync("OnPortClicked", port.x, port.y, port.side, role);
        requestDraw();
        return;
    }

    // Click on a connector to select it (deselects any component).
    const conn = connectorAt(px, py);
    if (conn) {
        selectedConnector = conn;
        selectedInstance = null;
        dotNet?.invokeMethodAsync("OnConnectorSelected", true, conn.from.x, conn.from.y, conn.from.side, conn.to.x, conn.to.y, conn.to.side);
        dotNet?.invokeMethodAsync("OnInstanceSelected", false, 0, 0);
        requestDraw();
        return;
    }

    const comp = componentAt(px, py);

    if (selected) {
        // Placement mode: clicking on grid to place component
        selectedConnector = null;
        dotNet?.invokeMethodAsync("OnConnectorSelected", false, 0, 0, 0, 0, 0, 0);
        const cell = cellAt(px, py);
        const ok = await dotNet.invokeMethodAsync("OnCellClicked", cell.x, cell.y);
        flash = { x: cell.x, y: cell.y, ok, until: performance.now() + FLASH_MS };
        setTimeout(requestDraw, FLASH_MS + 20);
    } else if (comp) {
        // Click on a component: select it (keep selection if already selected so it can be dragged).
        const alreadySelected = !!(selectedInstance && selectedInstance.x === comp.x && selectedInstance.y === comp.y);
        downComponentWasSelected = alreadySelected;
        if (!alreadySelected) {
            selectedInstance = { x: comp.x, y: comp.y };
            dotNet?.invokeMethodAsync("OnInstanceSelected", true, comp.x, comp.y);
        }
        selectedConnector = null;
        dotNet?.invokeMethodAsync("OnConnectorSelected", false, 0, 0, 0, 0, 0, 0);
    } else {
        // Click on empty space: deselect instance/connector
        if (selectedConnector) {
            selectedConnector = null;
            dotNet?.invokeMethodAsync("OnConnectorSelected", false, 0, 0, 0, 0, 0, 0);
        }
        if (selectedInstance) {
            selectedInstance = null;
            dotNet?.invokeMethodAsync("OnInstanceSelected", false, 0, 0);
        }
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
    if (pastePreview) {
        canvas.style.cursor = "copy";
        return;
    }
    if (dragging && moved) {
        canvas.style.cursor = "grabbing";
        return;
    }
    canvas.style.cursor = hoverPort ? "pointer"
        : selected ? "crosshair"
            : hoverComp ? "move"
                : "grab";
}

function gridBounds() {
    const xs = [];
    const ys = [];
    for (const c of components) { xs.push(c.x); ys.push(c.y); }
    for (const cn of connectors) {
        xs.push(cn.from.x, cn.to.x);
        ys.push(cn.from.y, cn.to.y);
        for (const cell of cn.cells || []) { xs.push(cell.x); ys.push(cell.y); }
    }
    if (xs.length === 0) return null;
    const pad = 2; // cells of padding around content
    return {
        minX: (Math.min(...xs) - pad) * BASE_CELL,
        minY: (Math.min(...ys) - pad) * BASE_CELL,
        maxX: (Math.max(...xs) + pad) * BASE_CELL,
        maxY: (Math.max(...ys) + pad) * BASE_CELL
    };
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
    // Ports are only selectable for the component that is already selected.
    // While a connector is pending, any port can be the other endpoint.
    // Hit-testing every component made ports steal clicks from selection at low zoom.
    if (selectionMode || (!pendingPort && !selectedInstance)) return null;

    const rect = canvas.getBoundingClientRect();
    const s = scale();
    const cell = BASE_CELL * s;
    // Cap the tolerance below half a cell so the component centre stays draggable.
    const tolerance = Math.max(2, Math.min(8, cell * 0.18));

    for (const c of components) {
        if (!pendingPort && (c.x !== selectedInstance.x || c.y !== selectedInstance.y)) continue;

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
    const animateConnectors = animationsAllowed();
    strokeConnectors(ctx, connectors, toScreen, BASE_CELL, connectorWidth, CONNECTOR_COLOR);
    drawConnectionArrows(ctx, connectors, toScreen, BASE_CELL, connectorWidth, s, animateConnectors);
    if (selectedConnector) {
        strokeConnectors(ctx, [selectedConnector], toScreen, BASE_CELL, Math.max(3, CONNECTOR_WIDTH * s * 1.5), SELECTION_COLOR);
    }
    drawSelectedConnectors(toScreen, BASE_CELL, Math.max(3, CONNECTOR_WIDTH * s * 1.5), SELECTION_COLOR);
    drawDragGhost(s, cell, w, h);
    drawPastePreview(s, w, h);
    drawPortDots(ctx, connectors, toScreen, BASE_CELL, Math.max(2.5, 4 * s));
    drawFilterPortIndicators(ctx, components, connectors, toScreen, s);
    drawPortHighlights(toScreen, s);
    drawInstanceRing(s, cell, w, h);
    if (selectionMode) drawSelectionRect(s, cell, w, h);
    drawSelectedInstances(s, cell, w, h);
    drawHover(s, cell, w, h);
    drawFlash(s, cell, w, h);
    drawNotice(s, w, h);

    // Animate chevrons only while at least one connection is transferring resources.
    if (animateConnectors && connectors.some(conn => conn.state === "working")) requestDraw();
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

    if (c.isLocked) {
        ctx.fillStyle = "#f59e0b";
        ctx.font = `${Math.max(10, cell * 0.28)}px 'Segoe UI Emoji', 'Noto Color Emoji', sans-serif`;
        ctx.textAlign = "right";
        ctx.textBaseline = "bottom";
        ctx.fillText("🔒", x + cell - 2, y + cell - 2);
        ctx.textAlign = "center";
        ctx.textBaseline = "middle";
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

function drawPastePreview(s, w, h) {
    if (!pastePreview || !clipboard) return;

    const rect = canvas.getBoundingClientRect();
    const anchor = hover ?? cellAt(rect.width / 2, rect.height / 2);
    const ax = anchor.x;
    const ay = anchor.y;
    const toScreen = (wx, wy) => ({ x: (wx - camera.x) * s + w / 2, y: (wy - camera.y) * s + h / 2 });

    // Connector ghosts first, under the component ghosts.
    ctx.save();
    ctx.strokeStyle = "rgba(34, 211, 238, 0.75)";
    ctx.lineWidth = Math.max(2, CONNECTOR_WIDTH * s * 0.5);
    ctx.lineJoin = "round";
    ctx.lineCap = "round";
    for (const conn of clipboard.connectors || []) {
        const from = { x: ax + conn.from.dx, y: ay + conn.from.dy, side: conn.from.side };
        const to = { x: ax + conn.to.dx, y: ay + conn.to.dy, side: conn.to.side };
        const cells = (conn.cells || []).map(cell => ({ x: ax + cell.dx, y: ay + cell.dy }));
        const pts = connectorWorldPoints({ from, to, cells }, BASE_CELL).map(p => toScreen(p.x, p.y));
        ctx.beginPath();
        if (pts.length === 1) {
            const extent = Math.max(4, 8 * s);
            const horizontal = conn.from.side === 1 || conn.from.side === 3;
            ctx.moveTo(pts[0].x - (horizontal ? extent : 0), pts[0].y - (horizontal ? 0 : extent));
            ctx.lineTo(pts[0].x + (horizontal ? extent : 0), pts[0].y + (horizontal ? 0 : extent));
        } else {
            ctx.moveTo(pts[0].x, pts[0].y);
            for (let i = 1; i < pts.length; i++) ctx.lineTo(pts[i].x, pts[i].y);
        }
        ctx.stroke();
    }
    ctx.restore();

    // Component ghosts, red where the target cell is already occupied.
    const cell = BASE_CELL * s;
    for (const comp of clipboard.components || []) {
        const cx = ax + comp.dx;
        const cy = ay + comp.dy;
        const x = (cx * BASE_CELL - camera.x) * s + w / 2;
        const y = (cy * BASE_CELL - camera.y) * s + h / 2;
        drawTile(comp, x, y, cell, 0.55);
        if (components.some(c => c.x === cx && c.y === cy)) {
            ctx.fillStyle = "rgba(239, 68, 68, 0.35)";
            ctx.fillRect(x, y, cell, cell);
        }
    }

    // Anchor cell outline.
    const x = (ax * BASE_CELL - camera.x) * s + w / 2;
    const y = (ay * BASE_CELL - camera.y) * s + h / 2;
    ctx.strokeStyle = "rgba(34, 197, 94, 0.9)";
    ctx.lineWidth = 2;
    ctx.strokeRect(x + 1, y + 1, cell - 2, cell - 2);
}

function drawFilterPortIndicators(ctx, components, connectors, toScreen, s) {
    const radius = Math.max(6, 8 * s);
    for (const comp of components) {
        if (!["EF", "NF", "CNF", "CLF", "CCF", "CBF", "CSF", "IF"].includes(comp.typeId)) continue;
        const outs = connectors.filter(c => c.from.x === comp.x && c.from.y === comp.y);
        if (outs.length === 0) continue;
        // Fixed output roles: 0 = success, 1 = fail. Legacy connectors without
        // an outputIndex fill the remaining free slots in list order.
        const slots = [null, null];
        const pending = [];
        for (const conn of outs) {
            if (Number.isInteger(conn.outputIndex) && conn.outputIndex >= 0 &&
                conn.outputIndex < slots.length && !slots[conn.outputIndex]) {
                slots[conn.outputIndex] = conn;
            } else {
                pending.push(conn);
            }
        }
        let next = 0;
        for (const conn of pending) {
            while (next < slots.length && slots[next]) next++;
            if (next >= slots.length) break;
            slots[next++] = conn;
        }
        const successConn = slots[0];
        const failConn = slots[1];

        const drawBadge = (conn, symbol, ringColor, textColor, fillColor) => {
            const w = sideMidWorld(conn.from.x, conn.from.y, conn.from.side, BASE_CELL);
            const p = toScreen(w.x, w.y);
            ctx.beginPath();
            ctx.arc(p.x, p.y, radius, 0, Math.PI * 2);
            ctx.fillStyle = fillColor;
            ctx.fill();
            ctx.lineWidth = Math.max(1, radius * 0.18);
            ctx.strokeStyle = ringColor;
            ctx.stroke();

            ctx.fillStyle = textColor;
            ctx.font = `700 ${Math.max(9, radius * 1.5)}px 'Segoe UI', sans-serif`;
            ctx.textAlign = "center";
            ctx.textBaseline = "middle";
            ctx.fillText(symbol, p.x, p.y + radius * 0.05);
        };

        if (successConn) drawBadge(successConn, "✓", "#22c55e", "#22c55e", "rgba(15, 23, 42, 0.95)");
        if (failConn) drawBadge(failConn, "✕", "#ef4444", "#ffffff", "rgba(239, 68, 68, 0.95)");
    }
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

function drawSelectionRect(s, cell, w, h) {
    if (!selectionMode || !selectRect) return;

    const { minX, minY, maxX, maxY } = selectRect;
    const x = (minX * BASE_CELL - camera.x) * s + w / 2;
    const y = (minY * BASE_CELL - camera.y) * s + h / 2;
    const width = (maxX - minX + 1) * cell;
    const height = (maxY - minY + 1) * cell;

    ctx.fillStyle = "rgba(59, 130, 246, 0.14)";
    ctx.fillRect(x, y, width, height);

    ctx.strokeStyle = "#3b82f6";
    ctx.lineWidth = Math.max(2, 2 * s);
    ctx.beginPath();
    ctx.roundRect(x + 0.5, y + 0.5, Math.max(0, width - 1), Math.max(0, height - 1), Math.max(2, cell * 0.12));
    ctx.stroke();

    // Outer contrasting stroke on the selection rectangle.
    ctx.strokeStyle = "rgba(255, 255, 255, 0.35)";
    ctx.lineWidth = Math.max(1, 1 * s);
    ctx.beginPath();
    ctx.roundRect(x, y, width, height, Math.max(2, cell * 0.12));
    ctx.stroke();
}

function drawSelectedInstances(s, cell, w, h) {
    // Orange ring indicator for each selected component in multi-instance selection mode.
    for (const inst of selectedInstances) {
        const x = (inst.x * BASE_CELL - camera.x) * s + w / 2;
        const y = (inst.y * BASE_CELL - camera.y) * s + h / 2;
        if (x + cell < 0 || y + cell < 0 || x > w || y > h) continue;

        // Translucent blue fill overlay on selected components.
        ctx.fillStyle = "rgba(59, 130, 246, 0.18)";
        ctx.fillRect(x + 1, y + 1, cell - 2, cell - 2);

        // Orange ring around each selected component.
        ctx.strokeStyle = INSTANCE_COLOR;
        ctx.lineWidth = Math.max(2, 2 * s);
        ctx.beginPath();
        ctx.roundRect(x + 1, y + 1, cell - 2, cell - 2, Math.max(2, cell * 0.12));
        ctx.stroke();
    }
}

function drawSelectedConnectors(toScreen, base, width, color) {
    ctx.strokeStyle = color;
    ctx.lineWidth = width;
    ctx.lineJoin = "round";
    ctx.lineCap = "round";

    for (const conn of selectedConnectors) {
        const pts = connectorWorldPoints(conn, base).map(p => toScreen(p.x, p.y));
        ctx.beginPath();
        if (pts.length === 1) {
            const extent = width * 1.5;
            const horizontal = conn.from.side === 1 || conn.from.side === 3;
            ctx.moveTo(pts[0].x - (horizontal ? extent : 0), pts[0].y - (horizontal ? 0 : extent));
            ctx.lineTo(pts[0].x + (horizontal ? extent : 0), pts[0].y + (horizontal ? 0 : extent));
        } else {
            ctx.moveTo(pts[0].x, pts[0].y);
            for (let i = 1; i < pts.length; i++) ctx.lineTo(pts[i].x, pts[i].y);
        }
        ctx.stroke();
    }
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

// Module initialization
let moved = false;
let dragging = false;
let dragComp = null;
let selectRect = null;
let selectedConnector = null;
let selectedInstance = null;
let selectedInstances = [];
let notice = null;
let noticeUntil = 0;
let flash = null;
let raf = 0;
let selected = null;
let clipboard = null;          // Copied components and connectors pushed from .NET.
let pastePreview = false;      // Whether the paste ghost follows the pointer.
let pointerX = 0;
let pointerY = 0;
let startX = 0;
let startY = 0;
let pointerIsDown = false;
let activePointerId = null;
let downCell = null;
let downComponent = null;
let downComponentWasSelected = false;
let selectionMode = false;
let selectedConnectors = [];
let components = [];
let connectors = [];
let listeners = null;
let animationsEnabled = true;

export function init(canvasElement, dotNetRef) {
    canvas = canvasElement;
    ctx = canvas.getContext("2d");
    dotNet = dotNetRef;

    const onPointerDownEvent = (e) => {
        if (e.button !== 0 || pointerIsDown) return;

        pointerIsDown = true;
        activePointerId = e.pointerId;
        moved = false;
        dragging = false;
        dragComp = null;
        const rect = canvas.getBoundingClientRect();
        const px = e.clientX - rect.left;
        const py = e.clientY - rect.top;
        startX = pointerX = px;
        startY = pointerY = py;
        downCell = cellAt(px, py);
        downComponent = componentAt(px, py);
        if (selectionMode) {
            selectRect = null;
        } else {
            onPointerDown(px, py);
        }

        if (canvas.setPointerCapture) canvas.setPointerCapture(e.pointerId);
    };

    const onPointerMoveEvent = (e) => {
        const rect = canvas.getBoundingClientRect();
        const px = e.clientX - rect.left;
        const py = e.clientY - rect.top;

        if (!pointerIsDown || e.pointerId !== activePointerId) {
            hoverPort = portAt(px, py);
            hoverComp = componentAt(px, py);
            hover = cellAt(px, py);
            updateCursor();
            requestDraw();
            return;
        }

        const dx = px - startX;
        const dy = py - startY;
        moved = Math.hypot(dx, dy) > CLICK_SLOP;

        if (selectionMode) {
            if (moved && downCell) {
                const endCell = cellAt(px, py);
                selectRect = {
                    minX: Math.min(downCell.x, endCell.x),
                    minY: Math.min(downCell.y, endCell.y),
                    maxX: Math.max(downCell.x, endCell.x),
                    maxY: Math.max(downCell.y, endCell.y)
                };
            }
        } else {
            if (selectedInstance && moved && !dragging) {
                dragging = true;
                dragComp = { from: selectedInstance };
            }

            if (dragging && dragComp) {
                dragComp.cell = cellAt(px, py);
            } else if (moved && !selectedInstance && (pointerX !== px || pointerY !== py)) {
                const s = scale();
                camera.x -= (px - pointerX) / s;
                camera.y -= (py - pointerY) / s;
                // Clamp the camera to the available grid bounds on both axes.
                const bounds = gridBounds();
                if (bounds) clampCamera(camera, bounds.minX, bounds.minY, bounds.maxX, bounds.maxY);
            }
        }

        pointerX = px;
        pointerY = py;

        if (!dragging) {
            hoverPort = portAt(px, py);
            hoverComp = componentAt(px, py);
            hover = cellAt(px, py);
            updateCursor();
        }

        requestDraw();
    };

    const onPointerUpEvent = (e) => {
        if (!pointerIsDown || e.pointerId !== activePointerId) return;

        const rect = canvas.getBoundingClientRect();
        const px = e.clientX - rect.left;
        const py = e.clientY - rect.top;
        moved = Math.hypot(px - startX, py - startY) > CLICK_SLOP;

        if (selectionMode) {
            if (moved && downCell) {
                const endCell = cellAt(px, py);
                dotNet?.invokeMethodAsync("OnAreaSelected", downCell.x, downCell.y, endCell.x, endCell.y);
            } else if (downComponent) {
                dotNet?.invokeMethodAsync("OnToggleInstanceSelection", downComponent.x, downComponent.y);
            }
            selectRect = null;
        } else if (dragComp) {
            const target = cellAt(px, py);
            dotNet?.invokeMethodAsync("OnComponentDropped",
                dragComp.from.x, dragComp.from.y, target.x, target.y);
            dragComp = null;
        } else if (!moved && downComponent && downComponentWasSelected) {
            // A simple click on an already-selected component deselects it.
            selectedInstance = null;
            dotNet?.invokeMethodAsync("OnInstanceSelected", false, 0, 0);
        }

        pointerIsDown = false;
        activePointerId = null;
        downCell = null;
        downComponent = null;
        downComponentWasSelected = false;
        dragging = false;
        moved = false;
        updateCursor();
        requestDraw();
    };

    const onPointerCancelEvent = (e) => {
        if (!pointerIsDown || e.pointerId !== activePointerId) return;
        pointerIsDown = false;
        activePointerId = null;
        downCell = null;
        downComponent = null;
        downComponentWasSelected = false;
        dragging = false;
        dragComp = null;
        selectRect = null;
        moved = false;
        updateCursor();
        requestDraw();
    };

    const onWheelEvent = (e) => {
        e.preventDefault();
        const delta = Math.sign(e.deltaY);
        if (delta !== 0) {
            if (delta > 0 && level < 4) level++;
            else if (delta < 0 && level > 0) level--;
            dotNet?.invokeMethodAsync("OnZoomChanged", level);
            requestDraw();
        }
    };

    const onKeyDownEvent = (e) => {
        if (e.target && (e.target.tagName === "INPUT" || e.target.tagName === "TEXTAREA" || e.target.isContentEditable)) return;

        // Copy / paste shortcuts are handled before the general modifier guard.
        if ((e.ctrlKey || e.metaKey) && !e.altKey) {
            const key = e.key.toLowerCase();
            if (key === "c") {
                dotNet?.invokeMethodAsync("OnCopySelection");
                e.preventDefault();
                return;
            }
            if (key === "v") {
                dotNet?.invokeMethodAsync("OnStartPaste");
                e.preventDefault();
                return;
            }
        }

        if (e.ctrlKey || e.metaKey || e.altKey) return;

        if (e.key === "Delete" || e.key === "Backspace") {
            if (selectionMode && selectedInstances.length > 0) {
                dotNet?.invokeMethodAsync("DeleteAllSelected");
            } else if (selectedConnector) {
                dotNet?.invokeMethodAsync("OnDeleteSelectedConnector",
                    selectedConnector.from.x, selectedConnector.from.y, selectedConnector.from.side,
                    selectedConnector.to.x, selectedConnector.to.y, selectedConnector.to.side);
            } else if (selectedInstance) {
                dotNet?.invokeMethodAsync("OnDeleteSelected");
            }
            e.preventDefault();
        } else if (e.key === "Escape") {
            if (pastePreview) {
                dotNet?.invokeMethodAsync("OnCancelPaste");
            } else {
                dotNet?.invokeMethodAsync("OnCancelSelection");
            }
        } else if (e.key === "s" || e.key === "S") {
            selectionMode = !selectionMode;
            dotNet?.invokeMethodAsync("OnSelectionModeToggled", selectionMode);
        } else if (e.key === "l" || e.key === "L") {
            if (selectionMode && selectedInstances.length > 0) {
                dotNet?.invokeMethodAsync("OnToggleLockSelection");
            } else if (selectedInstance) {
                dotNet?.invokeMethodAsync("OnToggleLock", selectedInstance.x, selectedInstance.y);
            }
        }
    };

    const onContextMenuEvent = (e) => {
        e.preventDefault();
        if (pastePreview) {
            // Right-click turns the whole preview 90° clockwise.
            dotNet?.invokeMethodAsync("OnPasteRightClicked");
            return;
        }
        const rect = canvas.getBoundingClientRect();
        const px = e.clientX - rect.left;
        const py = e.clientY - rect.top;
        const conn = connectorAt(px, py);
        if (conn) {
            dotNet?.invokeMethodAsync("OnConnectorRightClicked",
                conn.from.x, conn.from.y, conn.from.side,
                conn.to.x, conn.to.y, conn.to.side);
        } else {
            dotNet?.invokeMethodAsync("OnCancelSelection");
        }
    };

    listeners = {
        pointerdown: onPointerDownEvent,
        pointermove: onPointerMoveEvent,
        pointerup: onPointerUpEvent,
        pointercancel: onPointerCancelEvent,
        lostpointercapture: onPointerCancelEvent,
        pointerleave: onPointerLeave,
        wheel: onWheelEvent,
        contextmenu: onContextMenuEvent
    };
    canvas.addEventListener("pointerdown", listeners.pointerdown);
    canvas.addEventListener("pointermove", listeners.pointermove);
    canvas.addEventListener("pointerup", listeners.pointerup);
    canvas.addEventListener("pointercancel", listeners.pointercancel);
    canvas.addEventListener("lostpointercapture", listeners.lostpointercapture);
    canvas.addEventListener("pointerleave", listeners.pointerleave);
    canvas.addEventListener("wheel", listeners.wheel, { passive: false });
    canvas.addEventListener("contextmenu", listeners.contextmenu);

    window.addEventListener("keydown", onKeyDownEvent);
    // Store for cleanup.
    listeners.keydown = onKeyDownEvent;

    resize();
}

export function dispose() {
    if (!canvas || !listeners) return;
    for (const [event, listener] of Object.entries(listeners)) {
        if (event === "keydown") {
            window.removeEventListener(event, listener);
        } else {
            canvas.removeEventListener(event, listener);
        }
    }
    listeners = null;
    pointerIsDown = false;
    activePointerId = null;
}

// Functions called from C# via InvokeVoidAsync
export function setSelectionMode(on) {
    selectionMode = on;
    selectRect = null;
    requestDraw();
}

export function setSelectedInstances(instances) {
    selectedInstances = Array.isArray(instances) ? instances : (instances ? [instances] : []);
    requestDraw();
}

export function setSelectedConnectors(connectors) {
    selectedConnectors = Array.isArray(connectors) ? connectors : (connectors ? [connectors] : []);
    requestDraw();
}

export function setSelectedConnector(connector) {
    if (!connector) {
        selectedConnector = null;
    } else if (connector.from) {
        selectedConnector = connector;
    } else {
        // Accept the flat { fromX, fromY, ... } shape as well.
        selectedConnector = {
            from: { x: connector.fromX, y: connector.fromY, side: connector.fromSide },
            to: { x: connector.toX, y: connector.toY, side: connector.toSide },
            cells: connector.cells || []
        };
    }
    requestDraw();
}

export function setComponents(componentsData) {
    components = componentsData || [];
    requestDraw();
}

export function setConnectors(connectorsData) {
    connectors = connectorsData || [];
    requestDraw();
}

export function setPendingPort(port) {
    pendingPort = port;
    requestDraw();
}

// Enables or disables canvas animations (connector chevron flow).
export function setAnimationsEnabled(enabled) {
    animationsEnabled = enabled !== false;
    requestDraw();
}

// The CSS class is the authoritative user setting: checking it here as well
// keeps the canvas static even when no setAnimationsEnabled call arrived.
function animationsAllowed() {
    return animationsEnabled && !document.querySelector(".no-animations");
}

// Shows a paste ghost of the clipboard, anchored at the hovered cell.
export function startPastePreview(data) {
    clipboard = data || null;
    pastePreview = !!clipboard && (clipboard.components || []).length > 0;
    updateCursor();
    requestDraw();
}

// Stops the paste preview and drops the clipboard payload.
export function endPastePreview() {
    pastePreview = false;
    clipboard = null;
    updateCursor();
    requestDraw();
}

export function setSelectedInstance(instance) {
    selectedInstance = instance;
    requestDraw();
}

export function setSelection(typeId) {
    selected = typeId;
    requestDraw();
}

export function setSelectRect(rect) {
    selectRect = rect;
    requestDraw();
}

export function stepZoom(delta) {
    if (delta > 0 && level < 4) level++;
    else if (delta < 0 && level > 0) level--;
    dotNet?.invokeMethodAsync("OnZoomChanged", level);
    requestDraw();
}

export function resetView() {
    level = 0;
    camera = { x: 0, y: 0 };
    dotNet?.invokeMethodAsync("OnZoomChanged", level);
    requestDraw();
}

// Helpers exposed for tests / reuse.
// Map a scale factor to its SCALES index without assuming power-of-two steps.
export function zoomLevelForScale(scaleValue) {
    const idx = SCALES.indexOf(scaleValue);
    if (idx >= 0) return idx;
    // Fall back to the nearest scale instead of silently using index 0.
    let best = 0;
    let bestDiff = Infinity;
    for (let i = 0; i < SCALES.length; i++) {
        const diff = Math.abs(SCALES[i] - scaleValue);
        if (diff < bestDiff) {
            bestDiff = diff;
            best = i;
        }
    }
    return best;
}
export const getZoomLevel = zoomLevelForScale;

// Clamp a camera to a grid's bounds on both axes (min and max).
export function clampCamera(cam, gridMinX, gridMinY, gridMaxX, gridMaxY) {
    cam.x = Math.min(Math.max(cam.x, gridMinX), gridMaxX);
    cam.y = Math.min(Math.max(cam.y, gridMinY), gridMaxY);
    return cam;
}
export const clampCameraToBounds = clampCamera;
