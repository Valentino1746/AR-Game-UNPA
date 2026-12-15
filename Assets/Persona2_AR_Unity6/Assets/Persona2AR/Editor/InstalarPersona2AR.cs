using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Persona2AR.Editor
{
    internal static class InstalarPersona2AR
    {
        // La carpeta raíz se busca sola a partir del FBX.
        // Funciona en "Assets/Persona2AR" y también dentro de otra carpeta.
        private static string Raiz;
        private static string Salida;
        private static string RutaModelo;
        private static string RutaAR;
        private static string RutaVisual;

        private const string NombreModelo = "Persona2_LowPoly";
        private const string NombreClip = "Persona2_Idle";

        // Colores de cada parte. Los nombres son iguales a los materiales del FBX.
        private static readonly Dictionary<string, Color> Colores = new Dictionary<string, Color>
        {
            { "MAT_Piel",     new Color(0.80f, 0.61f, 0.50f) },
            { "MAT_Playera",  new Color(0.33f, 0.36f, 0.46f) },
            { "MAT_Pantalon", new Color(0.10f, 0.10f, 0.11f) },
            { "MAT_Cordon",   new Color(0.30f, 0.30f, 0.32f) },
            { "MAT_Crocs",    new Color(0.13f, 0.13f, 0.14f) },
            { "MAT_Suela",    new Color(0.47f, 0.43f, 0.39f) },
            { "MAT_Cabello",  new Color(0.05f, 0.045f, 0.045f) },
            { "MAT_Lentes",   new Color(0.03f, 0.03f, 0.035f) },
            { "MAT_Ojos",     new Color(0.14f, 0.09f, 0.06f) },
            { "MAT_Blanco",   new Color(0.93f, 0.91f, 0.88f) },
            { "MAT_Labios",   new Color(0.72f, 0.49f, 0.43f) },
            { "MAT_Amarillo", new Color(0.90f, 0.83f, 0.18f) },
            { "MAT_Turquesa", new Color(0.22f, 0.72f, 0.68f) },
            { "MAT_Rosa",     new Color(0.88f, 0.42f, 0.62f) },
        };

        [MenuItem("Tools/Persona2 AR/1 - Generar prefabs URP")]
        private static void Generar()
        {
            try
            {
                BuscarRutas();

                if (!AssetDatabase.IsValidFolder(Salida))
                    AssetDatabase.CreateFolder(Raiz, "Generado");

                var shader = BuscarShader("ColorPlano2");
                var modelo = PrepararModelo(out AnimationClip clip);

                var materiales = new Dictionary<string, Material>();
                foreach (var par in Colores)
                {
                    var mat = MaterialPara(par.Key, shader);
                    mat.SetColor("_BaseColor", par.Value);
                    EditorUtility.SetDirty(mat);
                    materiales[par.Key] = mat;
                }

                var controlador = ControladorPara(clip);

                // Persona2_Visual mide 1.75 m (escenas normales)
                // Persona2_AR mide 8 cm (encima de la tarjeta)
                CrearPrefab(RutaVisual, "Persona2_Visual", 1.75f, modelo, controlador, materiales);
                CrearPrefab(RutaAR, "Persona2_AR", 0.08f, modelo, controlador, materiales);
                AssetDatabase.SaveAssets();

                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(RutaAR);
                EditorGUIUtility.PingObject(Selection.activeObject);
                Debug.Log("Persona2 AR: prefabs listos en " + Salida +
                    ". Asigna Persona2_AR al campo Prefab Persona de MostrarPersona2.");
            }
            catch (Exception error)
            {
                Debug.LogError("Persona2 AR: no se pudo terminar la instalación. " + error);
            }
        }

        private static void BuscarRutas()
        {
            string[] encontrados = AssetDatabase.FindAssets(NombreModelo + " t:Model");
            if (encontrados.Length == 0)
                throw new InvalidOperationException("No se encontró " + NombreModelo
                    + ".fbx. Comprueba que copiaste la carpeta Persona2AR completa.");

            // Ejemplo: Assets/Persona2AR/Models/Persona2_LowPoly.fbx
            // Nombre exacto, para no confundirlo con otros modelos parecidos
            RutaModelo = encontrados.Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(r => Path.GetFileNameWithoutExtension(r) == NombreModelo);
            if (RutaModelo == null)
                throw new InvalidOperationException("No se encontró " + NombreModelo + ".fbx.");
            string carpetaModels = Path.GetDirectoryName(RutaModelo).Replace("\\", "/");
            Raiz = Path.GetDirectoryName(carpetaModels).Replace("\\", "/");

            Salida = Raiz + "/Generado";
            RutaAR = Salida + "/Persona2_AR.prefab";
            RutaVisual = Salida + "/Persona2_Visual.prefab";
        }

        private static Shader BuscarShader(string nombre)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(
                Raiz + "/Shaders/" + nombre + ".shader");
            if (shader == null)
                throw new InvalidOperationException("No se encontró el shader " + nombre
                    + ". Comprueba que copiaste la carpeta Persona2AR completa.");
            return shader;
        }

        private static GameObject PrepararModelo(out AnimationClip clip)
        {
            if (!(AssetImporter.GetAtPath(RutaModelo) is ModelImporter imp))
                throw new InvalidOperationException("No se encontró el FBX " + RutaModelo);

            imp.importAnimation = true;
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            imp.importCameras = false;
            imp.importLights = false;
            imp.optimizeGameObjects = false;
            imp.preserveHierarchy = true;
            imp.importNormals = ModelImporterNormals.Import; // conserva las caras planas (low poly)
            imp.SaveAndReimport();

            imp = (ModelImporter)AssetImporter.GetAtPath(RutaModelo);
            var clips = imp.defaultClipAnimations;
            if (clips.Length == 0)
                throw new InvalidOperationException("Unity no encontró la animación del FBX.");
            clips[0].name = NombreClip;
            clips[0].loopTime = true;
            clips[0].loopPose = false;
            imp.clipAnimations = clips;
            imp.SaveAndReimport();

            clip = AssetDatabase.LoadAllAssetsAtPath(RutaModelo)
                .OfType<AnimationClip>()
                .FirstOrDefault(a => a.name == NombreClip);
            if (clip == null || clip.length <= 0f)
                throw new InvalidOperationException("No se pudo importar la animación.");

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(RutaModelo);
            if (model == null)
                throw new InvalidOperationException("Unity no pudo leer el modelo.");
            return model;
        }

        private static Material MaterialPara(string nombre, Shader shader)
        {
            var path = Salida + "/" + nombre + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
                return mat;
            }
            mat = new Material(shader) { name = nombre };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static AnimatorController ControladorPara(AnimationClip clip)
        {
            var path = Salida + "/Persona2_Ciclo.controller";
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (ac == null)
                ac = AnimatorController.CreateAnimatorControllerAtPath(path);

            var sm = ac.layers[0].stateMachine;
            var st = sm.states.Select(s => s.state)
                .FirstOrDefault(s => s.name == "Reposo");
            if (st == null)
                st = sm.AddState("Reposo");
            st.motion = clip;
            sm.defaultState = st;
            EditorUtility.SetDirty(st);
            EditorUtility.SetDirty(sm);
            return ac;
        }

        private static void CrearPrefab(string ruta, string nombre, float altura,
            GameObject modelo, RuntimeAnimatorController controller,
            Dictionary<string, Material> materiales)
        {
            var root = new GameObject(nombre);
            try
            {
                // Objeto temporal. Se guarda como prefab y no queda en la escena.
                var obj = UnityEngine.Object.Instantiate(modelo, root.transform, false);
                obj.name = "ModeloFBX";

                bool hayMedida = false;
                Bounds medida = new Bounds();
                foreach (var rend in obj.GetComponentsInChildren<MeshRenderer>(true))
                {
                    // Cambiar cada material del FBX por el nuestro con el mismo nombre
                    var nuevos = rend.sharedMaterials;
                    for (int i = 0; i < nuevos.Length; i++)
                    {
                        if (nuevos[i] != null && materiales.ContainsKey(nuevos[i].name))
                            nuevos[i] = materiales[nuevos[i].name];
                    }
                    rend.sharedMaterials = nuevos;

                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    rend.receiveShadows = false;

                    if (!hayMedida)
                    {
                        medida = rend.bounds;
                        hayMedida = true;
                    }
                    else
                    {
                        medida.Encapsulate(rend.bounds);
                    }
                }
                if (!hayMedida)
                    throw new InvalidOperationException("El FBX no contiene mallas.");

                float alturaOriginal = medida.size.y;
                if (alturaOriginal <= 0f)
                    throw new InvalidOperationException("El modelo tiene un tamaño inválido.");

                // Los pies del modelo ya están en Y = 0, así que solo se escala
                root.transform.localScale = Vector3.one * (altura / alturaOriginal);

                if (!obj.TryGetComponent<Animator>(out var animator))
                {
                    animator = obj.AddComponent<Animator>();
                }
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                if (PrefabUtility.SaveAsPrefabAsset(root, ruta) == null)
                    throw new InvalidOperationException("No se pudo guardar " + ruta);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [MenuItem("Tools/Persona2 AR/2 - Crear escena de prueba")]
        private static void CrearDemo()
        {
            BuscarRutas();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaVisual);
            if (prefab == null)
            {
                Debug.LogWarning("Persona2 AR: ejecuta primero Tools > Persona2 AR > 1 - Generar prefabs URP.");
                return;
            }

            string ruta = Salida + "/Demo_Persona2.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ruta) != null)
            {
                Debug.Log("Persona2 AR: abre la escena de prueba existente en " + ruta);
                return;
            }

            Scene anterior = SceneManager.GetActiveScene();
            Scene demo = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(demo);
            try
            {
                PrefabUtility.InstantiatePrefab(prefab, demo);
                var cam = new GameObject("Camara de demostracion").AddComponent<Camera>();
                cam.transform.position = new Vector3(1.6f, 1.3f, 4.2f);
                cam.transform.LookAt(new Vector3(0f, 0.9f, 0f));
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.55f, 0.58f, 0.62f);
                cam.fieldOfView = 30f;
                cam.nearClipPlane = 0.03f;
                cam.farClipPlane = 30f;
                EditorSceneManager.SaveScene(demo, ruta);
                Debug.Log("Persona2 AR: abre " + ruta + " como escena independiente y pulsa Play.");
            }
            finally
            {
                SceneManager.SetActiveScene(anterior);
                EditorSceneManager.CloseScene(demo, true);
            }
        }
    }
}
