using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.XR.ARSubsystems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using TrackedPoseDriver = UnityEngine.InputSystem.XR.TrackedPoseDriver;

// Fase 2 de UNPA Arena: arma la galería en AR con menú y botones de animación.
//
// Tools > UNPA Arena > 3 - Crear galería AR (fase 2)
//   - Una ficha por personaje en Juego/Datos/Personajes (nombre, descripción, botones).
//     Si ya existe, respeta lo que hayas editado y solo agrega animaciones nuevas.
//   - El catálogo Juego/Datos/Catalogo y la biblioteca de marcadores Juego/Datos/Marcadores
//     (con las imágenes de Juego/Marcadores: Persona.png, Persona2.png, Heroe.png...).
//   - La escena Juego/Escenas/Galeria_AR con AR Foundation, y la pone primera en Build Settings.
//   - Agrega "AR Background Renderer Feature" a URP (sin eso la cámara sale negra en el teléfono).
//
// Antes hay que correr el menú 1 (que crea los prefabs de los personajes).
namespace Juego.Editor
{
    internal static class ConstruirFase2
    {
        private static string Raiz, Generado, Datos;

        // Texto de los botones y orden en que aparecen. Lo que no esté aquí va al final con su nombre.
        private static readonly (string estado, string etiqueta)[] Etiquetas =
        {
            ("Saludo", "Saludar"),
            ("Baile", "Bailar"),
            ("Golpe", "Golpe"),
            ("GolpeFuerte", "Golpe fuerte"),
            ("Patada", "Patada"),
            ("Bloqueo", "Bloquear"),
            ("RecibirGolpe", "Recibir golpe"),
            ("Caer", "Caer"),
            ("Levantarse", "Levantarse"),
            ("Victoria", "Victoria"),
            ("PeleaIdle", "En guardia"),
            ("Caminar", "Caminar"),
            ("Correr", "Correr"),
            ("Idle", "Reposo"),
            ("Especial_Attack", "Ataque con sables"),
            ("Especial_Jump", "Salto"),
            ("Especial_Death", "Derrotado"),
            ("Especial_Run", "Correr (sables)"),
            ("Especial_Walk", "Caminar (sables)"),
            ("Especial_Idle", "Reposo (sables)"),
        };

        private static readonly Dictionary<string, (string descripcion, Color color)> Fichas =
            new Dictionary<string, (string, Color)>
        {
            ["Persona"] = ("Estudiante de la UNPA. Rápido y ágil.", new Color(0.20f, 0.42f, 0.85f)),
            ["Persona2"] = ("Corredor incansable: KEEP RUNNING.", new Color(0.13f, 0.58f, 0.54f)),
            ["Heroe"] = ("Domina los sables de energía.", new Color(0.82f, 0.36f, 0.18f)),
            ["Persona3"] = ("Estudiante de la UNPA, siempre con su mochila.", new Color(0.55f, 0.30f, 0.42f)),
        };

        [MenuItem("Tools/UNPA Arena/3 - Crear galería AR (fase 2)")]
        private static void Construir()
        {
            try
            {
                BuscarRaiz();
                List<GameObject> prefabs = BuscarPrefabs();
                if (prefabs.Count == 0)
                    throw new InvalidOperationException("No hay prefabs en " + Generado + "/Prefabs. Corre antes el menú 1.");

                AsegurarCarpeta(Datos + "/Personajes");
                AsegurarCarpeta(Generado + "/AR");
                AsegurarCarpeta(Raiz + "/Escenas");

                CatalogoPersonajes catalogo = CrearCatalogo(prefabs);
                XRReferenceImageLibrary marcadores = CrearMarcadores(catalogo);
                Material plano = CrearMaterial("PlanoAR", 0, new Color(1f, 1f, 1f, 0.55f));
                Material indicador = CrearMaterial("Indicador", 1, new Color(1f, 1f, 1f, 0.9f));
                Material sombra = CrearMaterial("Sombra", 2, new Color(0f, 0f, 0f, 0.45f));
                GameObject prefabPlano = CrearPrefabPlano(plano);
                AssetDatabase.SaveAssets();

                AgregarFondoAR();

                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    Debug.LogWarning("UNPA Arena: cancelado. Guarda o descarta los cambios de la escena abierta y vuelve a intentar.");
                    return;
                }
                string escena = CrearEscena(catalogo, marcadores, prefabPlano, indicador, sombra);
                PonerEnBuild(escena);

                Debug.Log("UNPA Arena: galería AR lista en " + escena + " con " + catalogo.personajes.Count +
                    " personajes y " + (marcadores != null ? marcadores.count : 0) + " marcadores. " +
                    "Ajusta textos y botones en " + Datos + "/Personajes.");
            }
            catch (Exception error)
            {
                Debug.LogError("UNPA Arena: no se pudo terminar. " + error);
            }
        }

