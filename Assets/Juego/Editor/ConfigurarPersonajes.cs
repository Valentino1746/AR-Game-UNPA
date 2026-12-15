using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Fase 1 de UNPA Arena: deja listos los personajes con todas sus animaciones.
//
//   Juego/Personajes/<Nombre>/<Nombre>.fbx   un personaje (riggeado en Mixamo o Humanoid)
//   Juego/Animaciones/Mixamo/<Accion>.fbx    animaciones compartidas por TODOS los personajes
//
// Tools > UNPA Arena > 1 - Configurar personajes y animaciones
//   - Pone cada FBX como Humanoid.
//   - Nombra cada animación como su archivo (Golpe.fbx -> "Golpe") y marca las de bucle.
//   - Crea en Juego/Generado: materiales con luz incluida, un Animator por personaje y su prefab.
// Tools > UNPA Arena > 2 - Crear escena de prueba
//   - Escena con todos los personajes y botones para reproducir cada animación.
namespace Juego.Editor
{
    internal static class ConfigurarPersonajes
    {
        private static string Raiz;
        private static string Generado;

        // Animaciones compartidas que se repiten en bucle (nombre del archivo, sin .fbx)
        private static readonly string[] EnBucle = { "Idle", "PeleaIdle", "Caminar", "Correr", "Baile" };

        // Animaciones que NO regresan solas al reposo (el personaje se queda en el piso)
        private static readonly string[] SeQuedan = { "Caer", "Especial_Death" };

        // Animaciones propias de un FBX que van en bucle (por ejemplo las del héroe)
        private static readonly string[] PropiasEnBucle = { "Idle", "Walk", "Run" };

        // Personajes cuyo FBX necesita convertir ejes al importar (el héroe se exportó así)
        private static readonly string[] ConvertirEjes = { "Heroe" };

        // Colores por personaje y material. Si un material no aparece aquí,
        // se copian el color y la textura que trae el FBX.
        private struct Tono
        {
            public Color color;
            public float brillo;
            public Tono(float r, float g, float b, float brillo = 0f)
            {
                color = new Color(r, g, b);
                this.brillo = brillo;
            }
            public Tono(string hex, float brillo = 0f)
            {
                ColorUtility.TryParseHtmlString(hex, out Color leido);
                color = leido;
                this.brillo = brillo;
            }
        }

