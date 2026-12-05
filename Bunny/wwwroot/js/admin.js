// Shared helpers for the admin pages
function toast(message, isError) {
    let container = document.querySelector('.toasts');
    if (!container) {
        container = document.createElement('div');
        container.className = 'toasts';
        container.setAttribute('role', 'status');
        document.body.appendChild(container);
    }

    const element = document.createElement('div');
    element.className = 'toast' + (isError ? ' error' : '');
    element.textContent = message;
    container.appendChild(element);
    setTimeout(() => element.remove(), 4000);
}

// POSTs form fields and returns true on success; shows the server's reason otherwise
async function adminPost(url, fields, headers) {
    try {
        const response = await fetch(url, { method: 'POST', body: new URLSearchParams(fields || {}), headers: headers || {} });
        if (response.ok) {
            return true;
        }

        let reason = 'Request failed (' + response.status + ')';
        try {
            const body = await response.json();
            reason = body.reason || body.Reason || body.title || reason;
        } catch { }

        toast(reason, true);
    } catch {
        toast('The server cannot be reached', true);
    }

    return false;
}

async function adminAction(url, fields, confirmText) {
    if (confirmText && !confirm(confirmText)) {
        return;
    }

    if (await adminPost(url, fields)) {
        location.reload();
    }
}

async function copyText(text, label) {
    try {
        await navigator.clipboard.writeText(text);
        toast((label || 'Text') + ' copied');
    } catch {
        toast('Copying is not allowed in this browser', true);
    }
}

async function logout() {
    await adminPost('/api/admin/logout');
    location.href = '/admin/login';
}

// Client-side row filter: <input data-filter="#tableId">
document.addEventListener('input', event => {
    const target = event.target.closest('[data-filter]');
    if (!target) {
        return;
    }

    const query = target.value.trim().toLowerCase();
    document.querySelectorAll(target.dataset.filter + ' [data-row]').forEach(row => {
        row.hidden = query.length > 0 && !row.textContent.toLowerCase().includes(query);
    });
});
