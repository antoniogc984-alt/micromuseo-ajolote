/* Componentes visuales del Micromuseo del Ajolote.
 * Los textos se dibujan en un <canvas> y se usan como textura: así se ven nítidos
 * en el visor y admiten acentos, ñ y signos de apertura sin fuentes especiales. */

const PX_POR_METRO = 1000;           // resolución del texto dibujado
const FUENTE = '"Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif';

function rectRedondeado(ctx, x, y, w, h, r) {
  ctx.beginPath();
  ctx.moveTo(x + r, y);
  ctx.arcTo(x + w, y, x + w, y + h, r);
  ctx.arcTo(x + w, y + h, x, y + h, r);
  ctx.arcTo(x, y + h, x, y, r);
  ctx.arcTo(x, y, x + w, y, r);
  ctx.closePath();
}

/* Divide el texto en líneas que caben en `ancho` píxeles. */
function partirLineas(ctx, texto, ancho) {
  const lineas = [];
  for (const parrafo of String(texto).split('\n')) {
    let linea = '';
    for (const palabra of parrafo.split(' ')) {
      const prueba = linea ? linea + ' ' + palabra : palabra;
      if (ctx.measureText(prueba).width > ancho && linea) {
        lineas.push(linea);
        linea = palabra;
      } else {
        linea = prueba;
      }
    }
    lineas.push(linea);
  }
  return lineas;
}

/* Crea un plano con textura de canvas y devuelve {canvas, ctx, textura, mesh}. */
function planoCanvas(el, ancho, alto) {
  const escala = Math.min(PX_POR_METRO, 2048 / ancho, 2048 / alto);
  const canvas = document.createElement('canvas');
  canvas.width = Math.round(ancho * escala);
  canvas.height = Math.round(alto * escala);
  const textura = new THREE.CanvasTexture(canvas);
  textura.colorSpace = THREE.SRGBColorSpace;
  textura.anisotropy = 4;
  const material = new THREE.MeshBasicMaterial({ map: textura, transparent: true, depthWrite: true });
  const mesh = new THREE.Mesh(new THREE.PlaneGeometry(ancho, alto), material);
  el.setObject3D('mesh', mesh);
  return { canvas, ctx: canvas.getContext('2d'), textura, mesh, escala: escala / PX_POR_METRO };
}

/* Panel de información: título, subtítulo y cuerpo de texto. */
AFRAME.registerComponent('panel', {
  schema: {
    ancho: { default: 1.2 },
    alto: { default: 0.6 },
    titulo: { default: '' },
    subtitulo: { default: '' },
    texto: { default: '' },
    fondo: { default: '#10302F' },
    acento: { default: '#F6B3C2' },
    colorTitulo: { default: '#FFFFFF' },
    colorTexto: { default: '#E3F1EE' },
    tamTitulo: { default: 62 },
    tamTexto: { default: 42 },
    alinear: { default: 'left', oneOf: ['left', 'center'] }
  },

  update(anterior) {
    const d = this.data;
    if (!this.lienzo || anterior.ancho !== d.ancho || anterior.alto !== d.alto) {
      this.lienzo = planoCanvas(this.el, d.ancho, d.alto);
    }
    const { canvas, ctx, textura, escala } = this.lienzo;
    const W = canvas.width, H = canvas.height;
    const pad = 56 * escala;
    ctx.clearRect(0, 0, W, H);

    if (d.fondo !== 'transparente') {
      ctx.fillStyle = d.fondo;
      ctx.globalAlpha = 0.94;
      rectRedondeado(ctx, 0, 0, W, H, 36 * escala);
      ctx.fill();
      ctx.globalAlpha = 1;
      ctx.fillStyle = d.acento;
      rectRedondeado(ctx, 0, 0, 14 * escala, H, 7 * escala);
      ctx.fill();
    }

    const centrado = d.alinear === 'center';
    ctx.textAlign = centrado ? 'center' : 'left';
    ctx.textBaseline = 'top';
    const x = centrado ? W / 2 : pad + 10 * escala;
    const anchoUtil = W - 2 * pad - (centrado ? 0 : 10 * escala);
    let y = d.fondo === 'transparente' ? (H - d.tamTitulo * escala) / 2 : pad * 0.8;

    if (d.titulo) {
      ctx.fillStyle = d.colorTitulo;
      ctx.font = `700 ${d.tamTitulo * escala}px ${FUENTE}`;
      for (const l of partirLineas(ctx, d.titulo, anchoUtil)) {
        ctx.fillText(l, x, y);
        y += d.tamTitulo * escala * 1.15;
      }
    }
    if (d.subtitulo) {
      ctx.fillStyle = d.acento;
      ctx.font = `italic 500 ${d.tamTexto * 0.9 * escala}px ${FUENTE}`;
      ctx.fillText(d.subtitulo, x, y + 2 * escala);
      y += d.tamTexto * escala * 1.35;
    }
    if (d.texto) {
      y += 10 * escala;
      ctx.fillStyle = d.colorTexto;
      ctx.font = `400 ${d.tamTexto * escala}px ${FUENTE}`;
      for (const l of partirLineas(ctx, d.texto, anchoUtil)) {
        ctx.fillText(l, x, y);
        y += d.tamTexto * escala * 1.32;
      }
    }
    textura.needsUpdate = true;
  }
});

