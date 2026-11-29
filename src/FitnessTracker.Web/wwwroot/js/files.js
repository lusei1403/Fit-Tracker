// Saves text as a file. On phones that support it, opens the native share sheet so the
// backup can go straight to Drive/Files/e-mail; otherwise falls back to a download.
export async function saveText(fileName, content, contentType) {
    const blob = new Blob([content], { type: contentType });
    try {
        const file = new File([blob], fileName, { type: contentType });
        if (navigator.canShare && navigator.canShare({ files: [file] }) && /Android|iPhone|iPad/i.test(navigator.userAgent)) {
            await navigator.share({ files: [file], title: fileName });
            return;
        }
    } catch (e) {
        if (e && e.name === 'AbortError') return; // user closed the share sheet
    }
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    a.remove();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
}
