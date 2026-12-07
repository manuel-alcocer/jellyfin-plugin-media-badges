/*
 * Media Badges — web client script.
 * Injected into the Jellyfin web client index.html by the Media Badges plugin. It shows the badges
 * of albums, movies, series, episodes and photos (CD, Vinyl, 4K, HDR...) on their cards and on
 * their page, and adds quick filter chips to the library views (they drive the native "Tags" filter).
 */
(function () {
    'use strict';

    if (window.__mediaBadges) {
        return;
    }
    window.__mediaBadges = true;

    var REFRESH_MS = 60 * 1000;
    var FILTER_ICON = '[data-testid="FilterAltIcon"]';
    // Library views (jellyfin-web LibraryTab) and the item kind they list.
    var VIEW_KINDS = {
        albums: 'MusicAlbum',
        movies: 'Movie',
        series: 'Series',
        episodes: 'Episode',
        musicvideos: 'MusicVideo',
        videos: 'Video',
        photos: 'Photo',
        photoalbums: 'PhotoAlbum'
    };
    var data = null;
    var loadedAt = 0;
    var loading = null;
    var scheduled = false;
    // Library id → view the library page last read its settings for.
    var currentViews = {};

    var TEXT = {
        en: { all: 'All', filter: 'Show only the items with this badge' },
        es: { all: 'Todos', filter: 'Mostrar solo los elementos con este distintivo' }
    };

    function text(key) {
        var lang = (document.documentElement.lang || navigator.language || 'en').toLowerCase().slice(0, 2);
        return (TEXT[lang] || TEXT.en)[key];
    }

    // The library views keep their settings in localStorage under "<view> - <library id>"; noting
    // which key they read tells which view is on screen.
    (function watchViewSettings() {
        var getItem = Storage.prototype.getItem;
        Storage.prototype.getItem = function (key) {
            if (this === window.localStorage && typeof key === 'string') {
                var match = /^([a-z]+) - ([0-9a-f]{32})$/.exec(key);
                // Also views without chips (favorites, genres...), so they hide the chips.
                if (match) {
                    currentViews[match[2]] = match[1];
                }
            }
            return getItem.apply(this, arguments);
        };
    })();

    function addStyle() {
        var style = document.createElement('style');
        style.id = 'mediaBadgesStyle';
        style.textContent = [
            '.mb-badges{position:absolute;z-index:2;display:flex;flex-wrap:wrap;gap:.25em;pointer-events:none;max-width:90%;}',
            '.mb-pos-top-left{top:.4em;left:.4em;}',
            '.mb-pos-top-right{top:.4em;right:.4em;justify-content:flex-end;}',
            '.mb-pos-bottom-left{bottom:.4em;left:.4em;}',
            '.mb-pos-bottom-right{bottom:.4em;right:.4em;justify-content:flex-end;}',
            '.mb-badge{display:inline-block;padding:.15em .5em;border-radius:.3em;font-size:.72em;font-weight:600;line-height:1.4;',
            'color:#fff;letter-spacing:.03em;box-shadow:0 1px 3px rgba(0,0,0,.5);text-shadow:0 1px 1px rgba(0,0,0,.3);white-space:nowrap;}',
            '.mb-inline{display:inline-flex;gap:.3em;margin-left:.6em;vertical-align:middle;}',
            '.mb-inline .mb-badge{font-size:.45em;}',
            '.mb-list{display:inline-flex;gap:.3em;margin-left:.5em;vertical-align:middle;}',
            '.mb-list .mb-badge{font-size:.7em;}',
            '.mb-filter{display:inline-flex;flex-wrap:wrap;gap:.4em;margin-left:1em;align-items:center;}',
            '.mb-chip{border:1px solid rgba(255,255,255,.25);background:transparent;color:inherit;border-radius:1em;padding:.25em .9em;',
            'font:inherit;font-size:.85em;cursor:pointer;line-height:1.4;}',
            '.mb-chip:hover{background:rgba(255,255,255,.1);}',
            '.mb-chip.mb-active{border-color:transparent;color:#fff;font-weight:600;}'
        ].join('');
        document.head.appendChild(style);
    }

    function client() {
        var api = window.ApiClient;
        if (!api || typeof api.accessToken !== 'function' || !api.accessToken()) {
            return null;
        }
        return api;
    }

    function load(force) {
        var api = client();
        if (!api) {
            return Promise.resolve(null);
        }
        if (!force && data && Date.now() - loadedAt < REFRESH_MS) {
            return Promise.resolve(data);
        }
        if (loading) {
            return loading;
        }
        loading = api.getJSON(api.getUrl('MediaBadges/Data')).then(function (result) {
            data = result;
            loadedAt = Date.now();
            return data;
        }, function () {
            return data;
        }).then(function (result) {
            loading = null;
            return result;
        });
        return loading;
    }

    function rulesOf(ids) {
        if (!data || !ids) {
            return [];
        }
        return data.Rules.filter(function (rule) {
            return ids.indexOf(rule.Id) !== -1;
        });
    }

    function normalizeId(id) {
        return (id || '').replace(/-/g, '').toLowerCase();
    }

    function badgesOf(id) {
        return rulesOf(data.Items[normalizeId(id)]).filter(function (rule) {
            return rule.ShowBadge !== false;
        });
    }

    function badgeElement(rule) {
        var badge = document.createElement('span');
        badge.className = 'mb-badge';
        badge.textContent = rule.Label;
        badge.style.background = rule.Color || '#00a4dc';
        return badge;
    }

    /** Puts the badges of an item into host (once; replaced when they change). */
    function render(host, className, rules) {
        var key = rules.map(function (r) { return r.Id + r.Label + r.Color; }).join('|') + '|' + className;
        var existing = host.querySelector(':scope > .mb-badges, :scope > .mb-inline, :scope > .mb-list');
        if (existing && existing.getAttribute('data-mb-key') === key) {
            return;
        }
        if (existing) {
            existing.remove();
        }
        if (!rules.length) {
            return;
        }
        var container = document.createElement('span');
        container.className = className;
        container.setAttribute('data-mb-key', key);
        rules.forEach(function (rule) {
            container.appendChild(badgeElement(rule));
        });
        host.appendChild(container);
    }

    function decorateCards() {
        var position = 'mb-badges mb-pos-' + (data.BadgePosition || 'top-left');
        document.querySelectorAll('.card[data-id]').forEach(function (card) {
            var host = card.querySelector('.cardScalable');
            if (host) {
                render(host, position, data.ShowOnCards ? badgesOf(card.getAttribute('data-id')) : []);
            }
        });
        document.querySelectorAll('.listItem[data-id]').forEach(function (item) {
            var host = item.querySelector('.listItemBodyText');
            if (host) {
                render(host, 'mb-list', data.ShowOnCards ? badgesOf(item.getAttribute('data-id')) : []);
            }
        });
    }

    function hashParams() {
        var hash = window.location.hash || '';
        var query = hash.indexOf('?') === -1 ? '' : hash.slice(hash.indexOf('?') + 1);
        return new URLSearchParams(query);
    }

    function routeName() {
        var hash = (window.location.hash || '').replace(/^#!?\/?/, '');
        return hash.split('?')[0].replace(/\.html$/, '');
    }

    function decorateDetails() {
        if (routeName() !== 'details') {
            return;
        }
        var page = document.querySelector('.itemDetailPage:not(.hide)');
        var title = page && page.querySelector('.nameContainer .itemName');
        if (title) {
            render(title, 'mb-inline', data.ShowOnDetails ? badgesOf(hashParams().get('id')) : []);
        }
    }

    // ----------------------------------------------------------------- filter chips

    function storageKey(view, libraryId) {
        return view + ' - ' + libraryId;
    }

    function readViewSettings(key) {
        try {
            return JSON.parse(window.localStorage.getItem(key) || 'null');
        } catch (e) {
            return null;
        }
    }

    function currentTags(view, libraryId) {
        var settings = readViewSettings(storageKey(view, libraryId));
        return (settings && settings.Filters && settings.Filters.Tags) || [];
    }

    /** Same defaults as jellyfin-web uses when a view has no saved settings yet. */
    function defaultViewSettings(view) {
        return {
            ShowTitle: true,
            ShowYear: true,
            ViewMode: 'grid',
            ImageType: 'Primary',
            CardLayout: false,
            SortBy: [view === 'episodes' ? 'SeriesSortName' : 'SortName'],
            SortOrder: 'Ascending',
            StartIndex: 0
        };
    }

    function setTagFilter(view, libraryId, tag) {
        var key = storageKey(view, libraryId);
        var old = window.localStorage.getItem(key);
        var settings = readViewSettings(key) || defaultViewSettings(view);
        settings.Filters = settings.Filters || {};
        if (tag) {
            settings.Filters.Tags = [tag];
        } else {
            delete settings.Filters.Tags;
        }
        settings.StartIndex = 0;
        var value = JSON.stringify(settings);
        window.localStorage.setItem(key, value);
        // The library view listens to storage events, so it reloads with the new filter.
        window.dispatchEvent(new StorageEvent('storage', {
            key: key, oldValue: old, newValue: value, storageArea: window.localStorage
        }));
        schedule();
    }

    function removeFilterBars() {
        document.querySelectorAll('.mb-filter').forEach(function (el) { el.remove(); });
    }

    function decorateFilterBar() {
        var libraryId = normalizeId(hashParams().get('topParentId'));
        var view = libraryId ? currentViews[libraryId] : null;
        // The library view toolbar (with the native filter button) lives in the app header.
        var icon = view && data.ShowFilterBar ? document.querySelector(FILTER_ICON) : null;
        var toolbar = icon && icon.closest('.MuiToolbar-root');
        var ruleIds = (toolbar && data.Libraries[libraryId] && data.Libraries[libraryId][VIEW_KINDS[view]]) || [];
        if (!ruleIds.length) {
            removeFilterBars();
            return;
        }

        var rules = rulesOf(ruleIds).filter(function (rule) {
            return rule.ShowFilter !== false;
        });
        if (!rules.length) {
            removeFilterBars();
            return;
        }
        var tags = currentTags(view, libraryId);
        var active = tags.length === 1 ? tags[0].toLowerCase() : (tags.length ? null : '');
        var key = view + '|' + libraryId + '|' + active + '|' + rules.map(function (r) { return r.Id + r.Label + r.Color; }).join(',');
        var bar = toolbar.querySelector('.mb-filter');
        if (bar && bar.getAttribute('data-mb-key') === key) {
            return;
        }
        removeFilterBars();

        bar = document.createElement('div');
        bar.className = 'mb-filter';
        bar.setAttribute('data-mb-key', key);
        bar.appendChild(chip(text('all'), null, active === '', view, libraryId, null));
        rules.forEach(function (rule) {
            bar.appendChild(chip(rule.Label, rule.Color, active === rule.Tag.toLowerCase(), view, libraryId, rule.Tag));
        });

        // After the title and the item count.
        var anchor = toolbar.children.length > 1 ? toolbar.children[1] : toolbar.firstElementChild;
        anchor.insertAdjacentElement('afterend', bar);
    }

    function chip(label, color, active, view, libraryId, tag) {
        var button = document.createElement('button');
        button.type = 'button';
        button.className = 'mb-chip' + (active ? ' mb-active' : '');
        button.textContent = label;
        if (tag) {
            button.title = text('filter');
        }
        if (active) {
            button.style.background = color || '#00a4dc';
        }
        button.addEventListener('click', function (e) {
            e.preventDefault();
            e.stopPropagation();
            setTagFilter(view, libraryId, tag);
        });
        return button;
    }

    // ----------------------------------------------------------------- driver

    var observer = new MutationObserver(schedule);

    function update() {
        scheduled = false;
        load(false).then(function (result) {
            if (!result) {
                return;
            }
            observer.disconnect();
            try {
                decorateCards();
                decorateDetails();
                decorateFilterBar();
            } catch (e) {
                console.warn('MediaBadges:', e);
            } finally {
                observer.observe(document.body, { childList: true, subtree: true });
            }
        });
    }

    function schedule() {
        if (!scheduled) {
            scheduled = true;
            window.setTimeout(update, 150);
        }
    }

    function start() {
        addStyle();
        observer.observe(document.body, { childList: true, subtree: true });
        window.addEventListener('hashchange', schedule);
        window.addEventListener('storage', schedule);
        // Picks up new data after a library scan or a change in the settings.
        window.setInterval(function () {
            if (client() && Date.now() - loadedAt >= REFRESH_MS) {
                load(true).then(schedule);
            }
        }, REFRESH_MS);
        schedule();
    }

    if (document.body) {
        start();
    } else {
        document.addEventListener('DOMContentLoaded', start);
    }
})();