        private static readonly Dictionary<string, Dictionary<string, Tono>> Colores =
            new Dictionary<string, Dictionary<string, Tono>>
        {
            ["Persona"] = new Dictionary<string, Tono>
            {
                ["MAT_Piel"] = new Tono(0.67f, 0.50f, 0.38f),
                ["MAT_Playera"] = new Tono(0.42f, 0.44f, 0.48f),
                ["MAT_Pantalon"] = new Tono(0.30f, 0.42f, 0.63f),
                ["MAT_Tenis"] = new Tono(0.94f, 0.94f, 0.94f),
                ["MAT_Suela"] = new Tono(0.76f, 0.76f, 0.76f),
                ["MAT_Cabello"] = new Tono(0.08f, 0.08f, 0.09f),
                ["MAT_Ojos"] = new Tono(0.10f, 0.08f, 0.07f),
                ["MAT_Labios"] = new Tono(0.64f, 0.45f, 0.38f),
            },
            ["Persona2"] = new Dictionary<string, Tono>
            {
                ["MAT_Piel"] = new Tono(0.80f, 0.61f, 0.50f),
                ["MAT_Playera"] = new Tono(0.33f, 0.36f, 0.46f),
                ["MAT_Pantalon"] = new Tono(0.10f, 0.10f, 0.11f),
                ["MAT_Cordon"] = new Tono(0.30f, 0.30f, 0.32f),
                ["MAT_Crocs"] = new Tono(0.13f, 0.13f, 0.14f),
                ["MAT_Suela"] = new Tono(0.47f, 0.43f, 0.39f),
                ["MAT_Cabello"] = new Tono(0.05f, 0.045f, 0.045f),
                ["MAT_Lentes"] = new Tono(0.03f, 0.03f, 0.035f),
                ["MAT_Ojos"] = new Tono(0.14f, 0.09f, 0.06f),
                ["MAT_Blanco"] = new Tono(0.93f, 0.91f, 0.88f),
                ["MAT_Labios"] = new Tono(0.72f, 0.49f, 0.43f),
                ["MAT_Amarillo"] = new Tono(0.90f, 0.83f, 0.18f),
                ["MAT_Turquesa"] = new Tono(0.22f, 0.72f, 0.68f),
                ["MAT_Rosa"] = new Tono(0.88f, 0.42f, 0.62f),
            },
            ["Persona3"] = new Dictionary<string, Tono>
            {
                ["MAT_Piel"] = new Tono(0.70f, 0.50f, 0.38f),
                ["MAT_Cabello"] = new Tono(0.045f, 0.040f, 0.040f),
                ["MAT_Ojos"] = new Tono(0.16f, 0.10f, 0.06f),
                ["MAT_Blanco"] = new Tono(0.93f, 0.91f, 0.88f),
                ["MAT_Labios"] = new Tono(0.60f, 0.39f, 0.33f),
                ["MAT_Playera"] = new Tono(0.90f, 0.89f, 0.86f),
                ["MAT_Botones"] = new Tono(0.74f, 0.73f, 0.70f),
                ["MAT_Escudo"] = new Tono(0.12f, 0.12f, 0.13f),
                ["MAT_Pantalon"] = new Tono(0.19f, 0.31f, 0.55f),
                ["MAT_PantalonOscuro"] = new Tono(0.13f, 0.22f, 0.41f),
                ["MAT_Tenis"] = new Tono(0.07f, 0.07f, 0.08f),
                ["MAT_Suela"] = new Tono(0.92f, 0.92f, 0.91f),
                ["MAT_Mochila"] = new Tono(0.40f, 0.26f, 0.30f),
                ["MAT_MochilaGris"] = new Tono(0.45f, 0.44f, 0.47f),
                ["MAT_MochilaMorado"] = new Tono(0.37f, 0.33f, 0.57f),
            },
            ["Heroe"] = new Dictionary<string, Tono>
            {
                ["Skin"] = new Tono("#D9A07A"),
                ["Stubble"] = new Tono("#BF8F72"),
                ["Hair"] = new Tono("#1B1613"),
                ["Shirt"] = new Tono("#FFFFFF"),        // usa la textura de rayas del FBX
                ["ShirtTrim"] = new Tono("#1E2A4A"),
                ["Pants"] = new Tono("#1D2643"),
                ["Shoes"] = new Tono("#2A2C31"),
                ["Sole"] = new Tono("#A39E98"),
                ["Watch"] = new Tono("#17181A"),
                ["WatchFace"] = new Tono("#3A3F47"),
                ["Glasses"] = new Tono("#101010"),
                ["EyeWhite"] = new Tono("#F4F0EA"),
                ["Iris"] = new Tono("#3B2416"),
                ["Mouth"] = new Tono("#8C4A3E"),
                ["Brow"] = new Tono("#1B1613"),
                ["HiltMetal"] = new Tono("#A3A7AD"),
                ["HiltDark"] = new Tono("#202224"),
                ["Blade"] = new Tono("#8CFF96", 1f),   // sable verde brillante
            },
        };

        private class Personaje
        {
            public string nombre;
            public string rutaFbx;
            public GameObject modelo;
            public Avatar avatar;
            public List<AnimationClip> propias = new List<AnimationClip>();
        }

        // ------------------------------------------------------------------ menú 1
        [MenuItem("Tools/UNPA Arena/1 - Configurar personajes y animaciones")]
        private static void Configurar()
        {
            try
            {
                BuscarRaiz();
                AsegurarCarpeta(Generado);
                AsegurarCarpeta(Generado + "/Materiales");
                AsegurarCarpeta(Generado + "/Animator");
                AsegurarCarpeta(Generado + "/Prefabs");

                Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(Raiz + "/Shaders/ColorLuz.shader");
                if (shader == null)
                    throw new InvalidOperationException("Falta " + Raiz + "/Shaders/ColorLuz.shader");

                List<AnimationClip> compartidas = ImportarAnimacionesCompartidas();
                List<Personaje> personajes = ImportarPersonajes();
                if (personajes.Count == 0)
                    throw new InvalidOperationException("No hay personajes en " + Raiz + "/Personajes/<Nombre>/<Nombre>.fbx");

                var resumen = new List<string>();
                foreach (Personaje p in personajes)
                {
                    AnimatorController ac = CrearControlador(p, compartidas);
                    CrearPrefab(p, ac, shader);
                    resumen.Add(p.nombre + " (" + (compartidas.Count + p.propias.Count) + " animaciones)");
                }
                AssetDatabase.SaveAssets();

                Debug.Log("UNPA Arena: listo. " + string.Join(", ", resumen) +
                    ". Animaciones compartidas: " + string.Join(", ", compartidas.Select(c => c.name)) +
                    ". Prefabs en " + Generado + "/Prefabs.");
            }
            catch (Exception error)
            {
                Debug.LogError("UNPA Arena: no se pudo terminar. " + error);
            }
        }

