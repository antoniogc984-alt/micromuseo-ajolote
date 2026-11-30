/* Lógica del recorrido: bienvenida → tres piezas (cada una cuenta una sola vez) → cierre → reinicio. */

AFRAME.registerComponent('museo', {
  init() {
    this.visitados = new Set();
    this.iniciado = false;
    this.silencio = false;
    this.audioListo = false;

    const escena = this.el;
    const cargar = fetch('assets/contenido.json').then(r => r.json());
    const lista = new Promise(res => escena.hasLoaded ? res() : escena.addEventListener('loaded', res));
    Promise.all([cargar, lista]).then(([contenido]) => this.preparar(contenido));

    this.prepararPantallaInicio();
    escena.addEventListener('enter-vr', () => this.desbloquearAudio());
  },

  /* Botón «Iniciar experiencia» de la página: es la acción explícita que habilita el audio. */
  prepararPantallaInicio() {
    const estado = document.getElementById('estado-xr');
    const boton = document.getElementById('btn-iniciar');
    this.vrDisponible = false;
    if (navigator.xr && navigator.xr.isSessionSupported) {
      navigator.xr.isSessionSupported('immersive-vr').then(ok => {
        this.vrDisponible = ok;
        estado.textContent = ok
          ? 'Visor listo: al iniciar entrarás a realidad virtual.'
          : 'Este navegador no ofrece realidad virtual inmersiva; se abrirá la vista previa en pantalla.';
      }).catch(() => { estado.textContent = 'No se pudo comprobar WebXR; se abrirá la vista previa.'; });
    } else {
      estado.textContent = window.isSecureContext
        ? 'Este navegador no tiene WebXR; se abrirá la vista previa en pantalla.'
        : 'WebXR requiere HTTPS. Abre la dirección publicada con https://';
    }
    boton.addEventListener('click', () => {
      this.desbloquearAudio();
      document.getElementById('inicio').classList.add('oculto');
      if (this.vrDisponible) this.el.enterVR();
    });
  },

  desbloquearAudio() {
    const ctx = THREE.AudioContext.getContext();
    if (ctx.state === 'suspended') ctx.resume();
    if (this.audioListo) return;
    this.audioListo = true;
    document.getElementById('ambiente').components.sound.playSound();
  },

  preparar(c) {
    this.contenido = c;
    this.piezas = Array.from(document.querySelectorAll('[pieza]')).map(el => el.components.pieza);
    for (const p of this.piezas) {
      p.configurar(c.piezas.find(i => i.id === p.data.id));
      p.el.addEventListener('pieza-seleccionada', e => this.seleccionar(e.detail.id));
    }

    document.getElementById('panel-bienvenida').setAttribute('panel', {
      titulo: c.bienvenida.titulo, texto: c.bienvenida.texto
    });
    document.getElementById('btn-comenzar').setAttribute('boton', 'texto', c.bienvenida.boton);
    document.getElementById('panel-cierre').setAttribute('panel', {
      titulo: c.cierre.titulo, texto: c.cierre.texto
    });
    document.getElementById('btn-otra-vez').setAttribute('boton', 'texto', c.cierre.boton);
    document.getElementById('btn-reiniciar').setAttribute('boton', 'texto', c.controles.reiniciar);

    this.btnComenzar = document.getElementById('btn-comenzar');
    this.btnOtraVez = document.getElementById('btn-otra-vez');
    this.btnComenzar.addEventListener('click', () => this.comenzar());
    this.btnOtraVez.addEventListener('click', () => this.reiniciar());
    document.getElementById('btn-reiniciar').addEventListener('click', () => this.reiniciar());
    document.getElementById('btn-sonido').addEventListener('click', () => this.alternarSonido());

    this.clic(document.getElementById('btn-reiniciar'), true);
    this.clic(document.getElementById('btn-sonido'), true);
    this.mostrarBienvenida();
  },

  /* Activa o desactiva que el rayo pueda seleccionar un elemento. */
  clic(el, si) {
    el.classList.toggle('clickable', si);
    for (const r of document.querySelectorAll('[raycaster]')) {
      if (r.components.raycaster) r.components.raycaster.refreshObjects();
    }
  },

  sonar(id) {
    const s = document.getElementById(id).components.sound;
    if (s) { s.stopSound(); s.playSound(); }
  },

  mostrarBienvenida() {
    this.iniciado = false;
    document.getElementById('bienvenida').object3D.visible = true;
    document.getElementById('cierre').object3D.visible = false;
    this.clic(this.btnComenzar, true);
    this.clic(this.btnOtraVez, false);
    for (const p of this.piezas) p.seleccionable(false);
    this.actualizarProgreso();
  },

  comenzar() {
    this.desbloquearAudio();
    this.sonar('sfx-clic');
    this.iniciado = true;
    document.getElementById('bienvenida').object3D.visible = false;
    this.clic(this.btnComenzar, false);
    for (const p of this.piezas) p.seleccionable(true);
  },

  seleccionar(id) {
    if (!this.iniciado) return;
    for (const p of this.piezas) {
      if (p.data.id === id) p.activar(); else p.ocultarFicha();
    }
    // Cada pieza cuenta una sola vez: el Set ignora selecciones repetidas
    if (this.visitados.has(id)) return;
    this.visitados.add(id);
    this.actualizarProgreso();
    if (this.visitados.size === this.piezas.length) {
      clearTimeout(this.temporizador);
      this.temporizador = setTimeout(() => this.mostrarCierre(), 2600);
    }
  },

  mostrarCierre() {
    if (this.visitados.size !== this.piezas.length) return;
    for (const p of this.piezas) p.ocultarFicha();
    document.getElementById('cierre').object3D.visible = true;
    this.clic(this.btnOtraVez, true);
    this.sonar('sfx-cierre');
  },

  reiniciar() {
    clearTimeout(this.temporizador);
    this.sonar('sfx-clic');
    this.visitados.clear();
    for (const p of this.piezas) p.restablecer();
    this.mostrarBienvenida();
  },

  alternarSonido() {
    this.silencio = !this.silencio;
    const escucha = this.el.audioListener;
    if (escucha) escucha.setMasterVolume(this.silencio ? 0 : 1);
    const c = this.contenido.controles;
    document.getElementById('btn-sonido').setAttribute('boton', 'texto', this.silencio ? c.activarSonido : c.silenciar);
    if (!this.silencio) this.sonar('sfx-clic');
  },

  actualizarProgreso() {
    const total = this.piezas.length;
    const n = this.visitados.size;
    const puntos = this.piezas.map(p => (this.visitados.has(p.data.id) ? '●' : '○')).join('  ');
    document.getElementById('panel-progreso').setAttribute('panel', {
      titulo: `${this.contenido.controles.progreso}: ${n} / ${total}`, texto: puntos,
      acento: n === total ? '#F2C14E' : '#F6B3C2'
    });
  }
});
