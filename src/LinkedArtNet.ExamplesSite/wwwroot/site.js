// Tabs, copy buttons and highlighting, for the page and for any result put into it later.
function wire(root) {
  if (window.hljs) for (const block of root.querySelectorAll("pre code")) hljs.highlightElement(block);
  for (const section of root.querySelectorAll(".code-forms")) {
    for (const tab of section.querySelectorAll("button.form")) {
      tab.addEventListener("click", () => {
        for (const other of section.querySelectorAll("button.form")) {
          const active = other === tab;
          other.classList.toggle("active", active);
          other.setAttribute("aria-selected", active ? "true" : "false");
        }
        for (const pane of section.querySelectorAll("div[data-form]")) pane.hidden = pane.dataset.form !== tab.dataset.form;
        const copy = section.querySelector("button.copy");
        if (copy) copy.dataset.copy = tab.dataset.form;
      });
    }
  }
  for (const button of root.querySelectorAll("button.copy")) {
    button.addEventListener("click", async () => {
      const target = document.getElementById(button.dataset.copy);
      if (!target) return;
      try {
        await navigator.clipboard.writeText(target.textContent);
        const old = button.textContent;
        button.textContent = "Copied";
        setTimeout(() => (button.textContent = old), 1200);
      } catch {
        button.textContent = "Select and copy";
      }
    });
  }
}

// A playground reads as you type: the page is asked for again a moment after the last key, and its result put in place of this
// one. Without scripts the form still works with its button.
function live(form) {
  const result = document.getElementById("result");
  const box = form.querySelector("input[type=text]");
  if (!result || !box) return;
  let timer = 0, asked = 0;
  const ask = () => {
    const query = new URLSearchParams(new FormData(form));
    if (!box.value.trim()) { result.replaceChildren(); history.replaceState(null, "", form.action); return; }
    const url = form.action + "?" + query;
    const mine = ++asked;
    fetch(url, { headers: { "X-Requested-With": "live" } })
      .then(r => (r.ok ? r.text() : Promise.reject()))
      .then(html => {
        if (mine !== asked) return; // a later key has asked since
        const next = new DOMParser().parseFromString(html, "text/html").getElementById("result");
        if (!next) return;
        result.replaceChildren(...next.childNodes);
        wire(result);
        history.replaceState(null, "", url);
      })
      .catch(() => {});
  };
  const soon = () => { clearTimeout(timer); timer = setTimeout(ask, 300); };
  box.addEventListener("input", soon);
  for (const select of form.querySelectorAll("select")) select.addEventListener("change", ask);
}

document.addEventListener("DOMContentLoaded", () => {
  wire(document);
  for (const form of document.querySelectorAll("form.playground")) live(form);
});
