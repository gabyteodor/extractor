// File: atlas-map.js
// Purpose: Drag-to-pan navigation for the atlas map.
// Part of: Elemental Synthesis - Game Specification (Section 6.2 - Exploration)

const DRAG_THRESHOLD_PX = 5;
const CLICK_SUPPRESS_MS = 100;

let map = null;
let dotNetRef = null;
let pointerId = null;
let startX = 0;
let startY = 0;
let dragging = false;
let suppressClick = false;
let suppressTimer = 0;

export function initAtlasDrag(element, dotNet) {
    disposeAtlasDrag();
    map = element;
    dotNetRef = dotNet;
    map.addEventListener("pointerdown", onPointerDown);
    window.addEventListener("pointermove", onPointerMove, { passive: false });
    window.addEventListener("pointerup", onPointerUp);
    window.addEventListener("pointercancel", onPointerCancel);
    map.addEventListener("click", onClickCapture, true);
}

export function disposeAtlasDrag() {
    if (map) {
        map.removeEventListener("pointerdown", onPointerDown);
        map.removeEventListener("click", onClickCapture, true);
        map.style.transform = "";
        map.classList.remove("dragging");
    }

    window.removeEventListener("pointermove", onPointerMove);
    window.removeEventListener("pointerup", onPointerUp);
    window.removeEventListener("pointercancel", onPointerCancel);
    if (suppressTimer) {
        window.clearTimeout(suppressTimer);
        suppressTimer = 0;
    }

    map = null;
    dotNetRef = null;
    pointerId = null;
    dragging = false;
    suppressClick = false;
}

function onPointerDown(event) {
    if (!map || pointerId !== null) return;
    if (event.pointerType === "mouse" && event.button !== 0) return;

    pointerId = event.pointerId;
    startX = event.clientX;
    startY = event.clientY;
    dragging = false;
    suppressClick = false;
}

function onPointerMove(event) {
    if (!map || pointerId === null || event.pointerId !== pointerId) return;

    const dx = event.clientX - startX;
    const dy = event.clientY - startY;
    if (!dragging && Math.hypot(dx, dy) >= DRAG_THRESHOLD_PX) {
        dragging = true;
        map.classList.add("dragging");
    }
    if (!dragging) return;

    event.preventDefault();
    map.style.transform = `translate(${dx}px, ${dy}px)`;
}

function onPointerUp(event) {
    if (!map || pointerId === null || event.pointerId !== pointerId) return;

    const dx = event.clientX - startX;
    const dy = event.clientY - startY;
    const wasDragging = dragging;
    finishDrag();
    if (!wasDragging) return;

    suppressClick = true;
    suppressTimer = window.setTimeout(() => {
        suppressClick = false;
        suppressTimer = 0;
    }, CLICK_SUPPRESS_MS);

    const viewSize = parseViewSize();
    const rect = map.getBoundingClientRect();
    if (viewSize <= 0 || rect.width <= 0 || rect.height <= 0) return;

    const cellsX = Math.round(-dx / (rect.width / viewSize));
    const cellsY = Math.round(dy / (rect.height / viewSize));
    if (cellsX !== 0 || cellsY !== 0) {
        dotNetRef?.invokeMethodAsync("PanByCells", cellsX, cellsY);
    }
}

function onPointerCancel(event) {
    if (pointerId === null || event.pointerId !== pointerId) return;
    finishDrag();
}

function finishDrag() {
    if (map) {
        map.style.transform = "";
        map.classList.remove("dragging");
    }
    pointerId = null;
    dragging = false;
}

function onClickCapture(event) {
    if (!suppressClick) return;
    suppressClick = false;
    event.preventDefault();
    event.stopPropagation();
}

function parseViewSize() {
    if (!map) return 0;
    const raw = map.style.getPropertyValue("--view-size")
        || window.getComputedStyle(map).getPropertyValue("--view-size");
    const value = Number.parseInt(raw, 10);
    return Number.isFinite(value) ? value : 0;
}