/* Botón que se puede apuntar con el rayo; cambia de color al pasar encima. */
AFRAME.registerComponent('boton', {
  schema: {
    texto: { default: 'Botón' },
    ancho: { default: 0.4 },
    alto: { default: 0.12 },
    color: { default: '#F6B3C2' },
    colorTexto: { default: '#10302F' }
  },

  init() {
    this.encima = false;
    this.el.addEventListener('mouseenter', () => { this.encima = true; this.dibujar(); });
    this.el.addEventListener('mouseleave', () => { this.encima = false; this.dibujar(); });
  },

  update() {
    const d = this.data;
    this.lienzo = planoCanvas(this.el, d.ancho, d.alto);
    this.dibujar();
  },

  dibujar() {
    const d = this.data;
    const { canvas, ctx, textura, escala } = this.lienzo;
    const W = canvas.width, H = canvas.height;
    ctx.clearRect(0, 0, W, H);
    ctx.fillStyle = this.encima ? '#FFFFFF' : d.color;
    rectRedondeado(ctx, 4, 4, W - 8, H - 8, H / 2 - 4);
    ctx.fill();
    ctx.lineWidth = 6 * escala;
    ctx.strokeStyle = this.encima ? d.color : 'rgba(16,48,47,0.35)';
    ctx.stroke();
    ctx.fillStyle = d.colorTexto;
    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    ctx.font = `700 ${H * 0.42}px ${FUENTE}`;
    ctx.fillText(d.texto, W / 2, H / 2 + 2);
    textura.needsUpdate = true;
  }
});

