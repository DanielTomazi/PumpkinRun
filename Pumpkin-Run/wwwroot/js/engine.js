// Camada fina de navegador: toda a regra do jogo está em C# (pasta Game).
// Este arquivo só desenha os comandos recebidos, toca sons e repassa os controles.

const canvas = document.getElementById('game');
const ctx = canvas.getContext('2d', { alpha: false });
const sprites = [];
const glows = new Map();

/* ---------- Imagens ---------- */

function recolor(context, width, height, hue, saturation, brightness) {
    const image = context.getImageData(0, 0, width, height);
    const px = image.data;
    const a = hue * Math.PI / 180, c = Math.cos(a), s = Math.sin(a);
    const m = [
        .213 + c * .787 - s * .213, .715 - c * .715 - s * .715, .072 - c * .072 + s * .928,
        .213 - c * .213 + s * .143, .715 + c * .285 + s * .140, .072 - c * .072 - s * .283,
        .213 - c * .213 - s * .787, .715 - c * .715 + s * .715, .072 + c * .928 + s * .072
    ];
    for (let i = 0; i < px.length; i += 4) {
        if (!px[i + 3]) continue;
        const r = px[i], g = px[i + 1], b = px[i + 2];
        const rgb = [m[0] * r + m[1] * g + m[2] * b, m[3] * r + m[4] * g + m[5] * b, m[6] * r + m[7] * g + m[8] * b];
        const gray = .213 * rgb[0] + .715 * rgb[1] + .072 * rgb[2];
        for (let k = 0; k < 3; k++) px[i + k] = (gray + (rgb[k] - gray) * saturation) * brightness;
    }
    context.putImageData(image, 0, 0);
}

export async function loadSprite(id, url, frames, hue, saturation, brightness) {
    const image = new Image();
    image.src = url;
    await image.decode();
    // SVG é convertido em bitmap uma única vez, com o dobro da resolução.
    const scale = url.endsWith('.svg') ? 2 : 1;
    const bitmap = document.createElement('canvas');
    bitmap.width = image.naturalWidth * scale;
    bitmap.height = image.naturalHeight * scale;
    const context = bitmap.getContext('2d');
    context.drawImage(image, 0, 0, bitmap.width, bitmap.height);
    if (hue !== 0 || saturation !== 1 || brightness !== 1)
        recolor(context, bitmap.width, bitmap.height, hue, saturation, brightness);

    const white = document.createElement('canvas');
    white.width = bitmap.width;
    white.height = bitmap.height;
    const flash = white.getContext('2d');
    flash.drawImage(bitmap, 0, 0);
    flash.globalCompositeOperation = 'source-in';
    flash.fillStyle = '#fff';
    flash.fillRect(0, 0, white.width, white.height);

    sprites[id] = { bitmap, white, frameHeight: bitmap.height / frames };
}

/* ---------- Desenho ---------- */

const hex = color => '#' + (color | 0).toString(16).padStart(6, '0');

function glowSprite(color) {
    let glow = glows.get(color);
    if (!glow) {
        glow = document.createElement('canvas');
        glow.width = glow.height = 128;
        const context = glow.getContext('2d');
        const gradient = context.createRadialGradient(64, 64, 0, 64, 64, 64);
        gradient.addColorStop(0, hex(color));
        gradient.addColorStop(1, hex(color) + '00');
        context.fillStyle = gradient;
        context.fillRect(0, 0, 128, 128);
        glows.set(color, glow);
    }
    return glow;
}

