using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Micromuseo.EditorMuseo
{
    /// <summary>
    /// Construye la escena completa del micromuseo con el mismo diseño que la versión web.
    /// Menú: Micromuseo → 2. Construir escena. Se puede volver a ejecutar sin perder nada:
    /// regenera la escena a partir de los modelos, sonidos y contenido.json.
    /// Convención: la persona está en el origen mirando hacia +Z (en la web es -Z).
    /// </summary>
    public static class ConstructorMicromuseo
    {
        const string Raiz = "Assets/Micromuseo";
        public const string RutaEscena = Raiz + "/Escenas/Micromuseo.unity";
        const string RutaMateriales = Raiz + "/Materiales";

        static TMP_FontAsset fuente;

        struct DefPieza
        {
            public string id, modelo;
            public Vector3 posicion;
            public float escala, giro;
            public Color color;
        }

        static readonly DefPieza[] Piezas =
        {
            new DefPieza { id = "ajolote", modelo = "ajolote", posicion = new Vector3(-1.45f, 0, 1.95f), escala = 0.7f, giro = 150f, color = Hex("#F6B3C2") },
            new DefPieza { id = "adn", modelo = "adn", posicion = new Vector3(0, 0, 2.3f), escala = 0.95f, giro = 0f, color = Hex("#3FC1C9") },
            new DefPieza { id = "trajinera", modelo = "trajinera", posicion = new Vector3(1.45f, 0, 1.95f), escala = 0.6f, giro = 140f, color = Hex("#F2C14E") },
        };

        [MenuItem("Micromuseo/2. Construir escena")]
        public static void ConstruirEscena()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RutaEscena));
            Directory.CreateDirectory(RutaMateriales);
            fuente = TMP_Settings.defaultFontAsset;
            if (fuente == null)
                throw new System.Exception("Falta TMP Essential Resources: Window → TextMeshPro → Import TMP Essential Resources.");

            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Iluminacion();
            var rig = VisitanteXR();
            Sala();

            var gestorGO = new GameObject("Gestor del museo");
            var gestor = gestorGO.AddComponent<GestorMuseo>();
            gestor.contenidoJson = AssetDatabase.LoadAssetAtPath<TextAsset>(Raiz + "/Datos/contenido.json");

            var padrePiezas = new GameObject("Piezas").transform;
            gestor.piezas = Piezas.Select((d, i) => CrearPieza(d, i + 1, padrePiezas)).ToArray();

            PanelesYBotones(gestor);
            Audio(gestor);

            EditorSceneManager.SaveScene(escena, RutaEscena);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(RutaEscena, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[Micromuseo] Escena construida en {RutaEscena} (rig: {(rig ? rig.name : "FALTA")})");
        }

        // ------------------------------------------------------------------ escena

        static void Iluminacion()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#B8C7C4");
            RenderSettings.ambientEquatorColor = Hex("#93A9A5");
            RenderSettings.ambientGroundColor = Hex("#5E7B77");
            RenderSettings.skybox = null;
            RenderSettings.fog = false;

            var sol = new GameObject("Luz principal").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.color = Hex("#FFF4E6");
            sol.intensity = 0.9f;
            sol.shadows = LightShadows.None; // sin sombras en tiempo real: el Quest 2 va más fluido
            sol.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        static GameObject VisitanteXR()
        {
            // XR Origin de los Starter Assets del XR Interaction Toolkit: cámara + dos controles con rayo
            var guid = AssetDatabase.FindAssets("\"XR Origin (XR Rig)\" t:Prefab").FirstOrDefault();
            if (guid == null)
            {
                Debug.LogError("[Micromuseo] No encuentro el prefab XR Origin (XR Rig). Importa el sample Starter Assets del XR Interaction Toolkit.");
                return null;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            rig.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            // Posición fija: se desactiva todo desplazamiento (mover, teletransporte, escalar, girar)
            foreach (var t in rig.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Locomotion" || t.name.Contains("Teleport"))
                    t.gameObject.SetActive(false);
            }

            var cam = rig.GetComponentInChildren<Camera>(true);
            if (cam)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Hex("#CFE8E6");
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 50f;
            }
            return rig;
        }

        static void Sala()
        {
            var sala = new GameObject("Sala").transform;
            var piso = Mat("Piso", Hex("#B98F6A"));
            var alfombra = Mat("Alfombra", Hex("#2E7D7A"));
            var muro = Mat("Muro", Hex("#D3E9E5"));
            var fondo = Mat("MuroFondo", Hex("#DDEFEC"));
            var techo = Mat("Techo", Hex("#EEF5F3"));

            // 6 m de ancho, 6 m de fondo, 3.2 m de alto; la persona queda a 1.5 m de la pared trasera
            Caja("Piso", sala, new Vector3(0, -0.05f, 1.5f), new Vector3(6, 0.1f, 6), piso);
            Caja("Alfombra", sala, new Vector3(0, 0.002f, 2.05f), new Vector3(3.2f, 0.004f, 1.6f), alfombra);
            Caja("Techo", sala, new Vector3(0, 3.25f, 1.5f), new Vector3(6, 0.1f, 6), techo);
            Caja("Muro fondo", sala, new Vector3(0, 1.6f, 4.5f), new Vector3(6, 3.2f, 0.1f), fondo);
            Caja("Muro izquierdo", sala, new Vector3(-3, 1.6f, 1.5f), new Vector3(0.1f, 3.2f, 6), muro);
            Caja("Muro derecho", sala, new Vector3(3, 1.6f, 1.5f), new Vector3(0.1f, 3.2f, 6), muro);
            Caja("Muro trasero", sala, new Vector3(0, 1.6f, -1.5f), new Vector3(6, 3.2f, 0.1f), muro);
            Caja("Zoclo", sala, new Vector3(0, 0.06f, 4.43f), new Vector3(6, 0.12f, 0.04f), alfombra);

            // Mural de Xochimilco: la misma imagen que dibuja la versión web
            var texMural = AssetDatabase.LoadAssetAtPath<Texture2D>(Raiz + "/Texturas/mural.png");
            if (texMural)
            {
                var m = Mat("Mural", Color.white);
                m.mainTexture = texMural;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", texMural);
                var mural = GameObject.CreatePrimitive(PrimitiveType.Quad);
                mural.name = "Mural Xochimilco";
                Object.DestroyImmediate(mural.GetComponent<Collider>());
                mural.transform.SetParent(sala);
                mural.transform.SetPositionAndRotation(new Vector3(0, 1.75f, 4.44f), Quaternion.identity);
                mural.transform.localScale = new Vector3(5f, 1.7f, 1);
                mural.GetComponent<Renderer>().sharedMaterial = m;
            }
            Texto("Título", sala, "MICROMUSEO DEL AJOLOTE", new Vector3(0, 2.86f, 4.43f), Quaternion.identity,
                  new Vector2(4.5f, 0.4f), 0.2f, Hex("#10302F"), TextAlignmentOptions.Center, FontStyles.Bold);
        }

        static Pieza CrearPieza(DefPieza d, int numero, Transform padre)
        {
            var raiz = new GameObject($"Pieza {numero} · {d.id}").transform;
            raiz.SetParent(padre);
            raiz.position = d.posicion;
            // la pieza "mira" en la misma dirección que la persona, así sus textos se leen de frente
            raiz.rotation = Quaternion.LookRotation(new Vector3(d.posicion.x, 0, d.posicion.z));

            var pieza = raiz.gameObject.AddComponent<Pieza>();
            pieza.id = d.id;

            Cilindro("Pedestal", raiz, new Vector3(0, 0.45f, 0), 0.3f, 0.9f, Mat("Pedestal", Hex("#F4F1EA")));
            Cilindro("Base", raiz, new Vector3(0, 0.03f, 0), 0.34f, 0.06f, Mat("Peana", Hex("#2B2D42")));

            // Aro indicador: gris; se ilumina al apuntar y toma el color de la pieza al visitarla
            var aro = Cilindro("Aro", raiz, new Vector3(0, 0.905f, 0), 0.315f, 0.012f, Mat("Aro " + d.id, Hex("#9AA5A8")));
            pieza.aro = aro.GetComponent<Renderer>();

            // Placa al frente del pedestal
            var placa = new GameObject("Placa").transform;
            placa.SetParent(raiz, false);
            placa.localPosition = new Vector3(0, 0.62f, -0.31f);
            pieza.placaFondo = Caja("Fondo", placa, Vector3.zero, new Vector3(0.52f, 0.1f, 0.01f), Mat("Placa " + d.id, Hex("#10302F")), local: true).GetComponent<Renderer>();
            pieza.placa = Texto("Texto", placa, $"{numero} · {d.id}", new Vector3(0, 0, -0.008f), Quaternion.identity,
                                new Vector2(0.5f, 0.09f), 0.045f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, local: true);

            // Modelo importado sobre un soporte que gira
            pieza.soporte = new GameObject("Soporte").transform;
            pieza.soporte.SetParent(raiz, false);
            pieza.soporte.localPosition = new Vector3(0, 0.91f, 0);
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{Raiz}/Modelos/{d.modelo}.fbx");
            var modelo = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            modelo.name = "Modelo " + d.id;
            modelo.transform.SetParent(pieza.soporte, false);
            modelo.transform.localPosition = Vector3.zero;
            modelo.transform.localRotation = Quaternion.Euler(0, d.giro, 0);
            modelo.transform.localScale = Vector3.one * d.escala;
            pieza.modelo = modelo.transform;
            ApoyarSobreSoporte(modelo.transform);

            // Sonido espacial: sale del propio modelo
            var fuenteAudio = modelo.AddComponent<AudioSource>();
            fuenteAudio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Raiz}/Audio/{d.id}.ogg");
            fuenteAudio.playOnAwake = false;
            fuenteAudio.spatialBlend = 1f;
            fuenteAudio.rolloffMode = AudioRolloffMode.Logarithmic;
            fuenteAudio.minDistance = 1.2f;
            fuenteAudio.maxDistance = 15f;
            fuenteAudio.volume = 0.9f;
            pieza.sonido = fuenteAudio;

            // Zona de selección amplia e invisible que cubre pedestal y modelo
            var zona = new GameObject("Zona de selección");
            zona.transform.SetParent(raiz, false);
            var capsula = zona.AddComponent<CapsuleCollider>();
            capsula.center = new Vector3(0, 0.88f, 0);
            capsula.radius = 0.4f;
            capsula.height = 1.75f;
            pieza.zona = zona.AddComponent<XRSimpleInteractable>();

            // Ficha de información, oculta hasta seleccionar la pieza
            var ficha = Panel("Ficha", raiz, new Vector3(0, 2.02f, 0), new Vector2(1.2f, 0.62f), d.color, out var acento, local: true);
            pieza.ficha = ficha.gameObject;
            pieza.fichaAcento = acento;
            pieza.fichaTitulo = Texto("Título", ficha, d.id, new Vector3(-0.53f, 0.24f, -0.012f), Quaternion.identity,
                                      new Vector2(1.06f, 0.08f), 0.062f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Bold, local: true, pivote: new Vector2(0, 1));
            pieza.fichaSubtitulo = Texto("Subtítulo", ficha, "", new Vector3(-0.53f, 0.165f, -0.012f), Quaternion.identity,
                                         new Vector2(1.06f, 0.05f), 0.038f, d.color, TextAlignmentOptions.TopLeft, FontStyles.Italic, local: true, pivote: new Vector2(0, 1));
            pieza.fichaTexto = Texto("Texto", ficha, "", new Vector3(-0.53f, 0.11f, -0.012f), Quaternion.identity,
                                     new Vector2(1.06f, 0.38f), 0.042f, Hex("#E3F1EE"), TextAlignmentOptions.TopLeft, FontStyles.Normal, local: true, pivote: new Vector2(0, 1));
            ficha.gameObject.SetActive(false);
            return pieza;
        }

        static void PanelesYBotones(GestorMuseo g)
        {
            // Bienvenida y cierre ocupan el mismo lugar, frente a la persona
            var bienvenida = Panel("Bienvenida", null, new Vector3(0, 1.45f, 1.45f), new Vector2(1.3f, 0.48f), Hex("#F6B3C2"), out _);
            g.bienvenida = bienvenida.gameObject;
            g.bienvenidaTitulo = Texto("Título", bienvenida, "", new Vector3(-0.58f, 0.19f, -0.012f), Quaternion.identity,
                                       new Vector2(1.16f, 0.08f), 0.062f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Bold, local: true, pivote: new Vector2(0, 1));
            g.bienvenidaTexto = Texto("Texto", bienvenida, "", new Vector3(-0.58f, 0.1f, -0.012f), Quaternion.identity,
                                      new Vector2(1.16f, 0.3f), 0.046f, Hex("#E3F1EE"), TextAlignmentOptions.TopLeft, FontStyles.Normal, local: true, pivote: new Vector2(0, 1));
            g.btnComenzar = Boton("Botón comenzar", null, new Vector3(0, 1.12f, 1.44f), Quaternion.identity, new Vector2(0.42f, 0.12f));

            var cierre = Panel("Cierre", null, new Vector3(0, 1.45f, 1.45f), new Vector2(1.3f, 0.5f), Hex("#F2C14E"), out _);
            g.cierre = cierre.gameObject;
            g.cierreTitulo = Texto("Título", cierre, "", new Vector3(-0.58f, 0.2f, -0.012f), Quaternion.identity,
                                   new Vector2(1.16f, 0.08f), 0.062f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Bold, local: true, pivote: new Vector2(0, 1));
            g.cierreTexto = Texto("Texto", cierre, "", new Vector3(-0.58f, 0.11f, -0.012f), Quaternion.identity,
                                  new Vector2(1.16f, 0.3f), 0.046f, Hex("#E3F1EE"), TextAlignmentOptions.TopLeft, FontStyles.Normal, local: true, pivote: new Vector2(0, 1));
            g.btnOtraVez = Boton("Botón volver a empezar", cierre, new Vector3(0, -0.34f, -0.01f), Quaternion.identity, new Vector2(0.5f, 0.12f), local: true);

            // Atril de control: progreso, reinicio y sonido, inclinado hacia la persona
            var atril = new GameObject("Atril de control").transform;
            atril.SetPositionAndRotation(new Vector3(0, 0.72f, 0.9f), Quaternion.Euler(50f, 0, 0));
            atril.localScale = Vector3.one * 0.9f;
            Caja("Tablero", atril, new Vector3(0, 0, 0.02f), new Vector3(0.98f, 0.44f, 0.03f), Mat("Tablero", Hex("#2B2D42")), local: true);
            Caja("Pantalla", atril, new Vector3(0, 0.1f, 0.002f), new Vector3(0.92f, 0.2f, 0.004f), Mat("Panel", Hex("#10302F")), local: true);
            g.progresoTitulo = Texto("Progreso", atril, "", new Vector3(0, 0.14f, -0.004f), Quaternion.identity,
                                     new Vector2(0.9f, 0.07f), 0.046f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, local: true);
            g.progresoPuntos = Texto("Puntos", atril, "", new Vector3(0, 0.06f, -0.004f), Quaternion.identity,
                                     new Vector2(0.9f, 0.06f), 0.04f, Hex("#F6B3C2"), TextAlignmentOptions.Center, FontStyles.Normal, local: true);
            g.btnReiniciar = Boton("Botón reiniciar", atril, new Vector3(-0.22f, -0.1f, -0.01f), Quaternion.identity, new Vector2(0.38f, 0.11f), local: true);
            g.btnSonido = Boton("Botón sonido", atril, new Vector3(0.22f, -0.1f, -0.01f), Quaternion.identity, new Vector2(0.38f, 0.11f), local: true);
            Cilindro("Poste del atril", null, new Vector3(0, 0.31f, 0.93f), 0.04f, 0.62f, Mat("Tablero", Hex("#2B2D42")));

            cierre.gameObject.SetActive(false);
        }

        static void Audio(GestorMuseo g)
        {
            AudioSource Fuente(string nombre, string clip, float volumen, bool bucle)
            {
                var a = new GameObject(nombre).AddComponent<AudioSource>();
                a.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Raiz}/Audio/{clip}.ogg");
                a.loop = bucle;
                a.playOnAwake = false;
                a.spatialBlend = 0f;
                a.volume = volumen;
                return a;
            }
            g.ambiente = Fuente("Ambiente sonoro", "ambiente", 0.35f, true);
            g.sfxCierre = Fuente("Sonido de cierre", "cierre", 0.7f, false);
            g.sfxClic = Fuente("Sonido de clic", "clic", 0.5f, false);
        }

        // --------------------------------------------------------------- utilidades

        static Transform Panel(string nombre, Transform padre, Vector3 pos, Vector2 tam, Color acento, out Renderer rAcento, bool local = false)
        {
            var p = new GameObject(nombre).transform;
            if (padre) p.SetParent(padre, false);
            if (local) p.localPosition = pos; else p.position = pos;
            Caja("Fondo", p, Vector3.zero, new Vector3(tam.x, tam.y, 0.01f), Mat("Panel", Hex("#10302F")), local: true);
            rAcento = Caja("Acento", p, new Vector3(-tam.x / 2 + 0.008f, 0, -0.006f), new Vector3(0.014f, tam.y - 0.04f, 0.002f),
                           Mat("Acento " + ColorUtility.ToHtmlStringRGB(acento), acento), local: true).GetComponent<Renderer>();
            return p;
        }

        static BotonVR Boton(string nombre, Transform padre, Vector3 pos, Quaternion rot, Vector2 tam, bool local = false)
        {
            var b = Caja(nombre, padre, pos, new Vector3(tam.x, tam.y, 0.02f), Mat("Botón", Hex("#F6B3C2")), local);
            b.transform.localRotation = rot;
            b.AddComponent<XRSimpleInteractable>();
            var boton = b.AddComponent<BotonVR>();
            boton.fondo = b.GetComponent<Renderer>();
            // el texto es hijo de un objeto escalado: se compensa la escala para no deformarlo
            var t = Texto("Etiqueta", b.transform, "Botón", new Vector3(0, 0, -0.6f), Quaternion.identity,
                          new Vector2(tam.x, tam.y), tam.y * 0.42f, Hex("#10302F"), TextAlignmentOptions.Center, FontStyles.Bold, local: true);
            t.transform.parent.localScale = new Vector3(1f / tam.x, 1f / tam.y, 1f / 0.02f);
            boton.etiqueta = t;
            return boton;
        }

        static TextMeshPro Texto(string nombre, Transform padre, string texto, Vector3 pos, Quaternion rot, Vector2 tam,
                                 float alturaLetra, Color color, TextAlignmentOptions alineacion, FontStyles estilo,
                                 bool local = false, Vector2? pivote = null)
        {
            // El TextMeshPro va dentro de un contenedor: la posición la lleva el contenedor
            // (el RectTransform del texto, sin un Canvas padre, no conserva su posición X/Y)
            var contenedor = new GameObject(nombre).transform;
            if (padre) contenedor.SetParent(padre, false);
            if (local) { contenedor.localPosition = pos; contenedor.localRotation = rot; }
            else contenedor.SetPositionAndRotation(pos, rot);
            var go = new GameObject("TMP");
            go.transform.SetParent(contenedor, false);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = fuente;
            tmp.text = texto;
            // En TextMeshPro 3D, fontSize 10 ≈ 1 m de altura de línea
            tmp.fontSize = alturaLetra * 10f;
            tmp.color = color;
            tmp.alignment = alineacion;
            tmp.fontStyle = estilo;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.rectTransform.pivot = pivote ?? new Vector2(0.5f, 0.5f);
            tmp.rectTransform.sizeDelta = tam;
            tmp.rectTransform.anchoredPosition3D = Vector3.zero;
            return tmp;
        }

        static GameObject Caja(string nombre, Transform padre, Vector3 pos, Vector3 escala, Material m, bool local = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nombre;
            if (padre) go.transform.SetParent(padre, false);
            if (local) go.transform.localPosition = pos; else go.transform.position = pos;
            go.transform.localScale = escala;
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        static GameObject Cilindro(string nombre, Transform padre, Vector3 pos, float radio, float alto, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = nombre;
            if (padre) go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(radio * 2, alto / 2, radio * 2);
            go.GetComponent<Renderer>().sharedMaterial = m;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Baja o sube el modelo para que su parte inferior toque el soporte.</summary>
        static void ApoyarSobreSoporte(Transform modelo)
        {
            var rs = modelo.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            var soporte = modelo.parent.position;
            modelo.position += new Vector3(soporte.x - b.center.x, soporte.y - b.min.y, soporte.z - b.center.z);
            Debug.Log($"[Micromuseo] {modelo.name}: tamaño {b.size:F2} m");
        }

        static Material Mat(string nombre, Color color)
        {
            var ruta = $"{RutaMateriales}/{nombre}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                bool urp = GraphicsSettings.currentRenderPipeline != null;
                m = new Material(Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard"));
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.25f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.magenta;
    }
}
