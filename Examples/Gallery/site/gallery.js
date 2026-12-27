// Shared page behavior: pause/restart/download for the SVG in #stage, live values next to
// range inputs, and keeping a paused stage paused when its SVG is redrawn.
(function () {
  const stage = document.getElementById("stage");
  if (!stage) return;
  let paused = false;
  const currentSvg = () => stage.querySelector("svg");
  const pauseButton = document.getElementById("pause");

  function applyPause() {
    const svg = currentSvg();
    if (!svg || !svg.pauseAnimations) return;
    paused ? svg.pauseAnimations() : svg.unpauseAnimations();
    if (pauseButton) pauseButton.textContent = paused ? "Play" : "Pause";
  }

  if (pauseButton) pauseButton.addEventListener("click", () => { paused = !paused; applyPause(); });

  const restart = document.getElementById("restart");
  if (restart) restart.addEventListener("click", () => { const svg = currentSvg(); if (svg && svg.setCurrentTime) svg.setCurrentTime(0); });

  const download = document.getElementById("download");
  if (download) download.addEventListener("click", () => {
    const svg = currentSvg();
    if (!svg) return;
    const markup = new XMLSerializer().serializeToString(svg);
    const url = URL.createObjectURL(new Blob([markup], { type: "image/svg+xml" }));
    const link = document.createElement("a");
    link.href = url;
    link.download = (document.body.dataset.demo || "drawing") + ".svg";
    link.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  });

  // Show each range input's value in its <output>.
  document.querySelectorAll("input[type=range]").forEach((input) => {
    const output = document.querySelector(`output[for="${input.id}"]`);
    const show = () => { if (output) output.textContent = input.value + (input.dataset.unit || ""); };
    input.addEventListener("input", show);
    show();
  });

  // Pages without animation do not need pause or restart.
  const animated = () => !!stage.querySelector("animate, animateTransform, animateMotion, set");
  const syncButtons = () => [pauseButton, restart].forEach((b) => { if (b) b.hidden = !animated(); });
  syncButtons();

  // A redraw replaces the SVG; keep the paused state.
  new MutationObserver(syncButtons).observe(stage, { childList: true });
  new MutationObserver(applyPause).observe(stage, { childList: true });
})();