/* Mural de los canales de Xochimilco dibujado por código (sin imágenes externas). */
AFRAME.registerComponent('mural', {
  schema: { ancho: { default: 5.0 }, alto: { default: 1.7 } },
  init() {
    const { canvas, ctx, textura } = planoCanvas(this.el, this.data.ancho, this.data.alto);
    const W = canvas.width, H = canvas.height;
    const cielo = ctx.createLinearGradient(0, 0, 0, H * 0.55);
    cielo.addColorStop(0, '#8FD3E8');
    cielo.addColorStop(1, '#FCE9C8');
    ctx.fillStyle = cielo;
    ctx.fillRect(0, 0, W, H);
    // volcanes al fondo
    ctx.fillStyle = '#9DB7C4';
    ctx.beginPath();
    ctx.moveTo(W * 0.05, H * 0.55); ctx.lineTo(W * 0.2, H * 0.22); ctx.lineTo(W * 0.24, H * 0.24);
    ctx.lineTo(W * 0.38, H * 0.55); ctx.moveTo(W * 0.55, H * 0.55); ctx.lineTo(W * 0.72, H * 0.28);
    ctx.lineTo(W * 0.9, H * 0.55); ctx.fill();
    ctx.fillStyle = '#FFFFFF';
    ctx.beginPath();
    ctx.moveTo(W * 0.185, H * 0.26); ctx.lineTo(W * 0.2, H * 0.22); ctx.lineTo(W * 0.24, H * 0.24);
    ctx.lineTo(W * 0.255, H * 0.28); ctx.fill();
    // agua del canal
    const agua = ctx.createLinearGradient(0, H * 0.55, 0, H);
    agua.addColorStop(0, '#3AA6A0');
    agua.addColorStop(1, '#1D5F63');
    ctx.fillStyle = agua;
    ctx.fillRect(0, H * 0.55, W, H * 0.45);
    // chinampas con ahuejotes (árboles altos y delgados)
    const chinampa = (x0, x1, y) => {
      ctx.fillStyle = '#5E8C3A';
      ctx.fillRect(x0, y, x1 - x0, H * 0.045);
      for (let x = x0 + 30; x < x1 - 20; x += 55 + ((x * 7) % 30)) {
        const alto = H * (0.2 + ((x * 13) % 10) / 100);
        ctx.fillStyle = '#3F6E2A';
        ctx.beginPath();
        ctx.ellipse(x, y - alto / 2, 16, alto / 2, 0, 0, Math.PI * 2);
        ctx.fill();
      }
    };
    chinampa(0, W * 0.32, H * 0.53);
    chinampa(W * 0.62, W, H * 0.53);
    // reflejos
    ctx.strokeStyle = 'rgba(255,255,255,0.35)';
    ctx.lineWidth = 4;
    for (let i = 0; i < 40; i++) {
      const x = (i * 397) % W, y = H * 0.62 + ((i * 131) % (H * 0.35));
      ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + 40 + (i % 5) * 12, y); ctx.stroke();
    }
    // trajinera lejana
    ctx.fillStyle = '#C0392B';
    ctx.fillRect(W * 0.44, H * 0.6, W * 0.12, H * 0.035);
    ctx.fillStyle = '#F2C14E';
    ctx.fillRect(W * 0.455, H * 0.5, W * 0.09, H * 0.025);
    ctx.fillStyle = '#5B3A29';
    ctx.fillRect(W * 0.46, H * 0.525, 6, H * 0.075);
    ctx.fillRect(W * 0.535, H * 0.525, 6, H * 0.075);
    // marco
    ctx.strokeStyle = '#2E7D7A';
    ctx.lineWidth = 18;
    ctx.strokeRect(9, 9, W - 18, H - 18);
    textura.needsUpdate = true;
  }
});

/* Vibración breve del control al seleccionar algo con el gatillo. */
AFRAME.registerComponent('vibrar', {
  init() {
    this.el.addEventListener('triggerdown', () => {
      const rc = this.el.components.raycaster;
      if (!rc || rc.intersectedEls.length === 0) return;
      try {
        const tc = this.el.components['tracked-controls'];
        const gamepad = tc && tc.controller && tc.controller.gamepad;
        const act = gamepad && gamepad.hapticActuators && gamepad.hapticActuators[0];
        if (act) act.pulse(0.35, 50);
      } catch (e) { /* no todos los navegadores exponen vibración */ }
    });
  }
});

