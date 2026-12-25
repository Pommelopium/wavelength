// Browserfunktionen, die .NET nicht selbst anbietet: Dekodierung, Wiedergabe, Canvas, Download.
// Es gibt bewusst keinen Netzwerkzugriff; Aufnahmen verlassen das Gerät nicht.

const files = new Map();
let nextId = 1;

// ---------- Dateien und Dekodierung ----------

export function takeFiles(inputId) {
    const input = document.getElementById(inputId);
    const ids = [...input.files].map(file => {
        const id = `aufnahme-${nextId++}`;
        files.set(id, { file, url: URL.createObjectURL(file), buffer: null });
        return id;
    });
    input.value = ''; // dieselbe Datei soll erneut gewählt werden können
    return ids;
}

export const fileName = id => files.get(id).file.name;
export const objectUrl = id => files.get(id)?.url ?? '';
export const sampleRate = id => files.get(id).buffer.sampleRate;
export const sampleCount = id => files.get(id).buffer.length;
export const channelCount = id => files.get(id).buffer.numberOfChannels;

export async function decode(id) {
    const entry = files.get(id);
    if (entry.file.size === 0) throw new Error('empty');

    // Lange Aufnahmen mit geringerer Abtastrate dekodieren: Für die Hüllkurve genügt das,
    // und der Speicherbedarf sinkt auf etwa ein Drittel.
    const duration = await probeDuration(entry.url);
    const rate = duration > 15 * 60 ? 16000 : 44100;

    let data;
    try {
        data = await entry.file.arrayBuffer();
    } catch {
        throw new Error('memory');
    }

    const context = new OfflineAudioContext(1, 1, rate);
    try {
        entry.buffer = await context.decodeAudioData(data);
    } catch (error) {
        throw new Error(error instanceof RangeError ? 'memory' : 'decode');
    }
    if (entry.buffer.length === 0) throw new Error('empty');
}

export function readSamples(id, channel, offset, target) {
    const samples = files.get(id).buffer.getChannelData(channel);
    target.set(new Uint8Array(samples.buffer, samples.byteOffset + offset * 4, target.byteLength));
}

export function releaseSamples(id) {
    const entry = files.get(id);
    if (entry) entry.buffer = null;
}

export function releaseFile(id) {
    const entry = files.get(id);
    if (!entry) return;
    URL.revokeObjectURL(entry.url);
    files.delete(id);
}

function probeDuration(url) {
    return new Promise(resolve => {
        const audio = new Audio();
        const finish = () => { clearTimeout(timer); resolve(Number.isFinite(audio.duration) ? audio.duration : 0); };
        const timer = setTimeout(finish, 3000);
        audio.preload = 'metadata';
        audio.onloadedmetadata = finish;
        audio.onerror = finish;
        audio.src = url;
    });
}

// ---------- Wiedergabe ----------

const players = new WeakMap();

export function attachPlayer(audioId, playheadId, duration) {
    const audio = document.getElementById(audioId);
    const playhead = document.getElementById(playheadId);
    if (!audio || !playhead) return;

    const known = players.has(audio);
    const player = players.get(audio) ?? { stopAt: null };
    player.duration = duration;
    player.playhead = playhead;
    players.set(audio, player);
    if (known) return;

    const update = () => {
        player.playhead.style.left = `${Math.min(100, audio.currentTime / player.duration * 100)}%`;
        if (player.stopAt !== null && audio.currentTime >= player.stopAt) {
            player.stopAt = null;
            audio.pause();
        }
        if (!audio.paused) requestAnimationFrame(update);
    };
    audio.addEventListener('play', update);
    audio.addEventListener('seeked', update);
    audio.addEventListener('emptied', () => { player.stopAt = null; player.playhead.style.left = '0%'; });
}

export function playRange(audioId, start, end) {
    const audio = document.getElementById(audioId);
    players.get(audio).stopAt = end;
    audio.currentTime = start;
    audio.play().catch(() => { /* Abbruch durch sofortiges Pausieren ist unkritisch */ });
}

// ---------- Zeichnen ----------

const observers = new Map();

export function observeSize(elementId, onResize) {
    observers.get(elementId)?.disconnect();
    const observer = new ResizeObserver(([entry]) => onResize(entry.contentRect.width, entry.contentRect.height));
    observer.observe(document.getElementById(elementId));
    observers.set(elementId, observer);
}

// Einzige Zeichenroutine für Vorschau und PNG.
function drawScene(canvas, scene, width) {
    // Erst runden, dann skalieren: So sind Vorschau und Export bei gleicher Größe pixelgleich.
    canvas.width = Math.max(1, Math.round(width));
    const scale = canvas.width / scene.width;
    canvas.height = Math.max(1, Math.round(scene.height * scale));

    const context = canvas.getContext('2d');
    if (!context) throw new Error('canvas');
    if (scene.background) {
        context.fillStyle = scene.background;
        context.fillRect(0, 0, canvas.width, canvas.height);
    }
    context.scale(scale, scale);
    context.fillStyle = scene.color;
    context.strokeStyle = scene.color;
    context.lineJoin = 'round';

    for (const path of scene.paths) {
        const shape = new Path2D(path.data);
        if (path.filled) context.fill(shape);
        if (path.strokeWidth > 0) {
            context.lineWidth = path.strokeWidth;
            context.lineCap = path.roundCaps ? 'round' : 'butt';
            context.stroke(shape);
        }
    }
}

export function drawPreview(canvasId, sceneJson, cssWidth) {
    const canvas = document.getElementById(canvasId);
    if (!canvas) return;
    const scene = JSON.parse(sceneJson);
    const limit = 4096 * Math.min(1, scene.width / scene.height);
    drawScene(canvas, scene, Math.min(limit, cssWidth * (window.devicePixelRatio || 1)));
}

export async function exportPng(sceneJson, width, name) {
    const canvas = document.createElement('canvas');
    drawScene(canvas, JSON.parse(sceneJson), width);
    const blob = await new Promise(resolve => canvas.toBlob(resolve, 'image/png'));
    canvas.width = canvas.height = 0; // Grafikspeicher auf Mobilgeräten sofort freigeben
    if (!blob) throw new Error('canvas');
    download(blob, name);
}

export function exportText(content, mimeType, name) {
    download(new Blob([content], { type: mimeType }), name);
}

function download(blob, name) {
    const link = document.createElement('a');
    link.href = URL.createObjectURL(blob);
    link.download = name;
    document.body.append(link);
    link.click();
    link.remove();
    setTimeout(() => URL.revokeObjectURL(link.href), 10000);
}
