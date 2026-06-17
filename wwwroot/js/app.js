// Global app state and API helper
const API = (() => {
    const token = localStorage.getItem('token');
    const headers = { 'Content-Type': 'application/json' };
    if (token) headers['Authorization'] = `Bearer ${token}`;

    return {
        async get(url) {
            const res = await fetch(url, { headers });
            if (res.status === 401) { window.location.href = '/Home/Login'; return null; }
            if (!res.ok) throw new Error(await res.text());
            return res.json();
        },
        async post(url, body) {
            const res = await fetch(url, { method: 'POST', headers, body: JSON.stringify(body) });
            if (res.status === 401) { window.location.href = '/Home/Login'; return null; }
            if (!res.ok) { const e = await res.json(); throw new Error(e.error || e.message || 'Error'); }
            return res.json();
        },
        async put(url, body) {
            const res = await fetch(url, { method: 'PUT', headers, body: JSON.stringify(body) });
            if (res.status === 401) { window.location.href = '/Home/Login'; return null; }
            if (!res.ok) throw new Error(await res.text());
            return res;
        },
        async patch(url, body) {
            const res = await fetch(url, { method: 'PATCH', headers, body: JSON.stringify(body) });
            if (res.status === 401) { window.location.href = '/Home/Login'; return null; }
            if (!res.ok) throw new Error(await res.text());
            return res;
        },
        async del(url) {
            const res = await fetch(url, { method: 'DELETE', headers });
            if (res.status === 401) { window.location.href = '/Home/Login'; return null; }
            if (!res.ok) throw new Error(await res.text());
            return res;
        },
        formatCurrency(n) { return new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' }).format(n); },
        formatDate(d) { if (!d) return '-'; return new Date(d).toLocaleDateString('en-US', { year:'numeric', month:'short', day:'numeric' }); },
        statusClass(s) {
            const map = { Draft:'secondary', Sent:'info', Paid:'success', Overdue:'danger', Cancelled:'dark' };
            return `badge bg-${map[s] || 'secondary'}`;
        },
        methodClass(m) {
            const map = { Cash:'secondary', Check:'info', Card:'primary', BankTransfer:'warning', Stripe:'primary' };
            return `badge bg-${map[m] || 'secondary'}`;
        }
    };
})();

document.addEventListener('DOMContentLoaded', () => {
    const token = localStorage.getItem('token');
    if (!token && !window.noAuth) {
        const path = window.location.pathname;
        if (!path.includes('/Home/Login')) window.location.href = '/Home/Login';
    }
});

document.getElementById('logoutBtn')?.addEventListener('click', e => {
    e.preventDefault();
    localStorage.removeItem('token');
    localStorage.removeItem('user');
    localStorage.removeItem('permissions');
    window.location.href = '/Home/Login';
});

function initUser() {
    const user = JSON.parse(localStorage.getItem('user') || '{}');
    const el = document.getElementById('userName');
    if (el && user.name) el.textContent = user.name;
}

/// <summary>
/// Alpine.js layout component — provides permission-based nav visibility.
/// Call this in the body tag: <body x-data="appLayout()">
/// Then use x-if="can('permission.key')" in templates.
/// </summary>
function appLayout() {
    return {
        permissions: [],

        init() {
            initUser();
            // Load permissions from localStorage (set at login)
            const stored = localStorage.getItem('permissions');
            if (stored) {
                try { this.permissions = JSON.parse(stored); } catch {}
            }
        },

        /// <summary>
        /// Check if current user has a specific permission.
        /// Admin role always returns true.
        /// </summary>
        can(key) {
            const user = JSON.parse(localStorage.getItem('user') || '{}');
            if (user.role === 'Admin') return true;
            return this.permissions.includes(key);
        }
    };
}