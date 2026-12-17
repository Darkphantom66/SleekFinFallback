/*
 * SleekFin Fallback guard.
 *
 * Injected as early as possible in Jellyfin Web's <head>, ahead of every SleekFin asset.
 * On browsers that can't run SleekFin it neutralises SleekFin's stylesheets and scripts
 * before they load or run, then applies a CSS fallback theme (JellyThemes by default).
 *
 * Must stay ES5 with no newer DOM APIs: it has to run on webOS 4.x (Chromium 53).
 *
 * Per-device override (stored in localStorage, survives reloads):
 *   ?sleekfin=off   always use the fallback theme on this device
 *   ?sleekfin=on    always use SleekFin on this device, even if unsupported
 *   ?sleekfin=auto  go back to automatic detection
 */
(function (config) {
    'use strict';

    if (!config) {
        return;
    }

    var root = document.documentElement;
    var storageKey = 'sleekfin-fallback-mode';
    var mode = 'auto';

    try {
        var match = /[?&#]sleekfin=(on|off|auto)\b/.exec(location.search + location.hash);
        if (match) {
            if (match[1] === 'auto') {
                localStorage.removeItem(storageKey);
            } else {
                localStorage.setItem(storageKey, match[1]);
            }
        }

        mode = localStorage.getItem(storageKey) || 'auto';
    } catch (e) {
        mode = 'auto';
    }

    var supported = false;
    try {
        supported = !!(window.CSS && window.CSS.supports && window.CSS.supports('selector(:has(*))'));
    } catch (e) {
        supported = false;
    }

    var active = mode === 'off' || (mode === 'auto' && !supported);
    window.SleekFinFallback = { active: active, mode: mode, supported: supported };

    if (!active) {
        return;
    }

    root.setAttribute('data-sleekfin-fallback', mode === 'off' ? 'forced' : 'unsupported');

    function isSleekFinNode(node) {
        return node.nodeType === 1
            && (node.hasAttribute('data-sleekfin-asset') || node.hasAttribute('data-sleekfin-boot'));
    }

    function neutralise(node) {
        var tag = node.tagName;
        if (tag === 'SCRIPT') {
            // A non-JavaScript type stops the parser from running it; dropping src stops the download.
            node.type = 'text/sleekfin-blocked';
            if (node.hasAttribute('src')) {
                node.setAttribute('data-sleekfin-blocked-src', node.getAttribute('src'));
                node.removeAttribute('src');
            }
        } else if (tag === 'LINK' || tag === 'STYLE') {
            node.media = 'not all';
            node.disabled = true;
        }
    }

    function sweep() {
        var nodes = document.querySelectorAll('[data-sleekfin-asset],[data-sleekfin-boot]');
        for (var i = 0; i < nodes.length; i++) {
            neutralise(nodes[i]);
        }
    }

    var blocker = null;
    if (window.MutationObserver) {
        blocker = new MutationObserver(function (records) {
            for (var i = 0; i < records.length; i++) {
                var added = records[i].addedNodes;
                for (var j = 0; j < added.length; j++) {
                    if (isSleekFinNode(added[j])) {
                        neutralise(added[j]);
                    }
                }
            }
        });
        blocker.observe(root, { childList: true, subtree: true });
    }

    // The theme is applied like Jellyfin's Custom CSS: as the last stylesheet in <head>, so it wins.
    var theme = document.createElement('style');
    theme.setAttribute('data-sleekfin-fallback-theme', '');
    theme.appendChild(document.createTextNode(config.css || ''));

    function keepThemeLast() {
        var head = document.head;
        if (head && head.lastElementChild !== theme) {
            head.appendChild(theme);
        }
    }

    document.addEventListener('DOMContentLoaded', function () {
        if (blocker) {
            blocker.disconnect();
        }

        // Safety net for anything the observer could not catch.
        sweep();
        keepThemeLast();

        if (window.MutationObserver && document.head) {
            new MutationObserver(keepThemeLast).observe(document.head, { childList: true });
        }
    });
}(__SLEEKFIN_FALLBACK_CONFIG__));
