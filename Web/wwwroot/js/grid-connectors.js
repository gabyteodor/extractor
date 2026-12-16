// File: grid-connectors.js
// Purpose: Connector geometry and canvas stroking: port midpoints, cell-center
//          bends, 6px colored lines with round joins.
// Part of: Elemental Synthesis - Game Specification (Section 5: Connections)

export const SIDE_VECTORS = [{ x: 0, y: -1 }, { x: 1, y: 0 }, { x: 0, y: 1 }, { x: -1, y: 0 }];

export function sideMidWorld(cx, cy, side, base) {
    const v = SIDE_VECTORS[side];
    return { x: (cx + 0.5 + 0.5 * v.x) * base, y: (cy + 0.5 + 0.5 * v.y) * base };
}

export function cellCenterWorld(cx, cy, base) {
    return { x: (cx + 0.5) * base, y: (cy + 0.5) * base };
}

function sideBetween(fromCell, toCell) {
    const dx = toCell.x - fromCell.x;
    const dy = toCell.y - fromCell.y;
    if (dy === -1) return 0;
    if (dx === 1) return 1;
    if (dy === 1) return 2;
    return 3;
}

// World-space polyline: source port midpoint, then per empty cell the entry
// midpoint, the cell center (the 90-degree bend) and the exit midpoint,
// then the target port midpoint. Collinear duplicates are dropped.
export function connectorWorldPoints(conn, base) {
    const pts = [sideMidWorld(conn.from.x, conn.from.y, conn.from.side, base)];
    const nodes = [conn.from, ...conn.cells, conn.to];

    for (let i = 1; i < nodes.length - 1; i++) {
        const cell = conn.cells[i - 1];
        const entry = sideBetween(cell, nodes[i - 1]);
        const exit = sideBetween(cell, nodes[i + 1]);
        pts.push(sideMidWorld(cell.x, cell.y, entry, base));
        pts.push(cellCenterWorld(cell.x, cell.y, base));
        pts.push(sideMidWorld(cell.x, cell.y, exit, base));
    }

    pts.push(sideMidWorld(conn.to.x, conn.to.y, conn.to.side, base));

    return pts.filter((p, i) => i === 0 || p.x !== pts[i - 1].x || p.y !== pts[i - 1].y);
}

export function strokeConnectors(ctx, connectors, toScreen, base, width, color) {
    ctx.strokeStyle = color;
    ctx.lineWidth = width;
    ctx.lineJoin = "round";
    ctx.lineCap = "round";

    for (const conn of connectors) {
        const pts = connectorWorldPoints(conn, base).map(p => toScreen(p.x, p.y));
        ctx.beginPath();
        ctx.moveTo(pts[0].x, pts[0].y);
        for (let i = 1; i < pts.length; i++) ctx.lineTo(pts[i].x, pts[i].y);
        ctx.stroke();
    }
}

export function drawPortDots(ctx, connectors, toScreen, base, radius, color) {
    const PORT_OUTPUT_COLOR = "#22c55e"; // Output dot color (green).
    const PORT_INPUT_COLOR = "#ef4444";  // Input dot color (red).

    for (const conn of connectors) {
        // From end = output (green)
        ctx.fillStyle = PORT_OUTPUT_COLOR;
        const wFrom = sideMidWorld(conn.from.x, conn.from.y, conn.from.side, base);
        const pFrom = toScreen(wFrom.x, wFrom.y);
        ctx.beginPath();
        ctx.arc(pFrom.x, pFrom.y, radius, 0, Math.PI * 2);
        ctx.fill();

        // To end = input (red)
        ctx.fillStyle = PORT_INPUT_COLOR;
        const wTo = sideMidWorld(conn.to.x, conn.to.y, conn.to.side, base);
        const pTo = toScreen(wTo.x, wTo.y);
        ctx.beginPath();
        ctx.arc(pTo.x, pTo.y, radius, 0, Math.PI * 2);
        ctx.fill();
    }
}