export function draw(view, joinedLabels) {
    const c = view.slice();
    const labels = joinedLabels ? joinedLabels.split('\n') : [];
    let i = 0;
    while (i < c.length) {
        switch (c[i++]) {
            case 0: { // câmera: largura, altura, deslocamento x, deslocamento y
                const sx = canvas.width / c[i], sy = canvas.height / c[i + 1];
                ctx.setTransform(sx, 0, 0, sy, c[i + 2] * sx, c[i + 3] * sy);
                i += 4;
                break;
            }
            case 1: { // sprite: id, quadro, x, y, l, a, espelhar, rotação, opacidade, clarão
                const s = sprites[c[i]];
                const frame = c[i + 1], x = c[i + 2], y = c[i + 3], w = c[i + 4], h = c[i + 5];
                const flip = c[i + 6], rotation = c[i + 7], alpha = c[i + 8], flash = c[i + 9];
                i += 10;
                if (!s) break;
                const source = flash ? s.white : s.bitmap;
                const top = Math.round(frame * s.frameHeight);
                const height = Math.min(Math.floor(s.frameHeight), source.height - top);
                ctx.globalAlpha = alpha;
                if (!flip && !rotation) {
                    ctx.drawImage(source, 0, top, source.width, height, x, y, w, h);
                } else {
                    ctx.save();
                    ctx.translate(x + w / 2, y + h / 2);
                    if (rotation) ctx.rotate(rotation);
                    if (flip) ctx.scale(-1, 1);
                    ctx.drawImage(source, 0, top, source.width, height, -w / 2, -h / 2, w, h);
                    ctx.restore();
                }
                break;
            }
            case 2: // retângulo: x, y, l, a, cor, opacidade
                ctx.globalAlpha = c[i + 5];
                ctx.fillStyle = hex(c[i + 4]);
                ctx.fillRect(c[i], c[i + 1], c[i + 2], c[i + 3]);
                i += 6;
                break;
            case 3: // círculo: x, y, raio, cor, opacidade
                ctx.globalAlpha = c[i + 4];
                ctx.fillStyle = hex(c[i + 3]);
                ctx.beginPath();
                ctx.arc(c[i], c[i + 1], Math.max(0, c[i + 2]), 0, 6.2832);
                ctx.fill();
                i += 5;
                break;
            case 4: { // brilho: x, y, raio, cor, opacidade
                const r = c[i + 2];
                ctx.globalAlpha = c[i + 4];
                ctx.drawImage(glowSprite(c[i + 3]), c[i] - r, c[i + 1] - r, r * 2, r * 2);
                i += 5;
                break;
            }
            case 5: // texto: índice, x, y, tamanho, cor, opacidade
                ctx.globalAlpha = c[i + 5];
                ctx.font = `${c[i + 3]}px Acme, sans-serif`;
                ctx.textAlign = 'center';
                ctx.lineWidth = 5;
                ctx.lineJoin = 'round';
                ctx.strokeStyle = '#1a1022';
                ctx.strokeText(labels[c[i]], c[i + 1], c[i + 2]);
                ctx.fillStyle = hex(c[i + 4]);
                ctx.fillText(labels[c[i]], c[i + 1], c[i + 2]);
                i += 6;
                break;
            default:
                throw new Error('Comando de desenho desconhecido: ' + c[i - 1]);
        }
    }
}

/* ---------- Ciclo principal e controles ---------- */

const keys = {
    Space: 'jump', ArrowUp: 'jump', KeyW: 'jump',
    ArrowDown: 'slide', KeyS: 'slide',
    KeyX: 'shoot', KeyF: 'shoot', KeyD: 'shoot', ArrowRight: 'shoot',
    KeyE: 'rage', ShiftLeft: 'rage', ShiftRight: 'rage',
    KeyP: 'pause', Escape: 'pause', KeyM: 'mute', Enter: 'confirm'
};

export function isTouch() {
    return matchMedia('(pointer: coarse)').matches;
}

