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

export function sideBetween(fromCell, toCell) {
    const dx = toCell.x - fromCell.x;
    const dy = toCell.y - fromCell.y;
    if (dx === 0 && dy === -1) return 0;
    if (dx === 1 && dy === 0) return 1;
    if (dx === 0 && dy === 1) return 2;
    if (dx === -1 && dy === 0) return 3;
    throw new Error(`sideBetween: cells are not adjacent (from=(${fromCell.x},${fromCell.y}), to=(${toCell.x},${toCell.y}))`);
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

    return collinearDrop(pts);
}

// Drop points that are collinear with their neighbours (the middle point of a
// 3-point collinear run) as well as exact consecutive duplicates. A single pass
// with a sliding window of three keeps the path but removes zigzag-free
// intermediate points that add no corner.
export function collinearDrop(points) {
    const out = [];
    for (const p of points) {
        // Remove an exact duplicate of the last kept point.
        const last = out[out.length - 1];
        if (last && last.x === p.x && last.y === p.y) continue;

        // If the last kept point is collinear with the previous kept point and
        // the new point, drop it (it is not a real corner).
        if (out.length >= 2) {
            const a = out[out.length - 2];
            const b = out[out.length - 1];
            const cross = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
            if (cross === 0) out.pop();
        }

        out.push(p);
    }
    return out;
}

export function strokeConnectors(ctx, connectors, toScreen, base, width, color) {
    ctx.strokeStyle = color;
    ctx.lineWidth = width;
    ctx.lineJoin = "round";
    ctx.lineCap = "round";

    for (const conn of connectors) {
        ctx.strokeStyle = conn.state === "blocked" ? "#ef4444"
            : conn.state === "working" ? "#22c55e"
                : color;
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

export function drawConnectionArrows(ctx, connectors, toScreen, base, lineWidth, scale, animated = true) {
    const timeSeconds = performance.now() / 1000;

    for (const conn of connectors) {
        const points = connectorWorldPoints(conn, base).map(point => toScreen(point.x, point.y));
        if (points.length === 1) {
            const direction = SIDE_VECTORS[conn.from.side];
            const extent = lineWidth * 1.5;
            points.unshift({ x: points[0].x - direction.x * extent, y: points[0].y - direction.y * extent });
            points[1] = { x: points[1].x + direction.x * extent, y: points[1].y + direction.y * extent };
        }

        const segments = [];
        let totalLength = 0;
        for (let index = 1; index < points.length; index++) {
            const from = points[index - 1];
            const to = points[index];
            const dx = to.x - from.x;
            const dy = to.y - from.y;
            const length = Math.hypot(dx, dy);
            if (length < 0.001) continue;
            segments.push({ from, to, dx: dx / length, dy: dy / length, length });
            totalLength += length;
        }
        if (totalLength < 0.001) continue;

        const working = conn.state === "working";
        const blocked = conn.state === "blocked";
        const spacing = Math.min(Math.max(34, 64 * scale), totalLength);
        const offset = working && animated ? (timeSeconds * 45) % spacing : spacing / 2;
        const size = Math.max(4, 6 * scale);

        ctx.save();
        ctx.strokeStyle = blocked ? "#ef4444" : working ? "#22c55e" : "#22d3ee";
        ctx.globalAlpha = blocked ? 0.85 : working ? 1 : 0.55;
        ctx.lineWidth = Math.max(1.5, lineWidth * 0.35);
        ctx.lineCap = "round";
        ctx.lineJoin = "round";

        for (let distance = offset; distance < totalLength; distance += spacing) {
            let remaining = distance;
            for (const segment of segments) {
                if (remaining > segment.length) {
                    remaining -= segment.length;
                    continue;
                }

                const x = segment.from.x + segment.dx * remaining;
                const y = segment.from.y + segment.dy * remaining;
                const backX = x - segment.dx * size;
                const backY = y - segment.dy * size;
                const wingX = -segment.dy * size * 0.65;
                const wingY = segment.dx * size * 0.65;

                ctx.beginPath();
                ctx.moveTo(backX + wingX, backY + wingY);
                ctx.lineTo(x, y);
                ctx.lineTo(backX - wingX, backY - wingY);
                ctx.stroke();
                break;
            }
        }

        ctx.restore();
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