        // ------------------------------------------------------------------ rutas
        private static void BuscarRaiz()
        {
            // Este archivo está en <Raiz>/Editor/ConstruirFase2.cs
            string guid = AssetDatabase.FindAssets("ConstruirFase2 t:MonoScript").FirstOrDefault();
            if (guid == null)
                throw new InvalidOperationException("No encuentro ConstruirFase2.cs");
            string script = AssetDatabase.GUIDToAssetPath(guid);
            Raiz = Path.GetDirectoryName(Path.GetDirectoryName(script)).Replace('\\', '/');
            Generado = Raiz + "/Generado";
            Datos = Raiz + "/Datos";
        }

        private static void AsegurarCarpeta(string ruta)
        {
            if (AssetDatabase.IsValidFolder(ruta))
                return;
            string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
            AsegurarCarpeta(padre);
            AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
        }

        private static List<GameObject> BuscarPrefabs()
        {
            string carpeta = Generado + "/Prefabs";
            if (!AssetDatabase.IsValidFolder(carpeta))
                return new List<GameObject>();
            return AssetDatabase.FindAssets("t:Prefab", new[] { carpeta })
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(g => g != null && g.GetComponentInChildren<Animator>() != null)
                .OrderBy(g => g.name)
                .ToList();
        }

        // ------------------------------------------------------------------ fichas y catálogo
        private static CatalogoPersonajes CrearCatalogo(List<GameObject> prefabs)
        {
            string rutaCat = Datos + "/Catalogo.asset";
            var catalogo = AssetDatabase.LoadAssetAtPath<CatalogoPersonajes>(rutaCat);
            if (catalogo == null)
            {
                catalogo = ScriptableObject.CreateInstance<CatalogoPersonajes>();
                AssetDatabase.CreateAsset(catalogo, rutaCat);
            }
            catalogo.personajes.RemoveAll(d => d == null);

            foreach (GameObject prefab in prefabs)
            {
                DatosPersonaje d = CrearFicha(prefab);
                if (!catalogo.personajes.Contains(d))
                    catalogo.personajes.Add(d);
            }
            EditorUtility.SetDirty(catalogo);
            return catalogo;
        }

        private static DatosPersonaje CrearFicha(GameObject prefab)
        {
            string ruta = Datos + "/Personajes/" + prefab.name + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<DatosPersonaje>(ruta);
            if (d == null)
            {
                d = ScriptableObject.CreateInstance<DatosPersonaje>();
                d.nombre = prefab.name;
                d.nombreMarcador = prefab.name;
                if (Fichas.TryGetValue(prefab.name, out var ficha))
                {
                    d.descripcion = ficha.descripcion;
                    d.color = ficha.color;
                }
                else
                {
                    d.descripcion = "Personaje de UNPA Arena.";
                }
                AssetDatabase.CreateAsset(d, ruta);
            }
            if (string.IsNullOrEmpty(d.nombre)) d.nombre = prefab.name;
            if (string.IsNullOrEmpty(d.nombreMarcador)) d.nombreMarcador = prefab.name;
            d.prefab = prefab;
            d.alturaModelo = MedirAltura(prefab);

            // Botones: los estados que existen en su Animator
            var ac = prefab.GetComponentInChildren<Animator>().runtimeAnimatorController as AnimatorController;
            List<string> estados = ac != null
                ? ac.layers[0].stateMachine.states.Select(s => s.state.name).ToList()
                : new List<string>();
            d.animaciones.RemoveAll(a => a == null || !estados.Contains(a.estado));
            foreach (string e in Ordenar(estados))
            {
                if (d.animaciones.Any(a => a.estado == e))
                    continue;
                string etiqueta = Etiquetas.FirstOrDefault(x => x.estado == e).etiqueta ?? e.Replace("Especial_", "");
                d.animaciones.Add(new DatosPersonaje.Animacion { estado = e, etiqueta = etiqueta });
            }
            EditorUtility.SetDirty(d);
            return d;
        }

