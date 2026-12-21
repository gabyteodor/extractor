// File: clipboard.js
// Purpose: Copies text to the system clipboard for compound notation copy buttons.

// Copies text to the clipboard, falling back to a hidden textarea when the
// Clipboard API is unavailable (for example on a non-secure origin).
export async function copyText(text) {
    if (navigator.clipboard && window.isSecureContext) {
        try {
            await navigator.clipboard.writeText(text);
            return;
        } catch {
            // Permission denied or no user activation: fall through to the legacy path.
        }
    }

    const area = document.createElement("textarea");
    area.value = text;
    area.setAttribute("readonly", "");
    area.style.position = "fixed";
    area.style.opacity = "0";
    document.body.appendChild(area);
    area.select();
    try {
        document.execCommand("copy");
    } finally {
        document.body.removeChild(area);
    }
}
