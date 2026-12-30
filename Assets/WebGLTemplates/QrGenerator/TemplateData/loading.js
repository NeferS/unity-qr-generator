// Fills in the first QR code of the app while it loads, from the center outwards, then hands over to the app
const loading = (() => {
  // The link to the GitHub repository, as ZXing encodes it. If DefaultText in QrGenerator.cs changes, this must too
  const code = [
    "11111110010010110011001111111",
    "10000010001111111111001000001",
    "10111010111010010001001011101",
    "10111010011100110011001011101",
    "10111010001001110001001011101",
    "10000010010000111001101000001",
    "11111110101010101010101111111",
    "00000000111011011101100000000",
    "11101111101101011000111000100",
    "00010000101101000110101001001",
    "11111010010000001110111010111",
    "01101001100101100110100110010",
    "01011110000011000111111001011",
    "11001000010111101001111001001",
    "11111111001111100100001011011",
    "01100101000011010110111001010",
    "01001010010101000101101101011",
    "01100001100101001110011001101",
    "10101011010000100000010110011",
    "01110101000101111111111111010",
    "10001010101011011101111110000",
    "00000000100111100001100010111",
    "11111110110110000101101011011",
    "10000010110011010100100011010",
    "10111010101111010100111110010",
    "10111010010100001000100110111",
    "10111010101011001011000111001",
    "10000010111001111111110010010",
    "11111110110001000101110110011",
  ];
  const size = code.length;
  const middle = (size - 1) / 2;
  const pixels = 12;
  // How much of the loading a single module takes to grow
  const growing = 0.3;

  const container = document.getElementById("container");
  const screen = document.getElementById("loading");
  const status = document.getElementById("status");
  const canvas = document.getElementById("code");
  const context = canvas.getContext("2d");
  canvas.width = canvas.height = size * pixels;

  let target = 0;
  let shown = 0;
  let stopped = false;
  let onFilled;

  function draw() {
    context.clearRect(0, 0, canvas.width, canvas.height);
    for (let y = 0; y < size; y++) {
      for (let x = 0; x < size; x++) {
        if (code[y][x] !== "1") continue;
        const distance = Math.hypot(x - middle, y - middle) / (middle * Math.SQRT2);
        const t = Math.min(Math.max((shown * (1 + growing) - distance) / growing, 0), 1);
        const side = pixels * (1 - (1 - t) ** 3);
        const inset = (pixels - side) / 2;
        context.fillRect(x * pixels + inset, y * pixels + inset, side, side);
      }
    }
  }

  // The download arrives in jumps, the drawing follows it smoothly
  let last = performance.now();
  function step(now) {
    const passed = Math.min(now - last, 50) / 1000;
    last = now;
    shown = Math.min(shown + Math.max((target - shown) * 6, 0.3) * passed, target);
    draw();
    if (shown >= 1) onFilled?.();
    else if (!stopped) requestAnimationFrame(step);
  }
  requestAnimationFrame(step);

  // The size and position of the code in the app: see the Canvas Desktop prefab and PortraitLayout.cs
  function place() {
    const { clientWidth: width, clientHeight: height } = container;
    const portrait = height >= width * 1.5;
    const unit = Math.min(width / (portrait ? 960 : 1100), height / 1080);
    const scale = unit * (portrait ? 1.35 : 1);
    screen.style.setProperty("--size", `${380 * scale}px`);
    screen.style.setProperty("--radius", `${30 * scale}px`);
    screen.style.setProperty("--offset", `${(portrait ? 267 : 235) * unit}px`);
  }
  place();
  addEventListener("resize", place);

  const wait = ms => new Promise(resolve => setTimeout(resolve, ms));

  return {
    progress(value) {
      target = Math.max(target, Math.min(value, 1));
      // Unity stops at 90% while it starts the app
      status.textContent = value < 0.9 ? `Loading… ${Math.round(value * 100)}%` : "Starting…";
    },
    async finish() {
      target = 1;
      if (shown < 1) await new Promise(resolve => { onFilled = resolve; });
      screen.classList.add("placed");
      await wait(550);
      screen.classList.add("gone");
      await wait(450);
      removeEventListener("resize", place);
      screen.remove();
    },
    fail(error) {
      console.error(error);
      stopped = true;
      status.textContent = "The app couldn’t load. Reload the page to try again.";
    },
  };
})();
