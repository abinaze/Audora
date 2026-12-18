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

  // The screenshots come in a dark and a light version. The style sheet shows the one that fits the look.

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
    if (!button) return;
    syncButton(current());
    button.hidden = false;
    button.addEventListener("click", function () {
      var next = current() === "dark" ? "light" : "dark";
      root.setAttribute("data-theme", next);
      syncButton(next);
      try {
        window.localStorage.setItem(KEY, next);
      } catch (e) {
        // storage is blocked: the choice lasts until the page is closed
      }
    });
  });
})();
