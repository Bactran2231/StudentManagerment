(function (global) {
    'use strict';

    const TOKEN_KEY = 'jwt_token';
    const USER_KEY = 'jwt_user';

    function decodePayload(token) {
        if (!token || typeof token !== 'string') {
            return null;
        }

        const parts = token.split('.');
        if (parts.length !== 3) {
            return null;
        }

        try {
            const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
            const padded = base64 + '='.repeat((4 - (base64.length % 4)) % 4);
            const binary = atob(padded);
            const bytes = Uint8Array.from(binary, (c) => c.charCodeAt(0));
            const json = new TextDecoder().decode(bytes);
            return JSON.parse(json);
        } catch {
            return null;
        }
    }

    function isTokenValid(token) {
        const payload = decodePayload(token);
        if (!payload || typeof payload.exp !== 'number') {
            return false;
        }

        return payload.exp * 1000 > Date.now();
    }

    function getToken() {
        return global.localStorage.getItem(TOKEN_KEY);
    }

    function getUser() {
        const raw = global.localStorage.getItem(USER_KEY);
        if (!raw) {
            return null;
        }

        try {
            return JSON.parse(raw);
        } catch {
            return null;
        }
    }

    function setSession(token, user) {
        if (token) {
            global.localStorage.setItem(TOKEN_KEY, token);
        }
        if (user) {
            global.localStorage.setItem(USER_KEY, JSON.stringify(user));
        }
    }

    function clearSession() {
        global.localStorage.removeItem(TOKEN_KEY);
        global.localStorage.removeItem(USER_KEY);
    }

    function redirectToLogin() {
        const returnUrl = global.location.pathname + global.location.search;
        const target = !returnUrl || returnUrl === '/'
            ? '/Auth/Login'
            : '/Auth/Login?returnUrl=' + encodeURIComponent(returnUrl);
        global.location.replace(target);
    }

    async function logout() {
        clearSession();
        try {
            await global.fetch('/api/auth/logout', { method: 'POST', credentials: 'same-origin' });
        } catch {
            // Ignore network errors while clearing session
        }
        global.location.replace('/Auth/Login');
    }

    async function syncSession() {
        const token = getToken();
        if (token && !isTokenValid(token)) {
            clearSession();
        }

        try {
            const headers = {};
            const activeToken = getToken();
            if (activeToken && isTokenValid(activeToken)) {
                headers.Authorization = 'Bearer ' + activeToken;
            }

            const response = await global.fetch('/api/auth/me', {
                headers,
                credentials: 'same-origin'
            });

            if (response.status === 401) {
                clearSession();
                redirectToLogin();
                return false;
            }

            if (response.ok) {
                const user = await response.json().catch(() => null);
                if (user) {
                    global.localStorage.setItem(USER_KEY, JSON.stringify(user));
                }
                return true;
            }
        } catch {
            // Keep server-rendered page intact if transient network issue occurs
        }

        return true;
    }

    function checkToken(allowedRoles) {
        const token = getToken();
        if (!isTokenValid(token)) {
            syncSession();
            return false;
        }

        if (Array.isArray(allowedRoles) && allowedRoles.length > 0) {
            const payload = decodePayload(token);
            const role = payload?.['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] || payload?.role;
            if (!role || !allowedRoles.includes(role)) {
                global.location.replace('/Auth/AccessDenied');
                return false;
            }
        }

        return true;
    }

    async function redirectIfAuthenticated() {
        const token = getToken();
        const headers = {};
        if (token && isTokenValid(token)) {
            headers.Authorization = 'Bearer ' + token;
        } else if (token) {
            clearSession();
        }

        try {
            const response = await global.fetch('/api/auth/me', {
                headers,
                credentials: 'same-origin'
            });
            if (response.ok) {
                global.location.replace('/');
                return;
            }
        } catch {
            // Stay on auth page if verification fails
        }

        clearSession();
    }

    async function fetchWithAuth(url, options) {
        const token = getToken();
        const merged = Object.assign({ credentials: 'same-origin' }, options);
        merged.headers = Object.assign({}, options?.headers);
        if (token && isTokenValid(token)) {
            merged.headers.Authorization = 'Bearer ' + token;
        }

        const response = await global.fetch(url, merged);
        if (response.status === 401) {
            clearSession();
            redirectToLogin();
        }
        return response;
    }

    global.ProtectedRoute = {
        TOKEN_KEY,
        USER_KEY,
        getToken,
        getUser,
        decodePayload,
        isTokenValid,
        setSession,
        clearSession,
        syncSession,
        checkToken,
        redirectIfAuthenticated,
        fetchWithAuth,
        logout
    };
})(window);