/* Una pieza del museo: pedestal, aro indicador, ficha, modelo y sonido espacial. */
AFRAME.registerComponent('pieza', {
  schema: {
    id: { type: 'string' },
    modelo: { type: 'string' },
    sonido: { type: 'string' },
    escala: { default: 1 },
    giro: { default: 0 },
    color: { default: '#F6B3C2' },
    numero: { default: 1 }
  },

  init() {
    const d = this.data;
    const el = this.el;
    this.visitada = false;
    this.encima = false;

    const crear = (tag, attrs, padre = el) => {
      const e = document.createElement(tag);
      for (const [k, v] of Object.entries(attrs)) e.setAttribute(k, v);
      padre.appendChild(e);
      return e;
    };

    // Pedestal con aro luminoso arriba
    crear('a-cylinder', { radius: 0.3, height: 0.9, position: '0 0.45 0', material: 'color: #F4F1EA; roughness: 0.85', 'segments-radial': 32 });
    crear('a-cylinder', { radius: 0.34, height: 0.06, position: '0 0.03 0', material: 'color: #2B2D42; roughness: 0.7', 'segments-radial': 32 });
    this.aro = crear('a-torus', {
      radius: 0.3, 'radius-tubular': 0.014, position: '0 0.9 0', rotation: '90 0 0',
      'segments-tubular': 48, material: 'color: #9AA5A8; emissive: #000000; roughness: 0.4'
    });
    // Placa con número y nombre al frente del pedestal
    this.placa = crear('a-entity', { position: '0 0.62 0.302' });

    // Modelo 3D importado (glTF/GLB) con sonido espacial propio
    this.soporte = crear('a-entity', { position: '0 0.9 0' });
    this.modelo = crear('a-entity', {
      'gltf-model': d.modelo,
      rotation: `0 ${d.giro} 0`,
      scale: `${d.escala} ${d.escala} ${d.escala}`,
      sound: `src: ${d.sonido}; positional: true; refDistance: 1.2; rolloffFactor: 1.2; volume: 1`
    }, this.soporte);

    // Zona de selección amplia e invisible: facilita apuntar a la pieza completa
    this.zona = crear('a-cylinder', {
      radius: 0.4, height: 1.75, position: '0 0.88 0',
      material: 'transparent: true; opacity: 0; depthWrite: false'
    });
    this.zona.addEventListener('mouseenter', () => { this.encima = true; this.pintarAro(); });
    this.zona.addEventListener('mouseleave', () => { this.encima = false; this.pintarAro(); });
    this.zona.addEventListener('click', () => el.emit('pieza-seleccionada', { id: d.id }));

    // Ficha de información, oculta hasta seleccionar
    this.ficha = crear('a-entity', { position: '0 2.02 0', visible: false, panel: `ancho: 1.2; alto: 0.62; acento: ${d.color}` });
  },

  configurar(info) {
    this.ficha.setAttribute('panel', { titulo: info.titulo, subtitulo: info.subtitulo, texto: info.texto });
    this.nombre = info.titulo;
    this.pintarPlaca();
  },

  pintarPlaca() {
    this.placa.setAttribute('panel', {
      ancho: 0.52, alto: 0.1, titulo: `${this.visitada ? '✓' : this.data.numero} · ${this.nombre}`,
      tamTitulo: 40, alinear: 'center', acento: this.data.color, fondo: this.visitada ? '#2E7D7A' : '#10302F'
    });
  },

  pintarAro() {
    const d = this.data;
    let color = '#9AA5A8', emisivo = '#000000';
    if (this.visitada) { color = d.color; emisivo = d.color; }
    if (this.encima) { color = '#FFFFFF'; emisivo = d.color; }
    this.aro.setAttribute('material', { color, emissive: emisivo, emissiveIntensity: this.encima ? 0.9 : 0.5 });
  },

  seleccionable(si) {
    this.zona.classList.toggle('clickable', si);
    if (!si) { this.encima = false; this.pintarAro(); }
  },

  activar() {
    this.visitada = true;
    this.pintarAro();
    this.pintarPlaca();
    this.ficha.object3D.visible = true;
    // Cambio visual: pequeño salto y giro lento continuo, sin destellos
    const s = this.data.escala;
    this.modelo.setAttribute('animation__salto', {
      property: 'scale', from: `${s} ${s} ${s}`, to: `${s * 1.18} ${s * 1.18} ${s * 1.18}`,
      dur: 260, dir: 'alternate', loop: 2, easing: 'easeOutQuad'
    });
    this.soporte.setAttribute('animation__giro', {
      property: 'rotation', from: '0 0 0', to: '0 360 0', dur: 14000, loop: true, easing: 'linear'
    });
    const sonido = this.modelo.components.sound;
    if (sonido) { sonido.stopSound(); sonido.playSound(); }
  },

  ocultarFicha() {
    this.ficha.object3D.visible = false;
  },

  restablecer() {
    this.visitada = false;
    this.ocultarFicha();
    this.soporte.removeAttribute('animation__giro');
    this.soporte.object3D.rotation.set(0, 0, 0);
    const s = this.data.escala;
    this.modelo.removeAttribute('animation__salto');
    this.modelo.object3D.scale.set(s, s, s);
    this.pintarAro();
    this.pintarPlaca();
  }
});
