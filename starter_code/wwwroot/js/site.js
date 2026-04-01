(function () {
    'use strict';

    const STORAGE_TOKEN = 'eventsApiToken';
    const STORAGE_ROLE = 'eventsApiRole';
    const API = '/api/v2';

    function getToken() {
        return localStorage.getItem(STORAGE_TOKEN) || '';
    }

    function getRole() {
        return localStorage.getItem(STORAGE_ROLE) || '';
    }

    function setToken(token, role) {
        if (token) {
            localStorage.setItem(STORAGE_TOKEN, token);
            if (role) localStorage.setItem(STORAGE_ROLE, role);
        } else {
            localStorage.removeItem(STORAGE_TOKEN);
            localStorage.removeItem(STORAGE_ROLE);
        }
        updateAuthUi();
        applyRoleToUi();
    }

    function authHeaders() {
        const t = getToken();
        const h = { 'Content-Type': 'application/json' };
        if (t) h['Authorization'] = 'Bearer ' + t;
        return h;
    }

    function updateAuthUi() {
        const t = getToken();
        const r = getRole();
        const badge = document.getElementById('auth-badge');
        const display = document.getElementById('token-display');
        if (badge) {
            if (t) {
                badge.textContent = r ? r : 'Signed in';
                badge.className = r === 'Admin'
                    ? 'badge badge-lg badge-error border border-error/30'
                    : 'badge badge-lg badge-success border border-success/30';
            } else {
                badge.textContent = 'Guest';
                badge.className = 'badge badge-lg badge-ghost border border-base-300';
            }
        }
        if (display) display.value = t || '';
    }

    function applyRoleToUi() {
        var r = getRole();
        var isAdmin = r === 'Admin';
        var loggedIn = !!getToken();
        var createSection = document.getElementById('create-event-section');
        if (createSection) {
            createSection.classList.toggle('opacity-50', !isAdmin);
            var form = document.getElementById('form-create-event');
            if (form) {
                Array.prototype.forEach.call(form.querySelectorAll('input, textarea, button'), function (el) {
                    if (el.type === 'submit') el.disabled = !isAdmin;
                    else if (el.tagName === 'TEXTAREA') el.readOnly = !isAdmin;
                    else el.readOnly = !isAdmin;
                });
            }
        }
        var msgAdmin = document.getElementById('admin-messages-section');
        if (msgAdmin) {
            msgAdmin.classList.toggle('hidden', !isAdmin);
            msgAdmin.setAttribute('aria-hidden', isAdmin ? 'false' : 'true');
        }
    }

    function showAlert(el, type, message) {
        if (!el) return;
        el.className = 'alert ' + (type === 'error' ? 'alert-error' : type === 'success' ? 'alert-success' : 'alert-info');
        el.textContent = message;
        el.classList.remove('hidden');
    }

    function hideAlert(el) {
        if (el) {
            el.classList.add('hidden');
            el.textContent = '';
        }
    }

    async function apiJson(url, options) {
        const res = await fetch(url, options);
        const text = await res.text();
        var data = null;
        if (text) {
            try {
                data = JSON.parse(text);
            } catch {
                data = { raw: text };
            }
        }
        if (!res.ok) {
            const err = new Error(data && data.error ? data.error : res.statusText || 'Request failed');
            err.status = res.status;
            err.body = data;
            throw err;
        }
        return data;
    }

    async function refreshMe() {
        if (!getToken()) return;
        try {
            const data = await apiJson(API + '/auth/me', { headers: authHeaders() });
            if (data && data.role) localStorage.setItem(STORAGE_ROLE, data.role);
            updateAuthUi();
            applyRoleToUi();
        } catch {
            /* ignore */
        }
    }

    async function createToken() {
        const fullnameInput = document.getElementById('auth-fullname');
        const msgEl = document.getElementById('auth-message');
        const name = (fullnameInput && fullnameInput.value.trim()) || '';
        if (!name) {
            showAlert(msgEl, 'error', 'Please enter your full name.');
            return;
        }
        hideAlert(msgEl);
        try {
            const data = await apiJson(API + '/auth/register', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ fullname: name })
            });
            if (data && data.token) {
                setToken(data.token, data.role || 'User');
                showAlert(msgEl, 'success', 'Registered. Role: User. You can book events and post comments.');
                await loadEvents();
                await loadBookings();
            } else {
                showAlert(msgEl, 'error', 'Unexpected response from server.');
            }
        } catch (e) {
            showAlert(msgEl, 'error', e.message || 'Failed to register');
        }
    }

    function useDemoToken(role) {
        var admin = 'a1111111-1111-1111-1111-111111111111';
        var user = 'b2222222-2222-2222-2222-222222222222';
        var token = role === 'Admin' ? admin : user;
        var r = role === 'Admin' ? 'Admin' : 'User';
        setToken(token, r);
        var msgEl = document.getElementById('auth-message');
        showAlert(msgEl, 'info', 'Demo ' + r + ' token applied (see appsettings SeedTokens).');
        refreshMe();
        loadEvents();
        loadBookings();
    }

    function clearToken() {
        setToken('');
        var msgEl = document.getElementById('auth-message');
        showAlert(msgEl, 'info', 'Signed out — browsing as Guest.');
    }

    function buildEventsQuery() {
        const params = new URLSearchParams();
        const cat = document.getElementById('filter-category');
        const search = document.getElementById('filter-search');
        const title = document.getElementById('filter-title');
        const desc = document.getElementById('filter-description');
        const loc = document.getElementById('filter-location');
        if (cat && cat.value.trim()) params.set('category', cat.value.trim());
        if (search && search.value.trim()) params.set('search', search.value.trim());
        if (title && title.value.trim()) params.set('title', title.value.trim());
        if (desc && desc.value.trim()) params.set('description', desc.value.trim());
        if (loc && loc.value.trim()) params.set('location', loc.value.trim());
        const q = params.toString();
        return q ? '?' + q : '';
    }

    function formatDate(iso) {
        if (!iso) return '—';
        try {
            const d = new Date(iso);
            return isNaN(d.getTime()) ? String(iso) : d.toLocaleString();
        } catch {
            return String(iso);
        }
    }

    function escapeHtml(s) {
        if (s == null) return '';
        return String(s)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;');
    }

    function escapeAttr(s) {
        return escapeHtml(s).replace(/'/g, '&#39;');
    }

    function renderEventCard(ev) {
        const org = ev.organizer;
        const orgName = org && org.fullname ? org.fullname : '—';
        const comments = Array.isArray(ev.comments) ? ev.comments : [];
        const images = Array.isArray(ev.images) ? ev.images : [];
        const eid = ev.id;
        const imgHtml = images.length
            ? '<div class="carousel rounded-box max-h-48">' + images.map(function (u) {
                return '<div class="carousel-item w-full"><img src="' + escapeAttr(u) + '" class="w-full object-cover max-h-48" alt=""/></div>';
            }).join('') + ''
            : '';

        const commentsHtml = comments.length
            ? '<ul class="list-disc list-inside text-sm space-y-1">' + comments.map(function (c) {
                return '<li><span class="font-semibold">' + escapeHtml(c.author || '') + ':</span> ' + escapeHtml(c.content || '') + '</li>';
            }).join('') + '</ul>'
            : '<p class="text-sm text-base-content/60">No comments yet.</p>';

        const canBook = getToken() && (getRole() === 'User' || getRole() === 'Admin');
        const bookBtn = canBook
            ? '<div class="mt-3"><button type="button" class="btn btn-sm btn-primary book-btn" data-event-id="' + eid + '">Book this event</button></div>'
            : '<p class="text-xs text-base-content/60 mt-3 italic">Sign in as User or Admin to book.</p>';

        const commentBox = getToken() && (getRole() === 'User' || getRole() === 'Admin')
            ? '<div class="mt-4 rounded-box bg-base-200/80 p-3 border border-base-300">' +
              '<p class="text-xs font-bold uppercase tracking-wide text-base-content/70 mb-2">Add a comment</p>' +
              '<input type="text" class="input input-bordered input-sm w-full mb-2 comment-author" placeholder="Your name" data-event-id="' + eid + '"/>' +
              '<textarea class="textarea textarea-bordered textarea-sm w-full comment-body" rows="2" placeholder="Write your comment…" data-event-id="' + eid + '"></textarea>' +
              '<button type="button" class="btn btn-sm btn-primary mt-2 post-comment-btn" data-event-id="' + eid + '">Post comment</button></div>'
            : '';

        return (
            '<article class="card event-card-api bg-base-100 border border-base-300 border-l-4 border-l-primary shadow-md" data-event-id="' + eid + '" role="listitem">' +
            '<div class="card-body gap-3">' +
            (imgHtml ? '<figure class="-mx-6 -mt-6 mb-0 rounded-t-box overflow-hidden">' + imgHtml + '</figure>' : '') +
            '<div class="flex flex-wrap items-start justify-between gap-2">' +
            '<h3 class="card-title text-lg leading-snug">' + escapeHtml(ev.title || '') + '</h3>' +
            '<span class="badge badge-primary badge-outline shrink-0">#' + escapeHtml(String(ev.id != null ? ev.id : '')) + '</span></div>' +
            '<span class="badge badge-sm">' + escapeHtml(ev.category || '') + '</span>' +
            '<p class="text-sm leading-relaxed text-base-content/90">' + escapeHtml(ev.description || '') + '</p>' +
            '<dl class="grid grid-cols-1 gap-1 text-sm border-t border-base-200 pt-3">' +
            '<div><dt class="inline font-semibold text-base-content/80">Where</dt><dd class="inline ml-1">' + escapeHtml(ev.location || '') + '</dd></div>' +
            '<div><dt class="inline font-semibold text-base-content/80">When</dt><dd class="inline ml-1">' + escapeHtml(formatDate(ev.eventDate)) + '</dd></div>' +
            '<div><dt class="inline font-semibold text-base-content/80">Organizer</dt><dd class="inline ml-1">' + escapeHtml(orgName) +
            (org && org.email ? ' <span class="text-base-content/60">(' + escapeHtml(org.email) + ')</span>' : '') +
            '</dd></div></dl>' +
            bookBtn +
            '<div class="divider my-0 text-xs">Comments</div>' +
            '<div class="text-sm">' + commentsHtml + '</div>' +
            commentBox +
            '</div></article>'
        );
    }

    function wireEventCards() {
        document.querySelectorAll('.book-btn').forEach(function (btn) {
            btn.addEventListener('click', function () {
                var id = parseInt(btn.getAttribute('data-event-id'), 10);
                if (id) bookEvent(id);
            });
        });
        document.querySelectorAll('.post-comment-btn').forEach(function (btn) {
            btn.addEventListener('click', function () {
                var id = parseInt(btn.getAttribute('data-event-id'), 10);
                if (!id) return;
                var card = btn.closest('.card-body');
                var authorEl = card ? card.querySelector('.comment-author[data-event-id="' + id + '"]') : null;
                var bodyEl = card ? card.querySelector('.comment-body[data-event-id="' + id + '"]') : null;
                var author = authorEl ? authorEl.value.trim() : '';
                var content = bodyEl ? bodyEl.value.trim() : '';
                postComment(id, author, content);
            });
        });
    }

    async function loadEvents() {
        const grid = document.getElementById('events-grid');
        const loading = document.getElementById('events-loading');
        const alertEl = document.getElementById('events-alert');
        hideAlert(alertEl);

        if (loading) loading.classList.remove('hidden');
        if (grid) grid.innerHTML = '';

        try {
            const data = await apiJson(API + '/events' + buildEventsQuery(), {
                method: 'GET',
                headers: { 'Content-Type': 'application/json' }
            });
            const list = Array.isArray(data) ? data : [];
            if (grid) {
                grid.innerHTML = list.length ? list.map(renderEventCard).join('') : '<div class="col-span-full alert alert-info"><span>No events match these filters. Clear filters or load again.</span></div>';
                wireEventCards();
            }
        } catch (e) {
            showAlert(alertEl, 'error', e.message || 'Failed to load events');
        } finally {
            if (loading) loading.classList.add('hidden');
        }
    }

    async function bookEvent(eventId) {
        const alertEl = document.getElementById('bookings-alert');
        hideAlert(alertEl);
        if (!getToken() || (getRole() !== 'User' && getRole() !== 'Admin')) {
            showAlert(alertEl, 'error', 'Booking requires a User or Admin token.');
            return;
        }
        try {
            const data = await apiJson(API + '/bookings', {
                method: 'POST',
                headers: authHeaders(),
                body: JSON.stringify({ eventId: eventId })
            });
            showAlert(alertEl, 'success', 'Booked! Ticket: ' + (data.ticketCode || '') + '.');
            await loadBookings();
        } catch (e) {
            showAlert(alertEl, 'error', e.message || 'Booking failed');
        }
    }

    async function postComment(eventId, author, content) {
        const alertEl = document.getElementById('events-alert');
        if (!author || !content) {
            showAlert(alertEl, 'error', 'Author and comment text required.');
            return;
        }
        try {
            await apiJson(API + '/comments/' + eventId, {
                method: 'POST',
                headers: authHeaders(),
                body: JSON.stringify({ author: author, content: content })
            });
            showAlert(alertEl, 'success', 'Comment posted.');
            await loadEvents();
        } catch (e) {
            showAlert(alertEl, 'error', e.message || 'Failed to post comment');
        }
    }

    function clearFilters() {
        ['filter-category', 'filter-search', 'filter-title', 'filter-description', 'filter-location'].forEach(function (id) {
            const el = document.getElementById(id);
            if (el) el.value = '';
        });
    }

    async function submitCreateEvent(e) {
        e.preventDefault();
        const alertEl = document.getElementById('create-event-alert');
        hideAlert(alertEl);

        if (getRole() !== 'Admin') {
            showAlert(alertEl, 'error', 'Only Admin can create events (use demo Admin token).');
            return;
        }

        const form = e.target;
        const fd = new FormData(form);
        const payload = {
            category: (fd.get('category') || '').toString().trim(),
            title: (fd.get('title') || '').toString().trim(),
            description: (fd.get('description') || '').toString().trim(),
            location: (fd.get('location') || '').toString().trim()
        };
        const eventDate = (fd.get('eventDate') || '').toString().trim();
        if (eventDate) payload.eventDate = new Date(eventDate).toISOString();
        const oid = (fd.get('organizerId') || '').toString().trim();
        if (oid) {
            const n = parseInt(oid, 10);
            if (!isNaN(n)) payload.organizerId = n;
        }
        const imageUrls = (fd.get('imageUrls') || '').toString().trim();
        if (imageUrls) payload.imageUrls = imageUrls;

        try {
            await apiJson(API + '/events', {
                method: 'POST',
                headers: authHeaders(),
                body: JSON.stringify(payload)
            });
            showAlert(alertEl, 'success', 'Event created.');
            form.reset();
            await loadEvents();
        } catch (err) {
            showAlert(alertEl, 'error', err.message || 'Failed to create event');
        }
    }

    async function submitMessage(e) {
        e.preventDefault();
        const alertEl = document.getElementById('message-alert');
        hideAlert(alertEl);

        const form = e.target;
        const fd = new FormData(form);
        const payload = {
            fullname: (fd.get('fullname') || '').toString().trim(),
            email: (fd.get('email') || '').toString().trim(),
            content: (fd.get('content') || '').toString().trim()
        };
        const phone = (fd.get('phone') || '').toString().trim();
        if (phone) payload.phone = phone;

        try {
            await apiJson(API + '/messages', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(payload)
            });
            showAlert(alertEl, 'success', 'Message sent. Thank you!');
            form.reset();
        } catch (err) {
            showAlert(alertEl, 'error', err.message || 'Failed to send message');
        }
    }

    async function loadBookings() {
        const el = document.getElementById('bookings-list');
        const alertEl = document.getElementById('bookings-alert');
        if (!el) return;
        if (!getToken()) {
            el.innerHTML = '<p class="text-sm text-base-content/70"><strong>Guests</strong> cannot see bookings. Use <strong>Sign in</strong> above.</p>';
            return;
        }
        try {
            const data = await apiJson(API + '/bookings', { headers: authHeaders() });
            const list = Array.isArray(data) ? data : [];
            if (!list.length) {
                el.innerHTML = '<p class="text-sm text-base-content/70">No bookings yet — book an event from the list above.</p>';
                return;
            }
            el.innerHTML = '<ul class="divide-y divide-base-300">' + list.map(function (b) {
                return '<li class="py-3 first:pt-0 last:pb-0">' +
                    '<div class="font-semibold text-base-content">' + escapeHtml(b.eventTitle || 'Event') + '</div>' +
                    '<div class="text-xs mt-1 font-mono text-primary">Ticket: ' + escapeHtml(b.ticketCode || '') + '</div>' +
                    (b.cancelled ? '<div class="badge badge-ghost badge-sm mt-1">Cancelled</div>' : '') +
                    '</li>';
            }).join('') + '</ul>';
        } catch (e) {
            if (alertEl) showAlert(alertEl, 'error', e.message || 'Could not load bookings');
        }
    }

    async function loadAdminMessages() {
        const el = document.getElementById('admin-messages-list');
        if (!el || getRole() !== 'Admin') return;
        try {
            const data = await apiJson(API + '/messages', { headers: authHeaders() });
            const list = Array.isArray(data) ? data : [];
            el.innerHTML = list.length
                ? '<ul class="space-y-3">' + list.map(function (m) {
                    return '<li class="rounded-box border border-base-300 bg-base-100 p-3 text-sm">' +
                        '<div class="font-semibold">' + escapeHtml(m.fullname || '') + ' <span class="text-base-content/60 font-normal">(' + escapeHtml(m.email || '') + ')</span></div>' +
                        '<p class="mt-2 text-base-content/85 leading-relaxed">' + escapeHtml(m.content || '') + '</p></li>';
                }).join('') + '</ul>'
                : '<p class="text-sm text-base-content/70">No messages yet.</p>';
        } catch {
            el.textContent = 'Could not load messages (Admin only).';
        }
    }

    function scrollToAuth() {
        const el = document.getElementById('auth-section');
        if (el) el.scrollIntoView({ behavior: 'smooth', block: 'start' });
        const input = document.getElementById('auth-fullname');
        if (input) setTimeout(function () { input.focus(); }, 400);
    }

    document.addEventListener('DOMContentLoaded', function () {
        updateAuthUi();
        applyRoleToUi();

        var btnToken = document.getElementById('btn-create-token');
        if (btnToken) btnToken.addEventListener('click', createToken);
        var btnClear = document.getElementById('btn-clear-token');
        if (btnClear) btnClear.addEventListener('click', clearToken);
        var btnDemoAdmin = document.getElementById('btn-demo-admin');
        if (btnDemoAdmin) btnDemoAdmin.addEventListener('click', function () { useDemoToken('Admin'); });
        var btnDemoUser = document.getElementById('btn-demo-user');
        if (btnDemoUser) btnDemoUser.addEventListener('click', function () { useDemoToken('User'); });

        var btnLoad = document.getElementById('btn-load-events');
        if (btnLoad) btnLoad.addEventListener('click', loadEvents);
        var btnClearF = document.getElementById('btn-clear-filters');
        if (btnClearF) btnClearF.addEventListener('click', clearFilters);
        var btnStart = document.getElementById('btn-get-started');
        if (btnStart) btnStart.addEventListener('click', scrollToAuth);

        var formEv = document.getElementById('form-create-event');
        if (formEv) formEv.addEventListener('submit', submitCreateEvent);

        var formMsg = document.getElementById('form-message');
        if (formMsg) formMsg.addEventListener('submit', submitMessage);

        var btnLoadBookings = document.getElementById('btn-load-bookings');
        if (btnLoadBookings) btnLoadBookings.addEventListener('click', loadBookings);
        var btnLoadMsgs = document.getElementById('btn-load-admin-messages');
        if (btnLoadMsgs) btnLoadMsgs.addEventListener('click', loadAdminMessages);

        refreshMe().then(function () {
            loadEvents();
            loadBookings();
        });
    });
})();
