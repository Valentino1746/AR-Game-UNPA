using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PersonaAR.Editor
{
    internal static class InstalarPersonaAR
    {
        // La carpeta raíz se busca sola a partir del FBX.
        // Funciona en "Assets/PersonaAR" y también en "Assets/PersonaAR/Assets/PersonaAR".
        private static string Raiz;
        private static string Salida;
        private static string RutaModelo;
        private static string RutaAR;
        private static string RutaVisual;

        private const string NombreModelo = "Persona_LowPoly";
        private const string NombreClip = "Persona_Idle";

        // Colores de cada parte. Los nombres son iguales a los materiales del FBX.
        private static readonly Dictionary<string, Color> Colores = new Dictionary<string, Color>
        {
            { "MAT_Piel",     new Color(0.67f, 0.50f, 0.38f) },
            { "MAT_Playera",  new Color(0.42f, 0.44f, 0.48f) },
            { "MAT_Pantalon", new Color(0.30f, 0.42f, 0.63f) },
            { "MAT_Tenis",    new Color(0.94f, 0.94f, 0.94f) },
            { "MAT_Suela",    new Color(0.76f, 0.76f, 0.76f) },
            { "MAT_Cabello",  new Color(0.08f, 0.08f, 0.09f) },
            { "MAT_Ojos",     new Color(0.10f, 0.08f, 0.07f) },
            { "MAT_Labios",   new Color(0.64f, 0.45f, 0.38f) },
        };

        [MenuItem("Tools/Persona AR/1 - Generar prefabs URP")]
        private static void Generar()
        {
            try
            {
                BuscarRutas();

                if (!AssetDatabase.IsValidFolder(Salida))
                    AssetDatabase.CreateFolder(Raiz, "Generado");

                var shader = BuscarShader("ColorPlano");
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

                // Persona_Visual mide 1.70 m (escenas normales)
                // Persona_AR mide 8 cm (encima de la tarjeta)
                CrearPrefab(RutaVisual, "Persona_Visual", 1.70f, modelo, controlador, materiales);
                CrearPrefab(RutaAR, "Persona_AR", 0.08f, modelo, controlador, materiales);
                AssetDatabase.SaveAssets();

                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(RutaAR);
                EditorGUIUtility.PingObject(Selection.activeObject);
                Debug.Log("Persona AR: prefabs listos en " + Salida +
                    ". Asigna Persona_AR al campo Prefab Persona de MostrarPersona.");
            }
            catch (Exception error)
            {
                Debug.LogError("Persona AR: no se pudo terminar la instalación. " + error);
            }
        }

        private static void BuscarRutas()
        {
            string[] encontrados = AssetDatabase.FindAssets(NombreModelo + " t:Model");
            if (encontrados.Length == 0)
                throw new InvalidOperationException("No se encontró " + NombreModelo
                    + ".fbx. Comprueba que copiaste la carpeta PersonaAR completa.");

            // Ejemplo: Assets/PersonaAR/Models/Persona_LowPoly.fbx
            RutaModelo = AssetDatabase.GUIDToAssetPath(encontrados[0]);
            string carpetaModels = Path.GetDirectoryName(RutaModelo).Replace("\\", "/");
            Raiz = Path.GetDirectoryName(carpetaModels).Replace("\\", "/");

            Salida = Raiz + "/Generado";
            RutaAR = Salida + "/Persona_AR.prefab";
            RutaVisual = Salida + "/Persona_Visual.prefab";
        }

        private static Shader BuscarShader(string nombre)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(
                Raiz + "/Shaders/" + nombre + ".shader");
            if (shader == null)
                throw new InvalidOperationException("No se encontró el shader " + nombre
                    + ". Comprueba que copiaste la carpeta PersonaAR completa.");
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
            var path = Salida + "/Persona_Ciclo.controller";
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

        [MenuItem("Tools/Persona AR/2 - Crear escena de prueba")]
        private static void CrearDemo()
        {
            BuscarRutas();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaVisual);
            if (prefab == null)
            {
                Debug.LogWarning("Persona AR: ejecuta primero Tools > Persona AR > 1 - Generar prefabs URP.");
                return;
            }

            string ruta = Salida + "/Demo_Persona.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ruta) != null)
            {
                Debug.Log("Persona AR: abre la escena de prueba existente en " + ruta);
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
                Debug.Log("Persona AR: abre " + ruta + " como escena independiente y pulsa Play.");
            }
            finally
            {
                SceneManager.SetActiveScene(anterior);
                EditorSceneManager.CloseScene(demo, true);
            }
        }
    }
}