        private static void BuscarRaiz()
        {
            // Este archivo está en <Raiz>/Editor/ConfigurarPersonajes.cs
            string guid = AssetDatabase.FindAssets("ConfigurarPersonajes t:MonoScript").FirstOrDefault();
            if (guid == null)
                throw new InvalidOperationException("No encuentro ConfigurarPersonajes.cs");
            string script = AssetDatabase.GUIDToAssetPath(guid);
            Raiz = Path.GetDirectoryName(Path.GetDirectoryName(script)).Replace('\\', '/');
            Generado = Raiz + "/Generado";
        }

        private static void AsegurarCarpeta(string ruta)
        {
            if (AssetDatabase.IsValidFolder(ruta))
                return;
            string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
            AsegurarCarpeta(padre);
            AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
        }

        private static void PonerHumanoid(ModelImporter imp)
        {
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importCameras = false;
            imp.importLights = false;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        }

        private static void FijarRaiz(ModelImporterClipAnimation c, bool bucle)
        {
            c.loopTime = bucle;
            c.loopPose = bucle;
            // Animaciones "en el sitio": el personaje no se desplaza solo, lo mueve el juego
            c.lockRootRotation = true;
            // "Body Orientation": el personaje siempre mira hacia donde mira su cuerpo.
            // Con "Original" algunas animaciones (como las propias del Heroe) salían de espaldas.
            c.keepOriginalOrientation = false;
            c.lockRootHeightY = true;
            c.keepOriginalPositionY = true;
            c.lockRootPositionXZ = true;
            c.keepOriginalPositionXZ = true;
        }

        // ------------------------------------------------------------------ animaciones compartidas
        private static List<AnimationClip> ImportarAnimacionesCompartidas()
        {
            var lista = new List<AnimationClip>();
            string carpeta = Raiz + "/Animaciones/Mixamo";
            if (!AssetDatabase.IsValidFolder(carpeta))
            {
                Debug.LogWarning("UNPA Arena: no existe " + carpeta + ". Solo se usarán las animaciones propias.");
                return lista;
            }

            foreach (string ruta in AssetDatabase.FindAssets("t:Model", new[] { carpeta })
                         .Select(AssetDatabase.GUIDToAssetPath)
                         .Where(r => r.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
                         .OrderBy(r => r))
            {
                string nombre = Path.GetFileNameWithoutExtension(ruta);
                var imp = (ModelImporter)AssetImporter.GetAtPath(ruta);
                PonerHumanoid(imp);
                imp.SaveAndReimport();

                imp = (ModelImporter)AssetImporter.GetAtPath(ruta);
                ModelImporterClipAnimation[] clips = imp.defaultClipAnimations;
                if (clips.Length == 0)
                {
                    Debug.LogWarning("UNPA Arena: " + ruta + " no trae animación.");
                    continue;
                }
                ModelImporterClipAnimation c = clips[0];
                c.name = nombre;
                FijarRaiz(c, EnBucle.Contains(nombre));
                imp.clipAnimations = new[] { c };
                imp.SaveAndReimport();

                AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<AnimationClip>()
                    .FirstOrDefault(a => a.name == nombre);
                if (clip != null)
                    lista.Add(clip);
                else
                    Debug.LogWarning("UNPA Arena: no se pudo leer la animación de " + ruta);
            }
            return lista;
        }

        // ------------------------------------------------------------------ personajes
        private static List<Personaje> ImportarPersonajes()
        {
            var lista = new List<Personaje>();
            string carpeta = Raiz + "/Personajes";
            if (!AssetDatabase.IsValidFolder(carpeta))
                return lista;

            foreach (string sub in AssetDatabase.GetSubFolders(carpeta).OrderBy(s => s))
            {
                string nombre = Path.GetFileName(sub);
                string fbx = AssetDatabase.FindAssets("t:Model", new[] { sub })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .FirstOrDefault(r => r.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase));
                if (fbx == null)
                {
                    Debug.LogWarning("UNPA Arena: la carpeta " + sub + " no tiene FBX todavía; se omite.");
                    continue;
                }

                var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
                PonerHumanoid(imp);
                imp.bakeAxisConversion = ConvertirEjes.Contains(nombre);
                imp.SaveAndReimport();

                // Animaciones que trae el propio FBX (Mixamo agrega una llamada "mixamo.com" que se ignora)
                imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
                var propias = new List<ModelImporterClipAnimation>();
                foreach (ModelImporterClipAnimation c in imp.defaultClipAnimations)
                {
                    string toma = c.takeName ?? "";
                    if (toma.Contains("mixamo.com") || toma.StartsWith("Take 0"))
                        continue;
                    int barra = toma.LastIndexOf('|');
                    string corto = barra >= 0 ? toma.Substring(barra + 1) : toma;
                    c.name = "Especial_" + corto;
                    FijarRaiz(c, PropiasEnBucle.Contains(corto));
                    propias.Add(c);
                }
                imp.importAnimation = propias.Count > 0;
                imp.clipAnimations = propias.ToArray();
                imp.SaveAndReimport();

                UnityEngine.Object[] todo = AssetDatabase.LoadAllAssetsAtPath(fbx);
                var p = new Personaje
                {
                    nombre = nombre,
                    rutaFbx = fbx,
                    modelo = AssetDatabase.LoadAssetAtPath<GameObject>(fbx),
                    avatar = todo.OfType<Avatar>().FirstOrDefault(),
                };
                p.propias = todo.OfType<AnimationClip>()
                    .Where(a => a.name.StartsWith("Especial_"))
                    .OrderBy(a => a.name)
                    .ToList();

                if (p.avatar == null || !p.avatar.isValid || !p.avatar.isHuman)
                    Debug.LogWarning("UNPA Arena: el Avatar de " + nombre + " no es Humanoid válido. " +
                        "Selecciona " + fbx + " > Rig > Configure y revisa los huesos.");
                lista.Add(p);
            }
            return lista;
        }

