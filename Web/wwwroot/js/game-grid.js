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

function onPointerDown(px, py) {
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
        strokeConnectors(ctx, [selectedConnector], toScreen, BASE_CELL, Math.max(3, CONNECTOR_WIDTH * s * 1.5), SELECTION_COLOR);
    }
    drawSelectedConnectors(toScreen, BASE_CELL, Math.max(3, CONNECTOR_WIDTH * s * 1.5), SELECTION_COLOR);
    drawDragGhost(s, cell, w, h);
    drawPortDots(ctx, connectors, toScreen, BASE_CELL, Math.max(2.5, 4 * s));
    drawPortHighlights(toScreen, s);
    drawInstanceRing(s, cell, w, h);
    if (selectionMode) drawSelectionRect(s, cell, w, h);
    drawSelectedInstances(s, cell, w, h);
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
    // Blue ring indicator for multi-instance selection mode.
    for (const inst of selectedInstances) {
        const x = (inst.x * BASE_CELL - camera.x) * s + w / 2;
        const y = (inst.y * BASE_CELL - camera.y) * s + h / 2;
        if (x + cell < 0 || y + cell < 0 || x > w || y > h) continue;

        ctx.fillStyle = "rgba(59, 130, 246, 0.18)";
        ctx.fillRect(x + 1, y + 1, cell - 2, cell - 2);

        ctx.strokeStyle = SELECTION_COLOR;
        ctx.lineWidth = Math.max(2, 2 * s);
        ctx.beginPath();
        ctx.roundRect(x + 1, y + 1, cell - 2, cell - 2, Math.max(2, cell * 0.12));
        ctx.stroke();
    }

    // Orange ring indicator for components within the selection area.
    if (selectionMode && selectRect) {
        for (const c of components) {
            const x = (c.x * BASE_CELL - camera.x) * s + w / 2;
            const y = (c.y * BASE_CELL - camera.y) * s + h / 2;
            if (x + cell < 0 || y + cell < 0 || x > w || y > h) continue;

            if (c.x >= selectRect.minX && c.x <= selectRect.maxX &&
                c.y >= selectRect.minY && c.y <= selectRect.maxY) {
                ctx.strokeStyle = INSTANCE_COLOR;
                ctx.lineWidth = Math.max(2, 2 * s);
                ctx.beginPath();
                ctx.roundRect(x + 1, y + 1, cell - 2, cell - 2, Math.max(2, cell * 0.12));
                ctx.stroke();
            }
        }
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