        private static IEnumerable<string> Ordenar(List<string> estados)
        {
            var orden = Etiquetas.Select(x => x.estado).ToList();
            return estados.OrderBy(e => orden.Contains(e) ? orden.IndexOf(e) : 1000).ThenBy(e => e);
        }

        // Alto del cuerpo en metros (la malla más grande; así los sables no cuentan)
        private static float MedirAltura(GameObject prefab)
        {
            GameObject tmp = UnityEngine.Object.Instantiate(prefab);
            try
            {
                tmp.transform.position = Vector3.zero;
                Renderer cuerpo = tmp.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Where(r => r.sharedMesh != null)
                    .OrderByDescending(r => r.sharedMesh.vertexCount)
                    .FirstOrDefault();
                if (cuerpo == null)
                    cuerpo = tmp.GetComponentsInChildren<Renderer>(true).OrderByDescending(r => r.bounds.size.y).FirstOrDefault();
                float alto = cuerpo != null ? cuerpo.bounds.max.y : 0f;
                return alto > 0.3f ? (float)Math.Round(alto, 3) : 1.8f;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tmp);
            }
        }

        // ------------------------------------------------------------------ marcadores
        private static XRReferenceImageLibrary CrearMarcadores(CatalogoPersonajes catalogo)
        {
            string carpeta = Raiz + "/Marcadores";
            if (!AssetDatabase.IsValidFolder(carpeta))
            {
                Debug.LogWarning("UNPA Arena: no existe " + carpeta + ". El modo tarjetas no tendrá marcadores.");
                return null;
            }
            List<Texture2D> imagenes = AssetDatabase.FindAssets("t:Texture2D", new[] { carpeta })
                .Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(t => t != null)
                .OrderBy(t => t.name)
                .ToList();

            string ruta = Datos + "/Marcadores.asset";
            var lib = AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>(ruta);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<XRReferenceImageLibrary>();
                AssetDatabase.CreateAsset(lib, ruta);
            }
            for (int i = lib.count - 1; i >= 0; i--)
                lib.RemoveAt(i);

            foreach (Texture2D tex in imagenes)
            {
                lib.Add();
                int i = lib.count - 1;
                lib.SetName(i, tex.name);
                lib.SetTexture(i, tex, false);
                lib.SetSpecifySize(i, true);
                float ancho = catalogo.anchoTarjetaImpresa;
                lib.SetSize(i, new Vector2(ancho, ancho * tex.height / Mathf.Max(1f, tex.width)));

                if (!catalogo.personajes.Any(d => d.nombreMarcador == tex.name))
                    Debug.LogWarning("UNPA Arena: el marcador \"" + tex.name + "\" no coincide con ningún personaje. " +
                        "Renombra la imagen igual que el personaje (por ejemplo Heroe.png).");
            }
            EditorUtility.SetDirty(lib);
            return lib;
        }

        // ------------------------------------------------------------------ materiales y plano
        private static Material CrearMaterial(string nombre, int forma, Color color)
        {
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(Raiz + "/Shaders/MarcaSuelo.shader");
            if (shader == null)
                throw new InvalidOperationException("Falta " + Raiz + "/Shaders/MarcaSuelo.shader");
            string ruta = Generado + "/AR/" + nombre + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = shader;
            mat.SetFloat("_Forma", forma);
            mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject CrearPrefabPlano(Material mat)
        {
            var go = new GameObject("PlanoAR");
            try
            {
                go.AddComponent<ARPlane>();
                go.AddComponent<MeshFilter>();
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                go.AddComponent<ARPlaneMeshVisualizer>();
                return PrefabUtility.SaveAsPrefabAsset(go, Generado + "/AR/PlanoAR.prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        // Sin "AR Background Renderer Feature" en URP, el teléfono muestra negro en vez de la cámara
        private static void AgregarFondoAR()
        {
            Type tipo = TypeCache.GetTypesDerivedFrom<ScriptableRendererFeature>()
                .FirstOrDefault(t => t.Name == "ARBackgroundRendererFeature");
            if (tipo == null)
            {
                Debug.LogWarning("UNPA Arena: no encontré ARBackgroundRendererFeature. Agrégalo a mano al Renderer de URP.");
                return;
            }
            foreach (string guid in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets" }))
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                var data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(ruta);
                if (data == null || data.rendererFeatures.Any(f => f != null && f.GetType() == tipo))
                    continue;

                var feature = (ScriptableRendererFeature)ScriptableObject.CreateInstance(tipo);
                feature.name = "ARBackgroundRendererFeature";
                AssetDatabase.AddObjectToAsset(feature, data);
                AssetDatabase.SaveAssets();
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long id);

                var so = new SerializedObject(data);
                SerializedProperty lista = so.FindProperty("m_RendererFeatures");
                SerializedProperty mapa = so.FindProperty("m_RendererFeatureMap");
                lista.arraySize++;
                lista.GetArrayElementAtIndex(lista.arraySize - 1).objectReferenceValue = feature;
                mapa.arraySize++;
                mapa.GetArrayElementAtIndex(mapa.arraySize - 1).longValue = id;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(data);
                Debug.Log("UNPA Arena: agregué AR Background Renderer Feature a " + ruta);
            }
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ escena
        private static string CrearEscena(CatalogoPersonajes catalogo, XRReferenceImageLibrary marcadores,
            GameObject prefabPlano, Material indicador, Material sombra)
        {
            Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Sesión de AR
            var sesion = new GameObject("AR Session");
            sesion.AddComponent<ARSession>();
            sesion.AddComponent<ARInputManager>();

            // XR Origin con la cámara del teléfono
            var origen = new GameObject("XR Origin (AR)");
            var xr = origen.AddComponent<XROrigin>();
            var desfase = new GameObject("Camera Offset");
            desfase.transform.SetParent(origen.transform, false);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(desfase.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.13f, 0.15f, 0.20f);   // solo se ve en la PC; en el teléfono va la cámara
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 30f;
            camGo.AddComponent<ARCameraManager>();
            camGo.AddComponent<ARCameraBackground>();
            var pose = camGo.AddComponent<TrackedPoseDriver>();
            pose.positionInput = new InputActionProperty(new InputAction("Posicion", binding: "<HandheldARInputDevice>/devicePosition", expectedControlType: "Vector3"));
            pose.rotationInput = new InputActionProperty(new InputAction("Rotacion", binding: "<HandheldARInputDevice>/deviceRotation", expectedControlType: "Quaternion"));
            xr.Camera = cam;
            xr.CameraFloorOffsetObject = desfase;
            xr.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.NotSpecified;

            origen.AddComponent<ARRaycastManager>();
            var planos = origen.AddComponent<ARPlaneManager>();
            planos.planePrefab = prefabPlano;
            planos.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            planos.enabled = false;   // lo prende el juego en modo piso
            var imagenes = origen.AddComponent<ARTrackedImageManager>();
            imagenes.referenceLibrary = marcadores;
            imagenes.requestedMaxNumberOfMovingImages = 4;
            imagenes.enabled = false; // lo prende el juego en modo tarjetas

            // Botones de la interfaz
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            // Sin AssignDefaultActions aquí: crea acciones temporales que no se guardan en la escena.
            // ControladorJuego las asigna al dar Play si hacen falta.
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif

            // El juego
            var juego = new GameObject("Juego");
            var piso = juego.AddComponent<ColocadorPiso>();
            piso.raycaster = origen.GetComponent<ARRaycastManager>();
            piso.planos = planos;
            piso.camara = cam;
            piso.materialIndicador = indicador;
            piso.materialSombra = sombra;
            piso.catalogo = catalogo;
            var tarjetas = juego.AddComponent<SeguidorTarjetas>();
            tarjetas.imagenes = imagenes;
            tarjetas.camara = cam;
            tarjetas.catalogo = catalogo;
            var control = juego.AddComponent<ControladorJuego>();
            control.catalogo = catalogo;
            control.piso = piso;
            control.tarjetas = tarjetas;
            control.spriteRedondeado = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            string ruta = Raiz + "/Escenas/Galeria_AR.unity";
            EditorSceneManager.SaveScene(escena, ruta);
            return ruta;
        }

        private static void PonerEnBuild(string ruta)
        {
            // La galería va primero; las demás escenas se quedan en la lista pero apagadas
            var lista = EditorBuildSettings.scenes
                .Where(s => s.path != ruta)
                .Select(s => new EditorBuildSettingsScene(s.path, false))
                .ToList();
            lista.Insert(0, new EditorBuildSettingsScene(ruta, true));
            EditorBuildSettings.scenes = lista.ToArray();
        }
    }
}
