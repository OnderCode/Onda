// Onda.Web yardımcıları: tema, dosya indirme, yazdırma. Blazor'dan JS interop ile çağrılır.
(function () {
  const KEY = "onda-theme";
  function apply(mode) {
    document.documentElement.setAttribute("data-theme", mode);
  }
  window.onda = {
    theme: function () { return document.documentElement.getAttribute("data-theme") || "light"; },
    setTheme: function (mode) { apply(mode); try { localStorage.setItem(KEY, mode); } catch (e) { } return mode; },
    toggleTheme: function () { return window.onda.setTheme(window.onda.theme() === "dark" ? "light" : "dark"); },
    download: function (fileName, contentType, base64) {
      const bin = atob(base64);
      const bytes = new Uint8Array(bin.length);
      for (let i = 0; i < bin.length; i++) bytes[i] = bin.charCodeAt(i);
      const url = URL.createObjectURL(new Blob([bytes], { type: contentType }));
      const a = document.createElement("a");
      a.href = url; a.download = fileName; document.body.appendChild(a); a.click(); a.remove();
      setTimeout(function () { URL.revokeObjectURL(url); }, 2000);
    },
    print: function () { window.print(); },
    focus: function (el) { if (el) el.focus(); },
    scrollTop: function () { window.scrollTo({ top: 0, behavior: "smooth" }); }
  };
})();
