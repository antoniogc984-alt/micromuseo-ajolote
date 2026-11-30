using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Micromuseo
{
    /// <summary>
    /// Una pieza del museo: se apunta con el rayo y se selecciona con el gatillo.
    /// Al activarse muestra su ficha, da un pequeño salto, gira lentamente y suena (audio espacial).
    /// </summary>
    public class Pieza : MonoBehaviour
    {
        public string id;
        public XRSimpleInteractable zona;
        public Renderer aro;
        public GameObject ficha;
        public TMP_Text fichaTitulo;
        public TMP_Text fichaSubtitulo;
        public TMP_Text fichaTexto;
        public Renderer fichaAcento;
        public TMP_Text placa;
        public Renderer placaFondo;
        public Transform soporte;
        public Transform modelo;
        public AudioSource sonido;
        public float segundosPorVuelta = 14f;

        public event Action<Pieza> Seleccionada;

        static readonly Color Gris = new Color(0.6f, 0.65f, 0.66f);
        static readonly Color FondoPlaca = new Color32(0x10, 0x30, 0x2F, 0xFF);
        static readonly Color FondoPlacaVisitada = new Color32(0x2E, 0x7D, 0x7A, 0xFF);

        Color acento = Color.white;
        string nombre;
        int numero;
        bool visitada, encima, girando;
        Vector3 escalaBase;
        Coroutine salto;

        void Awake()
        {
            GuardarEscalaBase();
            zona.selectEntered.AddListener(_ => Seleccionada?.Invoke(this));
            zona.hoverEntered.AddListener(_ => { encima = true; PintarAro(); });
            zona.hoverExited.AddListener(_ => { encima = false; PintarAro(); });
        }

        void GuardarEscalaBase()
        {
            if (escalaBase == Vector3.zero) escalaBase = modelo.localScale;
        }

        public void Configurar(InfoPieza info, int numeroPieza)
        {
            GuardarEscalaBase();
            acento = info.Color;
            nombre = info.titulo;
            numero = numeroPieza;
            fichaTitulo.text = info.titulo;
            fichaSubtitulo.text = info.subtitulo;
            fichaSubtitulo.color = acento;
            fichaTexto.text = info.texto;
            if (fichaAcento) Colores.Pintar(fichaAcento, acento, Color.black);
            Restablecer();
        }

        public void Seleccionable(bool si)
        {
            zona.enabled = si;
            if (!si) { encima = false; PintarAro(); }
        }

        public void Activar()
        {
            visitada = true;
            PintarAro();
            PintarPlaca();
            ficha.SetActive(true);
            girando = true;
            if (salto != null) StopCoroutine(salto);
            salto = StartCoroutine(Salto());
            sonido.Stop();
            sonido.Play();
        }

        public void OcultarFicha() => ficha.SetActive(false);

        public void Restablecer()
        {
            visitada = false;
            girando = false;
            if (salto != null) StopCoroutine(salto);
            modelo.localScale = escalaBase;
            soporte.localRotation = Quaternion.identity;
            OcultarFicha();
            PintarAro();
            PintarPlaca();
        }

        void Update()
        {
            // Giro lento y constante: cambio visual sin destellos ni movimientos bruscos
            if (girando) soporte.Rotate(0f, 360f / segundosPorVuelta * Time.deltaTime, 0f, Space.Self);
        }

        IEnumerator Salto()
        {
            const float dur = 0.26f;
            for (int i = 0; i < 2; i++)
            {
                for (float t = 0; t < 1f; t += Time.deltaTime / dur)
                {
                    float k = 1f + 0.18f * Mathf.Sin(t * Mathf.PI);
                    modelo.localScale = escalaBase * k;
                    yield return null;
                }
            }
            modelo.localScale = escalaBase;
            salto = null;
        }

        void PintarAro()
        {
            Color color = Gris, emision = Color.black;
            if (visitada) { color = acento; emision = acento * 0.5f; }
            if (encima) { color = Color.white; emision = acento * 0.9f; }
            Colores.Pintar(aro, color, emision);
        }

        void PintarPlaca()
        {
            if (string.IsNullOrEmpty(nombre)) return;
            // la fuente LiberationSans no trae ✓; se marca con ● (sí incluido)
            placa.text = $"{numero} · {nombre}{(visitada ? "  ●" : "")}";
            if (placaFondo) Colores.Pintar(placaFondo, visitada ? FondoPlacaVisitada : FondoPlaca, Color.black);
        }
    }
}