export function start(onFrame, onInput) {
    document.documentElement.classList.toggle('is-touch', isTouch());

    const resize = () => {
        const ratio = Math.min(devicePixelRatio || 1, 2);
        canvas.width = Math.round(innerWidth * ratio);
        canvas.height = Math.round(innerHeight * ratio);
        ctx.imageSmoothingQuality = 'high';
    };
    addEventListener('resize', resize);
    resize();

    addEventListener('keydown', e => {
        const action = keys[e.code];
        if (!action || e.ctrlKey || e.metaKey || e.altKey) return;
        const tag = e.target.tagName;
        if (tag === 'INPUT') return;
        // Espaço e Enter em um botão focado devem acionar apenas o botão.
        if ((tag === 'BUTTON' || tag === 'A') && (e.code === 'Space' || e.code === 'Enter')) return;
        if (e.code === 'Space' || e.code.startsWith('Arrow')) e.preventDefault();
        if (!e.repeat) onInput(action, true);
    });
    addEventListener('keyup', e => {
        const action = keys[e.code];
        if (action && e.target.tagName !== 'INPUT') onInput(action, false);
    });

    // Tirar o foco após clique com mouse ou toque evita que o espaço repita o botão.
    addEventListener('click', e => {
        if (e.detail > 0 && document.activeElement?.tagName === 'BUTTON') document.activeElement.blur();
    });

    // Tocar pula, deslizar para baixo escorrega. Cada dedo é acompanhado separadamente.
    const fingers = new Map();
    canvas.addEventListener('pointerdown', e => {
        e.preventDefault();
        fingers.set(e.pointerId, { y: e.clientY, slid: false });
        onInput('jump', true);
    });
    canvas.addEventListener('pointermove', e => {
        const finger = fingers.get(e.pointerId);
        if (finger && !finger.slid && e.clientY - finger.y > 26) {
            finger.slid = true;
            onInput('jump', false);
            onInput('slide', true);
        }
    });
    const lift = e => {
        const finger = fingers.get(e.pointerId);
        if (!finger) return;
        fingers.delete(e.pointerId);
        onInput(finger.slid ? 'slide' : 'jump', false);
    };
    addEventListener('pointerup', lift);
    addEventListener('pointercancel', lift);
    addEventListener('contextmenu', e => { if (isTouch()) e.preventDefault(); });

    document.addEventListener('visibilitychange', () => {
        if (document.hidden) {
            onInput('hidden', true);
            music?.pause();
        } else {
            playMusic();
        }
    });
    addEventListener('pointerdown', unlockAudio, true);
    addEventListener('keydown', unlockAudio, true);

    let last = performance.now();
    const loop = now => {
        const dt = Math.min((now - last) / 1000, .05);
        last = now;
        onFrame(dt, innerWidth, innerHeight);
        requestAnimationFrame(loop);
    };
    requestAnimationFrame(loop);
}

/* ---------- Áudio ---------- */

let audio, noise, music, track = '';
let musicVolume = .5, effectsVolume = .7;

function unlockAudio() {
    audio ??= new AudioContext();
    if (audio.state === 'suspended') audio.resume();
    playMusic();
}

function playMusic() {
    if (music && music.paused && musicVolume > 0 && !document.hidden) music.play().catch(() => { });
}

export function setMusic(name) {
    if (name === track) return;
    track = name;
    music?.pause();
    music = new Audio(`assets/audio/${name}.mp3`);
    music.loop = true;
    music.volume = musicVolume;
    playMusic();
}

export function setVolume(musicLevel, effectsLevel) {
    musicVolume = musicLevel;
    effectsVolume = effectsLevel;
    if (!music) return;
    music.volume = musicLevel;
    if (musicLevel > 0) playMusic(); else music.pause();
}

export function tone(wave, from, to, duration, volume, delay) {
    if (!audio || audio.state !== 'running' || effectsVolume <= 0) return;
    const at = audio.currentTime + delay;
    const gain = audio.createGain();
    gain.gain.setValueAtTime(volume * effectsVolume, at);
    gain.gain.exponentialRampToValueAtTime(.0001, at + duration);
    gain.connect(audio.destination);

    let source;
    if (wave === 'noise') {
        if (!noise) {
            noise = audio.createBuffer(1, audio.sampleRate, audio.sampleRate);
            const data = noise.getChannelData(0);
            for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1;
        }
        source = audio.createBufferSource();
        source.buffer = noise;
        const filter = audio.createBiquadFilter();
        filter.type = 'lowpass';
        filter.frequency.setValueAtTime(from, at);
        filter.frequency.exponentialRampToValueAtTime(to, at + duration);
        source.connect(filter).connect(gain);
    } else {
        source = audio.createOscillator();
        source.type = wave;
        source.frequency.setValueAtTime(from, at);
        source.frequency.exponentialRampToValueAtTime(to, at + duration);
        source.connect(gain);
    }
    source.start(at);
    source.stop(at + duration);
}

/* ---------- Utilidades ---------- */

export function vibrate(ms) {
    navigator.vibrate?.(ms);
}

export function load(key) {
    try { return localStorage.getItem(key); } catch { return null; }
}

export function save(key, value) {
    try { localStorage.setItem(key, value); } catch { /* navegação privada sem armazenamento */ }
}

export function goFullscreen(toggle) {
    const root = document.documentElement;
    if (document.fullscreenElement) {
        if (toggle) document.exitFullscreen();
        return;
    }
    root.requestFullscreen?.()
        .then(() => isTouch() ? screen.orientation?.lock?.('landscape') : undefined)
        .catch(() => { });
}
