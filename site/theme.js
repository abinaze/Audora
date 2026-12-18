// Light or dark look. Without this script the page follows your system. With it, the button on the page
// lets you choose, and the choice is kept in this browser only (no cookie, nothing is sent anywhere).
(function () {
  var root = document.documentElement;
  var KEY = "audora-theme";
  var query = window.matchMedia ? window.matchMedia("(prefers-color-scheme: light)") : null;

  function stored() {
    try {
      var value = window.localStorage.getItem(KEY);
      return value === "light" || value === "dark" ? value : null;
    } catch (e) {
      return null;
    }
  }

  function current() {
    return root.getAttribute("data-theme") || (query && !query.matches ? "dark" : "light");
  }

  // Screenshots come in a dark and a light version inside <picture>. Once the visitor chooses,
  // the dark source is switched on or off by hand, because the system setting no longer decides.
  function syncPictures(theme) {
    var sources = document.querySelectorAll('picture source[media*="prefers-color-scheme"]');
    for (var i = 0; i < sources.length; i++) {
      sources[i].setAttribute("media", theme === "dark" ? "all" : "not all");
    }
  }

  function syncButton(theme) {
    var button = document.getElementById("theme-toggle");
    if (!button) return;
    var next = theme === "dark" ? "light" : "dark";
    button.setAttribute("data-next", next);
    button.setAttribute("aria-label", "Switch to the " + next + " look");
  }

  var saved = stored();
  if (saved) root.setAttribute("data-theme", saved);

  document.addEventListener("DOMContentLoaded", function () {
    var button = document.getElementById("theme-toggle");
    if (saved) syncPictures(saved);
    if (!button) return;
    syncButton(current());
    button.hidden = false;
    button.addEventListener("click", function () {
      var next = current() === "dark" ? "light" : "dark";
      root.setAttribute("data-theme", next);
      syncPictures(next);
      syncButton(next);
      try {
        window.localStorage.setItem(KEY, next);
      } catch (e) {
        // storage is blocked: the choice lasts until the page is closed
      }
    });
  });
})();