        // ------------------------------------------------------------------ materiales
        private static Material MaterialPara(string nombre, Material original, Shader shader,
            Dictionary<string, Tono> tonos)
        {
            string ruta = Generado + "/Materiales/" + nombre + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (mat == null)
            {
                mat = new Material(shader) { name = nombre };
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = shader;

            // Color y textura que trae el FBX (los usa si no hay un tono definido)
            Color color = Color.white;
            Texture textura = null;
            if (original != null)
            {
                if (original.HasProperty("_BaseColor")) color = original.GetColor("_BaseColor");
                else if (original.HasProperty("_Color")) color = original.GetColor("_Color");
                if (original.HasProperty("_BaseMap")) textura = original.GetTexture("_BaseMap");
                if (textura == null && original.HasProperty("_MainTex")) textura = original.GetTexture("_MainTex");
            }

            float brillo = 0f;
            string clave = original != null ? original.name : "";
            if (tonos != null && tonos.TryGetValue(clave, out Tono tono))
            {
                color = tono.color;
                brillo = tono.brillo;
            }

            mat.SetColor("_BaseColor", color);
            mat.SetTexture("_BaseMap", textura);
            mat.SetFloat("_BrilloPropio", brillo);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ------------------------------------------------------------------ animator
        private static AnimatorController CrearControlador(Personaje p, List<AnimationClip> compartidas)
        {
            string ruta = Generado + "/Animator/" + p.nombre + ".controller";
            AssetDatabase.DeleteAsset(ruta);   // se rehace limpio cada vez
            AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(ruta);
            AnimatorStateMachine sm = ac.layers[0].stateMachine;

            var estados = new Dictionary<string, AnimatorState>();
            int i = 0;
            foreach (AnimationClip clip in compartidas.Concat(p.propias))
            {
                if (estados.ContainsKey(clip.name))
                    continue;
                AnimatorState st = sm.AddState(clip.name, new Vector3(300f + 260f * (i / 10), 60f * (i % 10), 0f));
                st.motion = clip;
                estados[clip.name] = st;
                i++;
            }
            if (estados.Count == 0)
                return ac;

            // Reposo: el Idle propio del personaje si tiene uno, si no el Idle compartido
            AnimatorState reposo =
                estados.TryGetValue("Especial_Idle", out AnimatorState a) ? a :
                estados.TryGetValue("Idle", out AnimatorState b) ? b :
                estados.Values.First();
            sm.defaultState = reposo;

            // Las animaciones de una sola vez regresan solas al reposo
            foreach (KeyValuePair<string, AnimatorState> par in estados)
            {
                var clip = (AnimationClip)par.Value.motion;
                if (par.Value == reposo || clip.isLooping || SeQuedan.Contains(par.Key))
                    continue;
                AnimatorStateTransition t = par.Value.AddTransition(reposo);
                t.hasExitTime = true;
                t.exitTime = 0.92f;
                t.duration = 0.15f;
            }
            EditorUtility.SetDirty(ac);
            return ac;
        }

        // ------------------------------------------------------------------ prefab
        private static void CrearPrefab(Personaje p, AnimatorController ac, Shader shader)
        {
            Colores.TryGetValue(p.nombre, out Dictionary<string, Tono> tonos);
            var root = new GameObject(p.nombre);
            try
            {
                var obj = UnityEngine.Object.Instantiate(p.modelo, root.transform, false);
                obj.name = "Modelo";

                var hechos = new Dictionary<Material, Material>();
                foreach (Renderer rend in obj.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] mats = rend.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == null)
                            continue;
                        if (!hechos.TryGetValue(mats[i], out Material nuevo))
                        {
                            nuevo = MaterialPara(p.nombre + "_" + mats[i].name, mats[i], shader, tonos);
                            hechos[mats[i]] = nuevo;
                        }
                        mats[i] = nuevo;
                    }
                    rend.sharedMaterials = mats;
                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    rend.receiveShadows = false;
                    if (rend is SkinnedMeshRenderer piel)
                        piel.updateWhenOffscreen = true;   // que no desaparezca al saltar o caer
                }

                if (!obj.TryGetComponent<Animator>(out Animator animator))
                    animator = obj.AddComponent<Animator>();
                animator.avatar = p.avatar;
                animator.runtimeAnimatorController = ac;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                // Tamaño real (metros). En AR se escala al colocarlo.
                if (PrefabUtility.SaveAsPrefabAsset(root, Generado + "/Prefabs/" + p.nombre + ".prefab") == null)
                    throw new InvalidOperationException("No se pudo guardar el prefab de " + p.nombre);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // ------------------------------------------------------------------ menú 2
        [MenuItem("Tools/UNPA Arena/2 - Crear escena de prueba")]
        private static void CrearEscenaPrueba()
        {
            BuscarRaiz();
            string carpetaPrefabs = Generado + "/Prefabs";
            if (!AssetDatabase.IsValidFolder(carpetaPrefabs))
            {
                Debug.LogWarning("UNPA Arena: ejecuta primero Tools > UNPA Arena > 1 - Configurar personajes y animaciones.");
                return;
            }
            var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { carpetaPrefabs })
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(g => g != null)
                .OrderBy(g => g.name)
                .ToList();

            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(Raiz + "/Shaders/ColorLuz.shader");
            var matPiso = MaterialPara("Piso", null, shader, null);
            matPiso.SetColor("_BaseColor", new Color(0.42f, 0.45f, 0.55f));
            matPiso.SetFloat("_Luz", 0f);
            AssetDatabase.SaveAssets();

            string ruta = Generado + "/Prueba_Fase1.unity";
            Scene anterior = SceneManager.GetActiveScene();
            Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(escena);
            try
            {
                var piso = GameObject.CreatePrimitive(PrimitiveType.Plane);
                piso.name = "Piso";
                piso.GetComponent<MeshRenderer>().sharedMaterial = matPiso;

                var visor = new GameObject("Visor de animaciones").AddComponent<VisorAnimaciones>();
                float separacion = 1.3f;
                float inicio = -separacion * (prefabs.Count - 1) / 2f;
                for (int i = 0; i < prefabs.Count; i++)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i], escena);
                    go.transform.position = new Vector3(inicio + separacion * i, 0f, 0f);
                    go.transform.rotation = Quaternion.identity;   // los modelos ya miran hacia la cámara (-Z)

                    var entrada = new VisorAnimaciones.Entrada
                    {
                        nombre = prefabs[i].name,
                        animador = go.GetComponentInChildren<Animator>(),
                    };
                    var ac = entrada.animador != null
                        ? entrada.animador.runtimeAnimatorController as AnimatorController
                        : null;
                    if (ac != null)
                        entrada.estados = ac.layers[0].stateMachine.states.Select(s => s.state.name).OrderBy(n => n).ToList();
                    visor.personajes.Add(entrada);
                }

                var cam = new GameObject("Camara").AddComponent<Camera>();
                cam.tag = "MainCamera";
                cam.transform.position = new Vector3(0.6f, 1.5f, -5.5f);
                cam.transform.LookAt(new Vector3(0.6f, 0.9f, 0f));
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.30f, 0.33f, 0.42f);
                cam.fieldOfView = 35f;

                EditorSceneManager.SaveScene(escena, ruta);
                Debug.Log("UNPA Arena: escena de prueba en " + ruta + ". Ábrela y pulsa Play.");
            }
            finally
            {
                SceneManager.SetActiveScene(anterior);
                EditorSceneManager.CloseScene(escena, true);
            }
        }
    }
}
