using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Micromuseo
{
    /// <summary>
    /// Recorrido del museo: bienvenida → tres piezas (cada una cuenta una sola vez) → cierre → reinicio.
    /// </summary>
    public class GestorMuseo : MonoBehaviour
    {
        [Header("Contenido compartido con la versión web")]
        public TextAsset contenidoJson;

        [Header("Piezas")]
        public Pieza[] piezas;

        [Header("Paneles")]
        public GameObject bienvenida;
        public TMP_Text bienvenidaTitulo;
        public TMP_Text bienvenidaTexto;
        public GameObject cierre;
        public TMP_Text cierreTitulo;
        public TMP_Text cierreTexto;
        public TMP_Text progresoTitulo;
        public TMP_Text progresoPuntos;

        [Header("Botones")]
        public BotonVR btnComenzar;
        public BotonVR btnOtraVez;
        public BotonVR btnReiniciar;
        public BotonVR btnSonido;

        [Header("Audio")]
        public AudioSource ambiente;
        public AudioSource sfxCierre;
        public AudioSource sfxClic;
        public float esperaCierre = 2.6f;

        readonly HashSet<string> visitados = new HashSet<string>();
        ContenidoMuseo contenido;
        bool iniciado, silencio;
        Coroutine temporizador;

        void Start()
        {
            AplicarContenido();
            foreach (var p in piezas) p.Seleccionada += Seleccionar;

            btnComenzar.alPulsar.AddListener(Comenzar);
            btnOtraVez.alPulsar.AddListener(Reiniciar);
            btnReiniciar.alPulsar.AddListener(Reiniciar);
            btnSonido.alPulsar.AddListener(AlternarSonido);

            AudioListener.volume = 1f;
            ambiente.Play();
            MostrarBienvenida();
        }

        /// <summary>Vuelca los textos de contenido.json en piezas, paneles y botones.</summary>
        public void AplicarContenido()
        {
            contenido = ContenidoMuseo.Desde(contenidoJson);
            for (int i = 0; i < piezas.Length; i++)
                piezas[i].Configurar(contenido.Buscar(piezas[i].id), i + 1);

            bienvenidaTitulo.text = contenido.bienvenida.titulo;
            bienvenidaTexto.text = contenido.bienvenida.texto;
            btnComenzar.Texto = contenido.bienvenida.boton;
            cierreTitulo.text = contenido.cierre.titulo;
            cierreTexto.text = contenido.cierre.texto;
            btnOtraVez.Texto = contenido.cierre.boton;
            btnReiniciar.Texto = contenido.controles.reiniciar;
            btnSonido.Texto = contenido.controles.silenciar;
            ActualizarProgreso();
        }

        void MostrarBienvenida()
        {
            iniciado = false;
            bienvenida.SetActive(true);
            btnComenzar.Activo(true);
            cierre.SetActive(false);
            btnOtraVez.Activo(false);
            foreach (var p in piezas) p.Seleccionable(false);
            ActualizarProgreso();
        }

        public void Comenzar()
        {
            sfxClic.Play();
            iniciado = true;
            bienvenida.SetActive(false);
            btnComenzar.Activo(false);
            foreach (var p in piezas) p.Seleccionable(true);
        }

        void Seleccionar(Pieza pieza)
        {
            if (!iniciado) return;
            foreach (var p in piezas)
            {
                if (p == pieza) p.Activar(); else p.OcultarFicha();
            }

            // Cada pieza cuenta una sola vez: HashSet.Add devuelve false si ya estaba
            if (!visitados.Add(pieza.id)) return;
            ActualizarProgreso();
            if (visitados.Count == piezas.Length)
            {
                if (temporizador != null) StopCoroutine(temporizador);
                temporizador = StartCoroutine(MostrarCierreTras(esperaCierre));
            }
        }

        IEnumerator MostrarCierreTras(float segundos)
        {
            yield return new WaitForSeconds(segundos);
            temporizador = null;
            if (visitados.Count != piezas.Length) yield break;
            foreach (var p in piezas) p.OcultarFicha();
            cierre.SetActive(true);
            btnOtraVez.Activo(true);
            sfxCierre.Play();
        }

        public void Reiniciar()
        {
            if (temporizador != null) { StopCoroutine(temporizador); temporizador = null; }
            sfxClic.Play();
            visitados.Clear();
            foreach (var p in piezas) p.Restablecer();
            MostrarBienvenida();
        }

        public void AlternarSonido()
        {
            silencio = !silencio;
            AudioListener.volume = silencio ? 0f : 1f;
            btnSonido.Texto = silencio ? contenido.controles.activarSonido : contenido.controles.silenciar;
            if (!silencio) sfxClic.Play();
        }

        void ActualizarProgreso()
        {
            int n = visitados.Count, total = piezas.Length;
            progresoTitulo.text = $"{contenido.controles.progreso}: {n} / {total}";
            progresoPuntos.text = string.Join("  ", piezas.Select(p => visitados.Contains(p.id) ? "●" : "○"));
        }
    }
}
