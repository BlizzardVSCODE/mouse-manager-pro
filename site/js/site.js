/* Light/dark switch for the Mouse Manager Pro site. Default: light, like the app. */
(function () {
  "use strict";

  var KEY = "mmp-site-theme";
  var root = document.documentElement;
  var buttons = document.querySelectorAll("[data-theme-set]");
  var meta = document.querySelector('meta[name="theme-color"]');

  function apply(theme, save) {
    root.setAttribute("data-theme", theme);
    for (var i = 0; i < buttons.length; i++) {
      var on = buttons[i].getAttribute("data-theme-set") === theme;
      buttons[i].setAttribute("aria-pressed", on ? "true" : "false");
    }
    if (meta) meta.setAttribute("content", theme === "dark" ? "#171614" : "#EFEDE8");
    if (save) {
      try { localStorage.setItem(KEY, theme); } catch (e) { /* file:// without storage */ }
    }
  }

  for (var i = 0; i < buttons.length; i++) {
    buttons[i].addEventListener("click", function () {
      var next = this.getAttribute("data-theme-set") === "dark" ? "dark" : "light";
      apply(next, true);
    });
  }

  apply(root.getAttribute("data-theme") === "dark" ? "dark" : "light", false);
})();
