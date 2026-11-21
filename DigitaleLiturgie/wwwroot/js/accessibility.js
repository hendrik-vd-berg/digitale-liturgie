(() => {
  const content = document.querySelector(".reading-content");
  const sizeOutput = document.querySelector("#text-size-value");
  const contrastSelect = document.querySelector("#contrast-mode");
  const displaySettings = document.querySelector(".display-settings");
  const sizes = [100, 125, 150, 175, 200, 225, 250, 275, 300, 325, 350, 375, 400];
  const contrasts = ["gku", "night", "black-on-white", "white-on-black", "blue-on-yellow", "yellow-on-blue", "yellow-on-black", "black-on-yellow"];
  const readPreference = (key) => {
    try { return localStorage.getItem(key); } catch { return null; }
  };
  const savePreference = (key, value) => {
    try { localStorage.setItem(key, value); } catch { }
  };

  let size = Number(readPreference("reading-size"));
  if (!sizes.includes(size)) size = 100;
  let contrast = readPreference("reading-contrast");
  if (!contrasts.includes(contrast)) contrast = "gku";

  const applySize = () => {
    content.style.setProperty("--reading-scale", `${size}%`);
    sizeOutput.value = `${size}%`;
    document.querySelector('[data-text-size="decrease"]').disabled = size === sizes[0];
    document.querySelector('[data-text-size="increase"]').disabled = size === sizes.at(-1);
  };

  content.dataset.contrast = contrast;
  contrastSelect.value = contrast;
  displaySettings.open = matchMedia("(min-width: 48rem)").matches;
  applySize();

  document.querySelectorAll("[data-text-size]").forEach((button) => {
    button.addEventListener("click", () => {
      const index = sizes.indexOf(size);
      if (button.dataset.textSize === "reset") size = 100;
      else size = sizes[index + (button.dataset.textSize === "increase" ? 1 : -1)];
      applySize();
      savePreference("reading-size", size);
    });
  });

  contrastSelect.addEventListener("change", () => {
    contrast = contrastSelect.value;
    content.dataset.contrast = contrast;
    savePreference("reading-contrast", contrast);
  });
})();
